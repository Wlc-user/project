using System;
using System.Collections.Generic;
using System.Linq;

namespace ShipSim
{
    public class AircraftParams
    {
        public string Name;
        public double Speed, RCS, TurnRate, Radar, MissileRange;
        public int Missiles;
        public double ThrustWeightRatio;
    }
    
    /// <summary>
    /// 装备对比 + ODE/PDE + 非线性涌现 + 优化
    /// </summary>
    public class ComparisonWithODEPDE
    {
        // ============ ODE: 飞行轨迹（RK4） ============
        public double[] AircraftODE(double[] state, double thrust, double dragCoef)
        {
            double vx = state[3], vy = state[4], vz = state[5];
            double speed = Math.Sqrt(vx*vx + vy*vy + vz*vz);
            if (speed < 0.1) speed = 0.1;
            
            double ax = thrust * vx / speed - dragCoef * vx * speed;
            double ay = thrust * vy / speed - dragCoef * vy * speed;
            double az = thrust * vz / speed - dragCoef * vz * speed - 9.81;
            
            return new double[] { vx, vy, vz, ax, ay, az };
        }
        
        public List<double[]> IntegrateTrajectory(double[] initial, double thrust, double dragCoef, double dt, int steps)
        {
            var trajectory = new List<double[]>();
            double[] state = (double[])initial.Clone();
            trajectory.Add((double[])state.Clone());
            
            for (int i = 0; i < steps; i++)
            {
                double[] k1 = AircraftODE(state, thrust, dragCoef);
                double[] s2 = Add(state, Scale(k1, dt/2));
                double[] k2 = AircraftODE(s2, thrust, dragCoef);
                double[] s3 = Add(state, Scale(k2, dt/2));
                double[] k3 = AircraftODE(s3, thrust, dragCoef);
                double[] s4 = Add(state, Scale(k3, dt));
                double[] k4 = AircraftODE(s4, thrust, dragCoef);
                
                for (int j = 0; j < state.Length; j++)
                    state[j] += dt/6 * (k1[j] + 2*k2[j] + 2*k3[j] + k4[j]);
                
                trajectory.Add((double[])state.Clone());
            }
            return trajectory;
        }
        
        // ============ PDE: 环境场 ============
        public (double wind, double density, double turbulence) EnvironmentalField(double x, double y, double z, double t)
        {
            double wind = 10 * Math.Sin(x * 0.001 + t) * Math.Cos(y * 0.001) * Math.Exp(-z / 5000);
            double density = 1.225 * Math.Exp(-z / 8500);
            double turbulence = 5 * Math.Sin(x * 0.01 + t * 2) * Math.Cos(y * 0.01 - t);
            return (wind, density, turbulence);
        }
        
        // ============ 非线性涌现效能 ============
        public double EmergentEffectiveness(AircraftParams p)
        {
            // 感知 = 雷达 / RCS^0.25（雷达方程）
            double perception = p.Radar / Math.Pow(p.RCS, 0.25);
            
            // 攻击 = 感知 × 射程 × 弹药
            double attack = perception * p.MissileRange * p.Missiles;
            
            // 生存 = (1/RCS) × 速度
            double survival = (1.0 / p.RCS) * p.Speed;
            
            // 机动 = 转弯率 × 推重比
            double maneuver = p.TurnRate * p.ThrustWeightRatio;
            
            // 涌现 = 攻击^0.5 × 生存^0.5 × 机动^0.3（乘积形式）
            double emergent = Math.Pow(attack, 0.5) * Math.Pow(survival, 0.5) * Math.Pow(maneuver, 0.3);
            
            // 临界阈值（质变）
            if (p.RCS < 0.01) emergent *= 3;      // 隐身突防
            if (p.Speed > 600) emergent *= 1.5;   // 超巡
            if (p.Radar > 150) emergent *= 2;     // 远程先攻
            
            return emergent;
        }
        
        // ============ 蒙特卡洛对抗 ============
        public (double blueRate, double redRate) MonteCarloBattle(AircraftParams blue, AircraftParams red, int iterations)
        {
            double blueEff = EmergentEffectiveness(blue);
            double redEff = EmergentEffectiveness(red);
            
            int blueWins = 0, redWins = 0;
            var rand = new Random(42);
            
            for (int i = 0; i < iterations; i++)
            {
                double b = blueEff * (1 + (rand.NextDouble() - 0.5) * 0.3);
                double r = redEff * (1 + (rand.NextDouble() - 0.5) * 0.3);
                if (b > r) blueWins++; else redWins++;
            }
            
            return (blueWins * 100.0 / iterations, redWins * 100.0 / iterations);
        }
        
        // ============ 优化：找到最优改进方向 ============
        public void OptimizeWeakness(AircraftParams weak, AircraftParams strong)
        {
            Console.WriteLine("-- 弱点优化分析 --");
            Console.WriteLine();
            
            double baselineEff = EmergentEffectiveness(weak);
            Console.WriteLine($"当前效能: {baselineEff:E2}");
            Console.WriteLine();
            
            // 逐项改进，看哪项收益最大
            var improvements = new Dictionary<string, double>();
            
            // 改进RCS（降低10倍）
            var testRCS = new AircraftParams { Name = weak.Name, Speed = weak.Speed, RCS = weak.RCS/10, TurnRate = weak.TurnRate, Radar = weak.Radar, MissileRange = weak.MissileRange, Missiles = weak.Missiles, ThrustWeightRatio = weak.ThrustWeightRatio };
            improvements["RCS降低10倍"] = EmergentEffectiveness(testRCS) / baselineEff;
            
            // 改进雷达（提升50%）
            var testRadar = new AircraftParams { Name = weak.Name, Speed = weak.Speed, RCS = weak.RCS, TurnRate = weak.TurnRate, Radar = weak.Radar*1.5, MissileRange = weak.MissileRange, Missiles = weak.Missiles, ThrustWeightRatio = weak.ThrustWeightRatio };
            improvements["雷达提升50%"] = EmergentEffectiveness(testRadar) / baselineEff;
            
            // 改进速度（提升20%）
            var testSpeed = new AircraftParams { Name = weak.Name, Speed = weak.Speed*1.2, RCS = weak.RCS, TurnRate = weak.TurnRate, Radar = weak.Radar, MissileRange = weak.MissileRange, Missiles = weak.Missiles, ThrustWeightRatio = weak.ThrustWeightRatio };
            improvements["速度提升20%"] = EmergentEffectiveness(testSpeed) / baselineEff;
            
            // 改进弹药（增加50%）
            var testMissiles = new AircraftParams { Name = weak.Name, Speed = weak.Speed, RCS = weak.RCS, TurnRate = weak.TurnRate, Radar = weak.Radar, MissileRange = weak.MissileRange, Missiles = (int)(weak.Missiles*1.5), ThrustWeightRatio = weak.ThrustWeightRatio };
            improvements["弹药增加50%"] = EmergentEffectiveness(testMissiles) / baselineEff;
            
            // 排序输出
            Console.WriteLine($"{"改进项",-15} {"效能倍数",-10} {"优先级"}");
            Console.WriteLine(new string('-', 40));
            foreach (var kvp in improvements.OrderByDescending(kv => kv.Value))
            {
                string priority = kvp.Value > 2 ? "最高" : kvp.Value > 1.3 ? "高" : "中";
                Console.WriteLine($"{kvp.Key,-15} {kvp.Value,-10:F2}x {priority}");
            }
        }
        
        // ============ 完整演示 ============
        public void RunFullComparison()
        {
            Console.WriteLine("======== ODE/PDE装备对比+优化 ========");
            Console.WriteLine();
            
            // 装备参数
            var f22 = new AircraftParams { Name="F-22", Speed=670, RCS=0.0001, TurnRate=20, Radar=200, MissileRange=160, Missiles=8, ThrustWeightRatio=1.26 };
            var su57 = new AircraftParams { Name="Su-57", Speed=550, RCS=0.1, TurnRate=21, Radar=150, MissileRange=120, Missiles=6, ThrustWeightRatio=1.0 };
            var j20 = new AircraftParams { Name="J-20", Speed=600, RCS=0.001, TurnRate=18, Radar=180, MissileRange=150, Missiles=6, ThrustWeightRatio=1.0 };
            var f16 = new AircraftParams { Name="F-16", Speed=590, RCS=3.0, TurnRate=18, Radar=80, MissileRange=80, Missiles=6, ThrustWeightRatio=1.1 };
            
            // 1. 涌现效能对比
            Console.WriteLine("-- 1. 非线性涌现效能 --");
            Console.WriteLine($"{"机型",-8} {"感知",-10} {"攻击",-10} {"生存",-10} {"涌现效能"}");
            Console.WriteLine(new string('-', 55));
            
            var aircrafts = new[] { f22, su57, j20, f16 };
            foreach (var ac in aircrafts)
            {
                double perception = ac.Radar / Math.Pow(ac.RCS, 0.25);
                double attack = perception * ac.MissileRange * ac.Missiles;
                double survival = (1.0/ac.RCS) * ac.Speed;
                double emergent = EmergentEffectiveness(ac);
                Console.WriteLine($"{ac.Name,-8} {perception:E1} {attack:E1} {survival:E1} {emergent:E2}");
            }
            Console.WriteLine();
            
            // 2. 蒙特卡洛对抗
            Console.WriteLine("-- 2. 蒙特卡洛对抗 --");
            Console.WriteLine();
            
            var battles = new (AircraftParams blue, AircraftParams red)[]
            {
                (f22, su57), (f22, j20), (j20, su57), (f22, f16)
            };
            
            foreach (var (blue, red) in battles)
            {
                var (blueRate, redRate) = MonteCarloBattle(blue, red, 1000);
                Console.WriteLine($"{blue.Name} vs {red.Name}: {blue.Name}胜率{blueRate:F1}%");
            }
            Console.WriteLine();
            
            // 3. ODE轨迹
            Console.WriteLine("-- 3. ODE飞行轨迹（RK4积分） --");
            Console.WriteLine();
            
            var f22Traj = IntegrateTrajectory(new[] {0.0, 0, 8000, 400, 0, 0}, 1.0, 0.02, 0.5, 100);
            var su57Traj = IntegrateTrajectory(new[] {100000.0, 0, 8000, -350, 0, 0}, 1.0, 0.03, 0.5, 100);
            
            Console.WriteLine($"F-22: 起点({f22Traj[0][0]:F0},{f22Traj[0][2]:F0}) → 终点({f22Traj[100][0]:F0},{f22Traj[100][2]:F0})");
            Console.WriteLine($"Su-57: 起点({su57Traj[0][0]:F0},{su57Traj[0][2]:F0}) → 终点({su57Traj[100][0]:F0},{su57Traj[100][2]:F0})");
            Console.WriteLine();
            
            // 4. PDE环境
            Console.WriteLine("-- 4. PDE环境场 --");
            Console.WriteLine();
            Console.WriteLine($"{"高度",-8} {"风场",-10} {"密度",-10} {"湍流"}");
            for (double z = 0; z <= 15000; z += 5000)
            {
                var (wind, density, turb) = EnvironmentalField(50000, 30000, z, 10);
                Console.WriteLine($"{z,-8:F0} {wind,-10:F2} {density,-10:F4} {turb:F2}");
            }
            Console.WriteLine();
            
            // 5. 弱点优化
            Console.WriteLine("-- 5. Su-57弱点优化 --");
            Console.WriteLine();
            OptimizeWeakness(su57, f22);
        }
        
        private double[] Add(double[] a, double[] b)
        {
            var result = new double[a.Length];
            for (int i = 0; i < a.Length; i++) result[i] = a[i] + b[i];
            return result;
        }
        
        private double[] Scale(double[] a, double s)
        {
            var result = new double[a.Length];
            for (int i = 0; i < a.Length; i++) result[i] = a[i] * s;
            return result;
        }
    }
}