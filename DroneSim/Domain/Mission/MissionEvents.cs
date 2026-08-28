using System;

namespace DroneSim.Domain.Mission
{
    /// <summary>
    /// 领域事件
    /// </summary>
    public class MissionStartedEvent
    {
        public string MissionId { get; }
        public string MissionName { get; }
        public DateTime Timestamp { get; }
        
        public MissionStartedEvent(string id, string name)
        {
            MissionId = id;
            MissionName = name;
            Timestamp = DateTime.Now;
        }
    }
    
    public class WaypointReachedEvent
    {
        public string MissionId { get; }
        public int WaypointIndex { get; }
        public int TotalWaypoints { get; }
        
        public WaypointReachedEvent(string missionId, int index, int total)
        {
            MissionId = missionId;
            WaypointIndex = index;
            TotalWaypoints = total;
        }
    }
    
    public class MissionCompletedEvent
    {
        public string MissionId { get; }
        public float Duration { get; }
        public float Distance { get; }
        
        public MissionCompletedEvent(string id, float duration, float distance)
        {
            MissionId = id;
            Duration = duration;
            Distance = distance;
        }
    }
}