using System;
using UnityEngine;

namespace Aero.Sim
{
    /// <summary>
    /// 发动机 + 燃油模型
    ///
    /// 特性：
    ///   1) 油门一阶滞后（涡扇发动机 2-4s 才能达到目标推力）
    ///   2) 加力段（throttle > 0.85 时推力倍增 1.5×，油耗 ×2.5）
    ///   3) 高度衰减（ISA 密度比 ^0.7，涡扇典型）
    ///   4) 油耗消耗 fuelMass，总质量随之减小
    ///   5) 燃料耗尽 → 推力归零（模拟熄火）
    ///   6) CG 偏移（简化：燃油消耗不影响 CG，仅影响总质量）
    /// </summary>
    public sealed class EngineModel
    {
        // —— 状态 ——
        public float FuelMass { get; private set; }       // kg
        public float ThrottleActual { get; private set; } // 0..1（经滞后）
        public float ThrustOutput { get; private set; }    // N（实际推力）
        public float FuelFlow { get; private set; }        // kg/s
        public bool Flameout { get; private set; }         // 燃料耗尽

        // —— 配置 ——
        public float EmptyMass { get; set; } = 8000f;       // 干重 kg
        public float MaxFuelMass { get; set; } = 2000f;     // 满油 kg
        public float MaxThrustSL { get; set; } = 20000f;    // 海平面最大推力 N
        public float AfterburnerThrustMul { get; set; } = 1.5f;  // 加力推力倍数
        public float AfterburnerThreshold { get; set; } = 0.85f;  // 油门 > 此值启动加力

        // —— 时间常数 ——
        private const float ThrottleLagTau = 2.0f;       // 油门响应时间常数（2s）
        private const float SpoolDownTau = 4.0f;         // 减速更慢

        // —— 油耗模型（涡扇 SFC）——
        // 巡航 SFC ≈ 0.5 kg/(N·h) = 0.000139 kg/(N·s)
        // 加力段 SFC ≈ 2.5× 巡航
        private const float SfcCruise = 0.000139f;
        private const float SfcAbRatio = 2.5f;

        public float TotalMass => EmptyMass + FuelMass;

        public EngineModel()
        {
            FuelMass = MaxFuelMass;
            ThrottleActual = 0.25f;
            ThrustOutput = 0f;
        }

        public void Reset()
        {
            FuelMass = MaxFuelMass;
            ThrottleActual = 0.25f;
            ThrustOutput = 0f;
            FuelFlow = 0f;
            Flameout = false;
            Console.WriteLine($"[Engine] 复位 燃油={FuelMass:F0}kg 总质量={TotalMass:F0}kg");
        }

        public void Refuel(float kg)
        {
            FuelMass = Math.Min(MaxFuelMass, FuelMass + kg);
            Flameout = false;
            Console.WriteLine($"[Engine] 加油 +{kg:F0}kg 当前燃油={FuelMass:F0}kg");
        }

        /// <summary>
        /// 更新发动机模型。
        /// </summary>
        /// <param name="throttleCmd">油门指令 0..1</param>
        /// <param name="altitude">海拔 m</param>
        /// <param name="airspeed">空速 m/s</param>
        /// <param name="dt">步长 s</param>
        public void Update(float throttleCmd, float altitude, float airspeed, float dt)
        {
            if (dt <= 0f) return;
            throttleCmd = Math.Clamp(throttleCmd, 0f, 1f);

            // —— 燃料耗尽保护 ——
            if (Flameout)
            {
                throttleCmd = 0f;
            }
            else if (FuelMass <= 0f)
            {
                Flameout = true;
                throttleCmd = 0f;
                Console.WriteLine($"[Engine] 燃料耗尽 熄火 altitude={altitude:F0}m airspeed={airspeed:F1}m/s");
            }

            // —— 油门滞后（一阶低通）——
            // 加速慢、减速更慢（涡扇典型）
            float tau = throttleCmd > ThrottleActual ? ThrottleLagTau : SpoolDownTau;
            float k = 1f - MathF.Exp(-dt / tau);
            ThrottleActual += (throttleCmd - ThrottleActual) * k;

            // —— 加力段 ——
            bool ab = ThrottleActual > AfterburnerThreshold;
            float thrustMul = ab ? AfterburnerThrustMul : 1f;
            float sfcMul = ab ? SfcAbRatio : 1f;

            // —— 高度衰减（涡扇 n=0.7）——
            float rhoRatio = AeroCore.IsaDensity(altitude) / 1.225f;
            float altFactor = MathF.Pow(Math.Max(rhoRatio, 0.01f), 0.7f);

            // —— 速度修正（动量推力）——
            // 推力 = T₀·altFactor - mdot·V
            // 简化：高速时推力略减（5% 每 100m/s）
            float speedFactor = 1f - Math.Clamp(airspeed / 2000f, 0f, 0.3f);

            // —— 最终推力输出 ——
            ThrustOutput = ThrottleActual * MaxThrustSL * thrustMul * altFactor * speedFactor;

            // —— 油耗 ——
            // 油耗 = Thrust * SFC
            FuelFlow = ThrustOutput * SfcCruise * sfcMul;
            FuelMass -= FuelFlow * dt;
            if (FuelMass < 0f) FuelMass = 0f;
        }

        /// <summary>剩余续航时间（秒）</summary>
        public float EnduranceSec => FuelFlow > 0.1f ? FuelMass / FuelFlow : 9999f;
    }
}
