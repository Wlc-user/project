using System;
using Aero;
using Xunit;
using UnityEngine;

namespace AeroTests
{
    public class AeroCoreTests
    {
        // 默认测试参数
        private static AeroParams DefaultParams()
        {
            var p = AeroParams.Default();
            // 让测试参数更敏感，便于验证逻辑
            p.ClAlpha = 0.1f;   // 1/deg
            p.stallAngle = 15f;
            p.ClMax = 1.4f;
            p.Cd0 = 0.025f;
            p.inducedDragFactor = 0.05f;
            p.wingArea = 16.2f;
            // 关闭地面效应/压缩性等耦合项，让基础气动公式被独立验证
            // （地面效应在 altitude=0 时会把 Cd 乘 0.6，污染 Cd0 断言）
            p.useGroundEffect = false;
            p.useCompressibility = false;
            return p;
        }

        // 构造一个"机体水平、速度沿机头方向、迎角=aoaDeg"的标准飞行状态
        // 模型约定：机体 forward=+Z, up=+Y, right=+X
        // 速度在 X-Z 平面内绕 up 轴偏转表示偏航；为产生迎角，把速度向机体下方偏
        // 这里我们直接令速度方向相对机体前向绕 right 轴负向旋转 aoa 度
        // 为简化测试，直接让速度向量在 (forward, -up) 平面内分解
        private static AeroState BuildLevelState(float aoaDeg, float speed = 100f)
        {
            // 机体姿态：标准朝向
            Vector3 forward = new Vector3(0f, 0f, 1f);
            Vector3 up = new Vector3(0f, 1f, 0f);
            Vector3 right = new Vector3(1f, 0f, 0f);

            // 迎角为正：速度方向相对前向"向下"偏 aoa 度
            // 即速度在 (forward, -up) 平面内，向前为正，向下为正迎角
            float rad = aoaDeg * Mathf.Deg2Rad;
            Vector3 vDir = (forward * Mathf.Cos(rad) + (-up) * Mathf.Sin(rad)).normalized;

            AeroState s = new AeroState
            {
                forward = forward,
                up = up,
                right = right,
                velocity = vDir * speed,
            };
            return s;
        }

        // ---------- 基本输出 ----------

        [Fact]
        public void ZeroSpeed_ReturnsInvalidAndZeroForce()
        {
            var p = DefaultParams();
            var s = BuildLevelState(aoaDeg: 5f, speed: 0f);
            s.velocity = Vector3.zero;

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.False(f.valid);
            Assert.Equal(0f, f.total.x);
            Assert.Equal(0f, f.total.y);
            Assert.Equal(0f, f.total.z);
        }

        [Fact]
        public void VeryLowSpeed_BelowThreshold_ReturnsInvalid()
        {
            var p = DefaultParams();
            p.lowSpeedDampThreshold = 5f;
            var s = BuildLevelState(aoaDeg: 5f, speed: 0.05f);

            AeroForces f = AeroCore.Compute(in p, in s);
            // < 0.1 m/s 时算法核心返回 invalid
            Assert.False(f.valid);
        }

        // ---------- 升力系数 Cl ----------

        [Theory]
        [InlineData(0f, 0f)]      // 零迎角零升力
        [InlineData(5f, 0.5f)]    // 线性区
        [InlineData(-5f, -0.5f)]  // 负迎角负升力
        [InlineData(10f, 1.0f)]
        public void Cl_LinearRegion_MatchesAlphaTimesClAlpha(float aoaDeg, float expectedCl)
        {
            var p = DefaultParams();   // ClAlpha = 0.1 /deg, stall = 15°
            var s = BuildLevelState(aoaDeg, speed: 100f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            Assert.Equal(expectedCl, f.cl, 3);
        }

        [Fact]
        public void Cl_AtStallAngle_EqualsClAlphaTimesStallAngle()
        {
            var p = DefaultParams();   // 0.1 * 15 = 1.5，但被 ClMax=1.4 钳制
            var s = BuildLevelState(15f, 100f);

            AeroForces f = AeroCore.Compute(in p, in s);
            // ClAlpha * stallAngle = 1.5，但 ClMax=1.4 限制
            Assert.Equal(1.4f, f.cl, 3);
        }

        [Fact]
        public void Cl_BeyondStall_Decreases()
        {
            var p = DefaultParams();
            // 把 ClMax 调大避免它干扰失速测试
            p.ClMax = 5f;
            // 同时让失速后衰减明显
            var sAtStall = BuildLevelState(15f, 100f);
            var sBeyond = BuildLevelState(25f, 100f);

            AeroForces fAt = AeroCore.Compute(in p, in sAtStall);
            AeroForces fBeyond = AeroCore.Compute(in p, in sBeyond);

            Assert.True(fAt.valid);
            Assert.True(fBeyond.valid);
            Assert.True(Mathf.Abs(fBeyond.cl) < Mathf.Abs(fAt.cl),
                $"失速后升力应下降，at={fAt.cl} beyond={fBeyond.cl}");
        }

        [Fact]
        public void Cl_ClampedToClMax()
        {
            var p = DefaultParams();
            p.ClMax = 0.8f;
            var s = BuildLevelState(20f, 100f);  // 失速后
            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.cl <= p.ClMax + 1e-4f, $"Cl 应被 ClMax 钳制，实际 {f.cl}");
            Assert.True(f.cl >= -p.ClMax - 1e-4f);
        }

        // ---------- 阻力系数 Cd ----------

        [Fact]
        public void Cd_AtZeroLift_EqualsCd0()
        {
            var p = DefaultParams();
            var s = BuildLevelState(0f, 100f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            Assert.Equal(p.Cd0, f.cd, 4);
        }

        [Fact]
        public void Cd_IncreasesWithClSquared()
        {
            var p = DefaultParams();
            p.ClMax = 5f;
            var s0 = BuildLevelState(0f, 100f);
            var s1 = BuildLevelState(5f, 100f);   // Cl ≈ 0.5
            var s2 = BuildLevelState(10f, 100f);  // Cl ≈ 1.0

            AeroForces f0 = AeroCore.Compute(in p, in s0);
            AeroForces f1 = AeroCore.Compute(in p, in s1);
            AeroForces f2 = AeroCore.Compute(in p, in s2);

            // Cd = Cd0 + K·Cl²，Cl=1 时比 Cl=0.5 大 4 倍诱导阻力
            Assert.True(f1.cd > f0.cd, "有升力时阻力应大于零升阻力");
            Assert.True(f2.cd > f1.cd, "升力更大阻力更大");

            float expectedCd0 = p.Cd0;
            float expectedCd1 = p.Cd0 + p.inducedDragFactor * 0.5f * 0.5f;
            float expectedCd2 = p.Cd0 + p.inducedDragFactor * 1.0f * 1.0f;
            Assert.Equal(expectedCd0, f0.cd, 4);
            Assert.Equal(expectedCd1, f1.cd, 4);
            Assert.Equal(expectedCd2, f2.cd, 4);
        }

        // ---------- 力方向 ----------

        [Fact]
        public void Lift_Direction_IsUp_WhenPositiveAoA()
        {
            var p = DefaultParams();
            var s = BuildLevelState(5f, 100f);   // 正迎角，升力应朝上

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            // 升力方向 y 分量应大于 0
            Assert.True(f.lift.y > 0f, $"正迎角升力应朝上，lift={f.lift}");
        }

        [Fact]
        public void Drag_Direction_OppositeToVelocity()
        {
            var p = DefaultParams();
            var s = BuildLevelState(5f, 100f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            // 阻力应与速度方向相反
            Vector3 vDir = s.velocity.normalized;
            float dot = Vector3.Dot(f.drag, vDir);
            Assert.True(dot < -0.01f, $"阻力应反向，dot={dot}");
        }

        // ---------- 动压 ----------

        [Fact]
        public void DynamicPressure_MatchesFormula()
        {
            var p = DefaultParams();
            float speed = 100f;
            var s = BuildLevelState(0f, speed);

            AeroForces f = AeroCore.Compute(in p, in s);
            float expectedQ = 0.5f * p.airDensity * speed * speed;
            Assert.Equal(expectedQ, f.q, 1);
        }

        [Fact]
        public void SpeedBeyondMaxSpeed_QIsClamped()
        {
            var p = DefaultParams();
            p.maxSpeed = 50f;
            var s = BuildLevelState(0f, speed: 500f);   // 远超 maxSpeed

            AeroForces f = AeroCore.Compute(in p, in s);
            // 动压应按 maxSpeed 计算，而非实际速度
            float expectedQ = 0.5f * p.airDensity * p.maxSpeed * p.maxSpeed;
            Assert.Equal(expectedQ, f.q, 1);
        }

        // ---------- NaN 防护 ----------

        [Fact]
        public void NaN_Velocity_ReturnsInvalid()
        {
            var p = DefaultParams();
            var s = BuildLevelState(0f, 100f);
            s.velocity = new Vector3(float.NaN, 0f, 0f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.False(f.valid);
        }

        [Fact]
        public void NaN_Forward_ReturnsInvalid()
        {
            var p = DefaultParams();
            var s = BuildLevelState(0f, 100f);
            s.forward = new Vector3(float.NaN, 0f, 0f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.False(f.valid);
        }

        // ---------- 升阻比 L/D ----------

        [Fact]
        public void LiftToDragRatio_IsReasonable()
        {
            var p = DefaultParams();
            p.ClMax = 5f;
            // 在最佳 L/D 附近，Cl ≈ 0.5 时 L/D = 0.5 / (0.025 + 0.05 * 0.25) ≈ 10
            var s = BuildLevelState(5f, 100f);
            AeroForces f = AeroCore.Compute(in p, in s);
            float ld = Mathf.Abs(f.cd) > 1e-6f ? f.cl / f.cd : 0f;
            Assert.True(ld > 5f && ld < 30f, $"L/D 应在合理范围，实际 {ld}");
        }

        // ---------- 低速阻尼力 ----------

        [Fact]
        public void LowSpeedDamping_BelowThreshold_NonZero()
        {
            var p = DefaultParams();
            p.lowSpeedDampThreshold = 5f;
            p.lowSpeedDamping = 0.5f;

            // 速度 1 m/s，低于阈值
            Vector3 vel = new Vector3(1f, 0f, 0f);
            Vector3 damp = AeroCore.LowSpeedDampingForce(in p, in vel);

            Assert.True(damp.sqrMagnitude > 0f, "低速阻尼应非零");
            // 方向与速度相反
            Assert.True(Vector3.Dot(damp, vel) < 0f, "阻尼应反向");
        }

        [Fact]
        public void LowSpeedDamping_AboveThreshold_Zero()
        {
            var p = DefaultParams();
            p.lowSpeedDampThreshold = 5f;

            Vector3 vel = new Vector3(10f, 0f, 0f);  // 高于阈值
            Vector3 damp = AeroCore.LowSpeedDampingForce(in p, in vel);

            Assert.Equal(0f, damp.sqrMagnitude);
        }

        // ---------- 阶段 3：旋转气动导数 / 螺旋尾旋 ----------

        // 构造带角速度的状态：默认机体水平，叠加机体系角速度
        private static AeroState BuildLevelStateWithOmega(float aoaDeg, float pRate, float qRate, float rRate, float speed = 100f)
        {
            AeroState s = BuildLevelState(aoaDeg, speed);
            s.angularVelocityBody = new Vector3(qRate, rRate, pRate);   // x=q,y=r,z=p
            return s;
        }

        [Fact]
        public void RotDamp_ZeroAngularVelocity_NoExtraMoment()
        {
            // 平飞零角速度：旋转导数力矩应为 0
            var p = DefaultParams();
            p.useRotationalDamping = true;
            var s = BuildLevelStateWithOmega(aoaDeg: 5f, pRate: 0f, qRate: 0f, rRate: 0f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            Assert.Equal(0f, f.rotMoment.x, 1);
            Assert.Equal(0f, f.rotMoment.y, 1);
            Assert.Equal(0f, f.rotMoment.z, 1);
        }

        [Fact]
        public void RotDamp_RollRate_ProducesOpposingRollMoment()
        {
            // 正滚转率 p>0 应产生反向（负）滚转阻尼力矩
            var p = DefaultParams();
            p.useRotationalDamping = true;
            p.Cl_p = -0.5f;
            var s = BuildLevelStateWithOmega(aoaDeg: 5f, pRate: 1.0f, qRate: 0f, rRate: 0f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            // 旋转阻尼力矩方向应与角速度反向（Cl_p<0 + p>0 → 负滚转力矩）
            Assert.True(f.rotMoment.z < 0f, $"正滚率应产生反向滚转阻尼，实际 z={f.rotMoment.z}");
        }

        [Fact]
        public void RotDamp_YawRate_ProducesOpposingYawMoment()
        {
            var p = DefaultParams();
            p.useRotationalDamping = true;
            p.Cn_r = -0.15f;
            var s = BuildLevelStateWithOmega(aoaDeg: 5f, pRate: 0f, qRate: 0f, rRate: 1.0f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            Assert.True(f.rotMoment.y < 0f, $"正偏航率应产生反向偏航阻尼，实际 y={f.rotMoment.y}");
        }

        [Fact]
        public void RotDamp_PitchRate_ProducesOpposingPitchMoment()
        {
            var p = DefaultParams();
            p.useRotationalDamping = true;
            p.Cm_q = -8f;
            var s = BuildLevelStateWithOmega(aoaDeg: 5f, pRate: 0f, qRate: 1.0f, rRate: 0f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            Assert.True(f.rotMoment.x < 0f, $"正俯仰率应产生反向俯仰阻尼，实际 x={f.rotMoment.x}");
        }

        [Fact]
        public void RotDamp_RollYawCross_YawRateProducesRollMoment()
        {
            // Cl_r>0 + r>0 → 正滚转力矩（cross-coupling 验证）
            var p = DefaultParams();
            p.useRotationalDamping = true;
            p.Cl_r = 0.3f;
            // 关闭阻尼项避免污染交叉项验证
            p.Cl_p = 0f;
            p.Cn_r = 0f;
            p.Cn_p = 0f;
            p.Cm_q = 0f;
            var s = BuildLevelStateWithOmega(aoaDeg: 5f, pRate: 0f, qRate: 0f, rRate: 1.0f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.rotMoment.z > 0f, $"Cl_r>0 + r>0 应产生正滚转力矩，实际 z={f.rotMoment.z}");
        }

        [Fact]
        public void SpinPhase_NormalFlight_ReturnsZero()
        {
            // 小 AoA + 零偏航 → spinPhase = 0
            var p = DefaultParams();
            var s = BuildLevelStateWithOmega(aoaDeg: 5f, pRate: 0f, qRate: 0f, rRate: 0f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            Assert.Equal(0f, f.spinPhase, 2);
        }

        [Fact]
        public void SpinPhase_StallEntry_TriggeredWhenAoAExceedsAutorot()
        {
            // AoA > autorotationAoA(18°) → spinPhase = 0.33（失速进入区）
            var p = DefaultParams();
            p.autorotationAoA = 18f;
            var s = BuildLevelStateWithOmega(aoaDeg: 20f, pRate: 0f, qRate: 0f, rRate: 0.5f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            Assert.Equal(0.33f, f.spinPhase, 2);
        }

        [Fact]
        public void SpinPhase_FullSpin_TriggeredAtHighAoAAndYawRate()
        {
            // 大 AoA + 快偏航 → spinPhase = 0.66 或 1.0
            var p = DefaultParams();
            p.autorotationAoA = 18f;
            var s = BuildLevelStateWithOmega(aoaDeg: 28f, pRate: 0f, qRate: 0f, rRate: 1.2f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            Assert.InRange(f.spinPhase, 0.6f, 0.7f);
        }

        [Fact]
        public void SpinPhase_FlatSpin_TriggeredAtExtremeAoA()
        {
            var p = DefaultParams();
            p.autorotationAoA = 18f;
            var s = BuildLevelStateWithOmega(aoaDeg: 40f, pRate: 0f, qRate: 0f, rRate: 2.0f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            Assert.Equal(1f, f.spinPhase, 2);
        }

        [Fact]
        public void Autorotation_ClPSignReversesPastStall()
        {
            // AoA > autorotationAoA 时，Cl_p 应反号
            // 控制变量：小 AoA 时 Cl_p<0 + p>0 → 负滚转力矩
            //          大 AoA 时（反号后）Cl_p>0 + p>0 → 正滚转力矩（自转！）
            var p = DefaultParams();
            p.useAutorotation = true;
            p.autorotationAoA = 18f;
            p.autorotationStrength = 1.0f;   // 完全反号
            p.Cl_p = -0.5f;
            p.Cl_r = 0f; p.Cn_r = 0f; p.Cn_p = 0f; p.Cm_q = 0f;

            // 小 AoA：阻尼反向（z<0）
            var s1 = BuildLevelStateWithOmega(aoaDeg: 5f, pRate: 1f, qRate: 0f, rRate: 0f);
            AeroForces f1 = AeroCore.Compute(in p, in s1);
            Assert.True(f1.rotMoment.z < 0f, "小 AoA 应有滚转阻尼");

            // 大 AoA：自转反号（z>0）
            var s2 = BuildLevelStateWithOmega(aoaDeg: 35f, pRate: 1f, qRate: 0f, rRate: 0f);
            AeroForces f2 = AeroCore.Compute(in p, in s2);
            Assert.True(f2.rotMoment.z > 0f, $"大 AoA 应自转反号 Cl_p，实际 z={f2.rotMoment.z}");
            Assert.True(f2.autorotationFactor > 0.5f, "自转系数应激活");
        }

        [Fact]
        public void RotDamp_Disabled_WhenFlagOff()
        {
            // useRotationalDamping=false 时旋转力矩恒为 0
            var p = DefaultParams();
            p.useRotationalDamping = false;
            var s = BuildLevelStateWithOmega(aoaDeg: 5f, pRate: 2f, qRate: 2f, rRate: 2f);

            AeroForces f = AeroCore.Compute(in p, in s);
            Assert.True(f.valid);
            Assert.Equal(0f, f.rotMoment.x, 1);
            Assert.Equal(0f, f.rotMoment.y, 1);
            Assert.Equal(0f, f.rotMoment.z, 1);
        }
    }
}
