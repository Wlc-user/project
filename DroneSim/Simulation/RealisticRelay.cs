using System;
using System.Collections.Generic;
using UnityEngine;

namespace DroneSim.Simulation
{
    /// <summary>
    /// 真实无人机通信中继（含干扰+阴影+能耗）
    /// </summary>
    public class RealisticRelay
    {
        private List<Vector3> users = new();
        private System.Random rng = new(42);
        
        // 真实信道参数
        public float ShadowFadingStd = 8f;  // 阴影衰落标准差(dB)
        public float InterferenceFactor = 0.3f;  // 干扰因子
        public float DronePower = 26f;  // dBm
        public float NoiseFloor = -95f;  // dBm
        
        public RealisticRelay()
        {
            // 生成移动用户
            for (int i = 0; i < 50; i++)
            {
                users.Add(new Vector3(
                    (float)rng.NextDouble() * 2000f,
                    0f,
                    (float)rng.NextDouble() * 2000f));
            }
        }
        
        /// <summary>
        /// 真实路径损耗（含阴影）
        /// </summary>
        public float RealPathLoss(Vector3 drone, Vector3 user)
        {
            float dist = Vector3.Distance(drone, user);
            float freeSpace = 20f * Mathf.Log10(dist / 1000f) + 20f * Mathf.Log10(2400f) + 32.44f;
            float shadow = ShadowFadingStd * Gauss();
            return freeSpace + shadow;
        }
        
        /// <summary>
        /// 真实SINR计算（含干扰）
        /// </summary>
        public float CalculateSinr(Vector3 drone, Vector3 user, List<Vector3> allDrones)
        {
            float signal = DronePower - RealPathLoss(drone, user);
            
            // 干扰：其他无人机的信号
            float interference = 0f;
            foreach (var otherDrone in allDrones)
            {
                if (Vector3.Distance(otherDrone, drone) < 0.01f) continue;
                float interfRssi = DronePower - RealPathLoss(otherDrone, user);
                interference += Mathf.Pow(10f, interfRssi / 10f);
            }
            
            float signalPower = Mathf.Pow(10f, signal / 10f);
            float noisePower = Mathf.Pow(10f, NoiseFloor / 10f);
            float sinr = 10f * Mathf.Log10(signalPower / (interference + noisePower));
            
            return sinr;
        }
        
        /// <summary>
        /// 能耗模型
        /// </summary>
        public float CalculateEnergy(Vector3 from, Vector3 to, float speed)
        {
            float distance = Vector3.Distance(from, to);
            float moveTime = distance / speed;
            float movePower = 200f;  // 移动功率(W)
            float hoverPower = 80f;  // 悬停功率(W)
            return movePower * moveTime + hoverPower * 60f;  // +悬停1分钟
        }
        
        /// <summary>
        /// 粒子群优化（PSO）部署
        /// </summary>
        public List<Vector3> OptimizeDeployment(int droneCount, int iterations = 50)
        {
            int particles = 30;
            var positions = new List<List<Vector3>>();
            var velocities = new List<List<Vector3>>();
            var bestPositions = new List<List<Vector3>>();
            var bestFitness = new List<float>();
            
            // 初始化粒子
            for (int p = 0; p < particles; p++)
            {
                var pos = new List<Vector3>();
                var vel = new List<Vector3>();
                for (int d = 0; d < droneCount; d++)
                {
                    pos.Add(new Vector3(
                        (float)rng.NextDouble() * 2000f, 100f, (float)rng.NextDouble() * 2000f));
                    vel.Add(new Vector3(0f, 0f, 0f));
                }
                positions.Add(pos);
                velocities.Add(vel);
                bestPositions.Add(new List<Vector3>(pos));
                bestFitness.Add(CalculateFitness(pos));
            }
            
            // PSO迭代
            for (int iter = 0; iter < iterations; iter++)
            {
                for (int p = 0; p < particles; p++)
                {
                    for (int d = 0; d < droneCount; d++)
                    {
                        // 速度更新
                        float w = 0.7f, c1 = 1.5f, c2 = 1.5f;
                        var vel = velocities[p][d];
                        var newVel = new Vector3(
                            w * vel.x + c1 * (float)rng.NextDouble() * (bestPositions[p][d].x - positions[p][d].x) +
                                c2 * (float)rng.NextDouble() * (bestPositions[0][d].x - positions[p][d].x),
                            0f,
                            w * vel.z + c1 * (float)rng.NextDouble() * (bestPositions[p][d].z - positions[p][d].z) +
                                c2 * (float)rng.NextDouble() * (bestPositions[0][d].z - positions[p][d].z));
                        velocities[p][d] = newVel;
                        
                        // 位置更新
                        var newPos = positions[p][d] + new Vector3(newVel.x, 0f, newVel.z) * 0.1f;
                        newPos.x = Mathf.Clamp(newPos.x, 0f, 2000f);
                        newPos.z = Mathf.Clamp(newPos.z, 0f, 2000f);
                        newPos.y = 100f;
                        positions[p][d] = newPos;
                    }
                    
                    float fitness = CalculateFitness(positions[p]);
                    if (fitness > bestFitness[p])
                    {
                        bestFitness[p] = fitness;
                        bestPositions[p] = new List<Vector3>(positions[p]);
                    }
                }
            }
            
            // 返回最优部署
            int bestIndex = 0;
            for (int p = 1; p < particles; p++)
                if (bestFitness[p] > bestFitness[bestIndex])
                    bestIndex = p;
            
            return bestPositions[bestIndex];
        }
        
        /// <summary>
        /// 适应度函数：覆盖率 × 信号质量 - 能耗
        /// </summary>
        private float CalculateFitness(List<Vector3> drones)
        {
            int covered = 0;
            float totalSinr = 0f;
            float totalEnergy = 0f;
            
            foreach (var user in users)
            {
                float bestSinr = float.MinValue;
                Vector3 bestDrone = drones[0];
                foreach (var drone in drones)
                {
                    float sinr = CalculateSinr(drone, user, drones);
                    if (sinr > bestSinr)
                    {
                        bestSinr = sinr;
                        bestDrone = drone;
                    }
                }
                
                if (bestSinr > 0f)  // SINR > 0dB视为覆盖
                    covered++;
                totalSinr += bestSinr;
            }
            
            float coverageRate = covered / (float)users.Count;
            float avgSinr = totalSinr / users.Count;
            
            return coverageRate * 100f + avgSinr / 10f;  // 加权组合
        }
        
        private float Gauss()
        {
            double u1 = 1.0 - rng.NextDouble();
            double u2 = 1.0 - rng.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2));
        }
        
        /// <summary>
        /// 对比：均匀部署 vs PSO优化部署
        /// </summary>
        public void CompareDeployment()
        {
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine("  部署策略对比：均匀 vs PSO优化");
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine();
            
            int droneCount = 4;
            
            // 均匀部署
            var uniformDrones = new List<Vector3>();
            int gridSize = 2;
            for (int i = 0; i < droneCount; i++)
            {
                int row = i / gridSize;
                int col = i % gridSize;
                uniformDrones.Add(new Vector3((col + 0.5f) * 1000f, 100f, (row + 0.5f) * 1000f));
            }
            
            // PSO优化部署
            var psoDrones = OptimizeDeployment(droneCount, 30);
            
            // 对比
            float uniformCoverage = CalculateCoverageWithInterference(uniformDrones);
            float psoCoverage = CalculateCoverageWithInterference(psoDrones);
            
            Console.WriteLine("Deployment    Coverage    Avg SINR");
            Console.WriteLine("-----------   --------    --------");
            Console.WriteLine("Uniform       " + (uniformCoverage * 100).ToString("F1") + "%     " + 
                CalculateAvgSinr(uniformDrones).ToString("F1") + " dB");
            Console.WriteLine("PSO Optimized " + (psoCoverage * 100).ToString("F1") + "%     " + 
                CalculateAvgSinr(psoDrones).ToString("F1") + " dB");
            Console.WriteLine();
            
            Console.WriteLine("PSO优化后无人机位置:");
            for (int i = 0; i < psoDrones.Count; i++)
                Console.WriteLine("  Drone " + (i+1) + ": (" + psoDrones[i].x.ToString("F0") + ", " + psoDrones[i].z.ToString("F0") + ")");
            Console.WriteLine();
        }
        
        private float CalculateCoverageWithInterference(List<Vector3> drones)
        {
            int covered = 0;
            foreach (var user in users)
            {
                float bestSinr = float.MinValue;
                foreach (var drone in drones)
                {
                    float sinr = CalculateSinr(drone, user, drones);
                    bestSinr = Mathf.Max(bestSinr, sinr);
                }
                if (bestSinr > 0f) covered++;
            }
            return covered / (float)users.Count;
        }
        
        private float CalculateAvgSinr(List<Vector3> drones)
        {
            float totalSinr = 0f;
            foreach (var user in users)
            {
                float bestSinr = float.MinValue;
                foreach (var drone in drones)
                {
                    float sinr = CalculateSinr(drone, user, drones);
                    bestSinr = Mathf.Max(bestSinr, sinr);
                }
                totalSinr += bestSinr;
            }
            return totalSinr / users.Count;
        }
    }
}