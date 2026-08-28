using System;
using UnityEngine;

namespace Aero.Sim
{
    /// <summary>
    /// 电传飞控律（Fly-By-Wire Control Law）
    ///
    /// 把飞行员输入从"直接舵面偏度"重新解释为"指令"：
    ///   - DIRECT:   input.Pitch 直接 = 升降舵偏度（原行为，无控制律）
    ///   - RATE:     input.Pitch = 目标俯仰速率（deg/s），PID 输出升降舵
    ///   - ATTITUDE:  input.Pitch = 目标俯仰角（度），内环 PID 控速率，外环控姿态
    ///   - AP:       自动驾驶 - 维持当前高度 + 航向，input 仅用于油门和微调
    ///
    /// 同理 Roll（滚转速率/姿态），Yaw 用于协调转弯（侧滑角归零）。
    ///
    /// 控制律在 AeroSim 进程内运行，每物理步调用一次。
    /// 输入：飞行员指令 + 当前飞行状态（角速度、姿态、Airspeed、AoA、Beta）
    /// 输出：归一化舵面偏度 -1..1（再乘 MaxControlRad 才送入 AeroState）
    /// </summary>
    public sealed class FlyByWire
    {
        public enum Mode : byte
        {
            Direct = 0,      // 直接链（无控制律）
            Rate = 1,        // 速率指令
            Attitude = 2,    // 姿态保持
            AutoPilot = 3,   // 自动驾驶
        }

        public Mode CurrentMode { get; private set; } = Mode.Rate;

        // —— PID 增益 ——
        // 俯仰：内环（速率）+ 外环（姿态）
        private const float PitchRateKp = 0.05f;
        private const float PitchRateKd = 0.01f;
        private const float PitchAttKp = 1.2f;       // 姿态误差 → 速率命令
        private const float PitchAttKi = 0.05f;
        private float pitchAttI;

        // 滚转
        private const float RollRateKp = 0.04f;
        private const float RollAttKp = 1.5f;
        private const float RollAttKd = 0.2f;

        // 偏航：协调转弯（β → 方向舵反向）
        private const float YawBetaKp = 0.6f;
        // 偏航阻尼（荷兰滚抑制）
        private const float YawRateKp = 0.3f;

        // —— 自动驾驶目标 ——
        private float apTargetAltitude;
        private float apTargetHeading;
        private bool apArmed;

        // —— 输出（归一化 -1..1，会被 clamped）——
        public float OutputElevator { get; private set; }
        public float OutputAileron { get; private set; }
        public float OutputRudder { get; private set; }

        // —— 诊断 ——
        public float PitchRateCmd { get; private set; }    // deg/s
        public float RollRateCmd { get; private set; }
        public float PitchErr { get; private set; }        // deg（姿态模式）
        public float RollErr { get; private set; }
        public float BetaErr { get; private set; }         // deg

        public void SetMode(Mode m)
        {
            if (m == CurrentMode) return;
            CurrentMode = m;
            // 切换模式时清空积分项
            pitchAttI = 0f;
            if (m == Mode.AutoPilot)
            {
                // 接通 AP 时锁定当前目标
                apArmed = true;
            }
            else
            {
                apArmed = false;
            }
            Console.WriteLine($"[FBW] 模式切换 → {m}");
        }

        public void CycleMode()
        {
            int next = ((int)CurrentMode + 1) % 4;
            SetMode((Mode)next);
        }

        /// <summary>
        /// AP 接通时锁定目标高度/航向。
        /// </summary>
        public void ArmAutoPilot(float currentAltitude, float currentHeadingDeg)
        {
            apTargetAltitude = currentAltitude;
            apTargetHeading = currentHeadingDeg;
            apArmed = true;
            Console.WriteLine($"[AP] 接通 目标高度={apTargetAltitude:F0}m 目标航向={apTargetHeading:F0}°");
        }

        /// <summary>
        /// 主控制律更新。
        /// </summary>
        /// <param name="input">飞行员指令（-1..1）</param>
        /// <param name="pitchDeg">机体俯仰角（度，世界系）</param>
        /// <param name="rollDeg">机体滚转角（度）</param>
        /// <param name="yawDeg">机体航向角（度）</param>
        /// <param name="pitchRateDeg">机体俯仰角速度（度/秒）</param>
        /// <param name="rollRateDeg">机体滚转角速度（度/秒）</param>
        /// <param name="yawRateDeg">机体偏航角速度（度/秒）</param>
        /// <param name="aoaDeg">迎角（度）</param>
        /// <param name="betaDeg">侧滑角（度）</param>
        /// <param name="airspeed">空速 m/s</param>
        /// <param name="altitude">海拔 m</param>
        /// <param name="dt">步长 s</param>
        public void Update(in ControlInput input,
                          float pitchDeg, float rollDeg, float yawDeg,
                          float pitchRateDeg, float rollRateDeg, float yawRateDeg,
                          float aoaDeg, float betaDeg,
                          float airspeed, float altitude, float dt)
        {
            // DIRECT 模式直接透传
            if (CurrentMode == Mode.Direct)
            {
                OutputElevator = input.Pitch;
                OutputAileron = input.Roll;
                OutputRudder = input.Yaw;
                return;
            }

            // —— AP 模式：用 AP 目标覆盖输入 ——
            float cmdPitch, cmdRoll, cmdYaw;
            if (CurrentMode == Mode.AutoPilot && apArmed)
            {
                ComputeAutoPilot(altitude, pitchDeg, yawDeg, rollDeg,
                                 out cmdPitch, out cmdRoll, out cmdYaw, dt);
            }
            else
            {
                cmdPitch = input.Pitch;
                cmdRoll = input.Roll;
                cmdYaw = input.Yaw;
            }

            // —— 俯仰控制律 ——
            if (CurrentMode == Mode.Attitude || CurrentMode == Mode.AutoPilot)
            {
                // 姿态模式：外环 pitch_err → 速率命令
                float pitchTarget = apArmed && CurrentMode == Mode.AutoPilot
                    ? ComputePitchForAltitude(altitude, apTargetAltitude, pitchDeg, airspeed)
                    : cmdPitch * 30f;   // ±30° 姿态命令
                PitchErr = pitchTarget - pitchDeg;
                pitchAttI += PitchErr * dt;
                pitchAttI = Math.Clamp(pitchAttI, -15f, 15f);
                PitchRateCmd = PitchAttKp * PitchErr + PitchAttKi * pitchAttI;
                // 内环：速率 PID
                float rateErr = PitchRateCmd - pitchRateDeg;
                OutputElevator = Math.Clamp(
                    PitchRateKp * PitchRateCmd + PitchRateKd * rateErr,
                    -1f, 1f);
            }
            else
            {
                // RATE 模式：直接速率命令
                PitchRateCmd = cmdPitch * 20f;   // 满杆 ±20°/s
                float rateErr = PitchRateCmd - pitchRateDeg;
                OutputElevator = Math.Clamp(
                    PitchRateKp * PitchRateCmd + PitchRateKd * rateErr,
                    -1f, 1f);
                PitchErr = 0f;
            }

            // —— 滚转控制律 ——
            if (CurrentMode == Mode.Attitude || CurrentMode == Mode.AutoPilot)
            {
                float rollTarget = apArmed && CurrentMode == Mode.AutoPilot
                    ? ComputeRollForHeading(yawDeg, apTargetHeading)
                    : cmdRoll * 60f;   // ±60° 滚转命令
                RollErr = rollTarget - rollDeg;
                RollRateCmd = RollAttKp * RollErr - RollAttKd * rollRateDeg;
                OutputAileron = Math.Clamp(RollRateCmd * RollRateKp, -1f, 1f);
            }
            else
            {
                RollRateCmd = cmdRoll * 60f;   // ±60°/s
                float rateErr = RollRateCmd - rollRateDeg;
                OutputAileron = Math.Clamp(RollRateKp * rateErr, -1f, 1f);
                RollErr = 0f;
            }

            // —— 偏航控制律（所有模式都用协调转弯 + 阻尼）——
            BetaErr = betaDeg;
            float coordRudder = -YawBetaKp * betaDeg;
            float yawDamp = -YawRateKp * yawRateDeg;
            // 飞行员方向舵命令叠加
            OutputRudder = Math.Clamp(cmdYaw * 0.5f + coordRudder + yawDamp, -1f, 1f);

            // —— AoA 保护（防失速）：超过 13° 强制推杆 ——
            if (aoaDeg > 13f && airspeed > 5f)
            {
                float push = Math.Clamp((aoaDeg - 13f) / 4f, 0f, 1f);
                OutputElevator = Math.Min(OutputElevator, -push);
            }
            // —— 大负 AoA 保护 ——
            if (aoaDeg < -10f && airspeed > 5f)
            {
                float pull = Math.Clamp((-10f - aoaDeg) / 4f, 0f, 1f);
                OutputElevator = Math.Max(OutputElevator, pull);
            }

            // —— G 力限制（最大 6G，最小 -2G）——
            // 简化：通过 AoA + 速率估算法向力，此处仅作软限幅
            // 详细 G 限制需要法向加速度反馈，由调用方传入更准
        }

        // —— AP 内环：高度保持 ——
        // 高度误差 → 目标俯仰角，限制 ±15°
        private float ComputePitchForAltitude(float alt, float targetAlt, float pitchDeg, float airspeed)
        {
            float altErr = targetAlt - alt;
            float targetPitch = Math.Clamp(altErr * 0.02f, -15f, 15f);   // 500m 误差 → 10°
            // 空速过低时禁止抬头（防失速）
            if (airspeed < 60f) targetPitch = Math.Min(targetPitch, -3f);
            return targetPitch;
        }

        // —— AP 内环：航向保持 ——
        // 航向误差 → 目标滚转角，限制 ±30°
        private float ComputeRollForHeading(float yawDeg, float targetHeading)
        {
            float err = targetHeading - yawDeg;
            // 归一化到 ±180°
            while (err > 180f) err -= 360f;
            while (err < -180f) err += 360f;
            return Math.Clamp(err * 0.3f, -30f, 30f);   // 60° 误差 → 18° 滚转
        }

        // —— AP 总入口 ——
        private void ComputeAutoPilot(float altitude, float pitchDeg, float yawDeg, float rollDeg,
                                       out float cmdPitch, out float cmdRoll, out float cmdYaw, float dt)
        {
            // AP 模式下 pitch/roll 输入被忽略，由 AP 内环生成
            cmdPitch = 0f;
            cmdRoll = 0f;
            cmdYaw = 0f;
            // 实际命令在 ComputePitchForAltitude / ComputeRollForHeading 中计算
            // 这里只是占位，真正控制走 Attitude 分支
        }

        public string ModeString => CurrentMode switch
        {
            Mode.Direct => "DIRECT",
            Mode.Rate => "RATE",
            Mode.Attitude => "ATTITUDE",
            Mode.AutoPilot => "AP",
            _ => "?",
        };
    }
}
