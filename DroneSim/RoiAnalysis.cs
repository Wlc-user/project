using System;
using UnityEngine;

namespace Aero.DroneSim
{
    /// <summary>
    /// Technical-Economic Analysis (ROI)
    /// Quantify R&D value based on simulation results
    /// </summary>
    public class RoiAnalysis
    {
        // ============ R&D Costs (万元) ============
        public struct DevelopmentCost
        {
            public float aerodynamicDesign;    // 气动设计
            public float flightControl;        // 飞控开发
            public float structure;            // 结构设计
            public float propulsion;           // 动力系统
            public float certification;        // 适航认证
            public float tooling;              // 工装模具
            
            public float Total => aerodynamicDesign + flightControl + structure + 
                                   propulsion + certification + tooling;
        }
        
        // ============ Market Value ============
        public struct MarketValue
        {
            public float unitPrice;           // 单机价格（万元）
            public float annualSales;          // 年销量（架）
            public float grossMargin;          // 毛利率
            public float lifecycle;            // 产品周期（年）
            
            public float AnnualRevenue => unitPrice * annualSales;
            public float AnnualProfit => AnnualRevenue * grossMargin;
        }
        
        /// <summary>
        /// 计算多旋翼 vs VTOL固定翼的ROI
        /// </summary>
        public void CompareROI()
        {
            // 多旋翼投入
            var droneCost = new DevelopmentCost
            {
                aerodynamicDesign = 50f,
                flightControl = 100f,
                structure = 50f,
                propulsion = 100f,
                certification = 50f,
                tooling = 100f
            };  // 总计 ~450万
            
            // VTOL固定翼投入
            var vtolCost = new DevelopmentCost
            {
                aerodynamicDesign = 500f,
                flightControl = 300f,
                structure = 200f,
                propulsion = 300f,
                certification = 1000f,
                tooling = 300f
            };  // 总计 ~2600万
            
            // 市场价值
            var droneMarket = new MarketValue
            {
                unitPrice = 1.5f,     // 1.5万元/架
                annualSales = 10000f, // 年销1万架
                grossMargin = 0.3f,
                lifecycle = 3f
            };
            
            var vtolMarket = new MarketValue
            {
                unitPrice = 15f,      // 15万元/架
                annualSales = 200f,   // 年销200架
                grossMargin = 0.4f,
                lifecycle = 5f
            };
            
            Console.WriteLine("==============================================================");
            Console.WriteLine("  R&D Investment Analysis: Multirotor vs VTOL Fixed Wing");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            // 多旋翼
            float droneRoi = CalculateROI(droneCost, droneMarket);
            Console.WriteLine("--- Multirotor ---");
            Console.WriteLine("  R&D Cost:     " + droneCost.Total + " 万元");
            Console.WriteLine("  Annual Revenue: " + droneMarket.AnnualRevenue + " 万元");
            Console.WriteLine("  Annual Profit:  " + droneMarket.AnnualProfit + " 万元");
            Console.WriteLine("  Payback Period: " + (droneCost.Total / droneMarket.AnnualProfit).ToString("F1") + " 年");
            Console.WriteLine("  3-Year ROI:     " + droneRoi.ToString("F1") + "x");
            Console.WriteLine();
            
            // VTOL固定翼
            float vtolRoi = CalculateROI(vtolCost, vtolMarket);
            Console.WriteLine("--- VTOL Fixed Wing ---");
            Console.WriteLine("  R&D Cost:     " + vtolCost.Total + " 万元");
            Console.WriteLine("  Annual Revenue: " + vtolMarket.AnnualRevenue + " 万元");
            Console.WriteLine("  Annual Profit:  " + vtolMarket.AnnualProfit + " 万元");
            Console.WriteLine("  Payback Period: " + (vtolCost.Total / vtolMarket.AnnualProfit).ToString("F1") + " 年");
            Console.WriteLine("  5-Year ROI:     " + vtolRoi.ToString("F1") + "x");
            Console.WriteLine();
            
            // 性能对标（来自仿真）
            Console.WriteLine("--- Performance Foundation (from simulation) ---");
            Console.WriteLine("  Multirotor:  57min endurance, 30km range");
            Console.WriteLine("  VTOL:       294min endurance, 352km range");
            Console.WriteLine("  Endurance improvement: 5.1x");
            Console.WriteLine("  Range improvement:     11.7x");
            Console.WriteLine();
            
            // 决策建议
            Console.WriteLine("--- Decision Guidance ---");
            if (vtolRoi > droneRoi)
                Console.WriteLine("  Recommendation: VTOL has better long-term ROI");
            else
                Console.WriteLine("  Recommendation: Multirotor has faster payback");
            Console.WriteLine();
        }
        
        private float CalculateROI(DevelopmentCost cost, MarketValue market)
        {
            float totalProfit = market.AnnualProfit * market.lifecycle;
            return totalProfit / cost.Total;
        }
        
        /// <summary>
        /// 敏感度分析：销量的影响
        /// </summary>
        public void SensitivityAnalysis()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Sensitivity Analysis: Sales Volume Impact on ROI");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            Console.WriteLine("Annual VTOL Sales  R&D Cost     Payback   5yr ROI");
            Console.WriteLine("-----------------  ----------   -------   -------");
            
            var vtolCost = 2600f;  // 万元
            for (int sales = 50; sales <= 500; sales += 50)
            {
                float revenue = sales * 15f;
                float profit = revenue * 0.4f;
                float payback = vtolCost / profit;
                float roi = profit * 5f / vtolCost;
                
                Console.WriteLine(
                    sales.ToString().PadLeft(12) + "  " +
                    vtolCost.ToString().PadLeft(8) + "  " +
                    payback.ToString("F1").PadLeft(6) + "  " +
                    roi.ToString("F1").PadLeft(6) + "x");
            }
            Console.WriteLine();
        }
    }
}