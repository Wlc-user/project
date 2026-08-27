using System;
using System.Collections.Generic;
using System.Linq;

namespace AirCombatSim.Combat
{
    /// <summary>
    /// 路径优化 - 逐步溯源找最优
    /// </summary>
    public class PathOptimizer
    {
        /// <summary>
        /// 优化步骤记录
        /// </summary>
        public class OptimizationStep
        {
            public int StepNumber { get; set; }
            public string Parameter { get; set; }
            public double OldValue { get; set; }
            public double NewValue { get; set; }
            public double FitnessBefore { get; set; }
            public double FitnessAfter { get; set; }
            public double Improvement { get; set; }
            public string Reason { get; set; }
        }
        
        /// <summary>
        /// 逐步优化（贪心+回溯）
        /// </summary>
        public List<OptimizationStep> OptimizeStepByStep(
            Config startConfig,
            Config targetConfig,
            Func<Config, double> fitness,
            int maxSteps = 20)
        {
            var steps = new List<OptimizationStep>();
            var current = startConfig.Clone();
            double currentFitness = fitness(current);
            double targetFitness = fitness(targetConfig);
            
            Console.WriteLine($"起点胜率: {currentFitness:P0}");
            Console.WriteLine($"目标胜率: {targetFitness:P0}");
            Console.WriteLine($"差距: {targetFitness - currentFitness:P0}");
            Console.WriteLine();
            
            int step = 0;
            while (step < maxSteps && currentFitness < targetFitness - 0.01)
            {
                step++;
                
                // 试每个参数的最优单步改进
                var bestImprovement = FindBestSingleStep(current, targetConfig, fitness);
                
                if (bestImprovement == null) break;
                
                steps.Add(bestImprovement);
                current = ApplyStep(current, bestImprovement);
                currentFitness = bestImprovement.FitnessAfter;
                
                Console.WriteLine($"步骤{step}: {bestImprovement.Parameter} " +
                                  $"{bestImprovement.OldValue:F3}→{bestImprovement.NewValue:F3} " +
                                  $"胜率{bestImprovement.FitnessBefore:P0}→{bestImprovement.FitnessAfter:P0} " +
                                  $"(+{bestImprovement.Improvement:P0})");
                
                // 检查是否有其他参数现在成为瓶颈
                var bottleneck = FindBottleneck(current, targetConfig, fitness);
                if (bottleneck != null)
                {
                    Console.WriteLine($"  → 当前瓶颈: {bottleneck}");
                }
            }
            
            return steps;
        }
        
        private OptimizationStep FindBestSingleStep(Config current, Config target, Func<Config, double> fitness)
        {
            var candidates = new List<(string param, double newValue, double fitness)>();
            double currentFitness = fitness(current);
            
            // RCS改进（向目标方向走一步）
            candidates.Add(("RCS", current.RCS + (target.RCS - current.RCS) * 0.3, 0));
            candidates.Add(("RCS", current.RCS + (target.RCS - current.RCS) * 0.6, 0));
            
            // 雷达改进
            candidates.Add(("RadarPower", current.RadarPower + (target.RadarPower - current.RadarPower) * 0.3, 0));
            candidates.Add(("RadarPower", current.RadarPower + (target.RadarPower - current.RadarPower) * 0.6, 0));
            
            // 射程改进
            candidates.Add(("MissileRange", current.MissileRange + (target.MissileRange - current.MissileRange) * 0.3, 0));
            candidates.Add(("MissileRange", current.MissileRange + (target.MissileRange - current.MissileRange) * 0.6, 0));
            
            // 高度调整
            candidates.Add(("InitAltitude", current.InitAltitude + (target.InitAltitude - current.InitAltitude) * 0.3, 0));
            candidates.Add(("InitAltitude", current.InitAltitude + (target.InitAltitude - current.InitAltitude) * 0.6, 0));
            
            // 速度调整
            candidates.Add(("InitSpeed", current.InitSpeed + (target.InitSpeed - current.InitSpeed) * 0.3, 0));
            candidates.Add(("InitSpeed", current.InitSpeed + (target.InitSpeed - current.InitSpeed) * 0.6, 0));
            
            // 评估每个候选
            var evaluated = candidates.Select(c =>
            {
                var test = current.Clone();
                SetParam(test, c.param, c.newValue);
                double f = fitness(test);
                return (c.param, c.newValue, f);
            }).OrderByDescending(x => x.f).First();
            
            if (evaluated.f <= currentFitness + 0.001)
                return null;  // 没有改进
            
            return new OptimizationStep
            {
                StepNumber = 0,
                Parameter = evaluated.param,
                OldValue = GetParam(current, evaluated.param),
                NewValue = evaluated.newValue,
                FitnessBefore = currentFitness,
                FitnessAfter = evaluated.f,
                Improvement = evaluated.f - currentFitness,
                Reason = "向最优方向单步改进"
            };
        }
        
        private string FindBottleneck(Config current, Config target, Func<Config, double> fitness)
        {
            // 检查每个参数：如果单独改这个参数到目标值，胜率提升最大 → 这是瓶颈
            var bottlenecks = new List<(string param, double gain)>();
            
            foreach (var param in new[] { "RCS", "RadarPower", "MissileRange", "InitAltitude", "InitSpeed" })
            {
                var test = current.Clone();
                SetParam(test, param, GetParam(target, param));
                double gain = fitness(test) - fitness(current);
                bottlenecks.Add((param, gain));
            }
            
            var top = bottlenecks.OrderByDescending(b => b.gain).First();
            return top.gain > 0.01 ? top.param : null;
        }
        
        private Config ApplyStep(Config c, OptimizationStep step)
        {
            var result = c.Clone();
            SetParam(result, step.Parameter, step.NewValue);
            return result;
        }
        
        private void SetParam(Config c, string name, double value)
        {
            switch (name)
            {
                case "RCS": c.RCS = value; break;
                case "RadarPower": c.RadarPower = value; break;
                case "MissileRange": c.MissileRange = value; break;
                case "InitAltitude": c.InitAltitude = value; break;
                case "InitSpeed": c.InitSpeed = value; break;
            }
        }
        
        private double GetParam(Config c, string name)
        {
            return name switch
            {
                "RCS" => c.RCS,
                "RadarPower" => c.RadarPower,
                "MissileRange" => c.MissileRange,
                "InitAltitude" => c.InitAltitude,
                "InitSpeed" => c.InitSpeed,
                _ => 0
            };
        }
    }
}
