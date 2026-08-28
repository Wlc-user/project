using System;
using UnityEngine;

namespace Aero.DroneSim
{
    /// <summary>
    /// Industrial System Analysis
    /// R&D Value + Supply Chain + TRL Assessment
    /// </summary>
    public class IndustrialAnalysis
    {
        // ============ TRL 评估 ============
        public struct TrlAssessment
        {
            public string technology;
            public int currentTrl;      // 1-9
            public int targetTrl;       // 1-9
            public float maturity;      // 0-1
            public string gap;
            public string investment;   // 万元
        }
        
        // ============ 供应链评估 ============
        public struct SupplyChainItem
        {
            public string component;
            public float domesticMaturity;   // 0-1 国产成熟度
            public float costPercent;        // 占总成本比例
            public string risk;              // 风险等级
            public string alternative;       // 替代方案
        }
        
        /// <summary>
        /// TRL 评估
        /// </summary>
        public void AssessTRL()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Technology Readiness Level (TRL) Assessment");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            var technologies = new TrlAssessment[]
            {
                new TrlAssessment { technology = "多旋翼飞控", currentTrl = 9, targetTrl = 9, maturity = 1.0f, gap = "无", investment = "0" },
                new TrlAssessment { technology = "VTOL过渡飞控", currentTrl = 4, targetTrl = 9, maturity = 0.44f, gap = "过渡态控制律", investment = "500" },
                new TrlAssessment { technology = "高升阻比机翼", currentTrl = 6, targetTrl = 8, maturity = 0.75f, gap = "优化设计", investment = "300" },
                new TrlAssessment { technology = "轻量化复材", currentTrl = 5, targetTrl = 8, maturity = 0.63f, gap = "工艺成熟度", investment = "400" },
                new TrlAssessment { technology = "高密度电池", currentTrl = 6, targetTrl = 8, maturity = 0.75f, gap = "能量密度提升", investment = "200" },
                new TrlAssessment { technology = "适航认证", currentTrl = 2, targetTrl = 7, maturity = 0.29f, gap = "标准体系建设", investment = "1000" }
            };
            
            Console.WriteLine("Technology          TRL   Target  Maturity  Gap              Investment");
            Console.WriteLine("------------------  ----  ------  --------  ---------------  ----------");
            foreach (var tech in technologies)
            {
                Console.WriteLine(
                    tech.technology.PadRight(17) + "  " +
                    tech.currentTrl.ToString().PadLeft(3) + "  " +
                    tech.targetTrl.ToString().PadLeft(5) + "  " +
                    (tech.maturity * 100).ToString("F0").PadLeft(5) + "%  " +
                    tech.gap.PadRight(14) + "  " +
                    tech.investment.PadLeft(7) + "万");
            }
            Console.WriteLine();
        }
        
        /// <summary>
        /// 供应链评估
        /// </summary>
        public void AssessSupplyChain()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Supply Chain Assessment - VTOL Fixed Wing");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            var components = new SupplyChainItem[]
            {
                new SupplyChainItem { component = "无刷电机", domesticMaturity = 0.95f, costPercent = 15f, risk = "低", alternative = "国产替代充分" },
                new SupplyChainItem { component = "锂电池", domesticMaturity = 0.85f, costPercent = 20f, risk = "低", alternative = "宁德/比亚迪" },
                new SupplyChainItem { component = "飞控芯片", domesticMaturity = 0.7f, costPercent = 10f, risk = "中", alternative = "国产MCU可替代" },
                new SupplyChainItem { component = "碳纤维机翼", domesticMaturity = 0.5f, costPercent = 25f, risk = "高", alternative = "需工艺突破" },
                new SupplyChainItem { component = "舵机系统", domesticMaturity = 0.75f, costPercent = 8f, risk = "中", alternative = "国产成熟" },
                new SupplyChainItem { component = "航电系统", domesticMaturity = 0.6f, costPercent = 12f, risk = "中高", alternative = "部分进口" },
                new SupplyChainItem { component = "传感器", domesticMaturity = 0.8f, costPercent = 5f, risk = "低", alternative = "国产充足" },
                new SupplyChainItem { component = "适航服务", domesticMaturity = 0.2f, costPercent = 5f, risk = "极高", alternative = "需体系建设" }
            };
            
            Console.WriteLine("Component        Domestic  Cost%   Risk   Alternative");
            Console.WriteLine("---------------  --------  -----   ----   ------------");
            foreach (var item in components)
            {
                Console.WriteLine(
                    item.component.PadRight(14) + "  " +
                    (item.domesticMaturity * 100).ToString("F0").PadLeft(5) + "%  " +
                    item.costPercent.ToString("F0").PadLeft(4) + "%  " +
                    item.risk.PadRight(5) + "  " +
                    item.alternative);
            }
            Console.WriteLine();
        }
        
        /// <summary>
        /// 研发投入产出
        /// </summary>
        public void AnalyzeRoi()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  R&D Investment Analysis");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            // 投入
            float droneRndCost = 450f;   // 万元
            float vtolRndCost = 2600f;   // 万元
            
            // 产出
            float dronePrice = 1.5f;        // 万元/架
            float droneAnnualSales = 10000f;
            float droneMargin = 0.3f;
            
            float vtolPrice = 15f;          // 万元/架
            float vtolAnnualSales = 200f;
            float vtolMargin = 0.4f;
            
            // 计算
            float droneAnnualProfit = dronePrice * droneAnnualSales * droneMargin;
            float vtolAnnualProfit = vtolPrice * vtolAnnualSales * vtolMargin;
            
            Console.WriteLine("--- Multirotor ---");
            Console.WriteLine("  R&D Investment:    " + droneRndCost + " 万元");
            Console.WriteLine("  Annual Sales:      " + droneAnnualSales + " 架");
            Console.WriteLine("  Annual Revenue:    " + (dronePrice * droneAnnualSales).ToString("F0") + " 万元");
            Console.WriteLine("  Annual Profit:     " + droneAnnualProfit.ToString("F0") + " 万元");
            Console.WriteLine("  Payback Period:    " + (droneRndCost / droneAnnualProfit).ToString("F2") + " 年");
            Console.WriteLine();
            
            Console.WriteLine("--- VTOL Fixed Wing ---");
            Console.WriteLine("  R&D Investment:    " + vtolRndCost + " 万元");
            Console.WriteLine("  Annual Sales:      " + vtolAnnualSales + " 架");
            Console.WriteLine("  Annual Revenue:    " + (vtolPrice * vtolAnnualSales).ToString("F0") + " 万元");
            Console.WriteLine("  Annual Profit:     " + vtolAnnualProfit.ToString("F0") + " 万元");
            Console.WriteLine("  Payback Period:    " + (vtolRndCost / vtolAnnualProfit).ToString("F2") + " 年");
            Console.WriteLine();
            
            // 敏感度
            Console.WriteLine("--- Sensitivity: VTOL Sales vs Payback ---");
            Console.WriteLine("Sales(架)  Revenue(万)  Profit(万)  Payback(年)  5yrROI");
            Console.WriteLine("--------  -----------  ----------  -----------  ------");
            for (int sales = 50; sales <= 500; sales += 50)
            {
                float revenue = sales * vtolPrice;
                float profit = revenue * vtolMargin;
                float payback = vtolRndCost / profit;
                float roi5 = profit * 5f / vtolRndCost;
                Console.WriteLine(
                    sales.ToString().PadLeft(6) + "  " +
                    revenue.ToString("F0").PadLeft(9) + "  " +
                    profit.ToString("F0").PadLeft(8) + "  " +
                    payback.ToString("F1").PadLeft(9) + "  " +
                    roi5.ToString("F1").PadLeft(5) + "x");
            }
            Console.WriteLine();
        }
        
        /// <summary>
        /// 工业体系成熟度综合评估
        /// </summary>
        public void AssessIndustrialMaturity()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Industrial System Maturity - VTOL Fixed Wing");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            // 各环节成熟度
            Console.WriteLine("Capability Area        Maturity  Investment Needed  Priority");
            Console.WriteLine("---------------------  --------  ----------------  --------");
            
            string[] areas = { "气动设计", "结构设计", "飞控开发", "动力系统", "适航认证", "制造工艺", "试验验证" };
            float[] maturities = { 0.7f, 0.6f, 0.65f, 0.8f, 0.2f, 0.5f, 0.4f };
            float[] investments = { 500f, 400f, 500f, 300f, 1000f, 400f, 500f };
            string[] priorities = { "高", "高", "高", "中", "最高", "高", "中" };
            
            for (int i = 0; i < areas.Length; i++)
            {
                Console.WriteLine(
                    areas[i].PadRight(20) + "  " +
                    (maturities[i] * 100).ToString("F0").PadLeft(5) + "%  " +
                    investments[i].ToString().PadLeft(13) + "万  " +
                    priorities[i].PadLeft(7));
            }
            
            Console.WriteLine();
            float totalInvestment = 0f;
            foreach (float inv in investments) totalInvestment += inv;
            Console.WriteLine("  Total Industrial Investment: " + totalInvestment + " 万元");
            Console.WriteLine();
            
            // 总体结论
            Console.WriteLine("--- Overall Assessment ---");
            Console.WriteLine("  1. VTOL固定翼研发可行性: 技术可行，适航是最大瓶颈");
            Console.WriteLine("  2. 投资规模: 约" + totalInvestment + "万元（不含试制）");
            Console.WriteLine("  3. 建设周期: 3-5年（从概念到小批量）");
            Console.WriteLine("  4. 关键路径: 适航认证 > 飞控 > 气动 > 结构");
            Console.WriteLine("  5. 建议策略: 分阶段投入，先飞控后整机");
            Console.WriteLine();
        }
        
        /// <summary>
        /// 运行完整分析
        /// </summary>
        public void RunFullAnalysis()
        {
            AssessTRL();
            Console.WriteLine();
            AssessSupplyChain();
            Console.WriteLine();
            AnalyzeRoi();
            Console.WriteLine();
            AssessIndustrialMaturity();
        }
    }
}