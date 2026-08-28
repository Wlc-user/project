using System;
using Aero.Sim;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Aero.View
{
    /// <summary>
    /// AeroView：3D 可视端 + 键盘控制端一体化训练环境。
    ///
    /// 工作链路：
    ///   ┌──────────────────────────────────────────────────────────┐
    ///   │  AeroSim.exe（算法核心，60Hz 物理 + 共享内存写出）       │
    ///   └────────────┬───────────────────────────────────┬─────────┘
    ///               │ 共享内存（FlightState）            │ UDP 5010
    ///               │                                    │ （ControlInput）
    ///   ┌───────────▼───────────────────────────────────▼───────┐
    ///   │  AeroView.exe（本程序）                              │
    ///   │  1. 读 FlightState，OpenGL 渲染飞机                  │
    ///   │  2. 读键盘 → 缓动 → UDP 发送 ControlInput            │
    ///   └──────────────────────────────────────────────────────┘
    ///
    /// 启动顺序：
    ///   1. AeroSim.exe（必须先启动，创建共享内存）
    ///   2. AeroView.exe（本程序，可视化 + 控制）
    /// </summary>
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            FlightStateReader? reader = null;
            try
            {
                reader = new FlightStateReader();
            }
            catch (InvalidOperationException ex)
            {
                Console.Error.WriteLine(ex.Message);
                Console.WriteLine("按任意键退出...");
                Console.ReadKey();
                return;
            }

            // 默认发送到本机 5010 端口（AeroSim 监听）
            string host = args.Length > 0 ? args[0] : "127.0.0.1";
            int port = args.Length > 1 ? int.Parse(args[1]) : 5010;

            var settings = GameWindowSettings.Default;
            settings.UpdateFrequency = 60.0;

            var nativeSettings = new NativeWindowSettings
            {
                Size = new Vector2i(1280, 720),
                Title = "AeroView - 团结引擎工业版 飞行训练模拟器",
                Flags = ContextFlags.Default,
                API = ContextAPI.OpenGL,
                APIVersion = new Version(3, 3),
                Profile = ContextProfile.Compatability,
            };

            using var window = new ViewWindow(reader, host, port, settings, nativeSettings);
            window.Run();
        }
    }

    /// <summary>
    /// 主窗口：管理 OpenGL 上下文、Update/Render 循环、键盘控制。
    /// </summary>
    internal sealed class ViewWindow : GameWindow
    {
        private readonly FlightStateReader reader;
        private readonly KeyboardController controller;
        private readonly Renderer renderer = new Renderer();
        private readonly Camera camera = new Camera();
        private readonly Hud hud = new Hud();
        private readonly VisualFeedback feedback = new VisualFeedback();
        private readonly WeatherSystem weather = new WeatherSystem();
        private AudioEngine? audio;

        private FlightState latest;
        private bool hasState;
        private double lastFrameTimeMs;

        public ViewWindow(FlightStateReader reader, string host, int port,
                          GameWindowSettings gs, NativeWindowSettings ns)
            : base(gs, ns)
        {
            this.reader = reader;
            controller = new KeyboardController(host, port);
        }

        protected override void OnLoad()
        {
            base.OnLoad();
            Gl.ClearColor(0.1f, 0.1f, 0.15f, 1f);
            Gl.Enable(Gl.GL_DEPTH_TEST);
            Gl.Enable(Gl.GL_LINE_SMOOTH);
            Gl.glLineWidth(1.5f);

            Console.WriteLine("[AeroView] OpenGL 上下文已创建");
            Console.WriteLine($"[AeroView] GL_VERSION  : {Gl.GetString(Gl.GL_VERSION)}");
            Console.WriteLine($"[AeroView] GL_RENDERER : {Gl.GetString(Gl.GL_RENDERER)}");
            Console.WriteLine("[AeroView] 操作说明：");
            Console.WriteLine("  W/S = 升降舵（俯仰）");
            Console.WriteLine("  A/D = 副翼（滚转）");
            Console.WriteLine("  Q/E = 方向舵（偏航）");
            Console.WriteLine("  R/F = 油门增/减");
            Console.WriteLine("  Space = 刹车切换");
            Console.WriteLine("  Backspace = 复位");
            Console.WriteLine("  ESC = 退出");

            // 启动音效引擎（NAudio 合成）
            try
            {
                audio = new AudioEngine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AeroView] 音效系统启动失败（继续无声音运行）：{ex.Message}");
                audio = null;
            }
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            // 1) 读 FlightState
            if (reader.TryRead(out FlightState s))
            {
                latest = s;
                hasState = true;
            }

            // 2) 键盘控制：状态轮询 + 固定步长发送
            controller.Update(KeyboardState);
            controller.Tick();

            // 3) 更新视觉反馈（用最新飞行状态）
            if (hasState)
            {
                float dt = (float)args.Time;
                if (dt <= 0f || dt > 0.1f) dt = 1f / 60f;
                feedback.Update(dt, in latest);
                weather.Update(latest.TimeMs, dt);
                // 阵风触发相机震动
                if (weather.Gust > 0.1f)
                {
                    feedback.AddShake(weather.Gust * 0.2f);
                }
                audio?.Update(in latest);
                audio?.UpdateWeather(weather.Gust, weather.RainIntensity);
            }

            // 4) 数字键 1-4 切换天气
            if (KeyboardState.IsKeyPressed(Keys.D1)) weather.SetMode(WeatherSystem.WeatherMode.Clear);
            if (KeyboardState.IsKeyPressed(Keys.D2)) weather.SetMode(WeatherSystem.WeatherMode.Cloudy);
            if (KeyboardState.IsKeyPressed(Keys.D3)) weather.SetMode(WeatherSystem.WeatherMode.Rainy);
            if (KeyboardState.IsKeyPressed(Keys.D4)) weather.SetMode(WeatherSystem.WeatherMode.Storm);

            // 5) G/F 键触发起落架/襟翼机械声
            if (KeyboardState.IsKeyPressed(Keys.G)) audio?.PlayConfigurationChange(true);
            if (KeyboardState.IsKeyPressed(Keys.F)) audio?.PlayConfigurationChange(false);

            // 4) ESC 退出
            if (KeyboardState.IsKeyDown(Keys.Escape))
            {
                Close();
            }
        }

        // 一次性按键事件（用于油门增减、刹车切换、复位）
        protected override void OnKeyDown(KeyboardKeyEventArgs e)
        {
            base.OnKeyDown(e);
            controller.HandleKeyPress(e.Key);
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            Gl.Clear(Gl.GL_COLOR_BUFFER_BIT | Gl.GL_DEPTH_BUFFER_BIT);

            if (hasState)
            {
                Vector3 pos = new Vector3(latest.PosX, latest.PosY, latest.PosZ);
                Quaternion q = new Quaternion(latest.QuatX, latest.QuatY, latest.QuatZ, latest.QuatW);

                // 应用视觉反馈：震动偏移 + 动态 FOV
                Vector3 shakeOffset = feedback.GetCameraShakeOffset(latest.TimeMs);
                camera.Update(pos, q, Size.X, Size.Y, shakeOffset, feedback.CurrentFov);
                renderer.Render(in latest);
                hud.Draw(in latest, controller, Size.X, Size.Y, feedback);

                // 屏幕空间特效（速度线 + 暗角 + Mini-map）
                renderer.RenderScreenSpace(in latest, Size.X, Size.Y, feedback, weather);

                // 绘制 G 力效应覆盖层（红视/黑视）
                DrawGEffectOverlay(feedback.BlackoutIntensity, feedback.RedoutIntensity, Size.X, Size.Y);
            }
            else
            {
                Gl.glMatrixMode(Gl.GL_PROJECTION);
                Gl.glLoadIdentity();
                Gl.glOrtho(0, Size.X, 0, Size.Y, -1, 1);
                Gl.glMatrixMode(Gl.GL_MODELVIEW);
                Gl.glLoadIdentity();
            }

            SwapBuffers();
        }

        /// <summary>
        /// G 力红黑视覆盖层：屏幕边缘渐变变色
        /// blackout（正过载，黑视）：边缘暗化
        /// redout（负过载，红视）：边缘变红
        /// </summary>
        private void DrawGEffectOverlay(float blackout, float redout, int vw, int vh)
        {
            if (blackout < 0.01f && redout < 0.01f) return;

            // 切换到正交投影
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.glOrtho(0, vw, 0, vh, -1, 1);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();

            Gl.Disable(Gl.GL_DEPTH_TEST);
            Gl.Enable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.Disable(Gl.GL_TEXTURE_2D);

            // 画 4 个边缘的渐变四边形（黑视=黑色，红视=红色）
            // 简化：画一个全屏半透明四边形，覆盖强度由参数控制
            if (blackout > 0.01f)
            {
                float alpha = blackout * 0.9f;
                Gl.glColor4f(0f, 0f, 0f, alpha);
                DrawEdgeGradient(vw, vh, isBlack: true);
            }
            if (redout > 0.01f)
            {
                float alpha = redout * 0.8f;
                Gl.glColor4f(0.7f, 0f, 0f, alpha);
                DrawEdgeGradient(vw, vh, isBlack: false);
            }

            Gl.Disable(Gl.GL_BLEND);
            Gl.Enable(Gl.GL_DEPTH_TEST);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
        }

        /// <summary>画边缘渐变：四个边渐变到中间透明（模拟视野收缩）</summary>
        private void DrawEdgeGradient(int vw, int vh, bool isBlack)
        {
            // 简化：直接画 4 个梯形条带（上下左右各一条）
            int bw = Math.Max(vw, vh) / 4;   // 边缘带宽

            // 上
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glColor4f(isBlack ? 0f : 0.7f, 0f, 0f, 1f);
            Gl.glVertex2f(0, vh); Gl.glVertex2f(vw, vh);
            Gl.glColor4f(isBlack ? 0f : 0.7f, 0f, 0f, 0f);
            Gl.glVertex2f(vw, vh - bw); Gl.glVertex2f(0, vh - bw);
            Gl.glEnd();

            // 下
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glColor4f(isBlack ? 0f : 0.7f, 0f, 0f, 1f);
            Gl.glVertex2f(0, 0); Gl.glVertex2f(vw, 0);
            Gl.glColor4f(isBlack ? 0f : 0.7f, 0f, 0f, 0f);
            Gl.glVertex2f(vw, bw); Gl.glVertex2f(0, bw);
            Gl.glEnd();

            // 左
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glColor4f(isBlack ? 0f : 0.7f, 0f, 0f, 1f);
            Gl.glVertex2f(0, 0); Gl.glVertex2f(0, vh);
            Gl.glColor4f(isBlack ? 0f : 0.7f, 0f, 0f, 0f);
            Gl.glVertex2f(bw, vh); Gl.glVertex2f(bw, 0);
            Gl.glEnd();

            // 右
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glColor4f(isBlack ? 0f : 0.7f, 0f, 0f, 1f);
            Gl.glVertex2f(vw, 0); Gl.glVertex2f(vw, vh);
            Gl.glColor4f(isBlack ? 0f : 0.7f, 0f, 0f, 0f);
            Gl.glVertex2f(vw - bw, vh); Gl.glVertex2f(vw - bw, 0);
            Gl.glEnd();
        }

        protected override void OnResize(ResizeEventArgs e)
        {
            base.OnResize(e);
            Gl.Viewport(0, 0, e.Width, e.Height);
        }

        protected override void OnUnload()
        {
            audio?.Dispose();
            controller.Dispose();
            reader.Dispose();
            base.OnUnload();
        }
    }
}
