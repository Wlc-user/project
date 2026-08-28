using System;
using UnityEngine;
using DroneSim.Algorithms;

namespace DroneSim.Scenarios
{
    /// <summary>
    /// 通信中继覆盖场景
    /// 独立实现，专注数学问题本身
    /// </summary>
    public class RelayCoverageScenario : DroneSim.Framework.Service.IScenario
    {
        public float RegionRadius = 1000f;
        public float DroneAltitude = 100f;
        public float CoverageRadius = 800f;
        
        private Vector3[] groundUsers;
        
        public void Initialize(int userCount = 100)
        {
            var rng = new System.Random(42);
            groundUsers = new Vector3[userCount];
            for (int i = 0; i < userCount; i++)
            {
                float r = RegionRadius * Mathf.Sqrt((float)rng.NextDouble());
                float theta = (float)rng.NextDouble() * 2f * Mathf.PI;
                groundUsers[i] = new Vector3(
                    1000f + r * Mathf.Cos(theta), 0f, 1000f + r * Mathf.Sin(theta));
            }
        }
        
        /// <summary>
        /// 运行场景仿真
        /// </summary>
        public void Run()
        {
            Initialize();
            
            Console.WriteLine("══════════════════════════════════════");
            Console.WriteLine("  通信中继覆盖场景");
            Console.WriteLine("══════════════════════════════════════");
            Console.WriteLine();
            
            // 用PSO优化无人机部署
            var pso = new PsoOptimizer(
                particles: 30,
                dimensions: 4,  // 2架无人机×(x,z)
                lb: new float[] { 0f, 0f, 0f, 0f },
                ub: new float[] { 2000f, 2000f, 2000f, 2000f });
            
            float[] optimal = pso.Optimize(fitness =>
            {
                var d1 = new Vector3(fitness[0], DroneAltitude, fitness[1]);
                var d2 = new Vector3(fitness[2], DroneAltitude, fitness[3]);
                return CalculateCoverage(d1, d2);
            }, iterations: 50);
            
            var drone1 = new Vector3(optimal[0], DroneAltitude, optimal[1]);
            var drone2 = new Vector3(optimal[2], DroneAltitude, optimal[3]);
            
            float coverage = CalculateCoverage(drone1, drone2);
            
            Console.WriteLine("  PSO优化结果:");
            Console.WriteLine("    Drone 1: (" + drone1.x.ToString("F0") + ", " + drone1.z.ToString("F0") + ")");
            Console.WriteLine("    Drone 2: (" + drone2.x.ToString("F0") + ", " + drone2.z.ToString("F0") + ")");
            Console.WriteLine("    覆盖率: " + (coverage * 100).ToString("F1") + "%");
            Console.WriteLine();
        }
        
        private float CalculateCoverage(Vector3 d1, Vector3 d2)
        {
            int covered = 0;
            foreach (var user in groundUsers)
            {
                if (Vector3.Distance(user, d1) <= CoverageRadius ||
                    Vector3.Distance(user, d2) <= CoverageRadius)
                    covered++;
            }
            return covered / (float)groundUsers.Length;
        }
    }
}