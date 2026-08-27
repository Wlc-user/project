using System;
using System.Collections.Generic;
using System.Linq;

namespace AeroCombat.Core.Sensors
{
    public enum SensorType
    {
        Radar,          // 雷达
        Infrared,       // 红外
        Electronic,     // 电子
        Visual,         // 视觉
        Acoustic        // 声学
    }
    
    public abstract class SensorSystem
    {
        public int SensorId { get; set; }
        public string SensorName { get; set; }
        public SensorType Type { get; set; }
        public float Range { get; set; }
        public float Accuracy { get; set; }
        public float UpdateRate { get; set; }
        public bool IsActive { get; set; }
        public int OwnerId { get; set; }
        
        protected float _updateTimer;
        protected List<TargetInfo> _detectedTargets;
        
        public SensorSystem()
        {
            _detectedTargets = new List<TargetInfo>();
            IsActive = true;
        }
        
        public virtual void Initialize(int sensorId, int ownerId)
        {
            SensorId = sensorId;
            OwnerId = ownerId;
        }
        
        public virtual void Update(float deltaTime)
        {
            if (!IsActive) return;
            
            _updateTimer += deltaTime;
            if (_updateTimer >= 1f / UpdateRate)
            {
                _updateTimer = 0;
                Scan();
            }
        }
        
        protected abstract void Scan();
        
        public virtual List<TargetInfo> GetDetectedTargets()
        {
            return _detectedTargets.Where(t => t.IsValid).ToList();
        }
        
        public virtual bool IsTargetDetected(int targetId)
        {
            return _detectedTargets.Any(t => t.TargetId == targetId && t.IsValid);
        }
        
        public virtual TargetInfo GetTargetInfo(int targetId)
        {
            return _detectedTargets.FirstOrDefault(t => t.TargetId == targetId);
        }
    }
    
    public class TargetInfo
    {
        public int TargetId { get; set; }
        public Vector3 Position { get; set; }
        public Vector3 Velocity { get; set; }
        public float Distance { get; set; }
        public float SignalStrength { get; set; }
        public float DetectionTime { get; set; }
        public bool IsValid { get; set; }
        public Dictionary<string, object> AdditionalData { get; set; }
        
        public TargetInfo()
        {
            AdditionalData = new Dictionary<string, object>();
            IsValid = true;
        }
    }
    
    // 雷达系统
    public class RadarSystem : SensorSystem
    {
        public float BeamWidth { get; set; }
        public float PowerOutput { get; set; }
        public bool IsTracking { get; set; }
        public List<int> TrackedTargets { get; set; }
        
        public RadarSystem()
        {
            Type = SensorType.Radar;
            BeamWidth = 3f; // 度
            PowerOutput = 100f;
            TrackedTargets = new List<int>();
        }
        
        protected override void Scan()
        {
            // 雷达扫描逻辑
            // 模拟检测目标
            Console.WriteLine($"[RadarSystem] 雷达扫描中... 范围: {Range}m");
            
            // 这里应该与实际的战场数据交互
            // 简化实现
        }
        
        public bool LockTarget(int targetId)
        {
            if (IsTargetDetected(targetId))
            {
                if (!TrackedTargets.Contains(targetId))
                {
                    TrackedTargets.Add(targetId);
                    IsTracking = true;
                }
                return true;
            }
            return false;
        }
        
        public bool UnlockTarget(int targetId)
        {
            return TrackedTargets.Remove(targetId);
        }
    }
    
    // 红外系统
    public class IRSystem : SensorSystem
    {
        public float Sensitivity { get; set; }
        public float TemperatureThreshold { get; set; }
        public bool HasFLIR { get; set; }
        
        public IRSystem()
        {
            Type = SensorType.Infrared;
            Sensitivity = 0.8f;
            TemperatureThreshold = 100f; // 摄氏度
            HasFLIR = true;
        }
        
        protected override void Scan()
        {
            // 红外扫描逻辑
            Console.WriteLine($"[IRSystem] 红外扫描中... 灵敏度: {Sensitivity}");
        }
        
        public bool DetectHeatSignature(float temperature)
        {
            return temperature >= TemperatureThreshold;
        }
    }
    
    // 电子战系统
    public class EWSystem : SensorSystem
    {
        public float JammingPower { get; set; }
        public float DetectionThreshold { get; set; }
        public bool IsJamming { get; set; }
        public List<string> DetectedSignals { get; set; }
        
        public EWSystem()
        {
            Type = SensorType.Electronic;
            JammingPower = 50f;
            DetectionThreshold = 20f;
            DetectedSignals = new List<string>();
        }
        
        protected override void Scan()
        {
            // 电子战扫描逻辑
            Console.WriteLine($"[EWSystem] 电子战扫描中... 干扰功率: {JammingPower}");
        }
        
        public bool StartJamming(float power)
        {
            JammingPower = power;
            IsJamming = true;
            return true;
        }
        
        public bool StopJamming()
        {
            IsJamming = false;
            JammingPower = 0;
            return true;
        }
    }
    
    // 传感器管理器
    public class SensorManager
    {
        private Dictionary<int, SensorSystem> _sensors;
        private Dictionary<int, List<int>> _ownerSensors;
        
        public SensorManager()
        {
            _sensors = new Dictionary<int, SensorSystem>();
            _ownerSensors = new Dictionary<int, List<int>>();
        }
        
        public void RegisterSensor(int ownerId, SensorSystem sensor)
        {
            _sensors[sensor.SensorId] = sensor;
            
            if (!_ownerSensors.ContainsKey(ownerId))
            {
                _ownerSensors[ownerId] = new List<int>();
            }
            _ownerSensors[ownerId].Add(sensor.SensorId);
        }
        
        public List<SensorSystem> GetOwnerSensors(int ownerId)
        {
            if (!_ownerSensors.ContainsKey(ownerId)) return new List<SensorSystem>();
            
            var sensors = new List<SensorSystem>();
            foreach (var sensorId in _ownerSensors[ownerId])
            {
                if (_sensors.ContainsKey(sensorId))
                {
                    sensors.Add(_sensors[sensorId]);
                }
            }
            return sensors;
        }
        
        public List<TargetInfo> GetAllDetectedTargets(int ownerId)
        {
            var allTargets = new List<TargetInfo>();
            var sensors = GetOwnerSensors(ownerId);
            
            foreach (var sensor in sensors)
            {
                allTargets.AddRange(sensor.GetDetectedTargets());
            }
            
            // 去重
            return allTargets
                .GroupBy(t => t.TargetId)
                .Select(g => g.OrderByDescending(t => t.SignalStrength).First())
                .ToList();
        }
        
        public void Update(float deltaTime)
        {
            foreach (var sensor in _sensors.Values)
            {
                sensor.Update(deltaTime);
            }
        }
        
        public void ActivateAllSensors(int ownerId)
        {
            var sensors = GetOwnerSensors(ownerId);
            foreach (var sensor in sensors)
            {
                sensor.IsActive = true;
            }
        }
        
        public void DeactivateAllSensors(int ownerId)
        {
            var sensors = GetOwnerSensors(ownerId);
            foreach (var sensor in sensors)
            {
                sensor.IsActive = false;
            }
        }
    }
    
    // Vector3 简单实现
    public struct Vector3
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        
        public Vector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        
        public static Vector3 Zero => new Vector3(0, 0, 0);
        
        public float Length()
        {
            return (float)Math.Sqrt(X * X + Y * Y + Z * Z);
        }
        
        public static Vector3 operator +(Vector3 a, Vector3 b)
        {
            return new Vector3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        }
        
        public static Vector3 operator -(Vector3 a, Vector3 b)
        {
            return new Vector3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        }
        
        public static Vector3 operator *(Vector3 a, float scalar)
        {
            return new Vector3(a.X * scalar, a.Y * scalar, a.Z * scalar);
        }
        
        public override string ToString()
        {
            return $"({X:F2}, {Y:F2}, {Z:F2})";
        }
    }
}
