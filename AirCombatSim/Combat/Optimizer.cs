using System;
using System.Collections.Generic;
using System.Linq;

namespace AirCombatSim.Combat
{
    /// <summary>
    /// 遗传算法优化器
    /// 目标：找到使Su-57胜率最大的配置
    /// </summary>
    public class GeneticOptimizer
    {
        private Random _rand;
        private Func<Config, double> _fitnessFunction;
        
        // 参数范围
        public Dictionary<string, (double min, double max)> ParamRanges = new()
        {
            ["RCS"] = (0.0001, 0.1),
            ["RadarPower"] = (150, 300),
            ["MissileRange"] = (80, 200),
            ["InitAltitude"] = (1000, 20000),
            ["InitSpeed"] = (200, 600),
            ["Tactic"] = (0, 2)  // 0=正面 1=侧翼 2=低空
        };
        
        public GeneticOptimizer(int seed, Func<Config, double> fitness)
        {
            _rand = new Random(seed);
            _fitnessFunction = fitness;
        }
        
        /// <summary>
        /// 运行遗传算法
        /// </summary>
        public Config Optimize(int generations, int populationSize)
        {
            var population = InitializePopulation(populationSize);
            
            for (int gen = 0; gen < generations; gen++)
            {
                // 评估
                var scored = population
                    .Select(c => (Config: c, Fitness: _fitnessFunction(c)))
                    .OrderByDescending(x => x.Fitness)
                    .ToList();
                
                Console.WriteLine($"第{gen+1}代: 最优适应度={scored[0].Fitness:F3} " +
                                  $"(RCS={scored[0].Config.RCS:F5}, " +
                                  $"雷达={scored[0].Config.RadarPower:F0}, " +
                                  $"射程={scored[0].Config.MissileRange:F0}, " +
                                  $"高度={scored[0].Config.InitAltitude:F0}, " +
                                  $"速度={scored[0].Config.InitSpeed:F0}, " +
                                  $"战术={scored[0].Config.Tactic})");
                
                // 选择（前50%）
                var parents = scored.Take(populationSize / 2)
                    .Select(x => x.Config).ToList();
                
                // 交叉+变异
                population = new List<Config>();
                while (population.Count < populationSize)
                {
                    var p1 = parents[_rand.Next(parents.Count)];
                    var p2 = parents[_rand.Next(parents.Count)];
                    var child = Crossover(p1, p2);
                    Mutate(child);
                    population.Add(child);
                }
            }
            
            return population
                .Select(c => (Config: c, Fitness: _fitnessFunction(c)))
                .OrderByDescending(x => x.Fitness)
                .First().Config;
        }
        
        private List<Config> InitializePopulation(int size)
        {
            var pop = new List<Config>();
            for (int i = 0; i < size; i++)
            {
                pop.Add(new Config
                {
                    RCS = RandomRange("RCS"),
                    RadarPower = RandomRange("RadarPower"),
                    MissileRange = RandomRange("MissileRange"),
                    InitAltitude = RandomRange("InitAltitude"),
                    InitSpeed = RandomRange("InitSpeed"),
                    Tactic = (int)RandomRange("Tactic")
                });
            }
            return pop;
        }
        
        private double RandomRange(string param)
        {
            var (min, max) = ParamRanges[param];
            return min + _rand.NextDouble() * (max - min);
        }
        
        private Config Crossover(Config a, Config b)
        {
            return new Config
            {
                RCS = _rand.Next(2) == 0 ? a.RCS : b.RCS,
                RadarPower = _rand.Next(2) == 0 ? a.RadarPower : b.RadarPower,
                MissileRange = _rand.Next(2) == 0 ? a.MissileRange : b.MissileRange,
                InitAltitude = _rand.Next(2) == 0 ? a.InitAltitude : b.InitAltitude,
                InitSpeed = _rand.Next(2) == 0 ? a.InitSpeed : b.InitSpeed,
                Tactic = _rand.Next(2) == 0 ? a.Tactic : b.Tactic
            };
        }
        
        private void Mutate(Config c, double rate = 0.2)
        {
            if (_rand.NextDouble() < rate) c.RCS = RandomRange("RCS");
            if (_rand.NextDouble() < rate) c.RadarPower = RandomRange("RadarPower");
            if (_rand.NextDouble() < rate) c.MissileRange = RandomRange("MissileRange");
            if (_rand.NextDouble() < rate) c.InitAltitude = RandomRange("InitAltitude");
            if (_rand.NextDouble() < rate) c.InitSpeed = RandomRange("InitSpeed");
            if (_rand.NextDouble() < rate) c.Tactic = (int)RandomRange("Tactic");
        }
    }
    
    public class Config
    {
        public double RCS { get; set; }
        public double RadarPower { get; set; }
        public double MissileRange { get; set; }
        public double InitAltitude { get; set; }
        public double InitSpeed { get; set; }
        public int Tactic { get; set; }
    }
    
    /// <summary>
    /// 参数敏感性分析
    /// </summary>
    public class SensitivityAnalysis
    {
        /// <summary>
        /// 单参数扫描
        /// </summary>
        public void ScanOneParam(string paramName, double[] values, 
                                  Func<Config, double> fitness, Config baseline)
        {
            Console.WriteLine($"参数敏感性: {paramName}");
            Console.WriteLine($"{"值",-15} {"胜率",-10} {"变化"}");
            
            double baseFitness = fitness(baseline);
            
            foreach (double v in values)
            {
                var test = baseline.Clone();
                SetParam(test, paramName, v);
                double f = fitness(test);
                Console.WriteLine($"{v,-15:F4} {f,-10:F3} {(f-baseFitness)*100:+F1;-F1}%");
            }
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
    }
    
    public static class ConfigExtensions
    {
        public static Config Clone(this Config c)
        {
            return new Config
            {
                RCS = c.RCS,
                RadarPower = c.RadarPower,
                MissileRange = c.MissileRange,
                InitAltitude = c.InitAltitude,
                InitSpeed = c.InitSpeed,
                Tactic = c.Tactic
            };
        }
    }
}
