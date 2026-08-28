using System;
using System.IO.MemoryMappedFiles;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;

namespace Aero.Sim
{
    /// <summary>
    /// 模拟产线数据源：UDP 接收 ControlInput 数据包，写入共享内存供算法核心读取。
    /// 协议：每包 32 字节（ControlInput 结构），每 20ms 一帧（50Hz）。
    /// </summary>
    public static class UdpInputReceiver
    {
        public static void Run(int port, MemoryMappedViewAccessor accessor, CancellationToken ct)
        {
            Console.WriteLine($"[UdpInputReceiver] 监听 UDP 端口 {port}");

            UdpClient? client = null;
            try
            {
                client = new UdpClient(port);
                IPEndPoint ep = new IPEndPoint(IPAddress.Any, port);

                byte[] buffer = new byte[Marshal.SizeOf<ControlInput>()];
                uint seq = 2;   // 偶数：写入完成

                while (!ct.IsCancellationRequested)
                {
                    // 同步收包；UDP 不可靠，丢包就丢包，下一帧来即可
                    var asyncResult = client.BeginReceive(null, null);
                    if (!asyncResult.AsyncWaitHandle.WaitOne(100)) continue;   // 100ms 超时
                    byte[] received = client.EndReceive(asyncResult, ref ep);

                    if (received.Length != Marshal.SizeOf<ControlInput>())
                    {
                        Console.WriteLine($"[UdpInputReceiver] 包长度错误: {received.Length}");
                        continue;
                    }

                    // 反序列化
                    ControlInput input = MemoryMarshal.Read<ControlInput>(received);
                    input.Sequence = ++seq + 1;   // 奇数：写入中
                    accessor.Write(0, ref input);
                    input.Sequence = ++seq;       // 偶数：完成
                    accessor.Write(0, ref input);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"[UdpInputReceiver] 异常：{e.Message}");
            }
            finally
            {
                client?.Dispose();
            }
        }
    }
}
