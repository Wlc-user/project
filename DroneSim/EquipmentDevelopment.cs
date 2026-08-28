using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aero.DroneSim
{
    /// <summary>
    /// 装备研制全流程
    /// 装备选择 → 仿真尺度 → 具体场景
    /// </summary>
    
    // ============ 装备选择 ============
    public enum EquipmentCategory
    {
        ConsumerDrone,      // 消费级无人机
        IndustrialDrone,    // 工业级无人机
        LogisticsVtol,      // 物流VTOL
        MilitaryUav,        // 军用无人机
        PassengerEvtol      // 载人eVTOL
    }
    
    public class EquipmentSelector
    {
        public struct EquipmentOption
        {
            public EquipmentCategory category;
            public string name;
            public float mass;            // kg
            public float payload;         // kg
            public float range;           // km
            public float endurance;       // min
            public float cost;            // 万元
            public float developmentTime; // 月
            public float risk;            // 0-1
            public string targetMarket;
        }
        
        /// <summary>
        /// 根据需求选择装备类型
        /// </summary>
        public EquipmentOption SelectEquipment(float rangeNeed, float payloadNeed, float budget)
        {
            var options = GetAvailableEquipment();
            
            EquipmentOption bestMatch = default;
            float bestScore = float.MaxValue;
            
            foreach (var option in options)
            {
                // 打分：满足需求的加权
                float rangeScore = Mathf.Abs(option.range - rangeNeed) / rangeNeed;
                float payloadScore = Mathf.Abs(option.payload - payloadNeed) / Mathf.Max(payloadNeed, 0.1f);
                float costScore = option.cost / Mathf.Max(budget, 1f);
                float totalScore = rangeScore + payloadScore + costScore;
                
                if (totalScore < bestScore)
                {
                    bestScore = totalScore;
                    bestMatch = option;
                }
            }
            
            return bestMatch;
        }
        
        private EquipmentOption[] GetAvailableEquipment()
        {
            return new EquipmentOption[]
            {
                new EquipmentOption { category = EquipmentCategory.ConsumerDrone, name = "Mavic 3", mass = 0.895f, payload = 0.5f, range = 30f, endurance = 46f, cost = 1.5f, developmentTime = 12f, risk = 0.1f, targetMarket = "消费级" },
                new EquipmentOption { category = EquipmentCategory.IndustrialDrone, name = "M300 RTK", mass = 6.3f, payload = 2.7f, range = 15f, endurance = 55f, cost = 15f, developmentTime = 24f, risk = 0.3f, targetMarket = "工业巡检" },
                new EquipmentOption { category = EquipmentCategory.LogisticsVtol, name = "物流VTOL", mass = 25f, payload = 10f, range = 200f, endurance = 180f, cost = 50f, developmentTime = 36f, risk = 0.5f, targetMarket = "物流配送" },
                new EquipmentOption { category = EquipmentCategory.MilitaryUav, name = "侦察UAV", mass = 50f, payload = 15f, range = 500f, endurance = 600f, cost = 200f, developmentTime = 48f, risk = 0.7f, targetMarket = "军用" },
                new EquipmentOption { category = EquipmentCategory.PassengerEvtol, name = "载人eVTOL", mass = 1000f, payload = 400f, range = 100f, endurance = 30f, cost = 2000f, developmentTime = 60f, risk = 0.9f, targetMarket = "城市空中交通" }
            };
        }
        
        public void PrintEquipmentComparison()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Equipment Selection Guide");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            Console.WriteLine("Type             Mass(kg)  Payload(kg)  Range(km)  Endur(min)  Cost(万)  Time(月)  Risk");
            Console.WriteLine("---------------  --------  -----------  ---------  ----------  --------  --------  ----");
            
            foreach (var equip in GetAvailableEquipment())
            {
                Console.WriteLine(
                    equip.name.PadRight(14) + "  " +
                    equip.mass.ToString("F1").PadLeft(6) + "  " +
                    equip.payload.ToString("F1").PadLeft(8) + "  " +
                    equip.range.ToString("F0").PadLeft(7) + "  " +
                    equip.endurance.ToString("F0").PadLeft(7) + "  " +
                    equip.cost.ToString("F0").PadLeft(6) + "  " +
                    equip.developmentTime.ToString("F0").PadLeft(6) + "  " +
                    equip.risk.ToString("F1").PadLeft(5));
            }
            Console.WriteLine();
        }
    }
    
    // ============ 仿真尺度 ============
    public enum SimulationScale
    {
        Component,      // 部件级（单个电机）
        Subsystem,      // 子系统级（动力系统）
        System,         // 系统级（整机）
        Mission,        // 任务级（航线规划）
        Fleet           // 编队级（多机协同）
    }
    
    public class SimulationScaleManager
    {
        public struct ScaleInfo
        {
            public SimulationScale scale;
            public string description;
            public float fidelity;       // 保真度 0-1
            public float computationalCost; // 计算成本
            public string typicalTool;
            public string output;
        }
        
        public void PrintScaleGuide()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Simulation Scale Guide");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            var scales = new ScaleInfo[]
            {
                new ScaleInfo { scale = SimulationScale.Component, description = "单个电机/螺旋桨", fidelity = 0.95f, computationalCost = 1f, typicalTool = "CFD/有限元", output = "推力曲线/效率图" },
                new ScaleInfo { scale = SimulationScale.Subsystem, description = "动力系统/飞控", fidelity = 0.85f, computationalCost = 10f, typicalTool = "Simulink/你的C#", output = "响应特性/功耗" },
                new ScaleInfo { scale = SimulationScale.System, description = "整机飞行", fidelity = 0.7f, computationalCost = 100f, typicalTool = "6DOF仿真", output = "飞行包线/操控性" },
                new ScaleInfo { scale = SimulationScale.Mission, description = "航线规划", fidelity = 0.5f, computationalCost = 1000f, typicalTool = "任务规划", output = "航程/时间/能耗" },
                new ScaleInfo { scale = SimulationScale.Fleet, description = "多机编队", fidelity = 0.3f, computationalCost = 10000f, typicalTool = "分布式仿真", output = "协同效率/冲突" }
            };
            
            Console.WriteLine("Scale        Description         Fidelity  Cost      Tool           Output");
            Console.WriteLine("-----------  ------------------  --------  --------  -------------  ----------------");
            
            foreach (var s in scales)
            {
                Console.WriteLine(
                    s.scale.ToString().PadRight(10) + "  " +
                    s.description.PadRight(16) + "  " +
                    (s.fidelity * 100).ToString("F0").PadLeft(5) + "%  " +
                    s.computationalCost.ToString("F0").PadLeft(6) + "x  " +
                    s.typicalTool.PadRight(12) + "  " +
                    s.output);
            }
            Console.WriteLine();
            Console.WriteLine("  Your C# project currently operates at: Subsystem + System level");
            Console.WriteLine();
        }
    }
    
    // ============ 具体场景 ============
    public enum MissionScenario
    {
        SurveyMapping,      // 测绘
        PowerLineInspection, // 电力巡检
        LogisticsDelivery,   // 物流配送
        SearchAndRescue,     // 搜救
        AgriculturalSpray,   // 农业植保
        UrbanMonitoring      // 城市监控
    }
    
    public class ScenarioSimulator
    {
        public void SimulateScenario(MissionScenario scenario)
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Mission Scenario Simulation");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            switch (scenario)
            {
                case MissionScenario.SurveyMapping:
                    Console.WriteLine("  场景: 测绘任务");
                    Console.WriteLine("  面积: 5km²");
                    Console.WriteLine("  航线: 蛇形扫描，间距50m");
                    Console.WriteLine("  高度: 100m");
                    Console.WriteLine("  速度: 10m/s");
                    Console.WriteLine("  飞行时间: " + (5000000f / (50f * 10f) / 60f).ToString("F0") + " min");
                    Console.WriteLine("  照片数: " + (5000000f / (50f * 50f)).ToString("F0") + " 张");
                    Console.WriteLine("  电池更换: 2次");
                    break;
                    
                case MissionScenario.PowerLineInspection:
                    Console.WriteLine("  场景: 电力巡检");
                    Console.WriteLine("  线路长度: 20km");
                    Console.WriteLine("  飞行高度: 30m（距导线）");
                    Console.WriteLine("  速度: 5m/s");
                    Console.WriteLine("  飞行时间: " + (20000f / 5f / 60f).ToString("F0") + " min");
                    Console.WriteLine("  风险: 强电磁干扰");
                    Console.WriteLine("  需要: 防磁罗盘");
                    break;
                    
                case MissionScenario.LogisticsDelivery:
                    Console.WriteLine("  场景: 物流配送");
                    Console.WriteLine("  配送距离: 15km");
                    Console.WriteLine("  货物: 2kg");
                    Console.WriteLine("  速度: 15m/s");
                    Console.WriteLine("  飞行时间: " + (15000f / 15f / 60f).ToString("F0") + " min");
                    Console.WriteLine("  需要: VTOL固定翼（多旋翼续航不够）");
                    break;
                    
                case MissionScenario.SearchAndRescue:
                    Console.WriteLine("  场景: 搜救");
                    Console.WriteLine("  搜索面积: 10km²");
                    Console.WriteLine("  飞行高度: 200m");
                    Console.WriteLine("  传感器: 热成像+变焦相机");
                    Console.WriteLine("  需要: 高续航（>1小时）");
                    Console.WriteLine("  推荐: 工业级无人机或VTOL");
                    break;
            }
            Console.WriteLine();
        }
        
        public void PrintScenarioMatrix()
        {
            Console.WriteLine("Scenario          Range    Endurance  Payload   Best Equipment");
            Console.WriteLine("----------------  -------  ---------  --------  --------------");
            
            string[] scenarios = { "测绘", "电力巡检", "物流配送", "搜救", "农业植保", "城市监控" };
            float[] ranges = { 10f, 20f, 15f, 30f, 5f, 8f };
            float[] endurances = { 30f, 40f, 20f, 60f, 15f, 25f };
            float[] payloads = { 1f, 1f, 5f, 2f, 10f, 0.5f };
            string[] equipments = { "M300 RTK", "M300 RTK", "物流VTOL", "VTOL固定翼", "T40", "Mavic 3" };
            
            for (int i = 0; i < scenarios.Length; i++)
            {
                Console.WriteLine(
                    scenarios[i].PadRight(15) + "  " +
                    ranges[i].ToString().PadLeft(5) + "km  " +
                    endurances[i].ToString().PadLeft(6) + "min  " +
                    payloads[i].ToString().PadLeft(5) + "kg  " +
                    equipments[i].PadLeft(14));
            }
            Console.WriteLine();
        }
    }
}