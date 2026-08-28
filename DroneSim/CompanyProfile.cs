using System;
using UnityEngine;

namespace Aero.DroneSim
{
    /// <summary>
    /// 公司实际资产配置
    /// </summary>
    public class CompanyProfile
    {
        // ============ 财务资产 ============
        public float AvailableCapital = 1000f;    // 可用资金（万元）
        public float AnnualRndBudget = 500f;       // 年度研发预算（万元）
        public float DebtRatio = 0.3f;             // 负债率
        
        // ============ 人力资源 ============
        public int TotalEngineers = 30;
        public int AerodynamicEngineers = 3;
        public int FlightControlEngineers = 5;
        public int StructuralEngineers = 4;
        public int SoftwareEngineers = 10;
        public int TestEngineers = 3;
        public int CertificationSpecialists = 0;   // 关键缺口！
        
        // ============ 制造能力 ============
        public bool HasFactory = false;
        public bool HasAssemblyLine = true;
        public bool HasCompositeWorkshop = false;  // 关键缺口！
        public float AnnualProductionCapacity = 5000f; // 架/年
        
        // ============ 市场能力 ============
        public bool HasDistributionChannel = true;
        public bool HasEnterpriseSales = true;
        public bool HasGovernmentChannel = false;  // 关键缺口！
        public float ExistingCustomerBase = 2000f;  // 现有客户数
        
        // ============ 技术积累 ============
        public bool HasMultiRotorExperience = true;
        public bool HasFixedWingExperience = false;  // 关键缺口！
        public bool HasCompositeExperience = false;
        public bool HasCertificationExperience = false;
        public int Patents = 5;
        
        /// <summary>
        /// 评估是否适合启动VTOL项目
        /// </summary>
        public void AssessFitForVtol()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Company Capability Assessment for VTOL Development");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            int score = 0;
            int maxScore = 10;
            
            Console.WriteLine("--- Capability Check ---");
            Console.WriteLine();
            
            // 1. 资金
            if (AvailableCapital >= 2600f)
            {
                Console.WriteLine("  [OK] Capital: " + AvailableCapital + "万 (need 2600万)");
                score++;
            }
            else
            {
                Console.WriteLine("  [GAP] Capital: " + AvailableCapital + "万 (need 2600万) - 缺口" + (2600f - AvailableCapital) + "万");
            }
            
            // 2. 气动工程师
            if (AerodynamicEngineers >= 5)
            {
                Console.WriteLine("  [OK] Aero engineers: " + AerodynamicEngineers + " (need 5+)");
                score++;
            }
            else
            {
                Console.WriteLine("  [GAP] Aero engineers: " + AerodynamicEngineers + " (need 5+) - 需招聘" + (5 - AerodynamicEngineers) + "人");
            }
            
            // 3. 固定翼经验
            if (HasFixedWingExperience)
            {
                Console.WriteLine("  [OK] Fixed wing experience: Yes");
                score++;
            }
            else
            {
                Console.WriteLine("  [GAP] Fixed wing experience: None - 这是最大技术风险");
            }
            
            // 4. 复材能力
            if (HasCompositeWorkshop)
            {
                Console.WriteLine("  [OK] Composite workshop: Yes");
                score++;
            }
            else
            {
                Console.WriteLine("  [GAP] Composite workshop: None - 需投资500万建设");
            }
            
            // 5. 适航经验
            if (HasCertificationExperience || CertificationSpecialists > 0)
            {
                Console.WriteLine("  [OK] Certification: Have experience");
                score++;
            }
            else
            {
                Console.WriteLine("  [GAP] Certification: No experience - 最大瓶颈！");
            }
            
            // 6. 政府渠道
            if (HasGovernmentChannel)
            {
                Console.WriteLine("  [OK] Government channel: Yes");
                score++;
            }
            else
            {
                Console.WriteLine("  [GAP] Government channel: None - 军用市场受限");
            }
            
            // 7. 产能
            if (AnnualProductionCapacity >= 200f)
            {
                Console.WriteLine("  [OK] Production capacity: " + AnnualProductionCapacity + "/yr (need 200+)");
                score++;
            }
            else
            {
                Console.WriteLine("  [GAP] Production capacity: " + AnnualProductionCapacity + "/yr (need 200+)");
            }
            
            Console.WriteLine();
            Console.WriteLine("--- Assessment Result ---");
            Console.WriteLine("  Capability Score: " + score + "/" + maxScore);
            Console.WriteLine();
            
            if (score >= 7)
            {
                Console.WriteLine("  CONCLUSION: 公司具备VTOL研发基础，可以启动");
                Console.WriteLine("  Action: 立即启动详细设计，同步建设适航能力");
            }
            else if (score >= 4)
            {
                Console.WriteLine("  CONCLUSION: 部分能力具备，需要先补短板");
                Console.WriteLine("  Action: 先补足关键缺口（适航/复材/固定翼经验），再启动VTOL");
                Console.WriteLine("  Priority: 适航 > 复材 > 固定翼经验");
            }
            else
            {
                Console.WriteLine("  CONCLUSION: 能力差距较大，建议先做多旋翼积累");
                Console.WriteLine("  Action: 用多旋翼产品积累资金+团队+渠道，2-3年后再评估VTOL");
            }
            Console.WriteLine();
        }
        
        /// <summary>
        /// 基于公司实际情况生成合理规划
        /// </summary>
        public void GenerateStrategicPlan()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Strategic Development Plan (Based on Actual Assets)");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            // 基于实际资金
            float totalInvestment = AvailableCapital;
            float vtolCost = 2600f;
            float droneCost = 450f;
            
            Console.WriteLine("--- Phase 1: MultiRotor (0-12 months) ---");
            Console.WriteLine("  Investment: " + droneCost + "万 (from " + totalInvestment + "万 available)");
            Console.WriteLine("  Remaining: " + (totalInvestment - droneCost) + "万");
            Console.WriteLine("  Team: " + SoftwareEngineers + " software + " + FlightControlEngineers + " flight control");
            Console.WriteLine("  Production: " + AnnualProductionCapacity + "/yr capacity");
            Console.WriteLine("  Expected: 12个月回本，年利润450万");
            Console.WriteLine();
            
            float afterPhase1 = totalInvestment - droneCost + 450f;  // 回收投资+利润
            Console.WriteLine("--- Phase 2: Capability Building (12-24 months) ---");
            Console.WriteLine("  Available after Phase 1: " + afterPhase1 + "万");
            Console.WriteLine("  Investments:");
            Console.WriteLine("    - Composite workshop: 500万");
            Console.WriteLine("    - Certification team: 300万 (hire 3 specialists)");
            Console.WriteLine("    - Aero team expansion: 200万 (hire 2 engineers)");
            Console.WriteLine("  Total Phase 2: 1000万");
            Console.WriteLine("  Remaining: " + (afterPhase1 - 1000f) + "万");
            Console.WriteLine();
            
            float afterPhase2 = afterPhase1 - 1000f;
            Console.WriteLine("--- Phase 3: VTOL Development (24-48 months) ---");
            Console.WriteLine("  Available: " + afterPhase2 + "万");
            Console.WriteLine("  VTOL R&D need: " + vtolCost + "万");
            
            if (afterPhase2 >= vtolCost)
            {
                Console.WriteLine("  [OK] Sufficient funds for full VTOL development");
            }
            else
            {
                float gap = vtolCost - afterPhase2;
                Console.WriteLine("  [GAP] Need additional " + gap + "万");
                Console.WriteLine("  Options: debt financing or government grants");
            }
            Console.WriteLine();
        }
    }
}