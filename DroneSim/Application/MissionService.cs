using System;
using System.Collections.Generic;
using UnityEngine;
using DroneSim.Domain.Mission;
using DroneSim.Domain.Environment;

namespace DroneSim.Application
{
    /// <summary>
    /// 任务服务（应用层）
    /// 编排领域对象完成用例
    /// </summary>
    public class MissionService
    {
        private FlightEnvironment environment;
        
        public MissionService()
        {
            environment = new FlightEnvironment();
        }
        
        /// <summary>
        /// 创建测绘任务
        /// </summary>
        public Mission CreateSurveyMission(Vector3 center, float size)
        {
            var mission = new Mission("Survey-" + DateTime.Now.ToString("HHmmss"));
            
            mission.AddWaypoint(center + new Vector3(-size, 50f, -size), 50f);
            mission.AddWaypoint(center + new Vector3(size, 50f, -size), 50f);
            mission.AddWaypoint(center + new Vector3(size, 50f, size), 50f);
            mission.AddWaypoint(center + new Vector3(-size, 50f, size), 50f);
            mission.AddWaypoint(center + new Vector3(-size, 50f, -size), 50f);  // 回到起点
            
            return mission;
        }
        
        /// <summary>
        /// 创建巡检任务
        /// </summary>
        public Mission CreateInspectionMission(Vector3 start, Vector3 end)
        {
            var mission = new Mission("Inspection-" + DateTime.Now.ToString("HHmmss"));
            
            int steps = 8;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector3 point = Vector3.Lerp(start, end, t);
                mission.AddWaypoint(point, Mathf.Max(point.y, 30f));
            }
            
            return mission;
        }
        
        /// <summary>
        /// 执行任务
        /// </summary>
        public MissionExecutionResult ExecuteMission(Mission mission)
        {
            mission.Start();
            
            var result = new MissionExecutionResult
            {
                MissionId = mission.MissionId,
                MissionName = mission.MissionName,
                WaypointCount = mission.Waypoints.Count
            };
            
            // 模拟执行
            for (int i = 1; i < mission.Waypoints.Count; i++)
            {
                var from = mission.Waypoints[i - 1];
                var to = mission.Waypoints[i];
                float distance = Vector3.Distance(from.Position, to.Position);
                result.TotalDistance += distance;
            }
            
            mission.Complete();
            result.Success = mission.Status == MissionStatus.Completed;
            
            return result;
        }
    }
    
    /// <summary>
    /// 任务执行结果
    /// </summary>
    public class MissionExecutionResult
    {
        public string MissionId;
        public string MissionName;
        public int WaypointCount;
        public float TotalDistance;
        public bool Success;
        
        public void Print()
        {
            Console.WriteLine("══════════════════════════════════════");
            Console.WriteLine("  Mission: " + MissionName);
            Console.WriteLine("  ID: " + MissionId);
            Console.WriteLine("  Waypoints: " + WaypointCount);
            Console.WriteLine("  Distance: " + TotalDistance.ToString("F0") + "m");
            Console.WriteLine("  Result: " + (Success ? "SUCCESS" : "FAILED"));
            Console.WriteLine("══════════════════════════════════════");
        }
    }
}