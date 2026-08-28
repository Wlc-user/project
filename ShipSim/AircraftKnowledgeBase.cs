using System;
using System.Collections.Generic;
using System.Linq;

namespace ShipSim
{
    /// <summary>
    /// 机型特征知识库（公开数据）
    /// </summary>
    public class AircraftKnowledgeBase
    {
        public class AircraftProfile
        {
            public string Name;
            public string Side;           // 阵营
            public double Speed;          // m/s
            public double RCS;            // m²
            public double TurnRate;       // 度/s
            public double ClimbRate;      // m/s
            public double RadarRange;     // km
            public int Missiles;
            public double RadarFreq;      // GHz
            public string Strength;
            public string Weakness;
            public string TypicalTactic;  // 典型战术
        }
        
        private Dictionary<string, AircraftProfile> _profiles = new()
        {
            // ============ 美国 ============
            ["F-22"] = new AircraftProfile
            {
                Name = "F-22", Side = "US", Speed = 670, RCS = 0.0001, TurnRate = 20,
                ClimbRate = 300, RadarRange = 200, Missiles = 8, RadarFreq = 10,
                Strength = "隐身+超巡+雷达强",
                Weakness = "数量少+成本高+航程短",
                TypicalTactic = "超巡高速接近，隐身先发制人"
            },
            ["F-35"] = new AircraftProfile
            {
                Name = "F-35", Side = "US", Speed = 550, RCS = 0.001, TurnRate = 18,
                ClimbRate = 250, RadarRange = 150, Missiles = 4, RadarFreq = 8,
                Strength = "隐身+传感器融合",
                Weakness = "速度一般+载弹少",
                TypicalTactic = "网络中心战，传感器融合"
            },
            ["F-16"] = new AircraftProfile
            {
                Name = "F-16", Side = "US", Speed = 590, RCS = 3.0, TurnRate = 18,
                ClimbRate = 250, RadarRange = 80, Missiles = 6, RadarFreq = 9.5,
                Strength = "机动好+数量多+便宜",
                Weakness = "RCS大+雷达弱+航程短",
                TypicalTactic = "数量压制，缠斗"
            },
            ["F-15"] = new AircraftProfile
            {
                Name = "F-15", Side = "US", Speed = 660, RCS = 10, TurnRate = 15,
                ClimbRate = 280, RadarRange = 100, Missiles = 8, RadarFreq = 9.5,
                Strength = "雷达强+载弹多+高速",
                Weakness = "RCS很大+机动一般",
                TypicalTactic = "远程雷达+导弹压制"
            },
            
            // ============ 俄罗斯 ============
            ["Su-27"] = new AircraftProfile
            {
                Name = "Su-27", Side = "RU", Speed = 620, RCS = 15, TurnRate = 22,
                ClimbRate = 300, RadarRange = 90, Missiles = 8, RadarFreq = 9.3,
                Strength = "机动极好+载弹多+航程长",
                Weakness = "RCS极大+电子战弱",
                TypicalTactic = "高机动缠斗，能量战"
            },
            ["Su-35"] = new AircraftProfile
            {
                Name = "Su-35", Side = "RU", Speed = 550, RCS = 10, TurnRate = 23,
                ClimbRate = 280, RadarRange = 120, Missiles = 10, RadarFreq = 9.3,
                Strength = "机动+矢量推力+载弹多",
                Weakness = "RCS大+成本高",
                TypicalTactic = "矢量机动，近距离格斗"
            },
            ["Su-57"] = new AircraftProfile
            {
                Name = "Su-57", Side = "RU", Speed = 550, RCS = 0.1, TurnRate = 21,
                ClimbRate = 280, RadarRange = 150, Missiles = 6, RadarFreq = 10,
                Strength = "机动+矢量+准隐身",
                Weakness = "隐身不彻底+数量少",
                TypicalTactic = "准隐身接近+矢量机动"
            },
            ["MiG-29"] = new AircraftProfile
            {
                Name = "MiG-29", Side = "RU", Speed = 580, RCS = 5, TurnRate = 22,
                ClimbRate = 300, RadarRange = 70, Missiles = 4, RadarFreq = 9.3,
                Strength = "机动好+爬升快",
                Weakness = "航程短+RCS大",
                TypicalTactic = "近距离格斗"
            },
            
            // ============ 中国 ============
            ["J-20"] = new AircraftProfile
            {
                Name = "J-20", Side = "CN", Speed = 600, RCS = 0.001, TurnRate = 18,
                ClimbRate = 280, RadarRange = 180, Missiles = 6, RadarFreq = 10,
                Strength = "隐身+雷达强+航程长",
                Weakness = "数量少+发动机一般",
                TypicalTactic = "隐身突防+远程攻击"
            },
            ["J-10C"] = new AircraftProfile
            {
                Name = "J-10C", Side = "CN", Speed = 550, RCS = 1.0, TurnRate = 19,
                ClimbRate = 250, RadarRange = 90, Missiles = 4, RadarFreq = 9.5,
                Strength = "机动好+雷达不错+便宜",
                Weakness = "载弹少+航程短",
                TypicalTactic = "缠斗+对地攻击"
            },
            ["J-16"] = new AircraftProfile
            {
                Name = "J-16", Side = "CN", Speed = 550, RCS = 5, TurnRate = 17,
                ClimbRate = 260, RadarRange = 150, Missiles = 12, RadarFreq = 9.5,
                Strength = "载弹多+雷达强+航程长",
                Weakness = "RCS大+机动一般",
                TypicalTactic = "远程压制+对地打击"
            },
        };
        
        /// <summary>
        /// 基于速度+RCS+转弯率识别机型
        /// </summary>
        public (string name, double confidence, AircraftProfile profile) Identify(
            double observedSpeed, double observedRCS, double observedTurnRate)
        {
            string bestName = null;
            double bestScore = double.MaxValue;
            
            foreach (var kvp in _profiles)
            {
                var p = kvp.Value;
                
                double speedScore = Math.Abs(observedSpeed - p.Speed) / p.Speed;
                double rcsScore = Math.Abs(Math.Log10(observedRCS + 1e-10) - Math.Log10(p.RCS + 1e-10)) / 4;
                double turnScore = Math.Abs(observedTurnRate - p.TurnRate) / p.TurnRate;
                
                double totalScore = speedScore * 0.35 + rcsScore * 0.4 + turnScore * 0.25;
                
                if (totalScore < bestScore)
                {
                    bestScore = totalScore;
                    bestName = kvp.Key;
                }
            }
            
            double confidence = Math.Max(0, Math.Min(1, 1 - bestScore));
            return (bestName, confidence, _profiles[bestName]);
        }
        
        /// <summary>
        /// 针对性策略
        /// </summary>
        public string FormulateStrategy(AircraftProfile target)
        {
            string strategy = $"目标: {target.Name} ({target.Side})";
            strategy += $"\n  强项: {target.Strength}";
            strategy += $"\n  弱点: {target.Weakness}";
            
            // 针对弱点的策略
            if (target.RCS > 5)
                strategy += "\n  → RCS大：远程雷达先发现，先发制人";
            else if (target.RCS < 0.01)
                strategy += "\n  → 隐身目标：需要红外搜索+近距离格斗";
            
            if (target.Missiles <= 4)
                strategy += "\n  → 载弹少：消耗战，逼其打完";
            
            if (target.TurnRate > 20)
                strategy += "\n  → 机动极好：避免缠斗，保持距离";
            else
                strategy += "\n  → 机动一般：可以尝试格斗";
            
            if (target.RadarRange < 100)
                strategy += "\n  → 雷达弱：远距离安全";
            else
                strategy += "\n  → 雷达强：注意隐蔽";
            
            return strategy;
        }
        
        /// <summary>
        /// 展示完整知识库
        /// </summary>
        public void ShowKnowledgeBase()
        {
            Console.WriteLine("======== 机型特征知识库 ========");
            Console.WriteLine();
            Console.WriteLine($"{"机型",-8} {"速度",-8} {"RCS",-10} {"转弯率",-8} {"雷达",-8} {"弹药",-5} {"阵营"}");
            Console.WriteLine(new string('-', 60));
            
            foreach (var kvp in _profiles.OrderBy(p => p.Value.Side))
            {
                var p = kvp.Value;
                Console.WriteLine($"{p.Name,-8} {p.Speed,-8:F0} {p.RCS,-10:F4} {p.TurnRate,-8:F0} {p.RadarRange,-8:F0} {p.Missiles,-5} {p.Side}");
            }
        }
        
        /// <summary>
        /// 完整演示
        /// </summary>
        public void RunIdentificationDemo()
        {
            Console.WriteLine("======== 敌情识别与针对性策略 ========");
            Console.WriteLine();
            
            // 模拟观测到敌方特征
            var observations = new[]
            {
                new { speed = 580.0, rcs = 3.0, turnRate = 17.0, desc = "目标A" },
                new { speed = 660.0, rcs = 0.0001, turnRate = 19.0, desc = "目标B" },
                new { speed = 620.0, rcs = 14.0, turnRate = 21.0, desc = "目标C" },
                new { speed = 545.0, rcs = 0.8, turnRate = 18.5, desc = "目标D" },
                new { speed = 610.0, rcs = 0.0015, turnRate = 17.5, desc = "目标E" }
            };
            
            foreach (var obs in observations)
            {
                var (name, confidence, profile) = Identify(obs.speed, obs.rcs, obs.turnRate);
                
                Console.WriteLine($"── {obs.desc} ──");
                Console.WriteLine($"观测: 速度{obs.speed}m/s, RCS={obs.rcs}, 转弯率{obs.turnRate}度/s");
                Console.WriteLine($"识别: {name} (置信度{confidence:P0})");
                Console.WriteLine(FormulateStrategy(profile));
                Console.WriteLine();
            }
        }
    }
}