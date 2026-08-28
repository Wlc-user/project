using System;
using System.Collections.Generic;
using System.Linq;

namespace ShipSim
{
    /// <summary>
    /// 雷达实测驱动的闭环系统
    /// 感知（雷达返回数据）→ 决策 → 行动 → 雷达再测 → 闭环
    /// </summary>
    public class RadarClosedLoop
    {
        // ============ 真实目标（隐藏状态） ============
        public class TrueTarget
        {
            public double X, Y, Z;
            public double Vx, Vy, Vz;
            public double RCS;
            public string AircraftType;
        }
        
        // ============ 雷达实测（带噪声的观测） ============
        public class RadarMeasurement
        {
            public double Range;
            public double Azimuth;
            public double Elevation;
            public double DopplerHz;
            public double RCS;
            public double SNR;  // 信噪比
        }
        
        /// <summary>
        /// 雷达扫描：真实目标→实测数据（加噪声）
        /// </summary>
        public RadarMeasurement RadarScan(TrueTarget target, double ownX, double ownY, double ownZ, Random rand)
        {
            // 相对位置
            double dx = target.X - ownX;
            double dy = target.Y - ownY;
            double dz = target.Z - ownZ;
            double range = Math.Sqrt(dx*dx + dy*dy + dz*dz);
            
            // 相对速度（径向分量）
            double rHatX = dx / range, rHatY = dy / range, rHatZ = dz / range;
            double radialVel = target.Vx*rHatX + target.Vy*rHatY + target.Vz*rHatZ;
            
            // 多普勒
            double doppler = 2 * radialVel * 10e9 / 3e8;
            
            // 信噪比（RCS影响）
            double snr = 20 * Math.Log10(target.RCS) + 40;  // 简化
            
            // 加测量噪声
            double rangeNoise = (rand.NextDouble()-0.5) * 100;    // ±50m
            double azNoise = (rand.NextDouble()-0.5) * 0.01;     // ±0.5°
            double elevNoise = (rand.NextDouble()-0.5) * 0.01;
            double dopplerNoise = (rand.NextDouble()-0.5) * 200; // ±100Hz
            double rcsNoise = (rand.NextDouble()-0.5) * 3;       // ±1.5dB
            
            return new RadarMeasurement
            {
                Range = range + rangeNoise,
                Azimuth = Math.Atan2(dy, dx) + azNoise,
                Elevation = Math.Atan2(dz, Math.Sqrt(dx*dx+dy*dy)) + elevNoise,
                DopplerHz = doppler + dopplerNoise,
                RCS = target.RCS * Math.Pow(10, rcsNoise/10),
                SNR = snr + rcsNoise
            };
        }
        
        /// <summary>
        /// 闭环循环：实测→决策→行动→再实测
        /// </summary>
        public void RunRadarClosedLoop(int iterations)
        {
            Console.WriteLine("======== 雷达实测闭环系统 ========");
            Console.WriteLine();
            
            var rand = new Random(42);
            
            // 真实目标（我方不知道）
            var target = new TrueTarget
            {
                X = 80000, Y = 50000, Z = 8000,
                Vx = -300, Vy = -200, Vz = 0,
                RCS = 3.0,
                AircraftType = "Su-27"
            };
            
            // 我方状态
            double ownX = 0, ownY = 0, ownZ = 8000;
            double ownVx = 400, ownVy = 300, ownVz = 0;
            double ownAmmo = 8;
            double ownHealth = 100;
            
            Console.WriteLine($"真实目标: {target.AircraftType} @ ({target.X:F0}, {target.Y:F0})");
            Console.WriteLine($"我方初始: ({ownX:F0}, {ownY:F0})");
            Console.WriteLine();
            
            Console.WriteLine($"{"轮",-4} {"实测距离km",-12} {"实测多普勒",-12} {"实测RCS",-8} {"SNR",-8} {"决策",-10} {"行动后距离"}");
            Console.WriteLine(new string('-', 75));
            
            for (int i = 0; i < iterations; i++)
            {
                // ============ 1. 雷达实测 ============
                var measurement = RadarScan(target, ownX, ownY, ownZ, rand);
                
                // ============ 2. 基于实测决策 ============
                string decision;
                if (measurement.SNR < 10)
                    decision = "搜索（信号弱）";
                else if (measurement.Range < 30000)
                    decision = "攻击（近距）";
                else if (measurement.Range < 60000)
                    decision = "接近（中距）";
                else
                    decision = "跟踪（远距）";
                
                // ============ 3. 行动（改变我方位置） ============
                if (decision.Contains("攻击")) {
                    ownX += ownVx * 0.1;
                    ownY += ownVy * 0.1;
                    if (ownAmmo > 0) ownAmmo--;
                }
                else if (decision.Contains("接近")) {
                    ownX += ownVx * 0.05;
                    ownY += ownVy * 0.05;
                }
                else if (decision.Contains("跟踪")) {
                    ownX += ownVx * 0.02;
                    ownY += ownVy * 0.02;
                }
                
                // 目标也在移动
                target.X += target.Vx * 0.1;
                target.Y += target.Vy * 0.1;
                
                // ============ 4. 再实测（验证行动效果） ============
                var newMeasurement = RadarScan(target, ownX, ownY, ownZ, rand);
                
                Console.WriteLine($"{i,-4} {measurement.Range/1000,-12:F1} {measurement.DopplerHz,-12:F0} {measurement.RCS,-8:F1} {measurement.SNR,-8:F1} {decision,-10} {newMeasurement.Range/1000:F1}km");
                
                // 结束条件
                if (newMeasurement.Range < 5000) {
                    Console.WriteLine("→ 进入攻击范围！");
                    break;
                }
                if (ownAmmo <= 0) {
                    Console.WriteLine("→ 弹药耗尽！");
                    break;
                }
            }
            
            Console.WriteLine();
            Console.WriteLine("-- 闭环分析 --");
            Console.WriteLine("雷达实测数据驱动：");
            Console.WriteLine("  1. 每轮先雷达扫描（加噪声）");
            Console.WriteLine("  2. 基于实测SNR/Range决策");
            Console.WriteLine("  3. 行动后再扫描（验证效果）");
            Console.WriteLine("  4. 实测驱动闭环，不是假设驱动");
        }
    }
}