using System;
using Aero.Sim;
using OpenTK.Mathematics;

namespace Aero.View
{
    /// <summary>
    /// HUD 叠加层：左上角显示遥测数据 + 右上角显示按键提示 + 底部控制条。
    /// </summary>
    public sealed class Hud
    {
        private readonly FontData font = new FontData();
        private int fontTexture;
        private bool fontReady;

        private void EnsureFont()
        {
            if (fontReady) return;
            fontTexture = font.BuildTexture();
            fontReady = true;
        }

        public void Draw(in FlightState s, KeyboardController ctl, int viewportW, int viewportH,
                         VisualFeedback? feedback = null)
        {
            EnsureFont();

            // HUD 抖动偏移
            float shakeX = 0f, shakeY = 0f;
            if (feedback != null)
            {
                (shakeX, shakeY) = feedback.GetHudShake();
            }

            // 切换到正交投影（屏幕坐标）
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.glOrtho(0, viewportW, 0, viewportH, -1, 1);

            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();

            // 应用 HUD 抖动（平移整个 HUD）
            if (shakeX != 0f || shakeY != 0f)
            {
                Gl.glTranslatef(shakeX, shakeY, 0f);
            }

            Gl.Disable(Gl.GL_LIGHTING);
            Gl.Disable(Gl.GL_DEPTH_TEST);
            Gl.Enable(Gl.GL_TEXTURE_2D);
            Gl.Enable(Gl.GL_BLEND);
            Gl.glBindTexture(Gl.GL_TEXTURE_2D, fontTexture);

            // 左上：遥测
            DrawTelemetry(in s, viewportW, viewportH);
            // 右上：按键提示
            DrawKeyHints(viewportW, viewportH);
            // 顶部居中：FBW 模式 + spinPhase 状态
            DrawFbwModeStatus(ctl, in s, viewportW, viewportH);
            // 底部：控制条
            DrawControlBar(ctl, viewportW, viewportH);

            // 视觉反馈状态指示（右下角）
            if (feedback != null)
            {
                DrawFeedbackStatus(feedback, viewportW, viewportH);
            }

            // 专业仪表：F 梯度带 / G 过载指示器 / I 速度包络 / J 风向袋 / H 失速抖杆
            Gl.glDisable(Gl.GL_TEXTURE_2D);
            DrawAttitudeLadder(in s, viewportW, viewportH);     // F: 人工地平仪梯度带
            DrawGauge_GForce(in s, viewportW, viewportH);        // G: G 力表
            DrawAirspeedEnvelope(in s, viewportW, viewportH);   // I: 速度包络带
            DrawWindIndicator(in s, viewportW, viewportH);       // J: 风向袋
            DrawStallShaker(in s, viewportW, viewportH, feedback);// H: 失速抖杆视觉化
            Gl.glEnable(Gl.GL_TEXTURE_2D);

            Gl.Disable(Gl.GL_TEXTURE_2D);
            Gl.Disable(Gl.GL_BLEND);
            Gl.Enable(Gl.GL_DEPTH_TEST);

            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
        }

        private void DrawFeedbackStatus(VisualFeedback fb, int vw, int vh)
        {
            int x0 = vw - 230;
            int y0 = 80;
            const int lineH = 16;

            string[] lines = new[]
            {
                "── 体感反馈 ──",
                $"震动 {fb.ShakeAmplitude * 100:F1} cm",
                $"FOV  {fb.CurrentFov:F1}°",
                $"黑视 {fb.BlackoutIntensity * 100:F0}%",
                $"红视 {fb.RedoutIntensity * 100:F0}%",
            };

            for (int i = 0; i < lines.Length; i++)
            {
                DrawText(x0, y0 - i * lineH, lines[i]);
            }
        }

        private void DrawTelemetry(in FlightState s, int vw, int vh)
        {
            int x0 = 10;
            int yTop = vh - 20;
            const int lineH = 18;

            // 判断飞行状态：基于垂直速度
            string phase;
            string phaseColor;
            if (Math.Abs(s.VelY) < 0.5f && s.PosY > 5f)
            {
                phase = "平飞"; phaseColor = "green";
            }
            else if (s.VelY > 0.5f)
            {
                phase = "爬升"; phaseColor = "cyan";
            }
            else if (s.VelY < -0.5f && s.PosY > 5f)
            {
                phase = "下降"; phaseColor = "yellow";
            }
            else
            {
                phase = "地面"; phaseColor = "white";
            }

            string[] lines = new[]
            {
                "AeroView - 飞行训练模拟器",
                $"时间：{s.TimeMs / 1000:F2} s   阶段：[{phase}]",
                $"空速：{s.Airspeed:F1} m/s ({s.Airspeed * 3.6f:F0} km/h)  Mach={s.Mach:F2}",
                $"高度：{s.PosY:F1} m   垂直速度：{s.VelY * 60:F1} m/min",
                $"位置：({s.PosX:F0}, {s.PosY:F0}, {s.PosZ:F0})",
                $"迎角 α：{s.AoADeg:F2}°  侧滑 β：{s.BetaDeg:F2}°  {(s.AoADeg > 15f ? "[失速警告!]" : "")}",
                $"Cl={s.Cl:F3}  Cd={s.Cd:F4}  Cy={s.Cy:F3}  升阻比 L/D={(Math.Abs(s.Cd) > 1e-6f ? s.Cl / s.Cd : 0f):F2}",
                $"空气密度 ρ={s.AirDensity:F3} kg/m³   地面效应 GE={s.GroundEffect:F2}",
                $"力矩：俯仰={s.MomentPitch,7:F0}  偏航={s.MomentYaw,7:F0}  滚转={s.MomentRoll,7:F0}  N·m",
                $"舵偏：升降={s.ElevatorRad * 57.3f,6:F1}°  副翼={s.AileronRad * 57.3f,6:F1}°  方向={s.RudderRad * 57.3f,6:F1}°",
                $"油门：{s.Throttle * 100f:F0}%",
                $"体感：前后={s.BodyAccelZ,6:F2}  侧向={s.BodyAccelX,6:F2}  垂直={s.BodyAccelY,6:F2}  m/s²",
                $"平台：heave={s.MotionHeave,7:F3}m  surge={s.MotionSurge,7:F3}m  sway={s.MotionSway,7:F3}m",
                $"      pitch={s.MotionPitch * 57.3f,6:F1}°  roll={s.MotionRoll * 57.3f,6:F1}°  yaw={s.MotionYaw * 57.3f,6:F1}°",
            };

            for (int i = 0; i < lines.Length; i++)
            {
                DrawText(x0, yTop - i * lineH, lines[i]);
            }
        }

        private void DrawKeyHints(int vw, int vh)
        {
            int xRight = vw - 230;
            int yTop = vh - 20;
            const int lineH = 18;

            string[] hints = new[]
            {
                "── 操作提示 ──",
                "W/S  俯仰（升降舵）",
                "A/D  滚转（副翼）",
                "Q/E  偏航（方向舵）",
                "R/F  油门 + / -（按住）",
                "M    切换 FBW 模式",
                "     DIRECT→RATE→ATT→AP",
                "1-4  天气（晴/云/雨/暴）",
                "Space 刹车切换",
                "Backspace 复位",
                "ESC  退出",
            };

            for (int i = 0; i < hints.Length; i++)
            {
                DrawText(xRight, yTop - i * lineH, hints[i]);
            }
        }

        private void DrawControlBar(KeyboardController ctl, int vw, int vh)
        {
            int y = 20;
            int x0 = 10;
            const int lineH = 18;

            // 控制面状态条（带 ASCII bar）
            string pitchBar = Bar(ctl.CurPitch, 1f);
            string rollBar  = Bar(ctl.CurRoll, 1f);
            string yawBar   = Bar(ctl.CurYaw, 1f);
            string thrBar   = Bar(ctl.CurThrottle, 1f);

            string[] lines = new[]
            {
                $"Pitch [{pitchBar}] {ctl.CurPitch,6:F2}",
                $"Roll  [{rollBar}] {ctl.CurRoll,6:F2}",
                $"Yaw   [{yawBar}] {ctl.CurYaw,6:F2}",
                $"Throt [{thrBar}] {ctl.CurThrottle * 100f,3:F0}%",
                $"Brake: {(ctl.CurBrake == 1u ? "ON" : "OFF")}  Seq: {ctl.Seq}",
            };

            for (int i = 0; i < lines.Length; i++)
            {
                DrawText(x0, y + (lines.Length - 1 - i) * lineH, lines[i]);
            }
        }

        // 生成 -1..+1 的 ASCII 进度条（21 格）
        private static string Bar(float v, float max)
        {
            const int w = 21;
            float t = Math.Clamp(v / max, -1f, 1f);
            int pos = w / 2 + (int)(t * (w / 2));
            char[] arr = new string('-', w).ToCharArray();
            arr[w / 2] = '|';   // 中线
            arr[Math.Clamp(pos, 0, w - 1)] = '#';
            return new string(arr);
        }

        // 在屏幕坐标 (x, y)（左下原点）绘制字符串
        private void DrawText(int x, int y, string text)
        {
            const int cw = 8, ch = 12;
            int px = x;

            Gl.glBegin(Gl.GL_QUADS);
            foreach (char c in text)
            {
                if (c < 32 || c > 127) continue;

                int col = (c - 32) % 16;
                int row = (c - 32) / 16;
                float u0 = col / 16f;
                float v0 = row / 8f;
                float u1 = (col + 1) / 16f;
                float v1 = (row + 1) / 8f;

                Gl.glColor4f(1f, 1f, 1f, 1f);
                Gl.glTexCoord2f(u0, v1); Gl.glVertex3f(px, y, 0);
                Gl.glTexCoord2f(u1, v1); Gl.glVertex3f(px + cw, y, 0);
                Gl.glTexCoord2f(u1, v0); Gl.glVertex3f(px + cw, y + ch, 0);
                Gl.glTexCoord2f(u0, v0); Gl.glVertex3f(px, y + ch, 0);
                px += cw;
            }
            Gl.glEnd();
        }

        // 带颜色的文本绘制（用于模式/警告高亮）
        private void DrawTextColored(int x, int y, string text, float r, float g, float b, float scale = 2f)
        {
            const int cw = 8, ch = 12;
            int px = x;
            int sw = (int)(cw * scale);
            int sh = (int)(ch * scale);

            Gl.glBegin(Gl.GL_QUADS);
            foreach (char c in text)
            {
                if (c < 32 || c > 127) continue;

                int col = (c - 32) % 16;
                int row = (c - 32) / 16;
                float u0 = col / 16f;
                float v0 = row / 8f;
                float u1 = (col + 1) / 16f;
                float v1 = (row + 1) / 8f;

                Gl.glColor4f(r, g, b, 1f);
                Gl.glTexCoord2f(u0, v1); Gl.glVertex3f(px, y, 0);
                Gl.glTexCoord2f(u1, v1); Gl.glVertex3f(px + sw, y, 0);
                Gl.glTexCoord2f(u1, v0); Gl.glVertex3f(px + sw, y + sh, 0);
                Gl.glTexCoord2f(u0, v0); Gl.glVertex3f(px, y + sh, 0);
                px += sw;
            }
            Gl.glEnd();
            // 恢复白色
            Gl.glColor4f(1f, 1f, 1f, 1f);
        }

        // FBW 模式大字 + spinPhase 状态显示（屏幕顶部居中）
        private void DrawFbwModeStatus(KeyboardController ctl, in FlightState s, int vw, int vh)
        {
            // 从 Reserved 字段解析 spinPhase + autorotation
            // 高 16 位 = spinPhase×10000，低 16 位 = autorotationFactor×10000
            uint reserved = s.Reserved;
            float spinPhase = ((reserved >> 16) & 0xFFFF) / 10000f;
            float autorot = (reserved & 0xFFFF) / 10000f;

            string modeName = ctl.CurFbwModeName;
            // 模式颜色：DIRECT=灰、RATE=青、ATTITUDE=绿、AP=黄
            float mr, mg, mb;
            switch (ctl.CurFbwMode)
            {
                case 0: mr = 0.7f; mg = 0.7f; mb = 0.7f; break;   // DIRECT 灰
                case 1: mr = 0.3f; mg = 0.9f; mb = 0.9f; break;   // RATE 青
                case 2: mr = 0.3f; mg = 1.0f; mb = 0.3f; break;   // ATTITUDE 绿
                case 3: mr = 1.0f; mg = 0.9f; mb = 0.2f; break;   // AP 黄
                default: mr = 1f; mg = 1f; mb = 1f; break;
            }

            // 屏幕顶部居中显示模式
            string modeLine = $"[ {modeName} ]";
            int modeW = modeLine.Length * 16;   // scale=2, cw=8
            int modeX = (vw - modeW) / 2;
            DrawTextColored(modeX, vh - 40, modeLine, mr, mg, mb, 2f);

            // spinPhase 状态条（仅在 >0 时显示）
            if (spinPhase > 0.01f)
            {
                string spinText;
                float sr, sg, sb;
                if (spinPhase >= 1f)
                {
                    spinText = "! 平尾旋 !";
                    sr = 1f; sg = 0.2f; sb = 0.2f;
                }
                else if (spinPhase >= 0.6f)
                {
                    spinText = "! 尾旋 !";
                    sr = 1f; sg = 0.4f; sb = 0.2f;
                }
                else
                {
                    spinText = "! 失速进入 !";
                    sr = 1f; sg = 0.8f; sb = 0.2f;
                }
                int spinW = spinText.Length * 16;
                int spinX = (vw - spinW) / 2;
                DrawTextColored(spinX, vh - 70, spinText, sr, sg, sb, 2f);
            }

            // 失速警告（AoA > 13° 红色闪烁）
            if (s.AoADeg > 13f)
            {
                string stall = $"AoA {s.AoADeg:F1}° 失速警告";
                int stallW = stall.Length * 12;
                int stallX = (vw - stallW) / 2;
                DrawTextColored(stallX, vh - 100, stall, 1f, 0.2f, 0.2f, 1.5f);
            }
        }

        // 训练引导叠加层（屏幕中部：目标 + 进度 + 提示）
        public void DrawTrainingOverlay(TrainingSystem trainer, int vw, int vh)
        {
            if (trainer.CurrentStage > 9) return;  // 自由飞行后不显示

            int centerY = vh / 2;

            // —— 1) 顶部进度条（屏幕顶部居中，FBW 模式下方）——
            if (!trainer.IsCompleted && trainer.CurrentStage < 8)
            {
                int barW = 300;
                int barX = (vw - barW) / 2;
                int barY = vh - 70;
                string stageLabel = trainer.StageTitle;
                int labelW = stageLabel.Length * 8;
                DrawTextColored((vw - labelW) / 2, barY + 20, stageLabel, 0.9f, 0.9f, 0.3f, 1f);

                // 进度条背景
                Gl.glDisable(Gl.GL_TEXTURE_2D);
                Gl.glColor4f(0.3f, 0.3f, 0.3f, 0.7f);
                Gl.glBegin(Gl.GL_QUADS);
                Gl.glVertex3f(barX, barY, 0);
                Gl.glVertex3f(barX + barW, barY, 0);
                Gl.glVertex3f(barX + barW, barY + 8, 0);
                Gl.glVertex3f(barX, barY + 8, 0);
                Gl.glEnd();
                // 进度条填充
                Gl.glColor4f(0.3f, 1f, 0.3f, 0.9f);
                Gl.glBegin(Gl.GL_QUADS);
                Gl.glVertex3f(barX, barY, 0);
                Gl.glVertex3f(barX + barW * trainer.Progress, barY, 0);
                Gl.glVertex3f(barX + barW * trainer.Progress, barY + 8, 0);
                Gl.glVertex3f(barX, barY + 8, 0);
                Gl.glEnd();
                Gl.glColor4f(1f, 1f, 1f, 1f);
                Gl.glEnable(Gl.GL_TEXTURE_2D);
            }

            // —— 2) 屏幕中部：目标（绿色大字）——
            if (!string.IsNullOrEmpty(trainer.Objective) && trainer.CurrentStage < 8)
            {
                string obj = $"目标：{trainer.Objective}";
                int objW = obj.Length * 14;
                int objX = (vw - objW) / 2;
                DrawTextColored(objX, centerY + 30, obj, 0.2f, 1f, 0.2f, 1.75f);
            }

            // —— 3) 屏幕中部下方：智能提示（黄色）——
            if (!string.IsNullOrEmpty(trainer.Hint) && trainer.CurrentStage < 8)
            {
                int hintW = trainer.Hint.Length * 10;
                int hintX = (vw - hintW) / 2;
                DrawTextColored(hintX, centerY - 10, trainer.Hint, 1f, 0.9f, 0.2f, 1.25f);
            }

            // —— 4) 完成消息（绿色，居中显示 2 秒淡出）——
            if (trainer.CompleteMessageTimer > 0f && !string.IsNullOrEmpty(trainer.CompleteMessage))
            {
                string msg = trainer.CompleteMessage;
                int msgW = msg.Length * 12;
                int msgX = (vw - msgW) / 2;
                DrawTextColored(msgX, centerY - 50, msg, 0.2f, 1f, 0.2f, 1.5f);
            }

            // —— 5) 菜单选择（训练完成后）——
            if (trainer.IsMenuShown)
            {
                DrawModeSelectionMenu(vw, vh);
            }

            // —— 6) 模式原理卡片（选择后或按 H 触发）——
            if (trainer.ModeExplanationTimer > 0f)
            {
                DrawModeExplanation(trainer.SelectedMode, trainer.ModeExplanationTimer / 5f, vw, vh);
            }
        }

        // 训练完成后的模式选择菜单
        private void DrawModeSelectionMenu(int vw, int vh)
        {
            int centerY = vh / 2;
            string[] menu =
            {
                "================================",
                "  Training Complete!",
                "  Choose your flight mode:",
                "",
                "  [1] AP AutoPilot   (Easy)",
                "      Hold altitude + heading",
                "",
                "  [2] ATTITUDE       (Novice)",
                "      Hold pitch/roll on release",
                "",
                "  [3] RATE           (Medium)",
                "      Command angular rate",
                "",
                "  [4] DIRECT         (Hard)",
                "      Direct surface control",
                "",
                "  Press 1-4 to select",
                "================================",
            };
            int lineH = 18;
            int startY = centerY + (menu.Length * lineH) / 2;
            for (int i = 0; i < menu.Length; i++)
            {
                string line = menu[i];
                int lineW = line.Length * 10;
                int x = (vw - lineW) / 2;
                float r = 1f, g = 1f, b = 1f;
                if (line.Contains("[1]")) { r = 1f; g = 0.9f; b = 0.2f; }
                else if (line.Contains("[2]")) { r = 0.3f; g = 1f; b = 0.3f; }
                else if (line.Contains("[3]")) { r = 0.3f; g = 0.9f; b = 0.9f; }
                else if (line.Contains("[4]")) { r = 0.7f; g = 0.7f; b = 0.7f; }
                DrawTextColored(x, startY - i * lineH, line, r, g, b, 1.25f);
            }
        }

        // 模式原理说明卡片
        public void DrawModeExplanation(int selectedMode, float alpha, int vw, int vh)
        {
            if (selectedMode < 1 || selectedMode > 4) return;
            float a = Math.Clamp(alpha, 0f, 1f);

            // 半透明背景
            Gl.glDisable(Gl.GL_TEXTURE_2D);
            Gl.glColor4f(0f, 0f, 0f, 0.7f * a);
            int bgX = vw / 2 - 280, bgY = vh / 2 - 110;
            int bgW = 560, bgH = 220;
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glVertex3f(bgX, bgY, 0);
            Gl.glVertex3f(bgX + bgW, bgY, 0);
            Gl.glVertex3f(bgX + bgW, bgY + bgH, 0);
            Gl.glVertex3f(bgX, bgY + bgH, 0);
            Gl.glEnd();
            Gl.glColor4f(1f, 1f, 1f, 1f);
            Gl.glEnable(Gl.GL_TEXTURE_2D);

            string[] lines = selectedMode switch
            {
                1 => new[]   // AP
                {
                    "=== AP AutoPilot Principle ===",
                    "",
                    "1. Altitude Hold:",
                    "   alt_error = target_alt - current_alt",
                    "   target_pitch = Clamp(alt_error * 0.02, -15, +15)",
                    "   -> PID drives elevator to hold pitch",
                    "",
                    "2. Heading Hold:",
                    "   hdg_error = target_hdg - current_hdg",
                    "   target_roll = Clamp(hdg_error * 0.3, -30, +30)",
                    "   -> PID drives aileron to hold roll",
                    "",
                    "3. Coord Turn: beta -> reverse rudder (zero sideslip)",
                    "4. AoA Protection: > 13 deg auto push-down",
                },
                2 => new[]   // ATTITUDE
                {
                    "=== ATTITUDE Mode Principle ===",
                    "",
                    "1. Input = target attitude (not surface angle)",
                    "   pitch_input * 30 deg = target pitch",
                    "   roll_input  * 60 deg = target roll",
                    "",
                    "2. Outer loop: attitude error -> rate command",
                    "   rate_cmd = Kp * (target - current)",
                    "",
                    "3. Inner loop: rate error -> elevator/aileron",
                    "   output = Kp * rate_cmd + Kd * rate_error",
                    "",
                    "4. Release stick -> aircraft holds current attitude",
                    "   (no need to trim, FBW auto-stabilizes)",
                },
                3 => new[]   // RATE
                {
                    "=== RATE Mode Principle ===",
                    "",
                    "1. Input = target angular rate (deg/s)",
                    "   pitch_input * 20 deg/s = target pitch rate",
                    "   roll_input  * 60 deg/s = target roll rate",
                    "",
                    "2. Single loop: rate error -> surface",
                    "   output = Kp * (target_rate - current_rate)",
                    "",
                    "3. Release stick -> rate target = 0",
                    "   aircraft damps rotation but does NOT hold attitude",
                    "   (pilot must actively maintain attitude)",
                    "",
                    "4. Coordinated turn: beta -> rudder",
                },
                4 => new[]   // DIRECT
                {
                    "=== DIRECT Mode Principle ===",
                    "",
                    "1. Input = surface deflection directly",
                    "   pitch_input -> elevator (no control law)",
                    "   roll_input  -> aileron",
                    "   yaw_input   -> rudder",
                    "",
                    "2. No stabilization, no rate damping",
                    "   aircraft responds exactly to stick input",
                    "",
                    "3. Requires constant pilot attention",
                    "   Release stick -> surfaces return to neutral",
                    "   (aircraft continues current rotation)",
                    "",
                    "4. Closest to mechanical linkage (raw feel)",
                },
                _ => Array.Empty<string>(),
            };

            int lineH = 16;
            int startY = bgY + bgH - 30;
            float cr = selectedMode == 1 ? 1f : (selectedMode == 2 ? 0.3f : (selectedMode == 3 ? 0.3f : 0.7f));
            float cg = selectedMode == 1 ? 0.9f : (selectedMode == 2 ? 1f : (selectedMode == 3 ? 0.9f : 0.7f));
            float cb = selectedMode == 1 ? 0.2f : (selectedMode == 2 ? 0.3f : (selectedMode == 3 ? 0.9f : 0.7f));
            for (int i = 0; i < lines.Length; i++)
            {
                int lineW = lines[i].Length * 8;
                int x = (vw - lineW) / 2;
                DrawTextColored(x, startY - i * lineH, lines[i], cr, cg, cb, 1f);
            }
        }

        // ====================== F: 人工地平仪梯度带 ======================
        // 屏幕中部一条横线模拟地平线，pitch 上移/下移，roll 旋转
        private void DrawAttitudeLadder(in FlightState s, int vw, int vh)
        {
            // 从四元数提取 pitch 和 roll
            Quaternion q = new Quaternion(s.QuatX, s.QuatY, s.QuatZ, s.QuatW);
            // 用 q * -Forward = 机体 -Z 在世界系中的方向
            // 简化：用 q 的 euler
            Vector3 fwd = q * Vector3.UnitZ;
            Vector3 up = q * Vector3.UnitY;
            // pitch = asin(fwd.Y)
            float pitchDeg = MathF.Asin(Math.Clamp(fwd.Y, -1f, 1f)) * (180f / MathF.PI);
            // roll = atan2(right.Y, up.Y)
            Vector3 right = q * Vector3.UnitX;
            float rollDeg = MathF.Atan2(-right.Y, up.Y) * (180f / MathF.PI);

            int cx = vw / 2, cy = vh / 2;
            int halfW = 200;
            int pitchPixelsPerDeg = 5;

            Gl.glPushMatrix();
            Gl.glTranslatef(cx, cy, 0);
            Gl.glRotatef(rollDeg, 0, 0, 1);
            Gl.glTranslatef(0, pitchDeg * pitchPixelsPerDeg, 0);

            // 画地平线
            Gl.glLineWidth(2f);
            Gl.glBegin(Gl.GL_LINES);
            Gl.glColor3f(0.2f, 1f, 0.4f);
            Gl.glVertex2f(-halfW, 0); Gl.glVertex2f(halfW, 0);
            Gl.glEnd();

            // 画俯仰刻度（每 10°）
            Gl.glLineWidth(1f);
            Gl.glBegin(Gl.GL_LINES);
            for (int d = -90; d <= 90; d += 10)
            {
                if (d == 0) continue;
                int y = -d * pitchPixelsPerDeg;
                int len = (d % 30 == 0) ? 40 : 25;
                Gl.glColor3f(0.8f, 0.9f, 0.8f);
                Gl.glVertex2f(-len, y); Gl.glVertex2f(0, y);
                Gl.glVertex2f(0, y); Gl.glVertex2f(len, y);
            }
            Gl.glEnd();

            // 中央飞机标记
            Gl.glColor3f(1f, 1f, 0f);
            Gl.glLineWidth(2f);
            Gl.glBegin(Gl.GL_LINE_STRIP);
            Gl.glVertex2f(-halfW, 0);
            Gl.glVertex2f(-30, 0);
            Gl.glEnd();
            Gl.glBegin(Gl.GL_LINES);
            Gl.glVertex2f(-30, 0); Gl.glVertex2f(-15, 8);
            Gl.glVertex2f(30, 0); Gl.glVertex2f(15, 8);
            Gl.glEnd();
            Gl.glLineWidth(1f);
            Gl.glPopMatrix();
        }

        // ====================== G: G 力指示器 ======================
        // 屏幕左侧中部：垂直条形图，0..6G，红区 >4G
        private void DrawGauge_GForce(in FlightState s, int vw, int vh)
        {
            const int w = 24, h = 200;
            int x = 30, y = vh / 2 - h / 2;

            // 计算法向 G（用 bodyAccelY 转 G）
            float gNormal = s.BodyAccelY / 9.81f;
            float gAbs = Math.Abs(gNormal);

            // 背景框
            Gl.glColor3f(0.2f, 0.2f, 0.25f);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glVertex2f(x, y); Gl.glVertex2f(x + w, y);
            Gl.glVertex2f(x + w, y + h); Gl.glVertex2f(x, y + h);
            Gl.glEnd();

            // 刻度
            Gl.glColor3f(0.7f, 0.7f, 0.7f);
            Gl.glBegin(Gl.GL_LINES);
            for (int i = 0; i <= 6; i++)
            {
                int yy = y + h * i / 6;
                Gl.glVertex2f(x + w, yy); Gl.glVertex2f(x + w + 5, yy);
            }
            Gl.glEnd();

            // G 值条
            float fill = Math.Clamp(gAbs / 6f, 0f, 1f);
            int fillH = (int)(h * fill);
            // 颜色：>4G 红，2-4G 黄，<2G 绿
            if (gAbs > 4f) Gl.glColor3f(1f, 0.2f, 0.2f);
            else if (gAbs > 2f) Gl.glColor3f(1f, 1f, 0.2f);
            else Gl.glColor3f(0.2f, 1f, 0.4f);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glVertex2f(x, y); Gl.glVertex2f(x + w, y);
            Gl.glVertex2f(x + w, y + fillH); Gl.glVertex2f(x, y + fillH);
            Gl.glEnd();

            // 边框
            Gl.glColor3f(0.8f, 0.8f, 0.9f);
            Gl.glBegin(Gl.GL_LINE_STRIP);
            Gl.glVertex2f(x, y); Gl.glVertex2f(x + w, y);
            Gl.glVertex2f(x + w, y + h); Gl.glVertex2f(x, y + h);
            Gl.glVertex2f(x, y);
            Gl.glEnd();

            // 标签
            DrawText(x - 4, y - 16, "G");
            DrawText(x - 8, y + h + 4, $"{gNormal:+0.0;-0.0;0.0}");
        }

        // ====================== I: 速度包络带 ======================
        // 屏幕左侧：垂直速度带，绿区(正常)/黄区(襟翼)/红区(失速/Vne)
        private void DrawAirspeedEnvelope(in FlightState s, int vw, int vh)
        {
            const int w = 14, h = 240;
            int x = 60, y = vh / 2 - h / 2;

            // 速度范围 0..200 m/s
            float vMin = 0f, vMax = 200f;
            // 关键速度：Vs=30, Vfe=60, Vno=120, Vne=160
            const float Vs = 30f, Vfe = 60f, Vno = 120f, Vne = 160f;

            // 背景
            Gl.glColor3f(0.15f, 0.15f, 0.2f);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glVertex2f(x, y); Gl.glVertex2f(x + w, y);
            Gl.glVertex2f(x + w, y + h); Gl.glVertex2f(x, y + h);
            Gl.glEnd();

            // 红区：< Vs（失速） 和 > Vne（超速）
            float yVs = y + h * (Vs - vMin) / (vMax - vMin);
            float yVfe = y + h * (Vfe - vMin) / (vMax - vMin);
            float yVno = y + h * (Vno - vMin) / (vMax - vMin);
            float yVne = y + h * (Vne - vMin) / (vMax - vMin);

            Gl.glColor3f(1f, 0.2f, 0.2f);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glVertex2f(x, y); Gl.glVertex2f(x + w, y);
            Gl.glVertex2f(x + w, yVs); Gl.glVertex2f(x, yVs);
            Gl.glVertex2f(x, yVne); Gl.glVertex2f(x + w, yVne);
            Gl.glVertex2f(x + w, y + h); Gl.glVertex2f(x, y + h);
            Gl.glEnd();
            // 黄区（Vfe..Vno）
            Gl.glColor3f(1f, 1f, 0.2f);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glVertex2f(x, yVfe); Gl.glVertex2f(x + w, yVfe);
            Gl.glVertex2f(x + w, yVno); Gl.glVertex2f(x, yVno);
            Gl.glEnd();
            // 绿区（Vs..Vfe 和 Vno..Vne）
            Gl.glColor3f(0.2f, 1f, 0.4f);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glVertex2f(x, yVs); Gl.glVertex2f(x + w, yVs);
            Gl.glVertex2f(x + w, yVfe); Gl.glVertex2f(x, yVfe);
            Gl.glVertex2f(x, yVno); Gl.glVertex2f(x + w, yVno);
            Gl.glVertex2f(x + w, yVne); Gl.glVertex2f(x, yVne);
            Gl.glEnd();

            // 当前速度指针
            float curY = y + h * Math.Clamp(s.Airspeed, vMin, vMax) / (vMax - vMin);
            Gl.glColor3f(1f, 1f, 1f);
            Gl.glBegin(Gl.GL_TRIANGLES);
            Gl.glVertex2f(x + w + 2, curY);
            Gl.glVertex2f(x + w + 10, curY - 4);
            Gl.glVertex2f(x + w + 10, curY + 4);
            Gl.glEnd();

            // 边框
            Gl.glColor3f(0.8f, 0.8f, 0.9f);
            Gl.glBegin(Gl.GL_LINE_STRIP);
            Gl.glVertex2f(x, y); Gl.glVertex2f(x + w, y);
            Gl.glVertex2f(x + w, y + h); Gl.glVertex2f(x, y + h);
            Gl.glVertex2f(x, y);
            Gl.glEnd();

            DrawText(x - 4, y - 16, "IAS");
        }

        // ====================== J: 风向风速指示 ======================
        // 屏幕左下：风向袋箭头（暂时用固定风向 30°/5m/s）
        private void DrawWindIndicator(in FlightState s, int vw, int vh)
        {
            // 简化：固定风向（从 30° 方向来，即 30° → 210° 吹）
            float windFromDeg = 30f;
            float windSpeed = 5f;

            int cx = 80, cy = 120;
            int r = 30;

            // 背景圆
            Gl.glColor4f(0.1f, 0.15f, 0.2f, 0.7f);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.glBegin(Gl.GL_POLYGON);
            for (int i = 0; i < 24; i++)
            {
                float a = i * MathF.PI * 2 / 24;
                Gl.glVertex2f(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r);
            }
            Gl.glEnd();
            Gl.glDisable(Gl.GL_BLEND);

            // 边框 + N 标记
            Gl.glColor3f(0.6f, 0.8f, 1f);
            Gl.glBegin(Gl.GL_LINE_STRIP);
            for (int i = 0; i <= 24; i++)
            {
                float a = i * MathF.PI * 2 / 24;
                Gl.glVertex2f(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r);
            }
            Gl.glEnd();
            DrawText(cx - 4, cy + r + 2, "N");

            // 风向箭头（从 windFrom 方向指向中心）
            float aWind = (windFromDeg + 180f) * (MathF.PI / 180f); // 风去的方向（弧度）
            float rad = windFromDeg * (MathF.PI / 180f);
            float ax = cx + MathF.Sin(rad) * r * 0.8f;
            float ay = cy + MathF.Cos(rad) * r * 0.8f;
            float bx = cx - MathF.Sin(rad) * r * 0.8f;
            float by = cy - MathF.Cos(rad) * r * 0.8f;
            Gl.glColor3f(0.4f, 1f, 1f);
            Gl.glLineWidth(2f);
            Gl.glBegin(Gl.GL_LINES);
            Gl.glVertex2f(ax, ay); Gl.glVertex2f(bx, by);
            Gl.glEnd();
            // 箭头头
            Gl.glBegin(Gl.GL_TRIANGLES);
            Gl.glVertex2f(bx, by);
            Gl.glVertex2f(bx + MathF.Cos(rad + MathF.PI * 0.8f) * 8, by + MathF.Sin(rad + MathF.PI * 0.8f) * 8);
            Gl.glVertex2f(bx + MathF.Cos(rad - MathF.PI * 0.8f) * 8, by + MathF.Sin(rad - MathF.PI * 0.8f) * 8);
            Gl.glEnd();
            Gl.glLineWidth(1f);

            // 风速文字
            DrawText(cx - 30, cy - r - 14, $"风 {windSpeed:F1} m/s");
        }

        // ====================== H: 失速抖杆视觉化 ======================
        // 失速时屏幕中央闪烁红色边框 + "STALL!" 字样
        private void DrawStallShaker(in FlightState s, int vw, int vh, VisualFeedback? fb)
        {
            bool stalling = s.AoADeg > 15f;
            if (!stalling) return;

            // 闪烁强度
            double t = s.TimeMs * 0.001;
            float blink = (float)(0.4 + 0.6 * Math.Abs(Math.Sin(t * 6.0)));

            // 红色边框
            const int bw = 8;
            Gl.glColor4f(1f, 0.1f, 0.1f, blink * 0.8f);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.glBegin(Gl.GL_QUADS);
            // 上
            Gl.glVertex2f(0, vh); Gl.glVertex2f(vw, vh);
            Gl.glVertex2f(vw, vh - bw); Gl.glVertex2f(0, vh - bw);
            // 下
            Gl.glVertex2f(0, 0); Gl.glVertex2f(vw, 0);
            Gl.glVertex2f(vw, bw); Gl.glVertex2f(0, bw);
            // 左
            Gl.glVertex2f(0, 0); Gl.glVertex2f(0, vh);
            Gl.glVertex2f(bw, vh); Gl.glVertex2f(bw, 0);
            // 右
            Gl.glVertex2f(vw, 0); Gl.glVertex2f(vw, vh);
            Gl.glVertex2f(vw - bw, vh); Gl.glVertex2f(vw - bw, 0);
            Gl.glEnd();
            Gl.glDisable(Gl.GL_BLEND);

            // STALL 字样（屏幕中部上方）
            Gl.glEnable(Gl.GL_TEXTURE_2D);
            Gl.glBindTexture(Gl.GL_TEXTURE_2D, fontTexture);
            Gl.glColor4f(1f, 0.2f, 0.2f, blink);
            DrawText(vw / 2 - 30, vh - 120, "STALL!");
            Gl.glDisable(Gl.GL_TEXTURE_2D);
        }
    }
}
