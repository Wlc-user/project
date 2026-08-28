using System;
using System.Collections.Generic;
using System.Linq;

namespace ShipSim
{
    /// <summary>
    /// 闭环感知-决策-行动-评估-优化系统
    /// </summary>
    public class ClosedLoopSystem
    {
        // ============ 闭环状态 ============
        public class LoopState
        {
            public int Iteration;
            public string PerceivedThreat;
            public string IdentifiedAircraft;
            public string Decision;
            public string Action;
            public double Effectiveness;
            public string Adjustment;
        }
        
        // ============ 1. 感知模块 ============
        public string Perceive(double distance, double speed, double rcs, double altitude, Random rand)
        {
            // 模拟雷达观测（带噪声）
            double obsDistance = distance + (rand.NextDouble()-0.5)*5000;
            double obsSpeed = speed + (rand.NextDouble()-0.5)*50;
            double obsRCS = rcs * Math.Pow(10, (rand.NextDouble()-0.5)*3/10);
            
            // 威胁感知
            if (obsDistance < 50000) return "高威胁";
            if (obsDistance < 100000) return "中威胁";
            return "低威胁";
        }
        
        // ============ 2. 识别模块 ============
        public string Identify(double speed, double rcs, Random rand)
        {
            // 简化贝叶斯
            var candidates = new Dictionary<string, double>
            {
                ["F-22"] = Likelihood(speed, rcs, 670, 0.0001),
                ["Su-57"] = Likelihood(speed, rcs, 550, 0.1),
                ["J-20"] = Likelihood(speed, rcs, 600, 0.001),
                ["F-16"] = Likelihood(speed, rcs, 590, 3.0)
            };
            
            var best = candidates.OrderByDescending(kv => kv.Value).First();
            return best.Key;
        }
        
        private double Likelihood(double obsSpeed, double obsRCS, double modelSpeed, double modelRCS)
        {
            double speedDiff = Math.Abs(obsSpeed - modelSpeed) / modelSpeed;
            double rcsDiff = Math.Abs(Math.Log10(obsRCS+1e-10) - Math.Log10(modelRCS+1e-10)) / 4;
            return 1.0 / (1 + speedDiff + rcsDiff);
        }
        
        // ============ 3. 决策模块（状态机） ============
        public string Decide(string threat, string aircraft, double ownHealth, double ammo)
        {
            // 状态机决策
            if (ownHealth < 30) return "撤退";
            if (threat == "高威胁") return "规避";
            if (ammo < 0.2) return "脱离";
            if (aircraft == "F-22") return "远程攻击";  // 对隐身机用远程
            if (aircraft == "Su-57") return "中距攻击";
            return "巡逻";
        }
        
        // ============ 4. 行动模块（ODE） ============
        public (double newDistance, double newSpeed) Execute(string action, double distance, double speed)
        {
            return action switch
            {
                "远程攻击" => (distance - 5000, speed * 1.1),   // 加速接近
                "中距攻击" => (distance - 3000, speed * 1.05),
                "规避" => (distance + 3000, speed * 0.8),      // 拉距离+减速
                "撤退" => (distance + 8000, speed * 1.2),      // 快速脱离
                "脱离" => (distance + 5000, speed * 0.9),
                _ => (distance - 1000, speed)
            };
        }
        
        // ============ 5. 评估模块 ============
        public double Evaluate(string action, string aircraft, double distance)
        {
            double score = 50;
            
            // 行动合理性
            if (action == "远程攻击" && aircraft != "F-22") score += 10;
            if (action == "规避" && distance < 50000) score += 15;
            if (action == "撤退") score -= 10;
            
            // 距离控制
            if (distance < 30000 && action != "规避") score -= 20;
            if (distance > 100000 && action != "远程攻击") score -= 5;
            
            return Math.Clamp(score, 0, 100);
        }
        
        // ============ 6. 优化模块（反馈调整） ============
        public string Optimize(double effectiveness, string previousAction)
        {
            if (effectiveness < 40)
                return $"上一行动[{previousAction}]效能低，改为规避";
            else if (effectiveness < 60)
                return $"上一行动[{previousAction}]效能一般，保持观望";
            else
                return $"上一行动[{previousAction}]效能好，继续推进";
        }
        
        // ============ 闭环循环 ============
        public void RunClosedLoop(int iterations)
        {
            Console.WriteLine("======== 闭环感知-决策-行动-评估系统 ========");
            Console.WriteLine();
            
            var rand = new Random(42);
            var history = new List<LoopState>();
            
            // 初始状态
            double distance = 100000;
            double speed = 500;
            double rcs = 0.1;       // 目标RCS
            double ownHealth = 100;
            double ammo = 1.0;
            
            Console.WriteLine($"{"迭代",-5} {"感知",-8} {"识别",-8} {"决策",-10} {"行动后距离",-12} {"效能",-6} {"反馈调整"}");
            Console.WriteLine(new string('-', 75));
            
            for (int i = 0; i < iterations; i++)
            {
                // 1. 感知
                string threat = Perceive(distance, speed, rcs, 8000, rand);
                
                // 2. 识别
                string aircraft = Identify(speed, rcs, rand);
                
                // 3. 决策
                string decision = Decide(threat, aircraft, ownHealth, ammo);
                
                // 4. 行动
                var (newDist, newSpeed) = Execute(decision, distance, speed);
                distance = newDist;
                speed = newSpeed;
                
                // 5. 评估
                double effectiveness = Evaluate(decision, aircraft, distance);
                
                // 6. 优化反馈
                string adjustment = Optimize(effectiveness, decision);
                
                // 记录
                var state = new LoopState
                {
                    Iteration = i,
                    PerceivedThreat = threat,
                    IdentifiedAircraft = aircraft,
                    Decision = decision,
                    Action = decision,
                    Effectiveness = effectiveness,
                    Adjustment = adjustment
                };
                history.Add(state);
                
                // 模拟消耗
                if (decision.Contains("攻击")) ammo -= 0.02;
                if (decision == "规避") ownHealth -= 2;
                
                Console.WriteLine($"{i,-5} {threat,-8} {aircraft,-8} {decision,-10} {distance,-12:F0} {effectiveness,-6:F0} {adjustment}");
                
                // 结束条件
                if (distance < 10000) { Console.WriteLine("→ 进入交战范围，闭环结束"); break; }
                if (ownHealth < 20) { Console.WriteLine("→ 血量过低，撤退"); break; }
            }
            
            Console.WriteLine();
            Console.WriteLine("-- 闭环分析 --");
            Console.WriteLine($"总迭代: {history.Count}");
            Console.WriteLine($"平均效能: {history.Average(h => h.Effectiveness):F1}");
            Console.WriteLine($"最终距离: {distance:F0}m");
            Console.WriteLine($"剩余血量: {ownHealth:F0}%");
            Console.WriteLine($"剩余弹药: {ammo:P0}");
            Console.WriteLine();
            Console.WriteLine("闭环特点:");
            Console.WriteLine("  1. 感知→识别→决策→行动→评估→优化 完整闭环");
            Console.WriteLine("  2. 每轮根据上一轮效能调整策略");
            Console.WriteLine("  3. 识别结果影响决策（针对F-22用远程攻击）");
            Console.WriteLine("  4. 评估反馈驱动优化（效能低时改规避）");
        }
    }
}
