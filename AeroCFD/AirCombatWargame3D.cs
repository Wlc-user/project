using System;
using System.Collections.Generic;
using System.Linq;

namespace AeroCFD
{
    public class AirCombatWargame3D
    {
        public List<AircraftUnit3D> BlueForces = new();
        public List<AircraftUnit3D> RedForces = new();
        public List<string> Log = new();
        public int Turn = 0;
        private Random _rand = new Random(42);
        
        public void SetupScenario()
        {
            BlueForces = new List<AircraftUnit3D>
            {
                new AircraftUnit3D { Name = "蓝1", Side = "蓝", Type = "F-22", X = 100, Y = 500, Z = 15000, Speed = 400, RCS = 0.0001, Ammo = 8 },
                new AircraftUnit3D { Name = "蓝2", Side = "蓝", Type = "F-22", X = 100, Y = 520, Z = 15000, Speed = 400, RCS = 0.0001, Ammo = 8 },
                new AircraftUnit3D { Name = "蓝3", Side = "蓝", Type = "F-22", X = 100, Y = 480, Z = 12000, Speed = 400, RCS = 0.0001, Ammo = 8 },
                new AircraftUnit3D { Name = "蓝4", Side = "蓝", Type = "F-22", X = 100, Y = 540, Z = 12000, Speed = 400, RCS = 0.0001, Ammo = 8 }
            };
            
            RedForces = new List<AircraftUnit3D>
            {
                new AircraftUnit3D { Name = "红1", Side = "红", Type = "J-20", X = 900, Y = 500, Z = 10000, Speed = 350, RCS = 0.001, Ammo = 6 },
                new AircraftUnit3D { Name = "红2", Side = "红", Type = "J-20", X = 900, Y = 520, Z = 10000, Speed = 350, RCS = 0.001, Ammo = 6 },
                new AircraftUnit3D { Name = "红3", Side = "红", Type = "J-20", X = 900, Y = 480, Z = 5000, Speed = 300, RCS = 0.001, Ammo = 6 },
                new AircraftUnit3D { Name = "红4", Side = "红", Type = "J-20", X = 900, Y = 540, Z = 5000, Speed = 300, RCS = 0.001, Ammo = 6 }
            };
            
            Log.Add("══ 3D空战博弈推演 ══");
            Log.Add("蓝方: F-22×4 (高空15000m/12000m)");
            Log.Add("红方: J-20×4 (中空10000m/低空5000m)");
            Log.Add("");
        }
        
        public void PlayTurn()
        {
            Turn++;
            Log.Add($"── 回合 {Turn} ──");
            
            // 1. 三维移动 + 能量管理
            Move3D(BlueForces, RedForces);
            Move3D(RedForces, BlueForces);
            
            // 2. 3D探测（高度影响探测距离）
            Detect3D(BlueForces, RedForces);
            Detect3D(RedForces, BlueForces);
            
            // 3. 3D攻击（高度优势+能量加成）
            Attack3D(BlueForces, RedForces);
            Attack3D(RedForces, BlueForces);
            
            // 4. 清理
            BlueForces.RemoveAll(a => !a.Alive);
            RedForces.RemoveAll(a => !a.Alive);
            
            Log.Add($"蓝剩{BlueForces.Count} | 红剩{RedForces.Count}");
            Log.Add("");
        }
        
        private void Move3D(List<AircraftUnit3D> movers, List<AircraftUnit3D> targets)
        {
            foreach (var unit in movers.Where(u => u.Alive))
            {
                var nearest = targets.Where(t => t.Alive)
                    .OrderBy(t => unit.Distance3D(t)).FirstOrDefault();
                
                if (nearest == null) continue;
                
                // 能量管理：俯冲加速 or 爬升
                if (unit.Energy > nearest.Energy + 50000)
                {
                    // 能量优势：俯冲攻击
                    unit.Z = Math.Max(unit.Z - 1000, 2000);
                    unit.Speed = Math.Min(unit.Speed + 50, 600);
                }
                else if (unit.Z < nearest.Z)
                {
                    // 低位劣势：爬升换能量
                    unit.Z = Math.Min(unit.Z + 1000, 20000);
                    unit.Speed = Math.Max(unit.Speed - 30, 200);
                }
                
                // 朝目标移动
                double speed = unit.Speed / 5;  // km/turn
                double dx = nearest.X - unit.X;
                double dy = nearest.Y - unit.Y;
                double distH = Math.Sqrt(dx*dx + dy*dy);
                if (distH > 50)
                {
                    unit.X += dx / distH * speed;
                    unit.Y += dy / distH * speed;
                }
            }
        }
        
        private void Detect3D(List<AircraftUnit3D> detectors, List<AircraftUnit3D> targets)
        {
            foreach (var detector in detectors.Where(d => d.Alive))
            {
                detector.DetectedTargets.Clear();
                
                foreach (var target in targets.Where(t => t.Alive))
                {
                    double dist = detector.Distance3D(target);
                    
                    // 3D探测：距离 + RCS + 高度差
                    double baseRange = 200 * Math.Pow(target.RCS, 0.25);
                    double heightFactor = detector.Z > target.Z ? 1.2 : 0.8;  // 高看低远
                    double detectRange = baseRange * heightFactor;
                    
                    if (dist < detectRange)
                    {
                        detector.DetectedTargets.Add(target);
                    }
                }
                
                if (detector.DetectedTargets.Count > 0)
                    Log.Add($"  {detector.Name}({detector.Z:F0}m) 发现{detector.DetectedTargets.Count}目标");
            }
        }
        
        private void Attack3D(List<AircraftUnit3D> attackers, List<AircraftUnit3D> targets)
        {
            foreach (var attacker in attackers.Where(a => a.Alive && a.Ammo > 0))
            {
                var target = attacker.DetectedTargets
                    .Where(t => t.Alive)
                    .OrderBy(t => attacker.Distance3D(t))
                    .FirstOrDefault();
                
                if (target == null) continue;
                
                double dist = attacker.Distance3D(target);
                if (dist > 150) continue;
                
                attacker.Ammo--;
                
                // 高度优势加成
                double heightAdv = attacker.Z > target.Z + 2000 ? 1.3 :
                                  attacker.Z < target.Z - 2000 ? 0.7 : 1.0;
                
                // 能量优势
                double energyAdv = attacker.Energy > target.Energy ? 1.2 : 0.9;
                
                double pk = 0.6 * (1 - dist / 150) * heightAdv * energyAdv;
                
                if (_rand.NextDouble() < pk)
                {
                    target.Alive = false;
                    Log.Add($"  🔥 {attacker.Name}({attacker.Z:F0}m) 击落 {target.Name}({target.Z:F0}m)！");
                }
                else
                {
                    Log.Add($"  {attacker.Name} 攻击 {target.Name} 脱靶");
                }
            }
        }
        
        public bool IsGameOver() => BlueForces.Count == 0 || RedForces.Count == 0 || Turn >= 15;
        
        public void PrintResult()
        {
            Console.WriteLine();
            Console.WriteLine("════ 3D博弈结果 ════");
            
            if (BlueForces.Count > RedForces.Count)
            {
                Console.WriteLine("蓝方胜！高空能量优势+F-22隐身");
                Console.WriteLine("关键: 高度优势带来的探测和攻击加成");
            }
            else if (RedForces.Count > BlueForces.Count)
            {
                Console.WriteLine("红方胜！低空突防+数量优势");
                Console.WriteLine("关键: 低空躲避雷达+集中火力");
            }
            else
            {
                Console.WriteLine("平局");
            }
            
            Console.WriteLine($"最终: 蓝{BlueForces.Count} vs 红{RedForces.Count}");
        }
        
        public void Run()
        {
            Console.Clear();
            SetupScenario();
            
            while (!IsGameOver())
                PlayTurn();
            
            foreach (var l in Log)
                Console.WriteLine(l);
            
            PrintResult();
        }
    }
    
    public class AircraftUnit3D
    {
        public string Name { get; set; }
        public string Side { get; set; }
        public string Type { get; set; }
        public double X, Y, Z;
        public double Speed;
        public double RCS;
        public int Ammo;
        public bool Alive { get; set; } = true;
        public List<AircraftUnit3D> DetectedTargets { get; } = new();
        
        public double Energy => Z * 9.81 + 0.5 * Speed * Speed;
        
        public double Distance3D(AircraftUnit3D other)
        {
            double dx = X - other.X;
            double dy = Y - other.Y;
            double dz = Z - other.Z;
            return Math.Sqrt(dx*dx + dy*dy + dz*dz);
        }
    }
}
