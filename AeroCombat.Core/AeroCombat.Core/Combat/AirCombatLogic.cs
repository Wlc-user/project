using System;

namespace AeroCombat.Core.Combat
{
    /// <summary>
    /// 空战阶段
    /// </summary>
    public enum CombatPhase
    {
        Search,      // 搜索（雷达扫描）
        Track,       // 跟踪（发现目标）
        Lock,        // 锁定（准备攻击）
        Attack,      // 攻击（发射武器）
        Evade,       // 规避（摆脱攻击）
        Disengage,   // 脱离
        Destroyed    // 被击落
    }
    
    /// <summary>
    /// 雷达探测模型
    /// </summary>
    public class RadarModel
    {
        public double MaxRange { get; set; } = 200000;  // 200km
        public double FOV { get; set; } = 120;          // 度
        public double DetectionProbability { get; set; } = 0.9;
        
        /// <summary>
        /// 检测目标（考虑RCS）
        /// </summary>
        public DetectionResult Detect(double distance, double targetRCS, double relativeAngle)
        {
            var result = new DetectionResult();
            
            // 距离检查
            if (distance > MaxRange)
            {
                result.Detected = false;
                result.Reason = "超出雷达范围";
                return result;
            }
            
            // 角度检查
            if (Math.Abs(relativeAngle) > FOV / 2)
            {
                result.Detected = false;
                result.Reason = "目标在雷达视场外";
                return result;
            }
            
            // RCS影响探测距离
            double effectiveRange = MaxRange * Math.Pow(targetRCS / 1.0, 0.25);
            if (distance > effectiveRange)
            {
                result.Detected = false;
                result.Reason = "目标RCS过小";
                return result;
            }
            
            // 概率检测
            var rand = new Random();
            result.Detected = rand.NextDouble() < DetectionProbability;
            result.Reason = result.Detected ? "检测到目标" : "信号丢失";
            
            return result;
        }
    }
    
    public class DetectionResult
    {
        public bool Detected { get; set; }
        public string Reason { get; set; }
    }
    
    /// <summary>
    /// 导弹模型
    /// </summary>
    public class MissileModel
    {
        public string Name { get; set; }
        public double MaxRange { get; set; }
        public double Speed { get; set; }
        public double KillProbability { get; set; }  // 单发杀伤概率
        public double GuidanceType { get; set; }     // 0=红外 1=雷达
        
        /// <summary>
        /// 计算命中概率（考虑距离和规避）
        /// </summary>
        public double CalculateHitProbability(double distance, bool targetEvading)
        {
            double basePk = KillProbability;
            
            // 距离衰减
            double rangeFactor = Math.Max(0, 1 - distance / MaxRange);
            
            // 规避影响
            double evadeFactor = targetEvading ? 0.3 : 1.0;
            
            return basePk * rangeFactor * evadeFactor;
        }
    }
    
    /// <summary>
    /// 完整空战对抗
    /// </summary>
    public class AirCombatEngagement
    {
        public CombatPhase Phase { get; private set; } = CombatPhase.Search;
        
        public RadarModel Radar { get; } = new();
        public MissileModel AIM120 { get; } = new MissileModel
        {
            Name = "AIM-120D",
            MaxRange = 160000,
            Speed = 1200,
            KillProbability = 0.7,
            GuidanceType = 1
        };
        
        public MissileModel AIM9X { get; } = new MissileModel
        {
            Name = "AIM-9X",
            MaxRange = 35000,
            Speed = 850,
            KillProbability = 0.8,
            GuidanceType = 0
        };
        
        public int Missiles120Remaining { get; set; } = 6;
        public int Missiles9xRemaining { get; set; } = 2;
        
        /// <summary>
        /// 空战循环更新
        /// </summary>
        public CombatResult Update(double distance, double targetRCS, 
                                    double relativeAngle, bool targetEvading)
        {
            var result = new CombatResult();
            
            switch (Phase)
            {
                case CombatPhase.Search:
                    var detect = Radar.Detect(distance, targetRCS, relativeAngle);
                    if (detect.Detected)
                    {
                        Phase = CombatPhase.Track;
                        result.Message = "雷达发现目标！";
                    }
                    else
                    {
                        result.Message = "搜索中...";
                    }
                    break;
                    
                case CombatPhase.Track:
                    if (distance < 50000)
                    {
                        Phase = CombatPhase.Lock;
                        result.Message = "锁定目标！";
                    }
                    else
                    {
                        result.Message = "跟踪目标...";
                    }
                    break;
                    
                case CombatPhase.Lock:
                    if (distance < AIM120.MaxRange && Missiles120Remaining > 0)
                    {
                        Phase = CombatPhase.Attack;
                        Missiles120Remaining--;
                        result.Message = "发射AIM-120！";
                        result.WeaponFired = true;
                    }
                    else if (distance < AIM9X.MaxRange && Missiles9xRemaining > 0)
                    {
                        Phase = CombatPhase.Attack;
                        Missiles9xRemaining--;
                        result.Message = "发射AIM-9X！";
                        result.WeaponFired = true;
                    }
                    else
                    {
                        result.Message = "目标超出射程";
                    }
                    break;
                    
                case CombatPhase.Attack:
                    double pk = AIM120.CalculateHitProbability(distance, targetEvading);
                    var rand = new Random();
                    if (rand.NextDouble() < pk)
                    {
                        Phase = CombatPhase.Destroyed;
                        result.Message = "目标被击落！";
                        result.TargetDestroyed = true;
                    }
                    else
                    {
                        Phase = CombatPhase.Evade;
                        result.Message = "导弹脱靶，目标规避成功";
                        result.TargetEvaded = true;
                    }
                    break;
                    
                case CombatPhase.Evade:
                    result.Message = "重新搜索...";
                    Phase = CombatPhase.Search;
                    break;
            }
            
            result.Phase = Phase;
            return result;
        }
        
        /// <summary>
        /// 模拟完整BVR空战
        /// </summary>
        public void SimulateBVR()
        {
            Console.WriteLine("════ 超视距空战(BVR)仿真 ════");
            Console.WriteLine();
            Console.WriteLine("场景: F-22 vs F-35，初始距离150km");
            Console.WriteLine();
            Console.WriteLine("F-22 RCS: 0.0001m² (隐身)");
            Console.WriteLine("F-35 RCS: 0.001m² (隐身但稍大)");
            Console.WriteLine();
            
            Console.WriteLine("── F-22视角 ──");
            double distance = 150000;
            foreach (var phase in new[] { "搜索", "跟踪", "锁定" })
            {
                var detect = Radar.Detect(distance, 0.001, 0);
                Console.WriteLine($"  距离{distance/1000:F0}km: {(detect.Detected ? "发现" : "未发现")} - {detect.Reason}");
                distance -= 30000;
            }
            
            Console.WriteLine();
            Console.WriteLine("── 武器发射 ──");
            Console.WriteLine($"  发射{AIM120.Name}，射程{AIM120.MaxRange/1000:F0}km");
            double hitPk = AIM120.CalculateHitProbability(80000, false);
            Console.WriteLine($"  命中概率: {hitPk:P0}");
            
            Console.WriteLine();
            Console.WriteLine("── 对抗结果 ──");
            var rand = new Random();
            bool hit = rand.NextDouble() < hitPk;
            Console.WriteLine(hit ? "  F-35被击落!" : "  F-35规避成功");
        }
    }
    
    public class CombatResult
    {
        public CombatPhase Phase { get; set; }
        public string Message { get; set; }
        public bool WeaponFired { get; set; }
        public bool TargetDestroyed { get; set; }
        public bool TargetEvaded { get; set; }
    }
}
