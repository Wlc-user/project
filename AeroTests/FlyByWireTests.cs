using System;
using Aero;
using Aero.Sim;
using Xunit;
using UnityEngine;

namespace AeroTests
{
    public class FlyByWireTests
    {
        private static ControlInput BuildInput(float pitch = 0f, float roll = 0f, float yaw = 0f, float throttle = 0.5f)
            => new ControlInput { Pitch = pitch, Roll = roll, Yaw = yaw, Throttle = throttle };

        private static void RunFbwSteps(FlyByWire fbw, int n, float dt = 1f / 60f,
                                        float pitchCmd = 0f, float rollCmd = 0f, float yawCmd = 0f,
                                        float pitchDeg = 0f, float rollDeg = 0f, float yawDeg = 0f)
        {
            for (int i = 0; i < n; i++)
            {
                var inp = BuildInput(pitchCmd, rollCmd, yawCmd);
                fbw.Update(inp, pitchDeg, rollDeg, yawDeg, 0f, 0f, 0f, 0f, 0f, 100f, 1000f, dt);
            }
        }

        // ---------- 模式切换 ----------

        [Fact]
        public void SetMode_Direct_PassesInputsDirectly()
        {
            var fbw = new FlyByWire();
            fbw.SetMode(FlyByWire.Mode.Direct);
            Assert.Equal(FlyByWire.Mode.Direct, fbw.CurrentMode);

            var inp = BuildInput(pitch: 0.3f, roll: -0.2f, yaw: 0.1f);
            fbw.Update(inp, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 100f, 1000f, 1f / 60f);

            Assert.Equal(0.3f, fbw.OutputElevator, 3);
            Assert.Equal(-0.2f, fbw.OutputAileron, 3);
            Assert.Equal(0.1f, fbw.OutputRudder, 3);
        }

        [Fact]
        public void SetMode_CyclesThroughAllModes()
        {
            var fbw = new FlyByWire();
            fbw.SetMode(FlyByWire.Mode.Direct);
            Assert.Equal("DIRECT", fbw.ModeString);
            fbw.SetMode(FlyByWire.Mode.Rate);
            Assert.Equal("RATE", fbw.ModeString);
            fbw.SetMode(FlyByWire.Mode.Attitude);
            Assert.Equal("ATTITUDE", fbw.ModeString);
            fbw.SetMode(FlyByWire.Mode.AutoPilot);
            Assert.Equal("AP", fbw.ModeString);
        }

        // ---------- Rate 模式 ----------

        [Fact]
        public void RateMode_ZeroInput_ZeroOutput()
        {
            var fbw = new FlyByWire();
            fbw.SetMode(FlyByWire.Mode.Rate);
            RunFbwSteps(fbw, n: 10, pitchCmd: 0f);

            Assert.Equal(0f, fbw.OutputElevator, 2);
        }

        [Fact]
        public void RateMode_PitchCommand_ProducesPitchOutput()
        {
            var fbw = new FlyByWire();
            fbw.SetMode(FlyByWire.Mode.Rate);
            RunFbwSteps(fbw, n: 30, pitchCmd: 0.5f);   // 0.5 秒

            Assert.True(fbw.OutputElevator > 0.05f, $"pitch command 应驱动 elevator，实际 {fbw.OutputElevator}");
        }

        [Fact]
        public void RateMode_NegativePitchCommand_ProducesNegativeOutput()
        {
            var fbw = new FlyByWire();
            fbw.SetMode(FlyByWire.Mode.Rate);
            RunFbwSteps(fbw, n: 30, pitchCmd: -0.5f);

            Assert.True(fbw.OutputElevator < -0.05f, $"反向 pitch command 应产生负 elevator，实际 {fbw.OutputElevator}");
        }

        // ---------- Attitude 模式 ----------

        [Fact]
        public void AttitudeMode_TargetZeroPitch_PitchUpAircraft_PushesNoseDown()
        {
            var fbw = new FlyByWire();
            fbw.SetMode(FlyByWire.Mode.Attitude);

            // 当前俯仰角 +10°，目标 0° → 应推杆（elevator 为负）
            for (int i = 0; i < 30; i++)
            {
                var inp = BuildInput(pitch: 0f);
                fbw.Update(inp, pitchDeg: 10f, rollDeg: 0f, yawDeg: 0f,
                           0f, 0f, 0f, 0f, 0f, 100f, 1000f, 1f / 60f);
            }
            Assert.True(fbw.OutputElevator < -0.05f, $"俯仰+10° 目标0° 应推杆，实际 {fbw.OutputElevator}");
        }

        [Fact]
        public void AttitudeMode_TargetZeroPitch_PitchDownAircraft_PullsNoseUp()
        {
            var fbw = new FlyByWire();
            fbw.SetMode(FlyByWire.Mode.Attitude);

            for (int i = 0; i < 30; i++)
            {
                var inp = BuildInput(pitch: 0f);
                fbw.Update(inp, pitchDeg: -10f, rollDeg: 0f, yawDeg: 0f,
                           0f, 0f, 0f, 0f, 0f, 100f, 1000f, 1f / 60f);
            }
            Assert.True(fbw.OutputElevator > 0.05f, $"俯仰-10° 目标0° 应拉杆，实际 {fbw.OutputElevator}");
        }

        [Fact]
        public void AttitudeMode_RollTarget_NonZeroAttitude()
        {
            var fbw = new FlyByWire();
            fbw.SetMode(FlyByWire.Mode.Attitude);

            // 当前滚转 0°，输入 roll=0.5 → 目标滚转角非零，PID 推杆副翼
            for (int i = 0; i < 30; i++)
            {
                var inp = BuildInput(roll: 0.5f);
                fbw.Update(inp, pitchDeg: 0f, rollDeg: 0f, yawDeg: 0f,
                           0f, 0f, 0f, 0f, 0f, 100f, 1000f, 1f / 60f);
            }
            Assert.True(fbw.OutputAileron > 0.01f, "Roll command 应驱动副翼输出");
        }

        // ---------- 输出限幅 ----------

        [Fact]
        public void Output_ClampedToPlusMinusOne()
        {
            var fbw = new FlyByWire();
            fbw.SetMode(FlyByWire.Mode.Rate);
            // 长时间最大指令，输出不应超出 ±1
            RunFbwSteps(fbw, n: 200, pitchCmd: 1f, rollCmd: 1f, yawCmd: 1f);
            Assert.InRange(fbw.OutputElevator, -1.01f, 1.01f);
            Assert.InRange(fbw.OutputAileron, -1.01f, 1.01f);
            Assert.InRange(fbw.OutputRudder, -1.01f, 1.01f);
        }

        // ---------- AutoPilot 模式 ----------

        [Fact]
        public void AutoPilot_HoldsAltitude()
        {
            var fbw = new FlyByWire();
            // 先接通 AP 锁定目标高度 2000m
            fbw.ArmAutoPilot(currentAltitude: 2000f, currentHeadingDeg: 0f);
            fbw.SetMode(FlyByWire.Mode.AutoPilot);

            for (int i = 0; i < 60; i++)   // 1 秒
            {
                var inp = BuildInput();
                // 当前高度 1000m，目标 2000m → 应爬升 → 拉杆
                fbw.Update(inp, pitchDeg: 0f, rollDeg: 0f, yawDeg: 0f,
                           0f, 0f, 0f, 0f, 0f, 100f, altitude: 1000f, 1f / 60f);
            }
            Assert.True(fbw.OutputElevator > 0f, $"低高度应拉杆爬升，实际 {fbw.OutputElevator}");
        }

        [Fact]
        public void AutoPilot_HoldsHeading()
        {
            var fbw = new FlyByWire();
            // 锁定目标航向 90°
            fbw.ArmAutoPilot(currentAltitude: 1000f, currentHeadingDeg: 90f);
            fbw.SetMode(FlyByWire.Mode.AutoPilot);

            for (int i = 0; i < 60; i++)
            {
                var inp = BuildInput();
                // 当前航向 0°，目标 90° → 应右滚
                fbw.Update(inp, pitchDeg: 0f, rollDeg: 0f, yawDeg: 0f,
                           0f, 0f, 0f, 0f, 0f, 100f, 1000f, 1f / 60f);
            }
            // 应驱动副翼向目标航向修正
            Assert.True(fbw.OutputAileron != 0f, $"AP 应驱动副翼向目标航向修正，实际 {fbw.OutputAileron}");
        }
    }
}
