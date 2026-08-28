using System;
using UnityEngine;
using Aero.Sim;

namespace Aero.Sim
{
    /// <summary>
    /// 6-DOF 运动平台（Motion Platform）驱动模型。
    /// 实现经典协调 washout algorithm（classical washout filter）：
    ///   - 高通线性加速度通道：传递瞬态加速度（起飞、机动冲击），截止持续加速度
    ///   - 低通倾斜通道：用平台倾斜模拟持续加速度（重力分量）
    ///   - 高通角速度通道：传递瞬态姿态变化
    ///
    /// 输出为液压平台/六足平台指令：
    ///   - heave/sway/surge 位移（±0.5m）
    ///   - roll/pitch/yaw 角度（±30°）
    ///
    /// 参考：Reid & Nahon (1985) "Flight Simulator Motion-Base Drive Algorithm"
    /// </summary>
    public sealed class MotionPlatform
    {
        // —— 平台物理限制（典型 6-DOF Stewart 平台） ——
        public const float MaxDisplacement = 0.5f;     // ±0.5 m
        public const float MaxAngleRad = 0.52f;       // ±30° ≈ 0.52 rad

        // —— 滤波器截止频率（Hz） ——
        // 高通线性加速度：截止 0.4 Hz（瞬态持续约 2.5s 后归零，避免误激发体感）
        private const float HpAccelFc = 0.4f;
        // 低通倾斜通道：截止 0.1 Hz（缓慢倾斜，让人感觉"重力方向变了"）
        private const float LpTiltFc = 0.1f;
        // 高通角速度：截止 0.5 Hz（瞬态滚转/俯仰感）
        private const float HpRateFc = 0.5f;
        // 高通角速度一阶（去掉持续旋转感）
        private const float HpRate1stFc = 0.2f;

        // —— 缩放（仿真到平台的增益） ——
        private const float AccelGain = 1.0f;          // 1:1（仿真 1g → 平台 1g）
        private const float TiltLimit = 0.4f;          // 倾斜通道限幅（~23°，留余量给高通通道）

        // —— 二阶高通滤波器（用于线性加速度） ——
        private sealed class HighPass2
        {
            private float x1, x2, y1, y2;
            private float b0, b1, b2, a1, a2;
            private bool inited;

            // 双线性变换离散化：H(s) = s² / (s² + 2ζωs + ω²)
            public void Configure(float fc, float dt, float zeta = 0.707f)
            {
                float wc = 2f * MathF.PI * fc;
                float k = 2f / dt;
                float k2 = k * k;
                float kw = k * wc;
                float w2 = wc * wc;
                float denom = k2 + 2f * zeta * kw + w2;

                b0 =  k2 / denom;
                b1 = -2f * k2 / denom;
                b2 =  k2 / denom;
                a1 = (-2f * k2 + 2f * w2) / denom;
                a2 = (k2 - 2f * zeta * kw + w2) / denom;
            }

            public float Step(float u)
            {
                if (!inited) { x1 = x2 = y1 = y2 = u; inited = true; return 0f; }
                float y = b0 * u + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = u;
                y2 = y1; y1 = y;
                return y;
            }

            public void Reset() { inited = false; x1 = x2 = y1 = y2 = 0f; }
        }

        // —— 二阶低通滤波器（用于倾斜通道） ——
        private sealed class LowPass2
        {
            private float x1, x2, y1, y2;
            private float b0, b1, b2, a1, a2;
            private bool inited;

            // H(s) = ω² / (s² + 2ζωs + ω²)
            public void Configure(float fc, float dt, float zeta = 0.707f)
            {
                float wc = 2f * MathF.PI * fc;
                float k = 2f / dt;
                float k2 = k * k;
                float kw = k * wc;
                float w2 = wc * wc;
                float denom = k2 + 2f * zeta * kw + w2;

                b0 =  w2 / denom;
                b1 =  2f * w2 / denom;
                b2 =  w2 / denom;
                a1 = (-2f * k2 + 2f * w2) / denom;
                a2 = (k2 - 2f * zeta * kw + w2) / denom;
            }

            public float Step(float u)
            {
                if (!inited) { x1 = x2 = y1 = y2 = u; inited = true; return u; }
                float y = b0 * u + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = u;
                y2 = y1; y1 = y;
                return y;
            }

            public void Reset() { inited = false; x1 = x2 = y1 = y2 = 0f; }
        }

        // —— 一阶高通（用于角速度去直流） ——
        private sealed class HighPass1
        {
            private float y1;
            private float alpha;
            private bool inited;

            // H(s) = s / (s + ω), α = (2 - ω·dt) / (2 + ω·dt)
            public void Configure(float fc, float dt)
            {
                float wc = 2f * MathF.PI * fc;
                alpha = (2f - wc * dt) / (2f + wc * dt);
            }

            public float Step(float u)
            {
                if (!inited) { y1 = 0f; inited = true; return 0f; }
                float y = alpha * (y1 + u - prevU);
                prevU = u;
                y1 = y;
                return y;
            }
            private float prevU;
            public void Reset() { inited = false; y1 = prevU = 0f; }
        }

        // 三个二阶高通：surge（前向）、sway（侧向）、heave（垂直）
        private readonly HighPass2 hpSurge = new();
        private readonly HighPass2 hpSway = new();
        private readonly HighPass2 hpHeave = new();

        // 两个二阶低通：tilt_pitch（前向加速度 → 俯仰倾斜）、tilt_roll（侧向加速度 → 滚转倾斜）
        private readonly LowPass2 lpTiltPitch = new();
        private readonly LowPass2 lpTiltRoll = new();

        // 三个一阶高通：roll/pitch/yaw 角速度
        private readonly HighPass1 hpRollRate = new();
        private readonly HighPass1 hpPitchRate = new();
        private readonly HighPass1 hpYawRate = new();

        // 当前输出状态（供外部读取或 HUD 显示）
        public Vector3 Displacement;   // (surge, sway, heave) m
        public Vector3 EulerAngles;    // (pitch, yaw, roll) rad

        private float dt;
        private bool configured;

        /// <summary>配置滤波器系数（用固定步长 dt）。必须在 Update 首次调用前调用一次。</summary>
        public void Configure(double fixedDt)
        {
            dt = (float)fixedDt;
            hpSurge.Configure(HpAccelFc, dt);
            hpSway.Configure(HpAccelFc, dt);
            hpHeave.Configure(HpAccelFc, dt);
            lpTiltPitch.Configure(LpTiltFc, dt);
            lpTiltRoll.Configure(LpTiltFc, dt);
            hpRollRate.Configure(HpRate1stFc, dt);
            hpPitchRate.Configure(HpRate1stFc, dt);
            hpYawRate.Configure(HpRate1stFc, dt);
            configured = true;
        }

        /// <summary>
        /// 每物理步更新一次。
        /// 输入：
        ///   bodyAccel    机体系加速度（m/s²，已扣除重力）
        ///   bodyAngVel   机体系角速度（rad/s，x=pitch, y=yaw, z=roll）
        /// </summary>
        public void Update(Vector3 bodyAccel, Vector3 bodyAngVel)
        {
            if (!configured) return;

            // —— 1) 高通线性加速度通道 → 位移（二次积分近似） ——
            // 简化处理：用加速度通过二阶高通输出位移
            // 经典 washout：a_hp = HP(a_in)，然后积分两次得位移
            // 这里直接用二阶高通得到"等效位移感"（近似），避免双积分复杂度
            float surgeAccel = bodyAccel.z;   // 前向加速度
            float swayAccel  = bodyAccel.x;   // 侧向加速度
            float heaveAccel = bodyAccel.y;   // 垂直加速度

            // 高通后的加速度
            float surgeHp = hpSurge.Step(surgeAccel) * AccelGain;
            float swayHp  = hpSway.Step(swayAccel) * AccelGain;
            float heaveHp = hpHeave.Step(heaveAccel) * AccelGain;

            // 二次积分得位移（用梯形积分）
            // 简化：位移 = a_hp / ω²（稳态增益），近似为高通输出除以特征频率平方
            float dispScale = 1f / ((2f * MathF.PI * HpAccelFc) * (2f * MathF.PI * HpAccelFc));
            float surgeDisp = surgeHp * dispScale;
            float swayDisp  = swayHp  * dispScale;
            float heaveDisp = heaveHp * dispScale;

            // 限幅
            surgeDisp = Clamp(surgeDisp, -MaxDisplacement, MaxDisplacement);
            swayDisp  = Clamp(swayDisp,  -MaxDisplacement, MaxDisplacement);
            heaveDisp = Clamp(heaveDisp, -MaxDisplacement, MaxDisplacement);

            // —— 2) 低通倾斜通道：用平台倾斜模拟持续加速度 ——
            // 持续前向加速度 → 平台后仰（让飞行员感觉被压向椅背）
            // 持续侧向加速度 → 平台侧倾（让飞行员感觉重力方向偏移）
            // 倾斜角 = arctan(a_sustained / g)，g≈9.81
            const float g = 9.81f;
            float pitchTilt = lpTiltPitch.Step(surgeAccel);   // 持续前向加速度
            float rollTilt  = lpTiltRoll.Step(swayAccel);     // 持续侧向加速度

            // 转角度：arctan(a/g)
            float pitchTiltAngle = MathF.Atan2(pitchTilt, g);
            float rollTiltAngle  = MathF.Atan2(rollTilt,  g);

            // 倾斜通道限幅
            pitchTiltAngle = Clamp(pitchTiltAngle, -TiltLimit, TiltLimit);
            rollTiltAngle  = Clamp(rollTiltAngle,  -TiltLimit, TiltLimit);

            // —— 3) 高通角速度通道：直接传递瞬态角速度（去掉持续旋转） ——
            float pitchRateHp = hpPitchRate.Step(bodyAngVel.x);
            float yawRateHp   = hpYawRate.Step(bodyAngVel.y);
            float rollRateHp  = hpRollRate.Step(bodyAngVel.z);

            // 角速度积分得角度（一阶积分）
            float pitchRateAngle = pitchRateHp * dt * 2f;  // 增益 2 增强体感
            float yawRateAngle   = yawRateHp   * dt * 2f;
            float rollRateAngle  = rollRateHp  * dt * 2f;

            // 角度限幅
            pitchRateAngle = Clamp(pitchRateAngle, -MaxAngleRad, MaxAngleRad);
            yawRateAngle   = Clamp(yawRateAngle,   -MaxAngleRad, MaxAngleRad);
            rollRateAngle  = Clamp(rollRateAngle,  -MaxAngleRad, MaxAngleRad);

            // —— 4) 合成总输出 ——
            // 总俯仰角 = 倾斜通道 + 角速度通道
            float totalPitch = Clamp(pitchTiltAngle + pitchRateAngle, -MaxAngleRad, MaxAngleRad);
            float totalRoll  = Clamp(rollTiltAngle + rollRateAngle,   -MaxAngleRad, MaxAngleRad);
            float totalYaw   = Clamp(yawRateAngle,                   -MaxAngleRad, MaxAngleRad);

            Displacement = new Vector3(surgeDisp, swayDisp, heaveDisp);
            EulerAngles  = new Vector3(totalPitch, totalYaw, totalRoll);
        }

        /// <summary>归一化到 [0,1] 供 HUD 显示</summary>
        public Vector3 DisplacementNormalized
            => new Vector3(
                Displacement.z / MaxDisplacement,    // surge
                Displacement.x / MaxDisplacement,    // sway
                Displacement.y / MaxDisplacement);   // heave

        public Vector3 AngleNormalized
            => new Vector3(
                EulerAngles.x / MaxAngleRad,         // pitch
                EulerAngles.y / MaxAngleRad,         // yaw
                EulerAngles.z / MaxAngleRad);        // roll

        public void Reset()
        {
            hpSurge.Reset(); hpSway.Reset(); hpHeave.Reset();
            lpTiltPitch.Reset(); lpTiltRoll.Reset();
            hpRollRate.Reset(); hpPitchRate.Reset(); hpYawRate.Reset();
            Displacement = Vector3.zero;
            EulerAngles = Vector3.zero;
        }

        private static float Clamp(float v, float min, float max)
            => v < min ? min : (v > max ? max : v);
    }
}
