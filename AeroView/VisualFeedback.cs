using System;
using Aero.Sim;
using OpenTK.Mathematics;

namespace Aero.View
{
    /// <summary>
    /// 视觉反馈系统（Visual Feedback / "Flash 小游戏式体感欺骗"）
    /// 通过纯视觉手法在无硬件平台时增强代入感：
    ///   1) 相机震动：接地冲击、失速抖动、阵风
    ///   2) FOV 动态：加速/冲刺拉远视野
    ///   3) HUD 抖动：仪表随油门/速度抖动
    ///   4) G 力红视/黑视：高角速度或大过载时屏幕边缘变色
    ///   5) 速度模糊感（通过 FOV 拉伸近似）
    /// </summary>
    public sealed class VisualFeedback
    {
        // —— 相机震动 ——
        private float shakeAmplitude;       // 当前振幅（米）
        private float shakePhase;
        private const float MaxShakeAmp = 0.6f;
        private const float ShakeDecayPerSec = 1.8f;   // 衰减速率

        // —— FOV 动态 ——
        private const float BaseFov = 60f;
        private const float MaxFovBoost = 18f;          // 加速时最多拉到 78°
        private float currentFov = BaseFov;

        // —— HUD 抖动 ——
        private float hudShakeX, hudShakeY;

        // —— G 力效应 ——
        // blackout 模拟正过载（拉杆）→ 黑视
        // redout 模拟负过载（推杆）→ 红视
        private float blackout;        // 0..1
        private float redout;          // 0..1
        private float prevGNormal;     // 上一帧的机体垂直 G（用于求导检测突变）

        // —— 接地冲击检测 ——
        private float prevAltitude;
        private float prevVerticalSpeed;
        private bool firstFrame = true;

        /// <summary>
        /// 每帧更新（在渲染前调用）。
        /// dt：本帧时长（秒）
        /// s：飞行状态
        /// </summary>
        public void Update(float dt, in FlightState s)
        {
            if (dt <= 0f) return;

            // ===== 1) 接地冲击检测 =====
            if (!firstFrame)
            {
                // 检测高度从 >5m 跨越到 <2m 且垂直速度 < -2m/s → 视为接地
                if (prevAltitude > 5f && s.PosY < 2f && s.VelY < -2f)
                {
                    float impactStrength = Math.Min(Math.Abs(prevVerticalSpeed) * 0.12f, 1f);
                    AddShake(impactStrength);
                }
            }
            prevAltitude = s.PosY;
            prevVerticalSpeed = s.VelY;
            firstFrame = false;

            // ===== 2) 失速抖动 =====
            // 失速时（α > 15°）周期性小幅震动
            if (s.AoADeg > 15f)
            {
                float stallIntensity = Math.Clamp((s.AoADeg - 15f) / 8f, 0f, 1f);
                AddShake(stallIntensity * 0.08f * (float)Math.Abs(Math.Sin(s.TimeMs * 0.025)));
            }

            // ===== 3) 阵风/高动压震动 =====
            // 速度 > 120 m/s 或 Mach > 0.6 时持续小幅震动
            float dynamicShake = 0f;
            if (s.Airspeed > 120f)
            {
                dynamicShake = (s.Airspeed - 120f) * 0.001f;   // 0.001 m per m/s over 120
            }
            if (s.Mach > 0.6f)
            {
                dynamicShake += (s.Mach - 0.6f) * 0.3f;
            }
            AddShake(dynamicShake);

            // ===== 4) 油门震动 =====
            // 油门 > 80% 时引擎震动传递
            if (s.Throttle > 0.8f)
            {
                float engineShake = (s.Throttle - 0.8f) * 0.3f;   // 0..0.06
                AddShake(engineShake * (float)Math.Abs(Math.Sin(s.TimeMs * 0.05)));
            }

            // 衰减
            shakeAmplitude = Math.Max(0f, shakeAmplitude - ShakeDecayPerSec * dt);
            shakeAmplitude = Math.Min(shakeAmplitude, MaxShakeAmp);

            // ===== 5) FOV 动态 =====
            // 推力变化 + 加速度 → FOV 拉远（"速度感"）
            // 用体感加速度的前向分量作为"加速感"
            float accelForward = s.BodyAccelZ;   // m/s²
            float fovTarget = BaseFov + Math.Clamp(accelForward * 0.8f, -8f, MaxFovBoost);
            // 高速时也拉远（视觉冲击）
            if (s.Airspeed > 80f)
            {
                fovTarget += Math.Clamp((s.Airspeed - 80f) * 0.1f, 0f, 8f);
            }
            currentFov += (fovTarget - currentFov) * Math.Clamp(dt * 4f, 0f, 1f);

            // ===== 6) HUD 抖动 =====
            // 油门 / 速度 / 滚转速 → 抖动
            float hudShakeTarget = 0f;
            hudShakeTarget += s.Throttle * 0.6f;     // 油门越大抖越多
            hudShakeTarget += Math.Clamp(s.Airspeed / 200f, 0f, 1f);
            hudShakeTarget += Math.Clamp(Math.Abs(s.AngVelZ) * 0.1f, 0f, 0.5f);
            hudShakeTarget += shakeAmplitude * 4f;
            float jitterX = (float)(Math.Sin(s.TimeMs * 0.03) * 0.7 + Math.Sin(s.TimeMs * 0.071) * 0.3);
            float jitterY = (float)(Math.Cos(s.TimeMs * 0.029) * 0.7 + Math.Sin(s.TimeMs * 0.083) * 0.3);
            hudShakeX = jitterX * hudShakeTarget;
            hudShakeY = jitterY * hudShakeTarget;

            // ===== 7) G 力效应 =====
            // 机体垂直加速度（up 方向，扣重力后） → 法向过载
            // 巡航时 bodyAccelY ≈ 0；拉杆爬升时为正（+G，血液流向下身 → 黑视）
            // 推杆俯冲时为负（-G，血液流向头部 → 红视）
            // 转换为 G 当量：1G = 9.81 m/s²
            const float G = 9.81f;
            float gNormal = s.BodyAccelY / G;
            // 平滑（取低通），避免突变
            float gSmoothed = prevGNormal + (gNormal - prevGNormal) * Math.Clamp(dt * 3f, 0f, 1f);
            prevGNormal = gSmoothed;

            // 正过载 → 黑视（+3G 持续 2s 开始影响，+5G 严重）
            if (gSmoothed > 2f)
            {
                float intensity = Math.Clamp((gSmoothed - 2f) / 4f, 0f, 1f);   // 2~6G 映射到 0~1
                blackout += intensity * dt * 0.6f;   // 慢慢变黑
            }
            else
            {
                blackout -= dt * 0.8f;   // 恢复更快
            }
            // 负过载 → 红视（-1.5G 开始，-3G 严重）
            if (gSmoothed < -1f)
            {
                float intensity = Math.Clamp((-gSmoothed - 1f) / 2f, 0f, 1f);
                redout += intensity * dt * 0.6f;
            }
            else
            {
                redout -= dt * 0.8f;
            }
            blackout = Math.Clamp(blackout, 0f, 0.85f);
            redout = Math.Clamp(redout, 0f, 0.7f);
        }

        /// <summary>外部触发震动（如碰撞、阵风）</summary>
        public void AddShake(float amplitude)
        {
            shakeAmplitude = Math.Min(shakeAmplitude + amplitude, MaxShakeAmp);
        }

        /// <summary>获取当前相机震动偏移（世界坐标偏移）</summary>
        public Vector3 GetCameraShakeOffset(double timeMs)
        {
            if (shakeAmplitude < 0.001f) return Vector3.Zero;
            // 三种不同频率叠加，模拟自然震动
            double t = timeMs * 0.001;
            float x = (float)(Math.Sin(t * 31.4) * 0.5 + Math.Sin(t * 47.3) * 0.3 + Math.Sin(t * 73.1) * 0.2);
            float y = (float)(Math.Cos(t * 28.7) * 0.5 + Math.Sin(t * 53.2) * 0.3 + Math.Cos(t * 81.0) * 0.2);
            float z = (float)(Math.Sin(t * 35.5) * 0.5 + Math.Cos(t * 51.7) * 0.3 + Math.Sin(t * 77.3) * 0.2);
            return new Vector3(x, y, z) * shakeAmplitude;
        }

        /// <summary>当前 FOV（度），用于投影矩阵</summary>
        public float CurrentFov => currentFov;

        /// <summary>HUD 抖动偏移（像素）</summary>
        public (float dx, float dy) GetHudShake() => (hudShakeX, hudShakeY);

        /// <summary>黑视强度（0..1）</summary>
        public float BlackoutIntensity => blackout;

        /// <summary>红视强度（0..1）</summary>
        public float RedoutIntensity => redout;

        /// <summary>震动振幅（米，供外部判断）</summary>
        public float ShakeAmplitude => shakeAmplitude;
    }
}
