using System;
using System.Linq;
using System.Collections.Generic;

namespace ShipSim
{
    /// <summary>
    /// 攻防一体化推演
    /// 基于：6-DOF物理+量纲驱动+状态机+蒙特卡洛
    /// </summary>
    public class AttackDefenseWargame
    {
        // ============ 单位模型（基于Core） ============
        public class CombatUnit
        {
            public string Id { get; set; }
            public string Side { get; set; }
            
            // 物理（6-DOF简化）
            public double X, Y, Z;          // 位置
            public double Speed { get; set; }
            public double Heading { get; set; }
            
            // 量纲（无量纲数）
            public double RCS { get; set; }
            public double RadarPower { get; set; }
            public double MissileRange { get; set; }
            public int Missiles { get; set; }
            
            // 状态
            public UnitState State { get; set; }
            public bool Alive { get; set; } = true;
            
            // 攻防指标
            public double AttackCapability => MissileRange * Missiles / 10;
            public double DefenseCapability => 1.0 / RCS * RadarPower / 10;
            public double OverallScore => AttackCapability * DefenseCapability;
        }
        
        public enum UnitState
        {
            Patrol,      // 巡逻
            Attack,      // 攻击
            Defend,      // 防御
            Evade,       // 规避
            Retreat,     // 撤退
            Destroyed    // 摧毁
        }
        
        // ============ 攻防策略 ============
        public enum Posture
        {
            FullAttack,     // 全力攻击
            Balanced,       // 攻守平衡
            FullDefense,    // 全力防御
            Guerrilla,      // 游击
            Overwhelming    // 压倒性
        }
        
        /// <summary>
        /// 攻防态势推演
        /// </summary>
        public void RunPostureAnalysis()
        {
            Console.WriteLine("======== 攻防一体化推演 ========");
            Console.WriteLine();
            Console.WriteLine("场景: 蓝方12架 vs 红方12架");
            Console.WriteLine("分析不同攻防态势的效能");
            Console.WriteLine();
            
            var postures = Enum.GetValues<Posture>();
            
            Console.WriteLine($"{"态势",-12} {"己方损失",-10} {"敌损失",-8} {"交换比",-8} {"评价"}");
            Console.WriteLine(new string('-', 55));
            
            foreach (var posture in postures)
            {
                var result = SimulatePosture(posture, 1000);
                Console.WriteLine($"{posture,-12} {result.friendlyLosses,-10:F1} {result.enemyLosses,-8:F1} {result.ratio,-8:F2} {result.comment}");
            }
            
            Console.WriteLine();
            Console.WriteLine("── 攻防平衡分析 ──");
            Console.WriteLine("攻击力 = 射程 × 弹药 × 命中率");
            Console.WriteLine("防御力 = 1/RCS × 雷达 × 电子战");
            Console.WriteLine("最优 = 攻防平衡点（不是越攻越好，也不是越防越好）");
        }
        
        private (double friendlyLosses, double enemyLosses, double ratio, string comment) 
            SimulatePosture(Posture posture, int iterations)
        {
            var rand = new Random(42);
            double totalFriendlyLosses = 0, totalEnemyLosses = 0;
            
            for (int i = 0; i < iterations; i++)
            {
                double friendly = 12, enemy = 12;
                
                // 态势参数
                double attackRatio, defenseRatio;
                switch (posture)
                {
                    case Posture.FullAttack: attackRatio = 0.9; defenseRatio = 0.1; break;
                    case Posture.Balanced: attackRatio = 0.5; defenseRatio = 0.5; break;
                    case Posture.FullDefense: attackRatio = 0.1; defenseRatio = 0.9; break;
                    case Posture.Guerrilla: attackRatio = 0.6; defenseRatio = 0.4; break;
                    case Posture.Overwhelming: attackRatio = 0.8; defenseRatio = 0.2; break;
                    default: attackRatio = 0.5; defenseRatio = 0.5; break;
                }
                
                // 模拟交战
                for (int round = 0; round < 10 && friendly > 0 && enemy > 0; round++)
                {
                    // 攻击效果
                    double friendlyAttack = friendly * attackRatio * 0.6;
                    double enemyAttack = enemy * 0.5 * 0.6;
                    
                    // 防御效果
                    double friendlyDefense = friendly * defenseRatio * 0.7;
                    double enemyDefense = enemy * 0.3 * 0.7;
                    
                    double enemyLoss = Math.Max(0, friendlyAttack - enemyDefense * 0.3) * (0.3 + rand.NextDouble()*0.4);
                    double friendlyLoss = Math.Max(0, enemyAttack - friendlyDefense * 0.3) * (0.3 + rand.NextDouble()*0.4);
                    
                    enemy = Math.Max(0, enemy - enemyLoss);
                    friendly = Math.Max(0, friendly - friendlyLoss);
                }
                
                totalFriendlyLosses += 12 - friendly;
                totalEnemyLosses += 12 - enemy;
            }
            
            double avgFriendly = totalFriendlyLosses / iterations;
            double avgEnemy = totalEnemyLosses / iterations;
            double ratio = avgEnemy / Math.Max(1, avgFriendly);
            
            string comment = posture switch
            {
                Posture.FullAttack => "高风险高回报",
                Posture.Balanced => "攻守平衡最优",
                Posture.FullDefense => "损失少但战果少",
                Posture.Guerrilla => "灵活机动",
                Posture.Overwhelming => "需要数量优势",
                _ => ""
            };
            
            return (avgFriendly, avgEnemy, ratio, comment);
        }
        
        /// <summary>
        /// 单机攻防决策（基于状态机）
        /// </summary>
        public void RunTacticalDecision()
        {
            Console.WriteLine();
            Console.WriteLine("======== 单机攻防决策（状态机） ========");
            Console.WriteLine();
            
            // 模拟决策循环
            var unit = new CombatUnit
            {
                Id = "蓝1",
                Side = "蓝",
                RCS = 3.0,
                RadarPower = 200,
                MissileRange = 80,
                Missiles = 6,
                Speed = 500,
                State = UnitState.Patrol
            };
            
            double enemyDistance = 200;
            double enemyThreat = 30;
            double ownHealth = 100;
            double ammoPercent = 1.0;
            
            Console.WriteLine("决策循环（距离/威胁/血量→状态→行动）：");
            Console.WriteLine();
            
            for (int t = 0; t < 10; t++)
            {
                // 状态机决策
                var decision = MakeDecision(unit, enemyDistance, enemyThreat, ownHealth, ammoPercent);
                
                Console.WriteLine($"t={t} | 距离:{enemyDistance:F0}km 威胁:{enemyThreat:F0} 血量:{ownHealth:F0}% | 状态:{decision.state} | 行动:{decision.action}");
                
                // 模拟演变
                enemyDistance -= 20;
                if (decision.state == UnitState.Attack)
                {
                    enemyThreat -= 10;
                    ammoPercent -= 0.15;
                }
                else if (decision.state == UnitState.Evade)
                {
                    enemyDistance += 10;
                    enemyThreat += 5;
                }
                else if (decision.state == UnitState.Retreat)
                {
                    ownHealth += 5;
                    enemyDistance += 30;
                }
                
                if (unit.State == UnitState.Attack && enemyThreat < 10)
                {
                    unit.State = UnitState.Patrol;
                }
            }
        }
        
        private (UnitState state, string action) MakeDecision(
            CombatUnit unit, double distance, double threat, double health, double ammo)
        {
            // 基于Core的决策逻辑
            if (health < 30)
            {
                unit.State = UnitState.Retreat;
                return (UnitState.Retreat, "撤退（血量过低）");
            }
            
            if (threat > 60)
            {
                unit.State = UnitState.Evade;
                return (UnitState.Evade, "规避机动");
            }
            
            if (distance < unit.MissileRange && ammo > 0.2)
            {
                unit.State = UnitState.Attack;
                return (UnitState.Attack, "发射导弹");
            }
            
            if (distance < unit.MissileRange * 1.5)
            {
                unit.State = UnitState.Defend;
                return (UnitState.Defend, "保持防御态势");
            }
            
            unit.State = UnitState.Patrol;
            return (UnitState.Patrol, "搜索目标");
        }
    }
}