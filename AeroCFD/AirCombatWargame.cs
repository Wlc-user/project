using System;
using System.Collections.Generic;
using System.Linq;

namespace AeroCFD
{
    /// <summary>
    /// 空战军棋推演
    /// </summary>
    public class AirCombatWargame
    {
        // 地图
        public const double MAP_SIZE = 1000;  // km
        
        // 单位列表
        public List<AircraftUnit> BlueForces = new();
        public List<AircraftUnit> RedForces = new();
        
        // 推演记录
        public List<string> Log = new();
        public int Turn = 0;
        
        private Random _rand = new Random(42);
        
        public void SetupStandardScenario()
        {
            // 蓝方（F-22×4）
            BlueForces = new List<AircraftUnit>
            {
                new AircraftUnit { Name = "蓝1", Side = "蓝", Type = "F-22", X = 100, Y = 500, Ammo = 8, RCS = 0.0001 },
                new AircraftUnit { Name = "蓝2", Side = "蓝", Type = "F-22", X = 100, Y = 520, Ammo = 8, RCS = 0.0001 },
                new AircraftUnit { Name = "蓝3", Side = "蓝", Type = "F-22", X = 100, Y = 480, Ammo = 8, RCS = 0.0001 },
                new AircraftUnit { Name = "蓝4", Side = "蓝", Type = "F-22", X = 100, Y = 540, Ammo = 8, RCS = 0.0001 }
            };
            
            // 红方（J-20×4）
            RedForces = new List<AircraftUnit>
            {
                new AircraftUnit { Name = "红1", Side = "红", Type = "J-20", X = 900, Y = 500, Ammo = 6, RCS = 0.001 },
                new AircraftUnit { Name = "红2", Side = "红", Type = "J-20", X = 900, Y = 520, Ammo = 6, RCS = 0.001 },
                new AircraftUnit { Name = "红3", Side = "红", Type = "J-20", X = 900, Y = 480, Ammo = 6, RCS = 0.001 },
                new AircraftUnit { Name = "红4", Side = "红", Type = "J-20", X = 900, Y = 540, Ammo = 6, RCS = 0.001 }
            };
            
            Log.Add("══ 空战推演开始 ══");
            Log.Add($"蓝方: F-22×4 | 红方: J-20×4");
            Log.Add($"地图: {MAP_SIZE}km × {MAP_SIZE}km");
            Log.Add("");
        }
        
        public void PlayTurn()
        {
            Turn++;
            Log.Add($"── 回合 {Turn} ──");
            
            // 1. 移动阶段
            MovePhase(BlueForces, RedForces);
            MovePhase(RedForces, BlueForces);
            
            // 2. 探测阶段
            DetectPhase(BlueForces, RedForces);
            DetectPhase(RedForces, BlueForces);
            
            // 3. 攻击阶段
            AttackPhase(BlueForces, RedForces);
            AttackPhase(RedForces, BlueForces);
            
            // 4. 移除被击落
            BlueForces.RemoveAll(a => !a.Alive);
            RedForces.RemoveAll(a => !a.Alive);
            
            // 5. 检查胜负
            Log.Add($"蓝方剩余: {BlueForces.Count} | 红方剩余: {RedForces.Count}");
            Log.Add("");
        }
        
        private void MovePhase(List<AircraftUnit> movers, List<AircraftUnit> targets)
        {
            foreach (var unit in movers.Where(u => u.Alive))
            {
                // 朝最近敌机移动
                var nearest = targets.Where(t => t.Alive)
                    .OrderBy(t => Distance(unit, t)).FirstOrDefault();
                
                if (nearest != null)
                {
                    double speed = unit.Type == "F-22" ? 80 : 70;  // km/turn
                    double dx = nearest.X - unit.X;
                    double dy = nearest.Y - unit.Y;
                    double dist = Math.Sqrt(dx*dx + dy*dy);
                    
                    if (dist > 50)  // 保持距离
                    {
                        unit.X += dx / dist * speed;
                        unit.Y += dy / dist * speed;
                    }
                }
            }
        }
        
        private void DetectPhase(List<AircraftUnit> detectors, List<AircraftUnit> targets)
        {
            foreach (var detector in detectors.Where(d => d.Alive))
            {
                detector.DetectedTargets.Clear();
                
                foreach (var target in targets.Where(t => t.Alive))
                {
                    double dist = Distance(detector, target);
                    double detectRange = 200 * Math.Pow(target.RCS, 0.25);  // 雷达方程
                    
                    if (dist < detectRange)
                    {
                        detector.DetectedTargets.Add(target);
                    }
                }
                
                if (detector.DetectedTargets.Count > 0)
                {
                    Log.Add($"  {detector.Name} 发现 {detector.DetectedTargets.Count} 个目标");
                }
            }
        }
        
        private void AttackPhase(List<AircraftUnit> attackers, List<AircraftUnit> targets)
        {
            foreach (var attacker in attackers.Where(a => a.Alive && a.Ammo > 0))
            {
                // 攻击最近已探测目标
                var target = attacker.DetectedTargets
                    .Where(t => t.Alive)
                    .OrderBy(t => Distance(attacker, t))
                    .FirstOrDefault();
                
                if (target == null) continue;
                
                double dist = Distance(attacker, target);
                double range = 150;  // 导弹射程km
                
                if (dist < range)
                {
                    attacker.Ammo--;
                    
                    // 命中概率：距离越近越高
                    double pk = 0.7 * (1 - dist / range);
                    if (_rand.NextDouble() < pk)
                    {
                        target.Alive = false;
                        Log.Add($"  🔥 {attacker.Name} 击落 {target.Name}！(距离{dist:F0}km)");
                    }
                    else
                    {
                        Log.Add($"  {attacker.Name} 攻击 {target.Name} 未命中");
                    }
                }
            }
        }
        
        private double Distance(AircraftUnit a, AircraftUnit b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return Math.Sqrt(dx*dx + dy*dy);
        }
        
        public bool IsGameOver()
        {
            return BlueForces.Count == 0 || RedForces.Count == 0 || Turn >= 10;
        }
        
        public void PrintResult()
        {
            Console.WriteLine();
            Console.WriteLine("════ 推演结果 ════");
            if (BlueForces.Count > RedForces.Count)
                Console.WriteLine("蓝方胜！F-22隐身优势明显");
            else if (RedForces.Count > BlueForces.Count)
                Console.WriteLine("红方胜！J-20数量优势");
            else
                Console.WriteLine("平局");
            
            Console.WriteLine($"最终: 蓝{BlueForces.Count} vs 红{RedForces.Count}");
            Console.WriteLine($"推演回合: {Turn}");
        }
        
        public void RunFullGame()
        {
            Console.Clear();
            SetupStandardScenario();
            
            while (!IsGameOver())
            {
                PlayTurn();
            }
            
            foreach (var log in Log)
                Console.WriteLine(log);
            
            PrintResult();
        }
    }
    
    /// <summary>
    /// 飞机单位（棋子）
    /// </summary>
    public class AircraftUnit
    {
        public string Name { get; set; }
        public string Side { get; set; }
        public string Type { get; set; }
        public double X, Y;              // 地图坐标
        public double RCS { get; set; }  // 雷达截面
        public int Ammo { get; set; }    // 弹药
        public bool Alive { get; set; } = true;
        public List<AircraftUnit> DetectedTargets { get; } = new();
    }
}
