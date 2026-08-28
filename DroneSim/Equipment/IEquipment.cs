using System;
using UnityEngine;

namespace DroneSim.Equipment
{
    /// <summary>
    /// Unified equipment interface
    /// </summary>
    public interface IEquipment
    {
        string EquipmentId { get; }
        string EquipmentName { get; }
        float Mass { get; }
        Vector3 Position { get; }
        Vector3 Velocity { get; }
        
        void Initialize();
        void Update(float dt, ControlInput input);
        void Reset();
        string GetStatus();
    }
    
    /// <summary>
    /// Unified control input
    /// </summary>
    public struct ControlInput
    {
        public float throttle;
        public float pitch;
        public float roll;
        public float yaw;
        public bool brake;
        public bool reset;
    }
}