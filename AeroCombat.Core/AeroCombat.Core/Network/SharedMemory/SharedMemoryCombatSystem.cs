using System;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;
using System.Linq;

namespace AeroCombat.Core.Network
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CombatDataPacket
    {
        public int PlayerId;           // 4 bytes
        public float PositionX;        // 4 bytes
        public float PositionY;        // 4 bytes
        public float PositionZ;        // 4 bytes
        public float VelocityX;        // 4 bytes
        public float VelocityY;        // 4 bytes
        public float VelocityZ;        // 4 bytes
        public float RotationX;        // 4 bytes
        public float RotationY;        // 4 bytes
        public float RotationZ;        // 4 bytes
        public float Health;           // 4 bytes
        public float Shield;           // 4 bytes
        public int CurrentState;       // 4 bytes
        public int BuffMask;           // 4 bytes
        public float WeaponCooldown;   // 4 bytes
        public long Timestamp;         // 8 bytes
        // Total: 68 bytes
        
        public static int Size => Marshal.SizeOf<CombatDataPacket>();
    }
    
    public class SharedMemoryCombatSystem : IDisposable
    {
        private readonly int _maxPlayers;
        private readonly MemoryMappedFile _mmf;
        private readonly MemoryMappedViewAccessor _accessor;
        private readonly Mutex _mutex;
        private readonly Dictionary<int, int> _playerOffsets;
        private readonly int _packetSize;
        private bool _disposed;
        
        public SharedMemoryCombatSystem(string mapName, int maxPlayers = 16)
        {
            _maxPlayers = maxPlayers;
            _packetSize = CombatDataPacket.Size;
            
            _mmf = MemoryMappedFile.CreateOrOpen(
                mapName,
                maxPlayers * _packetSize + sizeof(int), // 额外空间存储玩家数量
                MemoryMappedFileAccess.ReadWrite
            );
            
            _accessor = _mmf.CreateViewAccessor();
            _mutex = new Mutex(false, $"{mapName}_Mutex");
            _playerOffsets = new Dictionary<int, int>();
            
            // 初始化玩家计数
            _accessor.Write(0, 0);
        }
        
        public int RegisterPlayer(int playerId)
        {
            _mutex.WaitOne();
            try
            {
                if (!_playerOffsets.ContainsKey(playerId))
                {
                    int playerCount = _accessor.ReadInt32(0);
                    if (playerCount >= _maxPlayers)
                    {
                        throw new InvalidOperationException("Maximum players reached");
                    }
                    
                    int offset = sizeof(int) + playerCount * _packetSize;
                    _playerOffsets[playerId] = offset;
                    _accessor.Write(0, playerCount + 1);
                    
                    return playerId;
                }
                return -1;
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }
        
        public void WriteData(int playerId, CombatDataPacket data)
        {
            if (!_playerOffsets.ContainsKey(playerId)) return;
            
            _mutex.WaitOne();
            try
            {
                int offset = _playerOffsets[playerId];
                byte[] bytes = SerializePacket(data);
                _accessor.WriteArray(offset, bytes, 0, bytes.Length);
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }
        
        public CombatDataPacket ReadData(int playerId)
        {
            if (!_playerOffsets.ContainsKey(playerId))
            {
                return default;
            }
            
            _mutex.WaitOne();
            try
            {
                int offset = _playerOffsets[playerId];
                byte[] bytes = new byte[_packetSize];
                _accessor.ReadArray(offset, bytes, 0, _packetSize);
                return DeserializePacket(bytes);
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }
        
        public List<CombatDataPacket> ReadAllData()
        {
            var allData = new List<CombatDataPacket>();
            
            _mutex.WaitOne();
            try
            {
                foreach (var playerId in _playerOffsets.Keys.ToList())
                {
                    var data = ReadData(playerId);
                    if (data.PlayerId != 0) // 过滤空数据
                    {
                        allData.Add(data);
                    }
                }
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
            
            return allData;
        }
        
        private byte[] SerializePacket(CombatDataPacket packet)
        {
            byte[] bytes = new byte[_packetSize];
            GCHandle handle = GCHandle.Alloc(packet, GCHandleType.Pinned);
            try
            {
                Marshal.Copy(handle.AddrOfPinnedObject(), bytes, 0, _packetSize);
            }
            finally
            {
                handle.Free();
            }
            return bytes;
        }
        
        private CombatDataPacket DeserializePacket(byte[] bytes)
        {
            GCHandle handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
            try
            {
                return Marshal.PtrToStructure<CombatDataPacket>(handle.AddrOfPinnedObject());
            }
            finally
            {
                handle.Free();
            }
        }
        
        public void Clear()
        {
            _mutex.WaitOne();
            try
            {
                _playerOffsets.Clear();
                _accessor.Write(0, 0);
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }
        
        public void Dispose()
        {
            if (_disposed) return;
            
            _mutex?.Dispose();
            _accessor?.Dispose();
            _mmf?.Dispose();
            _disposed = true;
        }
    }
}
