using System;
using Aero.Sim;
using Xunit;

namespace AeroTests
{
    public class EngineModelTests
    {
        // ---------- 初始状态 ----------

        [Fact]
        public void Init_FuelMaxedAndNotFlameout()
        {
            var eng = new EngineModel();
            Assert.Equal(2000f, eng.FuelMass, 0);
            Assert.Equal(8000f + 2000f, eng.TotalMass, 0);
            Assert.False(eng.Flameout);
            Assert.Equal(0.25f, eng.ThrottleActual, 2);
        }

        // ---------- 油门滞后 ----------

        [Fact]
        public void Update_ThrottleRampsUp_LowPassResponse()
        {
            var eng = new EngineModel();
            eng.Update(throttleCmd: 1.0f, altitude: 0f, airspeed: 100f, dt: 0.1f);
            // 一阶滞后，不能立即到 1.0
            Assert.True(eng.ThrottleActual > 0.25f, "推力应开始上升");
            Assert.True(eng.ThrottleActual < 0.9f, "推力应缓慢上升（一阶滞后）");
        }

        [Fact]
        public void Update_LongSteadyState_ConvergesToTarget()
        {
            var eng = new EngineModel();
            // 30 秒应充分收敛到目标油门
            for (int i = 0; i < 300; i++)
                eng.Update(throttleCmd: 0.5f, altitude: 0f, airspeed: 100f, dt: 0.1f);
            Assert.Equal(0.5f, eng.ThrottleActual, 2);
        }

        // ---------- 推力高度衰减 ----------

        [Fact]
        public void Update_AltitudeAffectsThrust()
        {
            var eng1 = new EngineModel();
            for (int i = 0; i < 300; i++)
                eng1.Update(throttleCmd: 1f, altitude: 0f, airspeed: 100f, dt: 0.1f);

            var eng2 = new EngineModel();
            for (int i = 0; i < 300; i++)
                eng2.Update(throttleCmd: 1f, altitude: 11000f, airspeed: 100f, dt: 0.1f);

            // 高空推力应明显小于海平面
            Assert.True(eng2.ThrustOutput < eng1.ThrustOutput,
                $"高空推力应小于海平面：sea={eng1.ThrustOutput} alt={eng2.ThrustOutput}");
            // 11km 密度比 ≈ 0.22，^0.7 ≈ 0.34 → 推力约为海平面 1/3
            Assert.True(eng2.ThrustOutput < eng1.ThrustOutput * 0.5f,
                "高空推力衰减应超过 50%");
        }

        // ---------- 加力段 ----------

        [Fact]
        public void Update_Afterburner_MultipliesThrust()
        {
            var engAB = new EngineModel();
            for (int i = 0; i < 500; i++)   // 50s 充分建立加力状态
                engAB.Update(throttleCmd: 1.0f, altitude: 0f, airspeed: 100f, dt: 0.1f);

            var engMil = new EngineModel();
            for (int i = 0; i < 500; i++)
                engMil.Update(throttleCmd: 0.84f, altitude: 0f, airspeed: 100f, dt: 0.1f);

            // 加力段（throttle>0.85）推力应为 1.5x 军用推力
            Assert.True(engAB.ThrustOutput > engMil.ThrustOutput * 1.3f,
                $"加力应显著增大推力：ab={engAB.ThrustOutput} mil={engMil.ThrustOutput}");
        }

        // ---------- 燃油消耗 ----------

        [Fact]
        public void Update_FuelDecreasesOverTime()
        {
            var eng = new EngineModel();
            float initialFuel = eng.FuelMass;
            for (int i = 0; i < 100; i++)
                eng.Update(throttleCmd: 1.0f, altitude: 0f, airspeed: 100f, dt: 0.1f);

            Assert.True(eng.FuelMass < initialFuel, "燃油应减少");
            Assert.True(eng.FuelFlow > 0f, "FuelFlow 应非零");
        }

        [Fact]
        public void Update_AfterburnerConsumesMoreFuel()
        {
            var engAB = new EngineModel();
            for (int i = 0; i < 100; i++)
                engAB.Update(throttleCmd: 1.0f, altitude: 0f, airspeed: 100f, dt: 0.1f);

            var engMil = new EngineModel();
            for (int i = 0; i < 100; i++)
                engMil.Update(throttleCmd: 0.84f, altitude: 0f, airspeed: 100f, dt: 0.1f);

            // 加力段油耗应为军用 2.5x
            Assert.True(engAB.FuelFlow > engMil.FuelFlow * 1.5f,
                $"加力油耗应远高于军用：ab={engAB.FuelFlow} mil={engMil.FuelFlow}");
        }

        // ---------- 燃料耗尽 / 熄火 ----------

        [Fact]
        public void Update_FuelExhaustion_TriggersFlameout()
        {
            var eng = new EngineModel();
            eng.Reset();
            // 强行设置低油量
            for (int i = 0; i < 5000; i++)   // 长时间运行耗光燃油
            {
                eng.Update(throttleCmd: 1.0f, altitude: 0f, airspeed: 100f, dt: 0.5f);
                if (eng.Flameout) break;
            }
            Assert.True(eng.Flameout, "燃油耗尽应熄火");
            Assert.Equal(0f, eng.FuelMass, 1);
            // 熄火后推力会通过 SpoolDownTau=4s 衰减到 0（不立即归零）
            for (int i = 0; i < 500; i++)   // 50 秒充分衰减
                eng.Update(throttleCmd: 1.0f, altitude: 0f, airspeed: 100f, dt: 0.1f);
            Assert.True(eng.ThrustOutput < 10f, $"熄火后推力应衰减到接近 0，实际 {eng.ThrustOutput}");
        }

        [Fact]
        public void Update_AfterFlameout_ThrustDecaysToZero()
        {
            var eng = new EngineModel();
            eng.Reset();
            for (int i = 0; i < 5000; i++)
            {
                eng.Update(throttleCmd: 1.0f, altitude: 0f, airspeed: 100f, dt: 0.5f);
                if (eng.Flameout) break;
            }
            float thrustAtFlameout = eng.ThrustOutput;
            // 多步后推力应衰减（SpoolDownTau=4s，500 步 × 0.1s = 50s 充分）
            for (int i = 0; i < 500; i++)
                eng.Update(throttleCmd: 1.0f, altitude: 0f, airspeed: 100f, dt: 0.1f);
            Assert.True(eng.ThrustOutput < thrustAtFlameout,
                $"熄火后推力应衰减：起始 {thrustAtFlameout} 终止 {eng.ThrustOutput}");
            Assert.True(eng.ThrustOutput < 10f, "熄火后推力应衰减到接近 0");
        }

        // ---------- 复位 / 加油 ----------

        [Fact]
        public void Reset_RestoresInitialState()
        {
            var eng = new EngineModel();
            for (int i = 0; i < 200; i++)
                eng.Update(throttleCmd: 1.0f, altitude: 0f, airspeed: 100f, dt: 0.1f);
            Assert.True(eng.FuelMass < 2000f);

            eng.Reset();
            Assert.Equal(2000f, eng.FuelMass, 0);
            Assert.False(eng.Flameout);
            Assert.Equal(0f, eng.ThrustOutput, 1);
        }

        [Fact]
        public void Refuel_RestoresFuelAndClearsFlameout()
        {
            var eng = new EngineModel();
            for (int i = 0; i < 5000; i++)
            {
                eng.Update(throttleCmd: 1.0f, altitude: 0f, airspeed: 100f, dt: 0.5f);
                if (eng.Flameout) break;
            }
            Assert.True(eng.Flameout);

            eng.Refuel(1000f);
            Assert.False(eng.Flameout);
            Assert.True(eng.FuelMass > 500f);
        }

        // ---------- 质量耦合 ----------

        [Fact]
        public void TotalMass_DecreasesWithFuel()
        {
            var eng = new EngineModel();
            float initialMass = eng.TotalMass;
            for (int i = 0; i < 200; i++)
                eng.Update(throttleCmd: 1.0f, altitude: 0f, airspeed: 100f, dt: 0.1f);
            Assert.True(eng.TotalMass < initialMass, "总质量应随燃油消耗减少");
        }

        // —— 续航时间估计 ——

        [Fact]
        public void EnduranceSec_ReturnsValidEstimate()
        {
            var eng = new EngineModel();
            for (int i = 0; i < 100; i++)
                eng.Update(throttleCmd: 0.5f, altitude: 0f, airspeed: 100f, dt: 0.1f);
            float endurance = eng.EnduranceSec;
            Assert.True(endurance > 0f && endurance < 9999f,
                $"续航时间应在合理范围 (0, 9999)，实际 {endurance}");
        }
    }
}
