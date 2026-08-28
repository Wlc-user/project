using System;
using System.Collections.Generic;
using UnityEngine;

namespace DroneSim.Simulation
{
    /// <summary>
    /// 仿真场景定义
    /// </summary>
    public struct SimulationScenario
    {
        public string scenarioId;
        public string name;
        public string description;
        public Vector3 startPosition;
        public Vector3 endPosition;
        public int waypoints;
        public float windSpeed;
        public float visibility;
        public float batteryLevel;
        public string missionType;
    }
    
    /// <summary>
    /// 仿真场景管理器
    /// 支持：场景选择、批量运行、结果归纳对比
    /// </summary>
    public class ScenarioManager
    {
        private List<SimulationScenario> scenarios = new();
        private List<SimulationResult> results = new();
        
        public ScenarioManager()
        {
            LoadDefaultScenarios();
        }
        
        /// <summary>
        /// 加载默认场景库
        /// </summary>
        private void LoadDefaultScenarios()
        {
            scenarios.Add(new SimulationScenario
            {
                scenarioId = "SURVEY-001",
                name = "测绘任务",
                description = "标准测绘航线，5km²覆盖",
                startPosition = new Vector3(0f, 50f, 0f),
                endPosition = new Vector3(800f, 100f, 800f),
                waypoints = 5,
                windSpeed = 3f,
                visibility = 8000f,
                batteryLevel = 100f,
                missionType = "Survey"
            });
            
            scenarios.Add(new SimulationScenario
            {
                scenarioId = "INSPECT-001",
                name = "电力巡检",
                description = "沿输电线路巡检",
                startPosition = new Vector3(0f, 30f, 0f),
                endPosition = new Vector3(2000f, 60f, 200f),
                waypoints = 8,
                windSpeed = 5f,
                visibility = 5000f,
                batteryLevel = 90f,
                missionType = "Inspection"
            });
            
            scenarios.Add(new SimulationScenario
            {
                scenarioId = "DELIVER-001",
                name = "物流配送",
                description = "城市短途配送",
                startPosition = new Vector3(0f, 80f, 0f),
                endPosition = new Vector3(1500f, 120f, 1500f),
                waypoints = 3,
                windSpeed = 8f,
                visibility = 3000f,
                batteryLevel = 80f,
                missionType = "Delivery"
            });
            
            scenarios.Add(new SimulationScenario
            {
                scenarioId = "RESCUE-001",
                name = "搜救任务",
                description = "山地搜救，复杂地形",
                startPosition = new Vector3(0f, 100f, 0f),
                endPosition = new Vector3(1000f, 150f, 500f),
                waypoints = 10,
                windSpeed = 10f,
                visibility = 2000f,
                batteryLevel = 70f,
                missionType = "Rescue"
            });
        }
        
        /// <summary>
        /// 显示所有可用场景
        /// </summary>
        public void DisplayScenarios()
        {
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine("  可用仿真场景");
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine();
            Console.WriteLine("  ID           Name        Wind     Vis      Waypoints  Type");
            Console.WriteLine("  -----------  ----------  -------  -------  ---------  ---------");
            
            foreach (var s in scenarios)
            {
                Console.WriteLine("  " + s.scenarioId.PadRight(11) + "  " +
                    s.name.PadRight(9) + "  " +
                    s.windSpeed.ToString("F0").PadLeft(5) + "m/s  " +
                    (s.visibility/1000f).ToString("F1").PadLeft(5) + "km  " +
                    s.waypoints.ToString().PadLeft(7) + "  " +
                    s.missionType.PadRight(8));
            }
            Console.WriteLine();
        }
        
        /// <summary>
        /// 选择场景
        /// </summary>
        public SimulationScenario SelectScenario(int index)
        {
            if (index >= 0 && index < scenarios.Count)
                return scenarios[index];
            return scenarios[0];
        }
        
        /// <summary>
        /// 批量运行所有场景
        /// </summary>
        public void RunAllScenarios()
        {
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine("  批量仿真运行");
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine();
            
            results.Clear();
            
            foreach (var scenario in scenarios)
            {
                Console.WriteLine("  运行: " + scenario.scenarioId + " (" + scenario.name + ")...");
                
                var executor = new MissionExecutor();
                executor.PlanMission(scenario.startPosition, scenario.endPosition, scenario.waypoints);
                var report = executor.ExecuteMission(60f);
                
                results.Add(new SimulationResult
                {
                    scenarioId = scenario.scenarioId,
                    scenarioName = scenario.name,
                    missionType = scenario.missionType,
                    windSpeed = scenario.windSpeed,
                    completed = report.missionComplete,
                    duration = report.duration,
                    efficiency = report.plannedLength / Mathf.Max(report.routeLength, 1f) * 100f,
                    waypointsReached = report.waypointsReached,
                    waypointsTotal = report.waypointsTotal
                });
                
                Console.WriteLine("    结果: " + (report.missionComplete ? "成功" : "未完成") +
                    " | 效率: " + (report.plannedLength / Mathf.Max(report.routeLength, 1f) * 100).ToString("F0") + "%");
                Console.WriteLine();
            }
            
            PrintBatchSummary();
        }
        
        /// <summary>
        /// 打印批次结果汇总
        /// </summary>
        private void PrintBatchSummary()
        {
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine("  批次仿真汇总报告");
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine();
            
            Console.WriteLine("  Scenario      Wind     Result   Efficiency  Waypoints  Time");
            Console.WriteLine("  ------------  -------  -------  ----------  ---------  -----");
            
            int successCount = 0;
            foreach (var r in results)
            {
                string status = r.completed ? "[OK]" : "[FAIL]";
                if (r.completed) successCount++;
                
                Console.WriteLine("  " + r.scenarioName.PadRight(12) + "  " +
                    r.windSpeed.ToString("F0").PadLeft(5) + "m/s  " +
                    status.PadRight(6) + "  " +
                    r.efficiency.ToString("F0").PadLeft(6) + "%  " +
                    r.waypointsReached.ToString().PadLeft(6) + "/" + r.waypointsTotal.ToString().PadLeft(3) + "  " +
                    r.duration.ToString("F0").PadLeft(4) + "s");
            }
            
            Console.WriteLine();
            Console.WriteLine("  Summary: " + successCount + "/" + results.Count + " scenarios completed");
            Console.WriteLine();
            
            // 归纳分析
            Console.WriteLine("  归纳分析:");
            Console.WriteLine("  ─────────────────────────────────────────────");
            
            // 按任务类型归纳
            var byType = new Dictionary<string, List<float>>();
            foreach (var r in results)
            {
                if (!byType.ContainsKey(r.missionType))
                    byType[r.missionType] = new List<float>();
                byType[r.missionType].Add(r.efficiency);
            }
            
            foreach (var group in byType)
            {
                float avg = 0f;
                foreach (float eff in group.Value) avg += eff;
                avg /= group.Value.Count;
                Console.WriteLine("  " + group.Key + ": 平均效率 " + avg.ToString("F0") + "%");
            }
            
            Console.WriteLine();
            
            // 风影响分析
            Console.WriteLine("  风影响分析:");
            var lightWind = results.FindAll(r => r.windSpeed <= 5f);
            var strongWind = results.FindAll(r => r.windSpeed > 5f);
            
            if (lightWind.Count > 0 && strongWind.Count > 0)
            {
                float lightAvg = 0f, strongAvg = 0f;
                foreach (var r in lightWind) lightAvg += r.efficiency;
                foreach (var r in strongWind) strongAvg += r.efficiency;
                lightAvg /= lightWind.Count;
                strongAvg /= strongWind.Count;
                
                Console.WriteLine("  轻风(<=5m/s): 效率 " + lightAvg.ToString("F0") + "%");
                Console.WriteLine("  强风(>5m/s):  效率 " + strongAvg.ToString("F0") + "%");
                Console.WriteLine("  风影响: 效率下降 " + (lightAvg - strongAvg).ToString("F0") + "%");
            }
            
            Console.WriteLine("══════════════════════════════════════════════════════════════");
        }
    }
    
    /// <summary>
    /// 仿真结果记录
    /// </summary>
    public struct SimulationResult
    {
        public string scenarioId;
        public string scenarioName;
        public string missionType;
        public float windSpeed;
        public bool completed;
        public float duration;
        public float efficiency;
        public int waypointsReached;
        public int waypointsTotal;
    }
}