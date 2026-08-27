using System;
using System.Collections.Generic;
using System.Linq;

namespace AirCombatSim.Combat
{
    /// <summary>
    /// 威胁等级
    /// </summary>
    public enum ThreatLevel
    {
        None,       // 无威胁
        Low,        // 低威胁
        Medium,     // 中威胁
        High,       // 高威胁
        Critical    // 致命威胁
    }
    
    /// <summary>
    /// 决策优先级
    /// </summary>
    public enum DecisionPriority
    {
        Survival,   // 生存优先（最高）
        Combat,     // 战斗
        Mission,    // 任务
        Navigation  // 导航（最低）
    }
    
    /// <summary>
    /// 态势感知（不完全信息）
    /// </summary>
    public class SituationalAwareness
    {
        // 已知信息
        public List<EstimatedTarget> EstimatedTargets { get; } = new();
        public bool IsLocked { get; set; }
        public bool MissileInbound { get; set; }
        public double FuelPercent { get; set; } = 1.0;
        public double HealthPercent { get; set; } = 1.0;
        public int AmmoRemaining { get; set; }
        
        // 不确定信息
        public double Confidence { get; set; } = 0.5;  // 信息置信度
    }
    
    /// <summary>
    /// 估计目标（不完全信息）
    /// </summary>
    public class EstimatedTarget
    {
        public double EstimatedX, EstimatedY, EstimatedZ;
        public double Uncertainty { get; set; } = 500;  // 位置不确定性
        public double EstimatedRCS { get; set; } = 0.01;
        public bool IsConfirmed { get; set; }
    }
    
    /// <summary>
    /// 真实决策状态机
    /// </summary>
    public class RealisticDecisionMachine
    {
        private DecisionPriority _currentPriority = DecisionPriority.Mission;
        private ThreatLevel _threatLevel = ThreatLevel.None;
        private Random _rand;
        
        public RealisticDecisionMachine(int seed)
        {
            _rand = new Random(seed);
        }
        
        /// <summary>
        /// 综合态势评估
        /// </summary>
        public ThreatLevel AssessThreat(SituationalAwareness sa)
        {
            double threatScore = 0;
            
            // 被锁定是最严重威胁
            if (sa.MissileInbound) threatScore += 50;
            if (sa.IsLocked) threatScore += 30;
            
            // 确认目标越近威胁越大
            var confirmedTargets = sa.EstimatedTargets.Where(t => t.IsConfirmed);
            foreach (var target in confirmedTargets)
            {
                double dist = Math.Sqrt(target.EstimatedX*target.EstimatedX + 
                                        target.EstimatedY*target.EstimatedY + 
                                        target.EstimatedZ*target.EstimatedZ);
                if (dist < 50000) threatScore += 20;
                else if (dist < 100000) threatScore += 10;
            }
            
            // 自身状态
            if (sa.HealthPercent < 0.3) threatScore += 15;
            if (sa.FuelPercent < 0.1) threatScore += 10;
            if (sa.AmmoRemaining == 0) threatScore += 20;
            
            // 置信度影响
            threatScore *= (0.5 + sa.Confidence);
            
            return threatScore switch
            {
                >= 70 => ThreatLevel.Critical,
                >= 50 => ThreatLevel.High,
                >= 30 => ThreatLevel.Medium,
                >= 10 => ThreatLevel.Low,
                _ => ThreatLevel.None
            };
        }
        
        /// <summary>
        /// 动态优先级调整
        /// </summary>
        public DecisionPriority UpdatePriority(SituationalAwareness sa)
        {
            var threat = AssessThreat(sa);
            _threatLevel = threat;
            
            // 生存优先
            if (threat >= ThreatLevel.High)
            {
                _currentPriority = DecisionPriority.Survival;
            }
            // 战斗优先
            else if (threat >= ThreatLevel.Low && sa.AmmoRemaining > 0)
            {
                _currentPriority = DecisionPriority.Combat;
            }
            // 任务优先
            else if (sa.FuelPercent > 0.2 && sa.HealthPercent > 0.5)
            {
                _currentPriority = DecisionPriority.Mission;
            }
            // 导航优先（返航）
            else
            {
                _currentPriority = DecisionPriority.Navigation;
            }
            
            return _currentPriority;
        }
        
        /// <summary>
        /// 综合决策（多因素判断）
        /// </summary>
        public string MakeDecision(SituationalAwareness sa)
        {
            var priority = UpdatePriority(sa);
            
            switch (priority)
            {
                case DecisionPriority.Survival:
                    return DecideSurvival(sa);
                    
                case DecisionPriority.Combat:
                    return DecideCombat(sa);
                    
                case DecisionPriority.Mission:
                    return DecideMission(sa);
                    
                case DecisionPriority.Navigation:
                    return DecideNavigation(sa);
            }
            
            return "巡航";
        }
        
        private string DecideSurvival(SituationalAwareness sa)
        {
            if (sa.MissileInbound)
            {
                // 导弹来袭：最紧急规避
                return _rand.Next(2) == 0 ? "急转规避" : "俯冲规避";
            }
            
            if (sa.IsLocked)
            {
                // 被锁定：释放干扰+机动
                return "释放干扰+机动规避";
            }
            
            if (sa.HealthPercent < 0.3)
            {
                // 严重损伤：脱离战斗
                return "紧急脱离";
            }
            
            return "保持警惕";
        }
        
        private string DecideCombat(SituationalAwareness sa)
        {
            var confirmed = sa.EstimatedTargets.Where(t => t.IsConfirmed).ToList();
            
            if (confirmed.Count == 0)
            {
                // 没有确认目标：搜索
                return "搜索目标";
            }
            
            // 选择最优目标（近+确定性高）
            var bestTarget = confirmed
                .OrderBy(t => Math.Sqrt(t.EstimatedX*t.EstimatedX + t.EstimatedY*t.EstimatedY + t.EstimatedZ*t.EstimatedZ))
                .First();
            
            double dist = Math.Sqrt(bestTarget.EstimatedX*bestTarget.EstimatedX + 
                                    bestTarget.EstimatedY*bestTarget.EstimatedY + 
                                    bestTarget.EstimatedZ*bestTarget.EstimatedZ);
            
            if (dist < 50000 && sa.AmmoRemaining > 0)
            {
                // 近且有弹药：攻击
                return $"攻击目标(距离{dist/1000:F0}km)";
            }
            else if (dist < 100000)
            {
                // 中距离：接近
                return "接近目标";
            }
            else
            {
                // 远距离：跟踪
                return "跟踪目标";
            }
        }
        
        private string DecideMission(SituationalAwareness sa)
        {
            if (sa.FuelPercent > 0.5)
            {
                return "执行任务";
            }
            else
            {
                return "准备返航";
            }
        }
        
        private string DecideNavigation(SituationalAwareness sa)
        {
            if (sa.FuelPercent < 0.1)
            {
                return "紧急返航";
            }
            return "返航";
        }
        
        /// <summary>
        /// 演示决策链
        /// </summary>
        public void Demonstrate()
        {
            Console.WriteLine("════ 真实决策状态机演示 ════");
            Console.WriteLine();
            
            // 场景1：巡航中
            var sa1 = new SituationalAwareness
            {
                FuelPercent = 0.8,
                HealthPercent = 1.0,
                AmmoRemaining = 8,
                Confidence = 0.7
            };
            sa1.EstimatedTargets.Add(new EstimatedTarget { EstimatedX = 50000, EstimatedY = 0, EstimatedZ = 5000, IsConfirmed = false });
            
            Console.WriteLine("场景1: 巡航中，未确认目标");
            Console.WriteLine($"  威胁等级: {AssessThreat(sa1)}");
            Console.WriteLine($"  优先级: {UpdatePriority(sa1)}");
            Console.WriteLine($"  决策: {MakeDecision(sa1)}");
            Console.WriteLine();
            
            // 场景2：发现目标
            var sa2 = new SituationalAwareness
            {
                FuelPercent = 0.7,
                HealthPercent = 1.0,
                AmmoRemaining = 6,
                Confidence = 0.9
            };
            sa2.EstimatedTargets.Add(new EstimatedTarget { EstimatedX = 30000, EstimatedY = 0, EstimatedZ = 3000, IsConfirmed = true });
            
            Console.WriteLine("场景2: 确认目标，距离30km");
            Console.WriteLine($"  威胁等级: {AssessThreat(sa2)}");
            Console.WriteLine($"  优先级: {UpdatePriority(sa2)}");
            Console.WriteLine($"  决策: {MakeDecision(sa2)}");
            Console.WriteLine();
            
            // 场景3：被锁定
            var sa3 = new SituationalAwareness
            {
                FuelPercent = 0.6,
                HealthPercent = 0.8,
                AmmoRemaining = 4,
                IsLocked = true,
                Confidence = 0.8
            };
            sa3.EstimatedTargets.Add(new EstimatedTarget { EstimatedX = 10000, EstimatedY = 0, EstimatedZ = 1000, IsConfirmed = true });
            
            Console.WriteLine("场景3: 被敌机锁定");
            Console.WriteLine($"  威胁等级: {AssessThreat(sa3)}");
            Console.WriteLine($"  优先级: {UpdatePriority(sa3)}");
            Console.WriteLine($"  决策: {MakeDecision(sa3)}");
            Console.WriteLine();
            
            // 场景4：导弹来袭
            var sa4 = new SituationalAwareness
            {
                FuelPercent = 0.5,
                HealthPercent = 0.6,
                AmmoRemaining = 2,
                IsLocked = true,
                MissileInbound = true,
                Confidence = 0.9
            };
            
            Console.WriteLine("场景4: 导弹来袭！");
            Console.WriteLine($"  威胁等级: {AssessThreat(sa4)}");
            Console.WriteLine($"  优先级: {UpdatePriority(sa4)}");
            Console.WriteLine($"  决策: {MakeDecision(sa4)}");
            Console.WriteLine();
            
            // 场景5：弹药耗尽+燃油不足
            var sa5 = new SituationalAwareness
            {
                FuelPercent = 0.15,
                HealthPercent = 0.7,
                AmmoRemaining = 0,
                Confidence = 0.5
            };
            
            Console.WriteLine("场景5: 弹药耗尽，燃油不足");
            Console.WriteLine($"  威胁等级: {AssessThreat(sa5)}");
            Console.WriteLine($"  优先级: {UpdatePriority(sa5)}");
            Console.WriteLine($"  决策: {MakeDecision(sa5)}");
        }
    }
}
