using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Aero.Sim;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Aero.View
{
    /// <summary>
    /// 键盘控制器：读取 GLFW 键盘状态 → 缓动 → UDP 发送到 AeroSim 5010。
    /// 协议与 AeroLine 完全一致，可互替。
    ///
    /// 缓动逻辑（与 AeroLine 一致）：
    ///   - 每个发送步长内，当前值向目标值做一阶低通
    ///   - 时间常数约 130ms，避免按键瞬变导致飞机姿态跳变
    /// </summary>
    [SupportedOSPlatform("windows")]
    public sealed class KeyboardController : IDisposable
    {
        private const double FixedDt = 0.020;      // 50Hz 发送
        private const double MaxSubSteps = 3;
        private const float LerpK = 0.10f;          // 缓动系数（从 0.15 调到 0.10，响应更柔和）
        private const float ThrottleRate = 0.5f;    // 油门每秒变化率（2 秒满杆）
        private const float Deadzone = 0.05f;       // 死区（过滤抖动）

        private readonly UdpClient udp;
        private readonly IPEndPoint ep;

        private float pitch, roll, yaw;
        private float throttle = 0.25f;          // 默认 25%（与 AeroSim 平衡值匹配，避免加速发散）
        private float tPitch, tRoll, tYaw;
        private float tThrottle = 0.25f;
        private uint brake;
        private uint reset;
        private uint seq;

        // FBW 模式（0..3）通过 Reserved 字段低 2 位传给 AeroSim
        // 0=DIRECT 1=RATE 2=ATTITUDE 3=AUTOPILOT
        // 默认 ATTITUDE（姿态保持）：松手自动保持当前姿态，新手最友好
        private uint fbwMode = 2;   // 默认 ATTITUDE
        public uint CurFbwMode => fbwMode;
        public string CurFbwModeName => fbwMode switch
        {
            0 => "DIRECT",
            1 => "RATE",
            2 => "ATTITUDE",
            3 => "AP",
            _ => "?",
        };

        private readonly System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        private double simTimeSec;
        private long lastTicks;

        // 暴露给 HUD 显示当前实际发送值
        public float CurPitch => pitch;
        public float CurRoll => roll;
        public float CurYaw => yaw;
        public float CurThrottle => throttle;
        public uint CurBrake => brake;
        public uint Seq => seq;

        public KeyboardController(string host, int port)
        {
            udp = new UdpClient();
            ep = IPEndPoint.Parse($"{host}:{port}");
            lastTicks = sw.ElapsedTicks;
            Console.WriteLine($"[AeroView] 键盘控制器已就绪，目标 {host}:{port}");
        }

        /// <summary>
        /// 在 Update 帧（60Hz）调用：读 GLFW 键盘状态，按固定步长发送 UDP。
        /// </summary>
        public void Update(KeyboardState ks)
        {
            // 1) 俯仰/滚转/偏航：按住时目标 ±1，松开归零
            tPitch = 0f; tRoll = 0f; tYaw = 0f;
            if (ks.IsKeyDown(Keys.W)) tPitch += 1f;
            if (ks.IsKeyDown(Keys.S)) tPitch -= 1f;
            if (ks.IsKeyDown(Keys.A)) tRoll -= 1f;
            if (ks.IsKeyDown(Keys.D)) tRoll += 1f;
            if (ks.IsKeyDown(Keys.Q)) tYaw -= 1f;
            if (ks.IsKeyDown(Keys.E)) tYaw += 1f;
            // 死区（键盘 0/1 时无效，但保留以防未来接入摇杆）
            if (MathF.Abs(tPitch) < Deadzone) tPitch = 0f;
            if (MathF.Abs(tRoll) < Deadzone) tRoll = 0f;
            if (MathF.Abs(tYaw) < Deadzone) tYaw = 0f;
            tPitch = Math.Clamp(tPitch, -1f, 1f);
            tRoll = Math.Clamp(tRoll, -1f, 1f);
            tYaw = Math.Clamp(tYaw, -1f, 1f);

            // 2) 油门：R/F 按住时连续增减（替代原"按一次跳 10%"）
            //    速率 0.5/s，约 2 秒从 0 推到 1
            if (ks.IsKeyDown(Keys.R))
                tThrottle = MathF.Min(tThrottle + ThrottleRate * (float)FixedDt, 1f);
            if (ks.IsKeyDown(Keys.F))
                tThrottle = MathF.Max(tThrottle - ThrottleRate * (float)FixedDt, 0f);
        }

        // 处理一次性按键事件（OnKeyDown 触发，不靠状态轮询）
        public void HandleKeyPress(Keys key)
        {
            switch (key)
            {
                case Keys.Space: brake = brake == 0u ? 1u : 0u; break;
                case Keys.Backspace: reset = 1; break;
                case Keys.M:  // 切换 FBW 模式：DIRECT → RATE → ATTITUDE → AP → DIRECT
                    fbwMode = (fbwMode + 1u) % 4u;
                    Console.WriteLine($"[FBW] 模式切换 → {CurFbwModeName}");
                    break;
                case Keys.N:  // 加油（补给燃油，测试用）
                    Console.WriteLine("[FBW] 加油键 N（AeroSim 未接入加油通道）");
                    break;
            }
        }

        /// <summary>
        /// 按 50Hz 固定步长发送控制输入。
        /// 在每帧调用，内部用累积器决定发几包。
        /// </summary>
        public void Tick()
        {
            long nowTicks = sw.ElapsedTicks;
            double wallSec = nowTicks / (double)System.Diagnostics.Stopwatch.Frequency;
            double lagSec = wallSec - simTimeSec;
            if (lagSec > MaxSubSteps * FixedDt) lagSec = MaxSubSteps * FixedDt;
            if (lagSec < 0) lagSec = 0;
            int stepsToDo = (int)(lagSec / FixedDt);
            if (stepsToDo <= 0) return;

            for (int i = 0; i < stepsToDo; i++)
            {
                pitch    += (tPitch    - pitch)    * LerpK;
                roll     += (tRoll     - roll)     * LerpK;
                yaw      += (tYaw      - yaw)      * LerpK;
                throttle += (tThrottle - throttle) * LerpK;

                ControlInput input = new ControlInput
                {
                    Sequence = ++seq,
                    Pitch = pitch,
                    Roll = roll,
                    Yaw = yaw,
                    Throttle = throttle,
                    Brake = brake,
                    Reset = reset,
                    Reserved = fbwMode,   // 低 2 位 = FBW 模式信号
                };
                reset = 0;

                byte[] buf = new byte[Marshal.SizeOf<ControlInput>()];
                MemoryMarshal.Write(buf, in input);
                try
                {
                    udp.Send(buf, buf.Length, ep);
                }
                catch (SocketException ex)
                {
                    if (ex.SocketErrorCode != SocketError.ConnectionReset)
                    {
                        Console.WriteLine($"[AeroView] 发送异常：{ex.SocketErrorCode}");
                    }
                }

                simTimeSec += FixedDt;
            }
        }

        public void Dispose() => udp?.Dispose();
    }
}
