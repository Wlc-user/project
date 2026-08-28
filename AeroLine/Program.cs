using System;
using System.Diagnostics;
using System.Net.Sockets;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using Aero.Sim;

namespace Aero.Line
{
    /// <summary>
    /// 模拟产线数据源：键盘控制 → UDP 包 → AeroSim 算法核心。
    /// 部署时把这一段替换为真实 CAN/SOME-IP 接收器即可，ControlInput 结构不变。
    /// </summary>
    public static class Program
    {
        public static void Main(string[] args)
        {
            Console.WriteLine("[AeroLine] 产线数据模拟器启动");
            Console.WriteLine("[AeroLine] 控制：");
            Console.WriteLine("  W/S = 俯仰");
            Console.WriteLine("  A/D = 滚转");
            Console.WriteLine("  Q/E = 偏航");
            Console.WriteLine("  R/F = 油门 +/-");
            Console.WriteLine("  Space = 刹车");
            Console.WriteLine("  Backspace = 复位");
            Console.WriteLine("  ESC = 退出");

            string host = args.Length > 0 ? args[0] : "127.0.0.1";
            int port = args.Length > 1 ? int.Parse(args[1]) : 5010;
            Console.WriteLine($"[AeroLine] 目标 {host}:{port}");

            using UdpClient udp = new UdpClient();
            IPEndPoint ep = IPEndPoint.Parse($"{host}:{port}");

            // 控制面缓动：维护"目标值"（按键触发）和"当前值"（实际发送）
            //   - 每个发送步长内，当前值向目标值做线性插值（一阶低通）
            //   - 时间常数 τ ≈ dt/lerpK = 20ms/0.15 ≈ 130ms
            //   - 避免按键瞬变导致飞机姿态跳变或迎角突变引发失速
            //   - pitch/roll/yaw 松键目标归零；throttle 保留累积状态；brake 切换状态
            const float lerpK = 0.15f;
            float pitch = 0f, roll = 0f, yaw = 0f, throttle = 0.6f;        // 当前值（实际发送）
            float tPitch = 0f, tRoll = 0f, tYaw = 0f, tThrottle = 0.6f;     // 目标值
            uint brake = 0, reset = 0;
            uint seq = 0;

            // 50Hz 发送（每 20ms），用 Stopwatch 累积器：
            //   - 物理步长固定 dt=20ms
            //   - 墙钟决定该发几包
            //   - 墙钟跳变时最多追 3 包，防止突涌
            //   - Environment.TickCount 沙盒分辨率 ~15ms 不可靠
            const double fixedDt = 0.020;     // 50Hz
            const double maxSubSteps = 3;
            var sw = Stopwatch.StartNew();
            double simTimeSec = 0;
            long lastTicks = sw.ElapsedTicks;
            double ticksPerSec = Stopwatch.Frequency;

            while (true)
            {
                // 1) 读键盘（非阻塞）
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(intercept: true).Key;
                    switch (key)
                    {
                        case ConsoleKey.W: tPitch = +1f; break;
                        case ConsoleKey.S: tPitch = -1f; break;
                        case ConsoleKey.A: tRoll = -1f; break;
                        case ConsoleKey.D: tRoll = +1f; break;
                        case ConsoleKey.Q: tYaw = -1f; break;
                        case ConsoleKey.E: tYaw = +1f; break;
                        case ConsoleKey.R: tThrottle = MathF.Min(tThrottle + 0.1f, 1f); break;
                        case ConsoleKey.F: tThrottle = MathF.Max(tThrottle - 0.1f, 0f); break;
                        case ConsoleKey.Spacebar: brake = brake == 0u ? 1u : 0u; break;
                        case ConsoleKey.Backspace: reset = 1; break;
                        case ConsoleKey.Escape: return;
                        default:
                            // 松开俯仰/滚转/偏航（目标归零，当前值由缓动收敛）
                            tPitch = 0f; tRoll = 0f; tYaw = 0f;
                            break;
                    }
                }
                else
                {
                    // 没按键时控制面目标回中（防"按住"误判）
                    // throttle / brake 保留状态
                    Thread.Sleep(2);
                    if (tPitch != 0f || tRoll != 0f || tYaw != 0f)
                    {
                        if (!Console.KeyAvailable)
                        {
                            tPitch = 0f; tRoll = 0f; tYaw = 0f;
                        }
                    }
                }

                // 2) 累积器：按墙钟差值决定发几包
                long nowTicks = sw.ElapsedTicks;
                double wallSec = nowTicks / ticksPerSec;
                lastTicks = nowTicks;

                double lagSec = wallSec - simTimeSec;
                if (lagSec > maxSubSteps * fixedDt) lagSec = maxSubSteps * fixedDt;
                if (lagSec < 0) lagSec = 0;
                int stepsToDo = (int)(lagSec / fixedDt);
                if (stepsToDo <= 0)
                {
                    Thread.Sleep(1);
                    continue;
                }

                for (int i = 0; i < stepsToDo; i++)
                {
                    // 控制面缓动：当前值向目标值做一阶低通过滤
                    //   - 离散化：cur += (target - cur) * lerpK
                    //   - 每步 20ms 收敛 15%，对应连续时间常数约 130ms
                    pitch   += (tPitch   - pitch)   * lerpK;
                    roll    += (tRoll    - roll)    * lerpK;
                    yaw     += (tYaw     - yaw)     * lerpK;
                    throttle += (tThrottle - throttle) * lerpK;

                    ControlInput input = new ControlInput
                    {
                        Sequence = ++seq,
                        Pitch = pitch,
                        Roll = roll,
                        Yaw = yaw,
                        Throttle = throttle,
                        Brake = brake,
                        Reset = reset,
                        Reserved = 0,
                    };
                    reset = 0;   // 复位脉冲只发一次

                    byte[] buf = new byte[Marshal.SizeOf<ControlInput>()];
                    MemoryMarshal.Write(buf, in input);
                    // Windows UDP 行为：对端未监听时，ICMP "端口不可达" 会被内核
                    // 缓存并在下一次 Send 时抛 SocketException。
                    // UDP 本来就允许丢包，对端未就绪时静默重试即可，无需崩溃。
                    try
                    {
                        udp.Send(buf, buf.Length, ep);
                    }
                    catch (SocketException ex)
                    {
                        // 10054 = WSAECONNRESET（ICMP 端口不可达），属预期行为
                        if (ex.SocketErrorCode != SocketError.ConnectionReset)
                        {
                            Console.WriteLine($"[AeroLine] 发送异常：{ex.SocketErrorCode}");
                        }
                    }

                    simTimeSec += fixedDt;
                }
            }
        }
    }
}
