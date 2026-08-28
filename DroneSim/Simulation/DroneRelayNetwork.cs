using System;
using System.Collections.Generic;
using UnityEngine;

namespace DroneSim.Simulation
{
    /// <summary>
    /// 无人机通信中继网络
    /// 复刻数学建模：无人机作为通信节点覆盖地面用户
    /// </summary>
    public class DroneRelayNetwork
    {
        // 通信参数
        public float DroneAltitude = 100f;      // 无人机高度
        public float CoverageRadius = 500f;      // 单机覆盖半径
        public float TransmitPower = 26f;        // dBm
        public float Frequency = 2.4f;           // GHz
        public float Bandwidth = 20f;            // MHz
        
        // 用户分布
        private List<Vector3> groundUsers = new();
        
        public DroneRelayNetwork()
        {
            GenerateGroundUsers(100);
        }
        
        /// <summary>
        /// 生成随机地面用户
        /// </summary>
        private void GenerateGroundUsers(int count)
        {
            var rng = new System.Random(42);
            for (int i = 0; i < count; i++)
            {
                float x = (float)rng.NextDouble() * 2000f;
                float z = (float)rng.NextDouble() * 2000f;
                groundUsers.Add(new Vector3(x, 0f, z));
            }
        }
        
        /// <summary>
        /// 计算路径损耗（自由空间模型）
        /// L = 20log10(d) + 20log10(f) + 32.44
        /// </summary>
        public float CalculatePathLoss(Vector3 dronePos, Vector3 userPos)
        {
            float distance = Vector3.Distance(dronePos, userPos);
            float frequencyMHz = Frequency * 1000f;
            float pathLoss = 20f * Mathf.Log10(distance / 1000f) + 20f * Mathf.Log10(frequencyMHz) + 32.44f;
            return pathLoss;
        }
        
        /// <summary>
        /// 计算接收信号强度
        /// RSSI = TxPower - PathLoss
        /// </summary>
        public float CalculateRssi(Vector3 dronePos, Vector3 userPos)
        {
            float pathLoss = CalculatePathLoss(dronePos, userPos);
            return TransmitPower - pathLoss;
        }
        
        /// <summary>
        /// 检查用户是否在覆盖范围内
        /// </summary>
        public bool IsCovered(Vector3 dronePos, Vector3 userPos, float rssiThreshold = -90f)
        {
            return CalculateRssi(dronePos, userPos) >= rssiThreshold;
        }
        
        /// <summary>
        /// 计算覆盖率
        /// </summary>
        public float CalculateCoverageRate(Vector3 dronePos)
        {
            int covered = 0;
            foreach (var user in groundUsers)
            {
                if (IsCovered(dronePos, user))
                    covered++;
            }
            return covered / (float)groundUsers.Count;
        }
        
        /// <summary>
        /// 优化无人机位置（贪心算法）
        /// </summary>
        public Vector3 OptimizeDronePosition()
        {
            Vector3 bestPos = new Vector3(1000f, DroneAltitude, 1000f);
            float bestCoverage = CalculateCoverageRate(bestPos);
            
            // 简单网格搜索
            for (float x = 0f; x <= 2000f; x += 200f)
            {
                for (float z = 0f; z <= 2000f; z += 200f)
                {
                    Vector3 candidate = new Vector3(x, DroneAltitude, z);
                    float coverage = CalculateCoverageRate(candidate);
                    if (coverage > bestCoverage)
                    {
                        bestCoverage = coverage;
                        bestPos = candidate;
                    }
                }
            }
            
            return bestPos;
        }
        
        /// <summary>
        /// 多无人机部署优化
        /// </summary>
        public void DeployMultipleDrones(int droneCount)
        {
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine("  无人机通信中继网络部署");
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine();
            Console.WriteLine("  地面用户数: " + groundUsers.Count);
            Console.WriteLine("  无人机数量: " + droneCount);
            Console.WriteLine("  单机覆盖半径: " + CoverageRadius + "m");
            Console.WriteLine();
            
            // 简单部署：均匀分布
            var drones = new List<Vector3>();
            int gridSize = (int)Math.Ceiling(Math.Sqrt(droneCount));
            float spacing = 2000f / gridSize;
            
            for (int i = 0; i < droneCount; i++)
            {
                int row = i / gridSize;
                int col = i % gridSize;
                float x = (col + 0.5f) * spacing;
                float z = (row + 0.5f) * spacing;
                drones.Add(new Vector3(x, DroneAltitude, z));
            }
            
            // 计算整体覆盖率
            int totalCovered = 0;
            foreach (var user in groundUsers)
            {
                bool covered = false;
                foreach (var drone in drones)
                {
                    if (IsCovered(drone, user))
                    {
                        covered = true;
                        break;
                    }
                }
                if (covered) totalCovered++;
            }
            
            float coverageRate = totalCovered / (float)groundUsers.Count;
            
            Console.WriteLine("  无人机部署位置:");
            for (int i = 0; i < drones.Count; i++)
                Console.WriteLine("    Drone " + (i+1) + ": (" + drones[i].x.ToString("F0") + ", " + drones[i].y.ToString("F0") + ", " + drones[i].z.ToString("F0") + ")");
            
            Console.WriteLine();
            Console.WriteLine("  覆盖率: " + (coverageRate * 100).ToString("F1") + "%");
            Console.WriteLine("  覆盖用户: " + totalCovered + "/" + groundUsers.Count);
            Console.WriteLine();
            
            // 信号质量统计
            float avgRssi = 0f;
            int rssiCount = 0;
            foreach (var user in groundUsers)
            {
                float bestRssi = float.MinValue;
                foreach (var drone in drones)
                {
                    float rssi = CalculateRssi(drone, user);
                    bestRssi = Mathf.Max(bestRssi, rssi);
                }
                avgRssi += bestRssi;
                rssiCount++;
            }
            avgRssi /= rssiCount;
            
            Console.WriteLine("  平均接收信号强度: " + avgRssi.ToString("F1") + " dBm");
            Console.WriteLine("  信号质量评级: " + (avgRssi > -70f ? "优秀" : avgRssi > -85f ? "良好" : "一般"));
            Console.WriteLine();
        }
        
        /// <summary>
        /// 对比不同无人机数量的覆盖效果
        /// </summary>
        public void CompareDroneCounts()
        {
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine("  无人机数量 vs 覆盖率");
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine();
            Console.WriteLine("Drone Count  Coverage Rate  Avg RSSI");
            Console.WriteLine("-----------  -------------  --------");
            
            for (int count = 1; count <= 10; count++)
            {
                var drones = new List<Vector3>();
                int gridSize = (int)Math.Ceiling(Math.Sqrt(count));
                float spacing = 2000f / gridSize;
                
                for (int i = 0; i < count; i++)
                {
                    int row = i / gridSize;
                    int col = i % gridSize;
                    drones.Add(new Vector3((col + 0.5f) * spacing, DroneAltitude, (row + 0.5f) * spacing));
                }
                
                int covered = 0;
                float totalRssi = 0f;
                foreach (var user in groundUsers)
                {
                    float bestRssi = float.MinValue;
                    bool isCovered = false;
                    foreach (var drone in drones)
                    {
                        float rssi = CalculateRssi(drone, user);
                        bestRssi = Mathf.Max(bestRssi, rssi);
                        if (rssi >= -90f) isCovered = true;
                    }
                    if (isCovered) covered++;
                    totalRssi += bestRssi;
                }
                
                float rate = covered / (float)groundUsers.Count;
                float avgRssi = totalRssi / groundUsers.Count;
                Console.WriteLine(
                    count.ToString().PadLeft(9) + "  " +
                    (rate * 100).ToString("F1").PadLeft(10) + "%  " +
                    avgRssi.ToString("F1").PadLeft(6) + " dBm");
            }
            Console.WriteLine();
        }
    }
}