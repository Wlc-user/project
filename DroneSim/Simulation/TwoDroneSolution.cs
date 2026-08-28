using System;
using UnityEngine;

namespace DroneSim.Simulation
{
    /// <summary>
    /// 两架无人机最优覆盖解
    /// 数学建模经典结论：对称放置，最少2架
    /// </summary>
    public class TwoDroneSolution
    {
        public float RegionRadius = 1000f;
        public float DroneAltitude = 100f;
        public float UserReceiverSensitivity = -95f;  // dBm
        
        /// <summary>
        /// 计算单架无人机的有效覆盖半径
        /// 基于自由空间路径损耗 + 接收灵敏度
        /// </summary>
        public float CalculateEffectiveRadius(float droneAltitude)
        {
            // 无人机到覆盖边缘用户的距离
            // 路径损耗模型：L = 20log10(d_km) + 20log10(f_MHz) + 32.44
            // RSSI = TxPower - L >= Sensitivity
            // → 最大距离 d_max = 10^((TxPower - Sensitivity - 32.44 - 20log10(f)) / 20)
            
            float txPower = 26f;      // dBm
            float frequencyMHz = 2400f;
            float maxPathLoss = txPower - UserReceiverSensitivity;
            // maxPathLoss = 20log10(d_km) + 20log10(2400) + 32.44
            // 20log10(d_km) = maxPathLoss - 20log10(2400) - 32.44
            // d_km = 10^(.../20)
            
            float logTerm = (maxPathLoss - 20f * Mathf.Log10(frequencyMHz) - 32.44f) / 20f;
            float maxDistanceKm = Mathf.Pow(10f, logTerm);
            float maxDistanceM = maxDistanceKm * 1000f;
            
            // 地面覆盖半径：sqrt(d_max² - h²)
            float groundRadius = Mathf.Sqrt(
                Mathf.Max(maxDistanceM * maxDistanceM - droneAltitude * droneAltitude, 0f));
            
            return groundRadius;
        }
        
        /// <summary>
        /// 两架无人机最优部署
        /// 对称放置在圆心两侧
        /// </summary>
        public void SolveTwoDroneOptimal()
        {
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine("  两架无人机最优覆盖解");
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine();
            Console.WriteLine("  区域半径: " + RegionRadius + "m");
            Console.WriteLine("  无人机高度: " + DroneAltitude + "m");
            Console.WriteLine();
            
            // 计算不同高度的覆盖半径
            Console.WriteLine("  高度分析:");
            Console.WriteLine("  Altitude(m)  CoverageRadius(m)  MinDrones(理论)");
            Console.WriteLine("  -----------  ----------------  --------------");
            
            float[] altitudes = { 50f, 100f, 150f, 200f, 300f, 500f };
            foreach (float alt in altitudes)
            {
                float coverageR = CalculateEffectiveRadius(alt);
                // 理论最少：面积比
                int minDrones = Math.Max(1, (int)Math.Ceiling(
                    (RegionRadius * RegionRadius) / (coverageR * coverageR)));
                Console.WriteLine(
                    "  " + alt.ToString("F0").PadLeft(7) + "  " +
                    coverageR.ToString("F0").PadLeft(13) + "  " +
                    minDrones.ToString().PadLeft(12));
            }
            Console.WriteLine();
            
            // 两架无人机最优位置
            float effectiveR = CalculateEffectiveRadius(DroneAltitude);
            Console.WriteLine("  有效覆盖半径(" + DroneAltitude + "m高度): " + effectiveR.ToString("F0") + "m");
            Console.WriteLine();
            
            // 对称放置：两圆心距区域中心偏移 d
            // 最优：两覆盖圆相交刚好覆盖整个区域
            // 覆盖圆半径 R_cover，区域半径 R_region
            // 当 R_cover >= R_region / sqrt(2) 时，2架对称放置即可全覆盖
            float requiredR = RegionRadius / Mathf.Sqrt(2f);
            float droneOffset = RegionRadius / Mathf.Sqrt(2f);
            
            var drone1 = new Vector3(1000f - droneOffset, DroneAltitude, 1000f);
            var drone2 = new Vector3(1000f + droneOffset, DroneAltitude, 1000f);
            
            Console.WriteLine("  最优部署（对称放置）:");
            Console.WriteLine("    Drone 1: (" + drone1.x.ToString("F0") + ", " + drone1.z.ToString("F0") + ")");
            Console.WriteLine("    Drone 2: (" + drone2.x.ToString("F0") + ", " + drone2.z.ToString("F0") + ")");
            Console.WriteLine();
            
            // 验证覆盖
            float verification = VerifyCoverage(drone1, drone2, effectiveR);
            Console.WriteLine("  覆盖率验证: " + (verification * 100).ToString("F1") + "%");
            Console.WriteLine();
            
            if (effectiveR >= requiredR)
                Console.WriteLine("  [结论] 两架无人机可以完全覆盖圆形区域！");
            else
                Console.WriteLine("  [结论] 需要更多无人机（当前高度覆盖半径不足）");
            
            Console.WriteLine();
            Console.WriteLine("  数学推导:");
            Console.WriteLine("    覆盖圆半径 R_c >= 区域半径 R_r / √2");
            Console.WriteLine("    R_c = " + effectiveR.ToString("F0") + "m, R_r/√2 = " + requiredR.ToString("F0") + "m");
            Console.WriteLine("    条件" + (effectiveR >= requiredR ? "满足 ✓" : "不满足 ✗"));
            Console.WriteLine();
        }
        
        /// <summary>
        /// 验证覆盖率（蒙特卡洛采样）
        /// </summary>
        private float VerifyCoverage(Vector3 drone1, Vector3 drone2, float coverageR)
        {
            int total = 10000;
            int covered = 0;
            var rng = new System.Random(42);
            
            for (int i = 0; i < total; i++)
            {
                float r = RegionRadius * Mathf.Sqrt((float)rng.NextDouble());
                float theta = (float)rng.NextDouble() * 2f * Mathf.PI;
                var user = new Vector3(
                    1000f + r * Mathf.Cos(theta),
                    0f,
                    1000f + r * Mathf.Sin(theta));
                
                if (Vector3.Distance(user, drone1) <= coverageR ||
                    Vector3.Distance(user, drone2) <= coverageR)
                    covered++;
            }
            
            return covered / (float)total;
        }
    }
}