using System;
using System.Collections.Generic;
using UnityEngine;

namespace DroneSim.Algorithms
{
    /// <summary>
    /// 通用粒子群优化算法
    /// 独立于任何具体场景
    /// </summary>
    public class PsoOptimizer
    {
        private System.Random rng;
        private int particleCount;
        private int dimension;
        private float[] lowerBounds;
        private float[] upperBounds;
        
        public PsoOptimizer(int particles, int dimensions, float[] lb, float[] ub, int seed = 42)
        {
            rng = new System.Random(seed);
            particleCount = particles;
            dimension = dimensions;
            lowerBounds = lb;
            upperBounds = ub;
        }
        
        /// <summary>
        /// 优化函数（返回最优解）
        /// </summary>
        public float[] Optimize(Func<float[], float> fitnessFunc, int iterations = 100)
        {
            // 初始化粒子
            var positions = new float[particleCount][];
            var velocities = new float[particleCount][];
            var personalBest = new float[particleCount][];
            var personalBestFitness = new float[particleCount];
            var globalBest = new float[dimension];
            var globalBestFitness = float.MinValue;
            
            for (int p = 0; p < particleCount; p++)
            {
                positions[p] = new float[dimension];
                velocities[p] = new float[dimension];
                for (int d = 0; d < dimension; d++)
                {
                    positions[p][d] = lowerBounds[d] + (float)rng.NextDouble() * (upperBounds[d] - lowerBounds[d]);
                }
                personalBest[p] = (float[])positions[p].Clone();
                personalBestFitness[p] = fitnessFunc(positions[p]);
                
                if (personalBestFitness[p] > globalBestFitness)
                {
                    globalBestFitness = personalBestFitness[p];
                    globalBest = (float[])positions[p].Clone();
                }
            }
            
            // 迭代
            for (int iter = 0; iter < iterations; iter++)
            {
                float w = 0.7f, c1 = 1.5f, c2 = 1.5f;
                
                for (int p = 0; p < particleCount; p++)
                {
                    for (int d = 0; d < dimension; d++)
                    {
                        float r1 = (float)rng.NextDouble();
                        float r2 = (float)rng.NextDouble();
                        
                        velocities[p][d] = w * velocities[p][d] +
                            c1 * r1 * (personalBest[p][d] - positions[p][d]) +
                            c2 * r2 * (globalBest[d] - positions[p][d]);
                        
                        positions[p][d] += velocities[p][d];
                        positions[p][d] = Mathf.Clamp(positions[p][d], lowerBounds[d], upperBounds[d]);
                    }
                    
                    float fitness = fitnessFunc(positions[p]);
                    if (fitness > personalBestFitness[p])
                    {
                        personalBestFitness[p] = fitness;
                        personalBest[p] = (float[])positions[p].Clone();
                        
                        if (fitness > globalBestFitness)
                        {
                            globalBestFitness = fitness;
                            globalBest = (float[])positions[p].Clone();
                        }
                    }
                }
            }
            
            return globalBest;
        }
    }
}