using System;
using System.IO.MemoryMappedFiles;
using Aero.Sim;

namespace Aero.View
{
    /// <summary>
    /// 共享内存读取器：从 Aero.FlightState 读 FlightState（无锁双缓冲）。
    /// 与 Unity 端 FlightStateReceiver 行为一致，便于代码迁移。
    /// </summary>
    public sealed class FlightStateReader : IDisposable
    {
        private readonly MemoryMappedFile mmf;
        private readonly MemoryMappedViewAccessor accessor;

        public FlightStateReader()
        {
            try
            {
                mmf = MemoryMappedFile.OpenExisting(SimChannel.StateMapName);
                accessor = mmf.CreateViewAccessor();
                Console.WriteLine($"[AeroView] 已连接共享内存 {SimChannel.StateMapName}");
            }
            catch (Exception e)
            {
                throw new InvalidOperationException(
                    $"无法打开共享内存 {SimChannel.StateMapName}，请先启动 AeroSim.exe：{e.Message}", e);
            }
        }

        /// <summary>
        /// 尝试读取最新 FlightState。返回 false 表示暂无有效数据。
        /// 采用双缓冲无锁读：读序号 → 若偶数则数据完整 → 二次读序号确认未变。
        /// </summary>
        public bool TryRead(out FlightState state)
        {
            if (accessor == null)
            {
                state = default;
                return false;
            }

            for (int tries = 0; tries < 4; tries++)
            {
                accessor.Read<FlightState>(0, out FlightState s);
                uint seq1 = s.Sequence;
                if ((seq1 & 1) != 0) continue;   // 写入中

                accessor.Read<FlightState>(0, out FlightState s2);
                if (s2.Sequence == seq1)
                {
                    state = s2;
                    return true;
                }
            }

            state = default;
            return false;
        }

        public void Dispose()
        {
            accessor?.Dispose();
            mmf?.Dispose();
        }
    }
}
