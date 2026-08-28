using System;
using System.Linq;
using System.Collections.Generic;

namespace ShipSim
{
    /// <summary>
    /// F-16损失最小化推演
    /// </summary>
    public class F16Optimization
    {
        // F-16参数
        public double MaxSpeed = 590;      // m/s (M2.0)
        public double MaxG = 9;
        public double RCS = 3.0;           // m² (无隐身)
        public double MissileCount = 6;
        public double MissileRange = 80;   // km (AIM-120)
        
        // 对方（假设Su-27级别）
        public double EnemyMaxSpeed = 550;
        public double EnemyRCS = 10;
        public double EnemyMissiles = 8;
        public double EnemyRange = 100;
        
        /// <summary>
        /// 推演策略
        /// </summary>
        public enum Strategy
        {
            HeadOn,      // 迎头攻击
            Flanking,    // 侧翼包抄
            LowAltitude, // 低空突防
            Defensive,   // 防御
            HitAndRun    // 打了就跑
        }
        
        /// <summary>
        /// 推演结果
        /// </summary>
        public class BattleOutcome
        {
            public Strategy Strategy { get; set; }
            public double FriendlyLosses { get; set; }
            public double EnemyLosses { get; set; }
            public bool MissionAccomplished { get; set; }
            public double LossRatio { get; set; }  // 交换比
        }
        
        /// <summary>
        /// 单次推演
        /// </summary>
        public BattleOutcome SimulateBattle(Strategy strategy, int friendlyCount, int enemyCount)
        {
            var rand = new Random();
            var result = new BattleOutcome { Strategy = strategy };
            
            double friendlyAlive = friendlyCount;
            double enemyAlive = enemyCount;
            double friendlyMissiles = friendlyCount * MissileCount;
            double enemyMissiles = enemyCount * EnemyMissiles;
            
            // 策略参数
            double friendlyPk, enemyPk, friendlyDetection, enemyDetection;
            
            switch (strategy)
            {
                case Strategy.HeadOn:
                    friendlyPk = 0.6;
                    enemyPk = 0.5;
                    friendlyDetection = 1.0;
                    enemyDetection = 1.0;  // 双方都看得见
                    break;
                    
                case Strategy.Flanking:
                    friendlyPk = 0.7;
                    enemyPk = 0.4;
                    friendlyDetection = 0.9;
                    enemyDetection = 0.6;  // 侧翼减少被发现
                    break;
                    
                case Strategy.LowAltitude:
                    friendlyPk = 0.5;
                    enemyPk = 0.3;
                    friendlyDetection = 0.7;
                    enemyDetection = 0.3;  // 低空隐蔽
                    break;
                    
                case Strategy.Defensive:
                    friendlyPk = 0.3;
                    enemyPk = 0.2;
                    friendlyDetection = 0.5;
                    enemyDetection = 0.4;
                    break;
                    
                case Strategy.HitAndRun:
                    friendlyPk = 0.8;
                    enemyPk = 0.2;  // 远距离攻击后脱离
                    friendlyDetection = 0.8;
                    enemyDetection = 0.3;
                    break;
                    
                default:
                    friendlyPk = 0.5;
                    enemyPk = 0.4;
                    friendlyDetection = 0.8;
                    enemyDetection = 0.6;
                    break;
            }
            
            // 模拟多轮交战
            for (int round = 0; round < 10 && friendlyAlive > 0 && enemyAlive > 0; round++)
            {
                // 探测
                double friendlyDetected = friendlyAlive * friendlyDetection;
                double enemyDetected = enemyAlive * enemyDetection;
                
                // 攻击
                double enemyLosses = Math.Min(friendlyDetected * friendlyPk, enemyAlive);
                double friendlyLosses = Math.Min(enemyDetected * enemyPk, friendlyAlive);
                
                enemyAlive -= enemyLosses;
                friendlyAlive -= friendlyLosses;
                
                friendlyMissiles -= enemyLosses;
                enemyMissiles -= friendlyLosses;
                
                if (friendlyMissiles <= 0 || enemyMissiles <= 0) break;
            }
            
            result.FriendlyLosses = friendlyCount - friendlyAlive;
            result.EnemyLosses = enemyCount - enemyAlive;
            result.MissionAccomplished = enemyAlive < enemyCount * 0.5;  // 击落50%算完成
            result.LossRatio = result.EnemyLosses / Math.Max(1, result.FriendlyLosses);
            
            return result;
        }
        
        /// <summary>
        /// 蒙特卡洛推演所有策略
        /// </summary>
        public void RunOptimization()
        {
            Console.WriteLine("======== F-16损失最小化推演 ========");
            Console.WriteLine();
            Console.WriteLine("场景: F-16×4 vs 敌机×4");
            Console.WriteLine();
            
            var strategies = Enum.GetValues<Strategy>();
            var results = new Dictionary<Strategy, List<BattleOutcome>>();
            
            // 每种策略跑1000次
            foreach (var strategy in strategies)
            {
                var outcomes = new List<BattleOutcome>();
                for (int i = 0; i < 1000; i++)
                {
                    outcomes.Add(SimulateBattle(strategy, 4, 4));
                }
                results[strategy] = outcomes;
            }
            
            // 汇总
            Console.WriteLine($"{"策略",-12} {"己方损失",-10} {"敌损失",-8} {"交换比",-8} {"任务完成率",-10} {"推荐"}");
            Console.WriteLine(new string('-', 65));
            
            foreach (var strategy in strategies)
            {
                var outcomes = results[strategy];
                double avgFriendlyLoss = outcomes.Average(o => o.FriendlyLosses);
                double avgEnemyLoss = outcomes.Average(o => o.EnemyLosses);
                double avgRatio = outcomes.Average(o => o.LossRatio);
                double completionRate = outcomes.Count(o => o.MissionAccomplished) * 100.0 / outcomes.Count;
                
                bool recommended = avgFriendlyLoss == strategies.Select(s => 
                    results[s].Average(o => o.FriendlyLosses)).Min();
                
                Console.WriteLine($"{strategy,-12} {avgFriendlyLoss,-10:F2} {avgEnemyLoss,-8:F2} {avgRatio,-8:F2} {completionRate,-10:F1}% {(recommended ? "RECOMMENDED" : "")}");
            }
            
            Console.WriteLine();
            
            // 最优策略
            var best = strategies.OrderBy(s => results[s].Average(o => o.FriendlyLosses)).First();
            var bestOutcomes = results[best];
            Console.WriteLine($"最优策略: {best}");
            Console.WriteLine($"最小己方损失: {bestOutcomes.Average(o => o.FriendlyLosses):F2}架");
            Console.WriteLine($"交换比: {bestOutcomes.Average(o => o.LossRatio):F2}:1");
            Console.WriteLine($"任务完成率: {bestOutcomes.Count(o => o.MissionAccomplished) * 100.0 / bestOutcomes.Count:F1}%");
            
            Console.WriteLine();
            Console.WriteLine("── 损失最小化建议 ──");
            Console.WriteLine("1. 低空突防：利用雷达杂波减少被发现");
            Console.WriteLine("2. Hit and Run：远距离攻击后立即脱离");
            Console.WriteLine("3. 避免迎头：双方都看得见，损失最大");
            Console.WriteLine("4. 侧翼包抄：减少被发现+提高命中");
        }
    }
}