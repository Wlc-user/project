using UnityEngine;
using System;

namespace Aero
{
    /// <summary>
    /// 风洞数据查表：按迎角线性插值 Cl/Cd。
    /// 数据点须按 aoa 升序排列。长度为 0 表示禁用，回退到公式法。
    /// </summary>
    [System.Serializable]
    public struct AeroTable
    {
        public float[] aoaDeg;   // 升序
        public float[] cl;
        public float[] cd;

        public int Length => aoaDeg != null ? aoaDeg.Length : 0;

        public bool IsValid => aoaDeg != null && cl != null && cd != null
                                && aoaDeg.Length == cl.Length
                                && aoaDeg.Length == cd.Length
                                && aoaDeg.Length >= 2;

        /// <summary>
        /// 在表中按迎角线性插值 Cl/Cd。表外按端点水平外推。
        /// </summary>
        public void Sample(float aoa, out float outCl, out float outCd)
        {
            int n = aoaDeg.Length;
            if (n == 0) { outCl = 0f; outCd = 0f; return; }
            if (n == 1) { outCl = cl[0]; outCd = cd[0]; return; }

            // 越界水平外推
            if (aoa <= aoaDeg[0]) { outCl = cl[0]; outCd = cd[0]; return; }
            if (aoa >= aoaDeg[n - 1]) { outCl = cl[n - 1]; outCd = cd[n - 1]; return; }

            // 二分查找
            int lo = 0, hi = n - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (aoaDeg[mid] <= aoa) lo = mid; else hi = mid;
            }

            float a0 = aoaDeg[lo], a1 = aoaDeg[hi];
            float t = (aoa - a0) / (a1 - a0);
            outCl = cl[lo] + (cl[hi] - cl[lo]) * t;
            outCd = cd[lo] + (cd[hi] - cd[lo]) * t;
        }
    }

    /// <summary>
    /// 气动模型参数（可序列化、可由配置文件/总线注入）。
    /// 与 MonoBehaviour 解耦，便于在 QNX/Embedded Linux 上以纯 C# 运行。
    /// </summary>
    [System.Serializable]
    public struct AeroParams
    {
        public float airDensity;          // kg/m^3
        public float wingArea;            // m^2
        public float wingSpan;            // m（翼展，用于侧力/力矩参考长度）
        public float Cd0;                 // 零升阻力系数
        public float inducedDragFactor;   // K = 1/(π·AR·e)
        public float ClAlpha;             // 1/deg（线性斜率）
        public float Cl0;                 // 零迎角升力系数（带弯度翼型此值非零，如 NACA 2412 ≈ 0.25）
        public float ClMax;
        public float stallAngle;         // deg

        // 失速后衰减配置
        public float stallDecayRate;     // 失速后 Cl 衰减斜率（1/deg），典型 0.06~0.10
        public float postStallClMin;     // 失速深区 Cl 下限（深失速时仍保留多少升力，0.0~0.4）

        // 阻力高阶项（可选，0 = 关闭）
        public float cdQuarticFactor;     // Cd 四次项系数 Cd=Cd0+K2·Cl²+K4·Cl⁴

        // 稳定性保护
        public float maxSpeed;            // m/s，动压钳制
        public float lowSpeedDampThreshold;
        public float lowSpeedDamping;

        // 风洞数据表（优先于公式法）
        public AeroTable table;

        // ISA 大气模型开关（true 时按 altitude 计算密度，覆盖 airDensity）
        public bool useISA;

        // 马赫数压缩性修正（Prandtl-Glauert），>0.3 Mach 时启用
        public bool useCompressibility;
        public float machStallShift;      // 每马赫数失速角减小量（典型 2°/M）
        public float machClMaxShift;      // 每马赫数 ClMax 减小量（典型 0.1/M）

        // —— 阶段 2: 侧滑角 β 侧力耦合 ——
        public bool useSideslip;           // 启用侧滑侧力（转弯、侧风必备）
        public float CyBeta;              // 侧力系数斜率 dCy/dβ，1/deg（典型 -0.5~-0.6）
        public float CnBeta;              // 偏航稳定导数 dCn/dβ（典型 0.05~0.1）
        public float ClBeta;              // 滚转稳定导数 dCl/dβ（后掠翼典型 -0.1~-0.15）

        // —— 阶段 2: 地面效应 ——
        public bool useGroundEffect;      // 启用地面效应（起降阶段）
        public float groundEffectSpan;    // 翼展 m（特征尺度）

        // —— 阶段 2: 控制面增量 ——
        public bool useControls;          // 启用控制面气动力
        public float ClDeltaElevator;     // 升降舵每弧度 Cl 增量
        public float CmDeltaElevator;     // 升降舵俯仰力矩斜率（负号：拉杆抬头）
        public float ClDeltaAileron;      // 副翼滚转力矩斜率 dCl/da_rad
        public float CyDeltaRudder;       // 方向舵侧力斜率
        public float CnDeltaRudder;      // 方向舵偏航力矩斜率

        // —— 阶段 3: 旋转气动导数（螺旋/尾旋核心）——
        // 无量纲角速度：(p̂, q̂, r̂) = (p·b/2V, q·c̄/V, r·b/2V)
        // b=翼展，c̄=平均气动弦，V=空速
        public bool useRotationalDamping;  // 启用旋转阻尼（平飞时角速度为 0，不影响基本测试）
        public float Cl_p;                 // 滚转阻尼 dCl/dp̂（典型 -0.5，失速后可反号→自转）
        public float Cn_r;                 // 偏航阻尼 dCn/dr̂（典型 -0.1~ -0.2）
        public float Cl_r;                 // 偏航→滚转交叉 dCl/dr̂（典型 0.1~0.4）
        public float Cn_p;                 // 滚转→偏航交叉 dCn/dp̂（adverse yaw，典型 -0.05~-0.2）
        public float Cm_q;                 // 俯仰阻尼 dCm/dq̂（典型 -5~-15）
        public float meanChord;            // 平均气动弦长 c̄（m），用于 q̂ 无量纲化

        // —— 阶段 3: 大迎角自转/尾旋修正 ——
        public bool useAutorotation;       // 启用失速后自转修正
        public float autorotationAoA;      // 自转起效 AoA 阈值（deg，典型 18~22°）
        public float autorotationStrength; // 自转强度系数（0~1，1=完全反号 Cl_p）

        public static AeroParams Default()
        {
            return new AeroParams
            {
                airDensity = 1.225f,
                wingArea = 16.2f,
                wingSpan = 11.0f,         // 教练机典型翼展 ~11m（Cessna 172 类）
                Cd0 = 0.025f,
                inducedDragFactor = 0.05f,
                ClAlpha = 0.11f,
                Cl0 = 0f,                // 默认对称翼（飞机可用 0.1~0.3 模拟带弯度主翼）
                ClMax = 1.4f,
                stallAngle = 15f,
                stallDecayRate = 0.18f,   // 失速后较陡衰减（实测 NACA 0012 ≈0.2/deg）
                postStallClMin = 0.2f,    // 深失速保留 20% 升力（非完全落空）
                cdQuarticFactor = 0f,     // 默认关闭高阶项（如需更准大迎角阻力可设 0.018）
                maxSpeed = 300f,
                lowSpeedDampThreshold = 5f,
                lowSpeedDamping = 0.5f,
                table = default,          // 默认不启用查表
                useISA = true,             // 默认启用 ISA 大气（高度耦合）
                useCompressibility = true, // 默认启用压缩性修正
                machStallShift = 2f,       // 跨音速失速角减小 2°/M
                machClMaxShift = 0.1f,     // ClMax 减小 0.1/M

                // —— 阶段 2: 侧滑/控制面/地面效应 ——
                useSideslip = true,        // 启用 β 侧力耦合
                CyBeta = -0.55f,           // 侧力斜率 dCy/dβ（典型 -0.5~-0.6/deg）
                CnBeta = 0.07f,            // 偏航稳定导数 dCn/dβ（典型 0.05~0.1/deg）
                ClBeta = -0.12f,           // 滚转稳定导数 dCl/dβ（典型 -0.1~-0.15/deg，后掠翼）
                useGroundEffect = true,    // 启用地面效应
                groundEffectSpan = 12f,    // 翼展 m（地面效应特征尺度）
                useControls = true,        // 启用控制面增量
                ClDeltaElevator = 0.6f,    // 升降舵每弧度 Cl 增量（控制俯仰）
                CmDeltaElevator = -1.2f,   // 升降舵俯仰力矩（负号：拉杆抬头）
                ClDeltaAileron = 0.18f,    // 副翼滚转力矩斜率
                CyDeltaRudder = -0.45f,    // 方向舵侧力
                CnDeltaRudder = -0.6f,     // 方向舵偏航力矩

                // —— 阶段 3: 旋转气动导数（教练机典型值）——
                useRotationalDamping = true,
                meanChord = 1.5f,          // 平均气动弦 c̄ ≈ S/b = 16.2/11 ≈ 1.47m
                Cl_p = -0.5f,              // 滚转阻尼（典型 -0.4~-0.6）
                Cn_r = -0.15f,             // 偏航阻尼（典型 -0.1~-0.2）
                Cl_r = 0.2f,               // 偏航→滚转交叉（典型 0.1~0.4）
                Cn_p = -0.1f,              // 滚转→偏航交叉（adverse yaw）
                Cm_q = -8f,                // 俯仰阻尼（典型 -5~-15）
                useAutorotation = true,    // 启用失速后自转修正
                autorotationAoA = 18f,     // 18° 起效（stallAngle 15°+ 3° 余量）
                autorotationStrength = 0.7f, // 70% 反号强度（不全反，避免过强）
            };
        }
    }

    /// <summary>
    /// 气动模型输入状态（由外部刚体/传感器填入）。
    /// </summary>
    public struct AeroState
    {
        public Vector3 velocity;          // 世界系速度 m/s
        public Vector3 forward;           // 机体前向（单位向量）
        public Vector3 up;                // 机体上向（单位向量）
        public Vector3 right;            // 机体右向（单位向量）
        public float altitude;           // 海拔高度 m（用于 ISA 大气密度计算）
        // 控制面偏度（弧度，正负按航空约定：拉杆为正 elevator，右滚为正 aileron，右舵为正 rudder）
        public float elevatorRad;         // 升降舵偏度
        public float aileronRad;          // 副翼偏度
        public float rudderRad;           // 方向舵偏度

        // 阶段 3: 机体系角速度（rad/s），用于旋转气动导数（螺旋/尾旋）
        // x = pitch rate (q)，y = yaw rate (r)，z = roll rate (p)
        public Vector3 angularVelocityBody;
    }

    /// <summary>
    /// 气动模型输出力（世界系，牛顿）。
    /// </summary>
    public struct AeroForces
    {
        public Vector3 lift;              // 升力
        public Vector3 drag;              // 阻力
        public Vector3 sideForce;         // 侧力（机体右向为正）
        public Vector3 total;             // 合力 = lift + drag + sideForce
        public Vector3 liftDirection;     // 升力方向（供可视化）
        // 机体坐标系力矩（N·m，绕 right/pitch、forward/roll、up/yaw）
        public Vector3 moment;             // x=pitch, y=yaw, z=roll（按 Unity 习惯）
        public float aoaDeg;              // 当前迎角（度，带符号）
        public float betaDeg;             // 当前侧滑角（度，带符号）
        public float cl;
        public float cd;
        public float cy;                  // 侧力系数
        public float q;                  // 动压
        public float density;             // 当前空气密度 kg/m³（ISA 计算）
        public float mach;                // 当前马赫数
        public float groundEffectFactor;  // 地面效应系数（1.0=无，>1 升力放大）
        public bool valid;                // 本帧是否有效（无效则不应施力）

        // 阶段 3: 旋转导数力矩（机体系，N·m，仅供调试/可视化）
        public Vector3 rotMoment;         // x=pitch_damp, y=yaw_damp, z=roll_damp
        public float spinPhase;          // 0=正常, 0.33=失速进入, 0.66=尾旋, 1=平尾旋
        public float autorotationFactor; // 自转强度（0~1，>0 pro-spin yaw）
    }

    /// <summary>
    /// 纯 C# 气动算法核心，无 MonoBehaviour 依赖，无 Input 依赖，无 Editor 依赖。
    /// 可在 QNX/Embedded Linux/.NET Core 上独立运行与单元测试。
    /// 所有方法无副作用、零 GC（输出通过 out/ref struct 返回）。
    /// </summary>
    public static class AeroCore
    {
        /// <summary>
        /// 计算给定状态下的气动力。
        /// 不依赖 Time、不依赖 Rigidbody，dt 由调用方决定（如需积分）。
        /// </summary>
        public static AeroForces Compute(in AeroParams p, in AeroState s)
        {
            AeroForces o = default;
            Vector3 v = s.velocity;

            // NaN 防护
            if (IsNaN(v) || IsNaN(s.forward) || IsNaN(s.up))
            {
                o.valid = false;
                return o;
            }

            float speed = v.magnitude;
            o.q = 0f;

            // 低速阻尼（防静止鬼畜），由调用方施加到刚体上
            // 这里只算出"是否需要低速阻尼"，由 wrapper 决定怎么施加
            // 为了让算法核心保持纯函数，低速阻尼改在 wrapper 处理
            if (speed < 0.1f)
            {
                o.valid = false;
                return o;
            }

            Vector3 vDir = v / speed;
            float effSpeed = Mathf.Min(speed, p.maxSpeed);

            // —— ISA 大气密度（高度耦合）——
            // 11km 以下：T=15-0.0065h (℃), ρ = ρ₀·(T/T₀)^4.256
            // 11~20km：等温层，ρ = ρ₁·exp(-(h-11000)/6341)
            float rho = p.airDensity;
            if (p.useISA)
            {
                rho = IsaDensity(s.altitude);
            }
            o.density = rho;

            // —— 马赫数（压缩性耦合）——
            // 音速 a = √(γ·R·T)  γ=1.4, R=287 J/kg/K
            float tempK = p.useISA ? IsaTemperatureK(s.altitude) : 288.15f;
            float soundSpeed = Mathf.Sqrt(1.4f * 287f * tempK);
            float mach = effSpeed / soundSpeed;
            o.mach = mach;

            float q = 0.5f * rho * effSpeed * effSpeed;
            o.q = q;

            // 迎角：用 atan2 直接计算带符号角度，避免 Sign(0) 在纯俯仰情况下失效
            // 正迎角定义：速度方向在机体下方（即飞机相对气流抬头）
            // sin α = -Dot(vDir, up)：速度向下穿过机翼 → sin α > 0
            // cos α =  Dot(vDir, forward)
            Vector3 f = s.forward;
            float sinAlpha = -Vector3.Dot(vDir, s.up);
            float cosAlpha = Mathf.Clamp(Vector3.Dot(vDir, f), -1f, 1f);
            float signedAoA = Mathf.Atan2(sinAlpha, cosAlpha) * Mathf.Rad2Deg;
            o.aoaDeg = signedAoA;

            // —— 侧滑角 β（带符号）——
            // β 定义：速度向量在机体右向的投影，β>0 表示气流从左侧来（飞机右侧滑）
            // sin β = Dot(vDir, right)
            Vector3 r = s.right;
            float sinBeta = Mathf.Clamp(Vector3.Dot(vDir, r), -1f, 1f);
            float cosBeta = Mathf.Clamp(Vector3.Dot(vDir, f), -1f, 1f);
            float signedBeta = Mathf.Atan2(sinBeta, cosBeta) * Mathf.Rad2Deg;
            o.betaDeg = signedBeta;

            // —— 压缩性修正（Prandtl-Glauert）——
            // M<0.3 不修正；0.3<M<0.75 用 1/√(1-M²)；M>0.75 不再适用（已接近波阻发散）
            float pgFactor = 1f;
            float stallAngleEff = p.stallAngle;
            float clMaxEff = p.ClMax;
            if (p.useCompressibility && mach > 0.3f)
            {
                float mClamped = Mathf.Min(mach, 0.75f);
                pgFactor = 1f / Mathf.Sqrt(1f - mClamped * mClamped);
                // 跨音速失速前移、ClMax 下降
                float dm = mach - 0.3f;
                if (dm < 0f) dm = 0f;
                stallAngleEff = p.stallAngle - p.machStallShift * dm;
                clMaxEff = p.ClMax - p.machClMaxShift * dm;
                if (stallAngleEff < 5f) stallAngleEff = 5f;   // 下限保护
                if (clMaxEff < 0.6f) clMaxEff = 0.6f;
            }

            // Cl/Cd：风洞表优先，回退到公式
            // 注意：查表得到的是 M=0 的值，需要乘压缩性系数
            float cl, cd;
            if (p.table.IsValid)
            {
                p.table.Sample(signedAoA, out cl, out cd);
                // 查表法只对 Cl 做 Prandtl-Glauert 修正，Cd 单独加波阻
                cl *= pgFactor;
                // 波阻增量（马赫数>0.6 后显著）
                if (mach > 0.6f)
                {
                    float dm = mach - 0.6f;
                    cd += 20f * dm * dm;   // 简化波阻近似
                }
            }
            else
            {
                // Cl = Cl0 + ClAlpha·α
                // 线性区：直接叠加零迎角升力，受 ClMax 钳制（防止线性外推过头）
                // 失速后：以 stallDecayRate 斜率衰减，独立于 ClMax（已在下降无需钳上限）
                //         深失速保留 postStallClMin
                float absAoA = Mathf.Abs(signedAoA);
                float sign = Mathf.Sign(signedAoA);
                if (absAoA <= stallAngleEff)
                {
                    // 线性区
                    cl = p.Cl0 + p.ClAlpha * signedAoA;
                    cl *= pgFactor;
                    cl = Mathf.Clamp(cl, -clMaxEff, clMaxEff);
                }
                else
                {
                    // 失速区：从"实际失速点 Cl"开始衰减
                    float linearClAtStall = p.Cl0 + sign * p.ClAlpha * stallAngleEff;
                    linearClAtStall *= pgFactor;
                    float clAtStall = sign * Mathf.Min(Mathf.Abs(linearClAtStall), clMaxEff);
                    float beyond = absAoA - stallAngleEff;
                    float decayed = clAtStall - sign * p.stallDecayRate * beyond;
                    float absDecayed = Mathf.Abs(decayed);
                    float absCl = Mathf.Max(p.postStallClMin, absDecayed);
                    if (Mathf.Abs(clAtStall) < p.postStallClMin)
                        absCl = Mathf.Abs(clAtStall);
                    cl = sign * absCl;
                }

                // Cd = Cd0 + K2·Cl² [+ K4·Cl⁴]
                float clSq = cl * cl;
                cd = p.Cd0 + p.inducedDragFactor * clSq;
                if (p.cdQuarticFactor > 0f)
                    cd += p.cdQuarticFactor * clSq * clSq;
                // 波阻
                if (mach > 0.6f)
                {
                    float dm = mach - 0.6f;
                    cd += 20f * dm * dm;
                }
            }
            o.cl = cl;
            o.cd = cd;

            // —— 地面效应（h < 翼展·1.5 时生效）——
            // 经验公式：GE factor = 1 / (1 + (h/b)²·0.15)，h<翼展/2 时显著
            // 同时减小诱导阻力（Cd_i *= 1/GE）
            float geFactor = 1f;
            if (p.useGroundEffect && p.groundEffectSpan > 0f && s.altitude < p.groundEffectSpan * 2f)
            {
                float hOverB = s.altitude / p.groundEffectSpan;
                // (1 - exp(-16·h/b))：极低高度时趋近 0.5（升力翻倍极限），高处趋近 1
                float geRaw = 1f - 0.5f * Mathf.Exp(-5.0f * hOverB);
                geFactor = Mathf.Clamp(geRaw, 1f, 1.5f);
                // 低高度时阻力减小（诱导阻力下降）
                if (hOverB < 1.5f)
                {
                    float dragReduce = 1f - 0.4f * Mathf.Exp(-3.0f * hOverB);
                    cd *= dragReduce;
                    o.cd = cd;
                }
            }
            o.groundEffectFactor = geFactor;

            // 升力方向
            Vector3 liftDir = Vector3.Cross(Vector3.Cross(vDir, s.up), vDir).normalized;
            if (Vector3.Dot(liftDir, s.up) < 0f) liftDir = -liftDir;
            o.liftDirection = liftDir;

            // —— 侧力（β + 方向舵）——
            float cy = 0f;
            Vector3 sideForce = Vector3.zero;
            if (p.useSideslip && Mathf.Abs(signedBeta) < 90f)
            {
                float betaRad = signedBeta * Mathf.Deg2Rad;
                // β 单位 deg，CyBeta 单位 1/deg → Cy = CyBeta·β(deg) + CyDeltaRudder·δr
                cy = p.CyBeta * signedBeta;
                if (p.useControls)
                {
                    cy += p.CyDeltaRudder * s.rudderRad;
                }
                o.cy = cy;
                // 侧力作用方向：沿机体 right（Cy>0 时侧力向左，因为 CyBeta<0 与 β>0 同号相乘得负）
                // 简化：sideForce = q·S·Cy·(right)
                sideForce = r * (q * p.wingArea * cy);
            }
            o.sideForce = sideForce;

            // 升力/阻力（地面效应放大升力）
            o.lift = liftDir * (q * p.wingArea * cl * geFactor);
            o.drag = -vDir * (q * p.wingArea * cd);
            o.total = o.lift + o.drag + o.sideForce;

            // —— 力矩（机体系，绕 right=pitch、up=yaw、forward=roll）——
            // 注意：Unity Vector3(x,y,z) 对应 (pitch, yaw, roll) 顺序
            float pitchMoment = 0f;
            float yawMoment = 0f;
            float rollMoment = 0f;
            float cRef = p.wingArea / p.wingSpan;   // 平均气动弦长 m（近似）
            if (p.useSideslip && Mathf.Abs(signedBeta) < 90f)
            {
                // 偏航恢复力矩：Cn = CnBeta·β(deg)
                yawMoment += p.CnBeta * signedBeta * q * p.wingArea * p.wingSpan;
                // 滚转稳定力矩：Cl = ClBeta·β(deg)（后掠翼 β>0 → 右滚趋势）
                rollMoment += p.ClBeta * signedBeta * q * p.wingArea * p.wingSpan;
            }
            if (p.useControls)
            {
                // 升降舵俯仰力矩
                pitchMoment += p.CmDeltaElevator * s.elevatorRad * q * p.wingArea * cRef;
                // 升降舵升力增量（拉杆抬头同时增加一些升力）
                // 注意：增量叠加在 lift 上已通过 cl 间接体现，这里只算力矩
                // 副翼滚转力矩
                rollMoment += p.ClDeltaAileron * s.aileronRad * q * p.wingArea * p.wingSpan;
                // 方向舵偏航力矩
                yawMoment += p.CnDeltaRudder * s.rudderRad * q * p.wingArea * p.wingSpan;
            }

            // —— 阶段 3: 旋转气动导数（螺旋/尾旋核心）——
            // 无量纲角速度：p̂ = p·b/(2V), q̂ = q·c̄/V, r̂ = r·b/(2V)
            // 力矩 = q_dyn · S · b · Ci_j · ω̂_j（滚转/偏航用 b 参考长度）
            //      = q_dyn · S · c̄ · Cm_q · q̂（俯仰用 c̄ 参考长度）
            // AeroState.angularVelocityBody 约定：x=q(pitch), y=r(yaw), z=p(roll)
            float rotPitch = 0f, rotYaw = 0f, rotRoll = 0f;
            float autorotFactor = 0f;
            if (p.useRotationalDamping && effSpeed > 1f)
            {
                float halfSpan = p.wingSpan * 0.5f;
                float chordRef = p.meanChord > 0f ? p.meanChord : cRef;
                float pHat = s.angularVelocityBody.z * halfSpan / effSpeed;   // roll rate p
                float qHat = s.angularVelocityBody.x * chordRef / effSpeed;    // pitch rate q
                float rHat = s.angularVelocityBody.y * halfSpan / effSpeed;    // yaw rate r

                // 自转修正：失速后 Cl_p 反号（机翼自转现象）
                // 当 AoA > autorotationAoA 时，按强度系数将 Cl_p 朝反号方向修正
                float clPEff = p.Cl_p;
                float cnREff = p.Cn_r;
                if (p.useAutorotation && Mathf.Abs(signedAoA) > p.autorotationAoA)
                {
                    float beyond = Mathf.Abs(signedAoA) - p.autorotationAoA;
                    float blend = Mathf.Min(beyond / 10f, 1f);   // 10° 内渐变到全强度
                    autorotFactor = p.autorotationStrength * blend;
                    clPEff = p.Cl_p * (1f - 2f * autorotFactor);  // strength=1 时完全反号
                    cnREff = p.Cn_r * (1f - 0.5f * autorotFactor); // 偏航阻尼减弱（pro-spin）
                }

                // 力矩 = q · S · b · C · ω̂
                float rollRefForce = q * p.wingArea * p.wingSpan;
                rotRoll = (clPEff * pHat + p.Cl_r * rHat) * rollRefForce;
                rotYaw = (cnREff * rHat + p.Cn_p * pHat) * rollRefForce;
                rotPitch = p.Cm_q * qHat * q * p.wingArea * chordRef;

                rollMoment += rotRoll;
                yawMoment += rotYaw;
                pitchMoment += rotPitch;
            }
            o.rotMoment = new Vector3(rotPitch, rotYaw, rotRoll);
            o.autorotationFactor = autorotFactor;

            // —— 尾旋模式判定（基于 AoA + 角速度耦合）——
            // spinPhase: 0=正常, 0.33=失速进入, 0.66=尾旋, 1=平尾旋
            float absAoAForSpin = Mathf.Abs(signedAoA);
            float spinYawRate = Mathf.Abs(s.angularVelocityBody.y);
            if (absAoAForSpin > p.autorotationAoA + 15f && spinYawRate > 1.5f)
                o.spinPhase = 1f;   // 平尾旋（大 AoA + 快偏航）
            else if (absAoAForSpin > p.autorotationAoA + 8f && spinYawRate > 1.0f)
                o.spinPhase = 0.66f; // 已进入尾旋
            else if (absAoAForSpin > p.autorotationAoA)
                o.spinPhase = 0.33f; // 失速进入区
            else
                o.spinPhase = 0f;
            o.moment = new Vector3(pitchMoment, yawMoment, rollMoment);

            // 输出 NaN 防护
            // —— 数值发散防护：力矩超阈值视为失控，输出清零防止 NaN 传播 ——
            const float MaxMoment = 1e6f;
            if (float.IsNaN(o.moment.x) || float.IsNaN(o.moment.y) || float.IsNaN(o.moment.z) ||
                Math.Abs(o.moment.x) > MaxMoment || Math.Abs(o.moment.y) > MaxMoment || Math.Abs(o.moment.z) > MaxMoment)
            {
                o.moment = Vector3.zero;
                o.sideForce = Vector3.zero;
            }

            if (IsNaN(o.total) || float.IsNaN(o.moment.x))
            {
                o.valid = false;
                return o;
            }

            o.valid = true;
            return o;
        }

        /// <summary>低速度时的线性阻尼力（牛顿），由 wrapper 施加。</summary>
        public static Vector3 LowSpeedDampingForce(in AeroParams p, in Vector3 velocity)
        {
            float speed = velocity.magnitude;
            if (speed >= p.lowSpeedDampThreshold || speed < 0.001f) return Vector3.zero;
            return -velocity * p.lowSpeedDamping;
        }

        private static bool IsNaN(Vector3 v)
        {
            return float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z);
        }

        // —— ISA 标准大气模型 ——
        // 0~11km:  对流层 T = T₀ - L·h,  ρ = ρ₀·(T/T₀)^(g/(L·R)-1) = ρ₀·(T/T₀)^4.256
        // 11~20km: 等温层 T=216.65K, ρ = ρ₁·exp(-(h-11000)/H), H=RT/g=6341m
        // 20~32km: 温度逆温层（此处简化为等温延伸）
        private const float SeaLevelTempK = 288.15f;   // 15℃
        private const float SeaLevelDensity = 1.225f;
        private const float TempLapse = 0.0065f;        // K/m
        private const float TropopauseK = 216.65f;     // 11km 温度
        private const float TropopauseDensity = 0.36391f; // 11km 密度
        private const float ScaleHeight = 6341f;       // 等温层标高
        private const float MaxAltitude = 20000f;      // 模型有效上限

        public static float IsaDensity(float altitude)
        {
            if (altitude <= 0f) return SeaLevelDensity;
            if (altitude >= MaxAltitude) return 0.088f;  // 20km 密度上限

            if (altitude <= 11000f)
            {
                float tempK = SeaLevelTempK - TempLapse * altitude;
                float ratio = tempK / SeaLevelTempK;
                return SeaLevelDensity * Mathf.Pow(ratio, 4.256f);
            }
            else
            {
                // 等温层指数衰减
                return TropopauseDensity * Mathf.Exp(-(altitude - 11000f) / ScaleHeight);
            }
        }

        public static float IsaTemperatureK(float altitude)
        {
            if (altitude <= 0f) return SeaLevelTempK;
            if (altitude <= 11000f) return SeaLevelTempK - TempLapse * altitude;
            return TropopauseK;  // 对流层以上等温
        }

        // 发动机高度特性（推力随密度衰减）
        // T(h)/T₀ = (ρ(h)/ρ₀)^n，n≈0.7（涡扇典型）
        public static float ThrustAltitudeFactor(float altitude)
        {
            float rhoRatio = IsaDensity(altitude) / SeaLevelDensity;
            return Mathf.Pow(rhoRatio, 0.7f);
        }
    }
}
