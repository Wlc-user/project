using System;
using System.Collections.Generic;
using UnityEngine;

namespace DroneSim.Domain.Mission
{
    /// <summary>
    /// 任务聚合根（Aggregate Root）
    /// 管理航点、航线、执行状态
    /// </summary>
    public class Mission
    {
        public string MissionId { get; private set; }
        public string MissionName { get; private set; }
        public MissionStatus Status { get; private set; }
        
        private List<Waypoint> waypoints = new();
        public IReadOnlyList<Waypoint> Waypoints => waypoints;
        
        public Mission(string name)
        {
            MissionId = Guid.NewGuid().ToString("N").Substring(0, 8);
            MissionName = name;
            Status = MissionStatus.Planned;
        }
        
        public void AddWaypoint(Vector3 position, float altitude)
        {
            waypoints.Add(new Waypoint(position, altitude));
        }
        
        public void Start()
        {
            if (waypoints.Count < 2) throw new InvalidOperationException("Need at least 2 waypoints");
            Status = MissionStatus.InProgress;
        }
        
        public void Complete()
        {
            Status = MissionStatus.Completed;
        }
        
        public void Fail(string reason)
        {
            Status = MissionStatus.Failed;
        }
    }
    
    public enum MissionStatus
    {
        Planned,
        InProgress,
        Completed,
        Failed,
        Aborted
    }
    
    /// <summary>
    /// 航点实体
    /// </summary>
    public class Waypoint
    {
        public Vector3 Position { get; }
        public float RequiredAltitude { get; }
        
        public Waypoint(Vector3 position, float altitude)
        {
            Position = position;
            RequiredAltitude = altitude;
        }
    }
}