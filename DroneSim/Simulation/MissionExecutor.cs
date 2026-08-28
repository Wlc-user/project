using System;
using System.Collections.Generic;
using UnityEngine;
using DroneSim.Equipment;

namespace DroneSim.Simulation
{
    public class MissionExecutor
    {
        private DroneModel drone;
        private TerrainModel terrain;
        private List<Vector3> plannedRoute;
        private List<Vector3> actualRoute;
        
        public bool MissionComplete { get; private set; }
        public float MissionProgress { get; private set; }
        public float MaxDeviation { get; private set; }
        public float AvgDeviation { get; private set; }
        public int WaypointsReached { get; private set; }
        
        public MissionExecutor()
        {
            drone = new DroneModel();
            terrain = new TerrainModel();
            actualRoute = new List<Vector3>();
        }
        
        public void PlanMission(Vector3 start, Vector3 end, int waypoints)
        {
            plannedRoute = new List<Vector3>();
            for (int i = 0; i <= waypoints; i++)
            {
                float t = i / (float)waypoints;
                Vector3 wp = new Vector3(
                    Mathf.Lerp(start.x, end.x, t),
                    Mathf.Lerp(start.y, end.y, t),
                    Mathf.Lerp(start.z, end.z, t));
                wp.y = Mathf.Max(wp.y, terrain.GetSafeAltitude(wp.x, wp.z, 30f));
                plannedRoute.Add(wp);
            }
            
            drone.Initialize();
            drone.Position = start;
            actualRoute.Clear();
            MissionComplete = false;
            MaxDeviation = 0f;
            AvgDeviation = 0f;
            WaypointsReached = 0;
        }
        
        public MissionReport ExecuteMission(float maxDuration = 120f)
        {
            float dt = 0.05f;
            int currentWaypoint = 1;
            float time = 0f;
            float totalDeviation = 0f;
            int deviationSamples = 0;
            
            Console.WriteLine("  Mission started!");
            
            while (time < maxDuration && !MissionComplete)
            {
                Vector3 target = plannedRoute[currentWaypoint];
                Vector3 current = drone.Position;
                
                // 直接移动（简化快速仿真）
                Vector3 dir = target - current;
                float step = Math.Min(15f * dt, dir.magnitude);
                drone.Position = current + dir.normalized * step;
                actualRoute.Add(drone.Position);
                
                // 计算到下一个航点的距离
                float distToWaypoint = Vector3.Distance(current, target);
                
                // 计算到计划航线的垂直偏差（简化：当前点到目标航点的距离）
                totalDeviation += distToWaypoint;
                deviationSamples++;
                MaxDeviation = Mathf.Max(MaxDeviation, distToWaypoint);
                
                if (distToWaypoint < 5f)
                {
                    WaypointsReached = currentWaypoint;
                    currentWaypoint++;
                    
                    if (currentWaypoint >= plannedRoute.Count)
                    {
                        MissionComplete = true;
                    }
                }
                
                time += dt;
                MissionProgress = (float)currentWaypoint / plannedRoute.Count;
            }
            
            AvgDeviation = totalDeviation / Mathf.Max(deviationSamples, 1);
            
            return new MissionReport
            {
                missionComplete = MissionComplete,
                duration = time,
                waypointsTotal = plannedRoute.Count - 1,
                waypointsReached = WaypointsReached,
                maxDeviation = MaxDeviation,
                avgDeviation = AvgDeviation,
                routeLength = CalculateRouteLength(actualRoute),
                plannedLength = CalculateRouteLength(plannedRoute)
            };
        }
        
        private float CalculateRouteLength(List<Vector3> route)
        {
            float length = 0f;
            for (int i = 1; i < route.Count; i++)
                length += Vector3.Distance(route[i-1], route[i]);
            return length;
        }
        
        public void PrintDeviationReport(MissionReport report)
        {
            Console.WriteLine();
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine("  航线任务执行报告");
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine();
            Console.WriteLine("  Status: " + (report.missionComplete ? "[SUCCESS] Completed" : "[FAILED] Not completed"));
            Console.WriteLine("  Time:   " + report.duration.ToString("F1") + "s");
            Console.WriteLine("  Progress: " + report.waypointsReached + "/" + report.waypointsTotal + " waypoints");
            Console.WriteLine();
            Console.WriteLine("  Distance:");
            Console.WriteLine("    Planned: " + report.plannedLength.ToString("F0") + "m");
            Console.WriteLine("    Actual:  " + report.routeLength.ToString("F0") + "m");
            Console.WriteLine("    Efficiency: " + (report.plannedLength / Mathf.Max(report.routeLength, 1f) * 100).ToString("F0") + "%");
            Console.WriteLine();
            Console.WriteLine("  Deviation:");
            Console.WriteLine("    Max: " + report.maxDeviation.ToString("F1") + "m (to next waypoint)");
            Console.WriteLine("    Avg: " + report.avgDeviation.ToString("F1") + "m");
            Console.WriteLine();
            
            if (report.missionComplete)
            {
                Console.WriteLine("  [OK] Mission completed successfully");
                Console.WriteLine("  [OK] Path efficiency: " + (report.plannedLength / Mathf.Max(report.routeLength, 1f) * 100).ToString("F0") + "%");
            }
            else
            {
                Console.WriteLine("  [WARN] Mission not completed in time");
                Console.WriteLine("  [WARN] Suggest: increase speed or extend duration");
            }
            Console.WriteLine("══════════════════════════════════════════════════════════════");
        }
    }
    
    public struct MissionReport
    {
        public bool missionComplete;
        public float duration;
        public int waypointsTotal;
        public int waypointsReached;
        public float maxDeviation;
        public float avgDeviation;
        public float routeLength;
        public float plannedLength;
    }
}