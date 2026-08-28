using System;
using Aero.Sim;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Aero.View
{
    public sealed class TrainingSystem
    {
        public const int TotalStages = 7;
        public int CurrentStage { get; private set; } = 0;
        public bool IsCompleted => CurrentStage >= TotalStages;
        public bool IsMenuShown => CurrentStage == 8;

        public string StageTitle => GetStageTitle(CurrentStage);
        public string Objective => GetObjective(CurrentStage);
        public string Hint { get; private set; } = "";
        public float Progress { get; private set; } = 0f;
        public string CompleteMessage { get; private set; } = "";
        public float CompleteMessageTimer { get; private set; } = 0f;

        public int SelectedMode { get; private set; } = 0;
        public float ModeExplanationTimer { get; private set; } = 0f;

        private float stageTimer;
        private float conditionTimer;
        private const float ConditionHoldSec = 1.0f;

        private static void ExtractEuler(Quaternion q, out float pitchDeg, out float rollDeg)
        {
            Vector3 fwd = q * Vector3.UnitZ;
            Vector3 right = q * Vector3.UnitX;
            Vector3 up = q * Vector3.UnitY;
            pitchDeg = MathF.Asin(Math.Clamp(fwd.Y, -1f, 1f)) * (180f / MathF.PI);
            rollDeg = MathF.Atan2(-right.Y, up.Y) * (180f / MathF.PI);
        }

        public void Update(in FlightState state, KeyboardController ctl, float dt)
        {
            if (dt <= 0f || dt > 0.1f) dt = 1f / 60f;
            stageTimer += dt;

            if (CompleteMessageTimer > 0f)
            {
                CompleteMessageTimer -= dt;
                if (CompleteMessageTimer <= 0f)
                    CompleteMessage = "";
            }

            if (ModeExplanationTimer > 0f)
                ModeExplanationTimer -= dt;

            if (CurrentStage == 8)
            {
                Hint = "Training complete! Select mode to enter free flight";
                Progress = 1f;
                return;
            }

            if (IsCompleted)
            {
                Hint = "Free flight - press M to switch mode, H for mode info";
                Progress = 1f;
                return;
            }

            ExtractEuler(new Quaternion(state.QuatX, state.QuatY, state.QuatZ, state.QuatW),
                         out float pitchDeg, out float rollDeg);

            bool met = false;
            switch (CurrentStage)
            {
                case 0:
                    Hint = "Observe layout: telemetry top-left, controls top-right";
                    Progress = Math.Clamp(stageTimer / 5f, 0f, 1f);
                    met = stageTimer >= 5f;
                    break;

                case 1:
                    Hint = BuildThrottleHint(state.Throttle, 0.5f);
                    Progress = Math.Clamp(state.Throttle / 0.5f, 0f, 1f);
                    met = state.Throttle >= 0.45f;
                    break;

                case 2:
                    Hint = pitchDeg < 3f
                        ? $"Press W to pitch up, current {pitchDeg:F1} deg, target +8"
                        : pitchDeg > 12f
                            ? $"Pitch {pitchDeg:F1} too high, release W"
                            : $"Good! Hold pitch {pitchDeg:F1} deg";
                    Progress = Math.Clamp(pitchDeg / 8f, 0f, 1f);
                    met = pitchDeg >= 6f;
                    break;

                case 3:
                    Hint = pitchDeg < 3f
                        ? $"Pitch {pitchDeg:F1} too low, press W"
                        : pitchDeg > 12f
                            ? $"Pitch {pitchDeg:F1} too high, release W"
                            : $"Climbing, altitude {state.PosY:F0}m, target 200m";
                    Progress = Math.Clamp(state.PosY / 200f, 0f, 1f);
                    met = state.PosY >= 200f;
                    break;

                case 4:
                    bool pitchOk = pitchDeg >= -2f && pitchDeg <= 5f;
                    Hint = pitchOk
                        ? $"Hold pitch {pitchDeg:F1}, countdown {Math.Max(0f, 3f - conditionTimer):F1}s"
                        : pitchDeg > 5f
                            ? $"Pitch {pitchDeg:F1} too high, release W"
                            : $"Pitch {pitchDeg:F1} too low, press W";
                    Progress = Math.Clamp(conditionTimer / 3f, 0f, 1f);
                    met = pitchOk && conditionTimer >= 3f;
                    break;

                case 5:
                    Hint = rollDeg < 20f
                        ? $"Press D to roll right, current {rollDeg:F1}, target +30"
                        : rollDeg > 40f
                            ? $"Roll {rollDeg:F1} too much, release D"
                            : $"Good! Hold roll {rollDeg:F1}";
                    Progress = Math.Clamp(rollDeg / 30f, 0f, 1f);
                    met = rollDeg >= 25f && rollDeg <= 35f;
                    break;

                case 6:
                    bool rollOk = Math.Abs(rollDeg) <= 5f;
                    Hint = rollOk
                        ? $"Hold roll {rollDeg:F1}, countdown {Math.Max(0f, 2f - conditionTimer):F1}s"
                        : rollDeg > 5f
                            ? $"Roll {rollDeg:F1}, release D"
                            : $"Roll {rollDeg:F1}, release A";
                    Progress = Math.Clamp(conditionTimer / 2f, 0f, 1f);
                    met = rollOk && conditionTimer >= 2f;
                    break;
            }

            if (met)
            {
                conditionTimer += dt;
                bool needHold = CurrentStage == 2 || CurrentStage == 4 || CurrentStage == 6;
                if (!needHold || conditionTimer >= ConditionHoldSec)
                {
                    AdvanceStage();
                }
            }
            else
            {
                conditionTimer = 0f;
            }

            if (state.AoADeg > 13f && CurrentStage > 0 && CurrentStage < TotalStages)
            {
                Hint = $"WARNING AoA {state.AoADeg:F1} near stall, release W!";
            }
        }

        private string BuildThrottleHint(float current, float target)
        {
            if (current < 0.1f) return $"Hold R for throttle, current {current * 100:F0}%, target 50%";
            if (current < 0.4f) return $"Keep holding R, current {current * 100:F0}%";
            if (current < 0.5f) return $"Almost there {current * 100:F0}%, release R";
            return $"Throttle set {current * 100:F0}%";
        }

        private void AdvanceStage()
        {
            string nextName = GetStageTitle(CurrentStage + 1);
            if (CurrentStage + 1 < TotalStages)
            {
                CompleteMessage = $"Stage {CurrentStage + 1} complete -> Next: {nextName}";
            }
            else if (CurrentStage + 1 == TotalStages)
            {
                CompleteMessage = "Training complete!";
            }
            CompleteMessageTimer = 2.5f;

            CurrentStage++;
            stageTimer = 0f;
            conditionTimer = 0f;

            if (CurrentStage == TotalStages)
            {
                CurrentStage = 8;
            }
        }

        private static string GetStageTitle(int stage)
        {
            return stage switch
            {
                0 => "Stage 1/7: Startup Check",
                1 => "Stage 2/7: Throttle",
                2 => "Stage 3/7: Takeoff Rotation",
                3 => "Stage 4/7: Climb",
                4 => "Stage 5/7: Level Off",
                5 => "Stage 6/7: Roll Control",
                6 => "Stage 7/7: Level Return",
                7 => "Training Complete",
                8 => "Select Mode",
                _ => "Free Flight",
            };
        }

        private static string GetObjective(int stage)
        {
            return stage switch
            {
                0 => "Observe layout, auto-advance in 5s",
                1 => "Hold R to throttle to 50%",
                2 => "Press W to pitch up to +8 deg",
                3 => "Hold pitch +5~+10 deg, climb to 200m",
                4 => "Release W, hold pitch -2~+5 deg for 3s",
                5 => "Press D to roll right 30 deg",
                6 => "Release D, hold roll +/-5 deg for 2s",
                7 => "Training complete",
                8 => "Press 1-4 to select flight mode",
                _ => "Free flight",
            };
        }

        public void SkipStage()
        {
            if (CurrentStage < TotalStages)
            {
                AdvanceStage();
            }
        }

        public void Reset()
        {
            CurrentStage = 0;
            stageTimer = 0f;
            conditionTimer = 0f;
            CompleteMessage = "Training reset";
            CompleteMessageTimer = 2f;
            SelectedMode = 0;
            ModeExplanationTimer = 0f;
        }

        public void SelectMode(int mode)
        {
            if (CurrentStage != 8) return;
            if (mode < 1 || mode > 4) return;
            SelectedMode = mode;
            CurrentStage = 9;
            ModeExplanationTimer = 5f;
        }
    }
}
