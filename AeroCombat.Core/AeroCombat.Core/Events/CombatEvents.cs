using System.Numerics;

namespace AeroCombat.Core.Events
{
    // 具体事件类型
    public class AircraftSpawnedEvent : CombatEvent
    {
        public int AircraftId { get; set; }
        public string AircraftType { get; set; }
        public Vector3 Position { get; set; }
    }
    
    public class AircraftDestroyedEvent : CombatEvent
    {
        public int AircraftId { get; set; }
        public int KillerId { get; set; }
        public string KillReason { get; set; }
    }
    
    public class WeaponFiredEvent : CombatEvent
    {
        public int ShooterId { get; set; }
        public int WeaponId { get; set; }
        public string WeaponType { get; set; }
        public Vector3 FirePosition { get; set; }
        public Vector3 TargetPosition { get; set; }
    }
    
    public class BuffAppliedEvent : CombatEvent
    {
        public int TargetId { get; set; }
        public string BuffType { get; set; }
        public float Duration { get; set; }
        public float Magnitude { get; set; }
    }
    
    public class StateChangedEvent : CombatEvent
    {
        public int AircraftId { get; set; }
        public string OldState { get; set; }
        public string NewState { get; set; }
    }
}
