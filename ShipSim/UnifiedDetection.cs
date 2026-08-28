using System;
using System.Collections.Generic;
using System.Linq;

namespace ShipSim
{
    /// <summary>
    /// 统一递归贝叶斯估计框架
    /// 可迁移：机型识别/网络监测/信号识别/导航融合
    /// </summary>
    public class UnifiedBayesianFilter
    {
        // 通用状态模型：状态名 → (均值, 标准差)
        protected Dictionary<string, (double mean, double std)> _models;
        // 先验
        protected Dictionary<string, double> _priors;
        // 后验
        protected Dictionary<string, double> _posterior;
        
        public UnifiedBayesianFilter(Dictionary<string, double> priors,
                                      Dictionary<string, (double, double)> models)
        {
            _priors = new Dictionary<string, double>(priors);
            _models = models;
            _posterior = new Dictionary<string, double>(priors);
        }
        
        /// <summary>
        /// 贝叶斯更新
        /// </summary>
        public Dictionary<string, double> Update(double observation, double noise)
        {
            double total = 0;
            var newPosterior = new Dictionary<string, double>();
            
            foreach (var kvp in _posterior)
            {
                var (mean, std) = _models[kvp.Key];
                double effectiveStd = Math.Sqrt(std * std + noise * noise);
                double z = (observation - mean) / effectiveStd;
                double likelihood = Math.Exp(-0.5 * z * z) / effectiveStd;
                
                newPosterior[kvp.Key] = kvp.Value * likelihood;
                total += newPosterior[kvp.Key];
            }
            
            foreach (var k in newPosterior.Keys.ToList())
                newPosterior[k] /= total;
            
            _posterior = newPosterior;
            return _posterior;
        }
        
        /// <summary>
        /// 输出当前状态概率
        /// </summary>
        public void PrintState()
        {
            foreach (var kvp in _posterior.OrderByDescending(kv => kv.Value))
            {
                string bar = new string('#', (int)(kvp.Value * 40));
                Console.WriteLine($"  {kvp.Key,-10} {kvp.Value:P0} {bar}");
            }
        }
        
        public string BestState => _posterior.OrderByDescending(kv => kv.Value).First().Key;
        public double BestConfidence => _posterior.Values.Max();
    }
    
    /// <summary>
    /// 网络质量监测（演示统一框架）
    /// </summary>
    public class NetworkMonitor : UnifiedBayesianFilter
    {
        public NetworkMonitor() : base(
            new Dictionary<string, double>
            {
                ["正常"] = 0.7,
                ["拥塞"] = 0.2,
                ["故障"] = 0.1
            },
            new Dictionary<string, (double, double)>
            {
                ["正常"] = (50, 15),      // 延迟50ms±15
                ["拥塞"] = (150, 50),     // 延迟150ms±50
                ["故障"] = (500, 200)     // 延迟500ms±200
            })
        { }
    }
    
    /// <summary>
    /// 机型识别（演示统一框架）
    /// </summary>
    public class AircraftIdentifier : UnifiedBayesianFilter
    {
        public AircraftIdentifier() : base(
            new Dictionary<string, double>
            {
                ["F-22"] = 0.05, ["F-35"] = 0.10, ["F-16"] = 0.25,
                ["F-15"] = 0.10, ["Su-27"] = 0.15, ["Su-35"] = 0.05,
                ["J-20"] = 0.05, ["J-10C"] = 0.10, ["J-16"] = 0.05
            },
            new Dictionary<string, (double, double)>
            {
                ["F-22"] = (670, 25), ["F-35"] = (550, 20), ["F-16"] = (590, 25),
                ["F-15"] = (660, 25), ["Su-27"] = (620, 25), ["Su-35"] = (550, 20),
                ["J-20"] = (600, 25), ["J-10C"] = (550, 20), ["J-16"] = (550, 20)
            })
        { }
    }
    
    /// <summary>
    /// 完整演示
    /// </summary>
    public static class UnifiedDemo
    {
        public static void Run()
        {
            Console.WriteLine("======== 统一递归贝叶斯估计框架 ========");
            Console.WriteLine();
            
            // ============ 演示1: 网络监测 ============
            Console.WriteLine("-- 场景1: 网络质量监测 --");
            Console.WriteLine("真实状态: 拥塞（延迟逐渐升高）");
            Console.WriteLine();
            
            var network = new NetworkMonitor();
            var rand = new Random(42);
            
            double[] delays = { 60, 80, 120, 160, 200, 250, 300 };
            
            foreach (var delay in delays)
            {
                network.Update(delay, 30);
                Console.WriteLine($"观测延迟={delay}ms → {network.BestState} ({network.BestConfidence:P0})");
            }
            Console.WriteLine();
            Console.WriteLine("最终概率分布:");
            network.PrintState();
            Console.WriteLine();
            
            // ============ 演示2: 机型识别 ============
            Console.WriteLine("-- 场景2: 机型识别 --");
            Console.WriteLine("真实目标: F-16（速度590m/s）");
            Console.WriteLine();
            
            var identifier = new AircraftIdentifier();
            
            double[] speeds = { 560, 580, 600, 595, 585, 592 };
            
            foreach (var speed in speeds)
            {
                identifier.Update(speed, 30);
                Console.WriteLine($"观测速度={speed}m/s → {identifier.BestState} ({identifier.BestConfidence:P0})");
            }
            Console.WriteLine();
            Console.WriteLine("最终概率分布(前5):");
            identifier.PrintState();
            Console.WriteLine();
            
            // ============ 框架通用性说明 ============
            Console.WriteLine("-- 框架通用性 --");
            Console.WriteLine("同一代码框架可以用于:");
            Console.WriteLine("  1. 网络监测: 延迟→网络状态");
            Console.WriteLine("  2. 机型识别: 速度→机型");
            Console.WriteLine("  3. 导航融合: 伪距→位置");
            Console.WriteLine("  4. 信号识别: 频率→信号源");
            Console.WriteLine("  5. 异常检测: 指标→系统状态");
            Console.WriteLine("  6. 医疗诊断: 症状→疾病");
            Console.WriteLine();
            Console.WriteLine("本质: 递归贝叶斯估计（和卡尔曼滤波同框架）");
        }
    }
}