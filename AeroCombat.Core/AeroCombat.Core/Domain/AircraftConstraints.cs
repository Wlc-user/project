using System;
using System.Collections.Generic;

namespace AeroCombat.Core.Domain
{
    /// <summary>
    /// 飞机类型
    /// </summary>
    public enum AircraftCategory
    {
        Fighter,        // 战斗机（F-22/F-35）
        Commercial,     // 客机（A320/B737）
        UAV,            // 无人机（MQ-9/翼龙）
        Transport,      // 运输机（C-17/运-20）
        GeneralAviation // 通用航空（塞斯纳）
    }
    
    /// <summary>
    /// 飞机任务域约束
    /// </summary>
    public class AircraftConstraints
    {
        public AircraftCategory Category { get; set; }
        
        // 飞行包线
        public double MinSpeed { get; set; }      // m/s（失速速度）
        public double MaxSpeed { get; set; }      // m/s
        public double CruiseSpeed { get; set; }   // m/s
        public double MinAltitude { get; set; }   // m
        public double MaxAltitude { get; set; }   // m（升限）
        public double MaxG { get; set; }          // 最大过载
        public double MaxRange { get; set; }      // km（航程）
        public double Endurance { get; set; }     // h（续航时间）
        
        // 允许的任务
        public HashSet<MissionType> AllowedMissions { get; set; }
        
        /// <summary>
        /// 检查任务是否允许
        /// </summary>
        public bool IsMissionAllowed(MissionType mission)
        {
            return AllowedMissions.Contains(mission);
        }
        
        /// <summary>
        /// 检查飞行状态是否在包线内
        /// </summary>
        public bool IsWithinEnvelope(double speed, double altitude, double g)
        {
            if (speed < MinSpeed || speed > MaxSpeed) return false;
            if (altitude < MinAltitude || altitude > MaxAltitude) return false;
            if (Math.Abs(g) > MaxG) return false;
            return true;
        }
        
        // ============ 预定义约束 ============
        
        public static AircraftConstraints F22 => new AircraftConstraints
        {
            Category = AircraftCategory.Fighter,
            MinSpeed = 50, MaxSpeed = 670, CruiseSpeed = 450,
            MinAltitude = 0, MaxAltitude = 20000, MaxG = 9,
            MaxRange = 3000, Endurance = 3,
            AllowedMissions = new HashSet<MissionType> { MissionType.Intercept, MissionType.Patrol, MissionType.Training }
        };
        
        public static AircraftConstraints A320 => new AircraftConstraints
        {
            Category = AircraftCategory.Commercial,
            MinSpeed = 60, MaxSpeed = 250, CruiseSpeed = 230,
            MinAltitude = 0, MaxAltitude = 12000, MaxG = 2.5,
            MaxRange = 6000, Endurance = 7,
            AllowedMissions = new HashSet<MissionType> { MissionType.Training }
        };
        
        public static AircraftConstraints MQ9 => new AircraftConstraints
        {
            Category = AircraftCategory.UAV,
            MinSpeed = 30, MaxSpeed = 90, CruiseSpeed = 60,
            MinAltitude = 100, MaxAltitude = 15000, MaxG = 3,
            MaxRange = 1850, Endurance = 24,
            AllowedMissions = new HashSet<MissionType> { MissionType.Reconnaissance, MissionType.Patrol }
        };
        
        public static AircraftConstraints C17 => new AircraftConstraints
        {
            Category = AircraftCategory.Transport,
            MinSpeed = 70, MaxSpeed = 230, CruiseSpeed = 200,
            MinAltitude = 0, MaxAltitude = 13000, MaxG = 2.5,
            MaxRange = 4500, Endurance = 6,
            AllowedMissions = new HashSet<MissionType> { MissionType.Training }
        };
    }
    
    /// <summary>
    /// 大飞机生命周期状态（商业运营视角）
    /// </summary>
    public enum CommercialAircraftLifecycle
    {
        Manufactured,        // 制造完成
        Delivered,           // 交付航空公司
        InService,           // 运营中
        HeavyMaintenance,    // 大修（C检/D检）
        Storage,             // 封存
        Retired,             // 退役
        Scrapped             // 拆解
    }
    
    /// <summary>
    /// 大飞机生命周期管理
    /// </summary>
    public class CommercialLifecycle
    {
        public double FlightHours { get; set; }
        public double FlightCycles { get; set; }      // 起降次数
        public double YearsInService { get; set; }
        
        // 检修间隔
        public double AHours { get; set; } = 600;     // A检每600飞行小时
        public double CHours { get; set; } = 6000;    // C检每6000小时
        public double DHours { get; set; } = 24000;   // D检每24000小时
        public double MaxCycles { get; set; } = 60000; // 设计起降循环
        
        // 疲劳
        public double FatigueIndex { get; set; }       // 疲劳指数
        public double CorrosionIndex { get; set; }     // 腐蚀指数
        
        public CommercialAircraftLifecycle CurrentStatus { get; set; } = CommercialAircraftLifecycle.InService;
        
        /// <summary>
        /// 每次飞行循环更新
        /// </summary>
        public void UpdateCycle(double flightHours, double stressLevel)
        {
            FlightHours += flightHours;
            FlightCycles += 1;
            
            // 疲劳累积（大飞机：低应力高循环）
            FatigueIndex += stressLevel / 100000;  // 大飞机寿命循环长
            
            // 腐蚀（环境因素）
            CorrosionIndex += 0.001;  // 简化
            
            // 检查检修
            if (FlightCycles >= MaxCycles)
            {
                CurrentStatus = CommercialAircraftLifecycle.Retired;
            }
            else if (FlightHours >= DHours)
            {
                CurrentStatus = CommercialAircraftLifecycle.HeavyMaintenance;
            }
        }
        
        public string GetStatus()
        {
            return $"状态: {CurrentStatus} | {FlightHours:F0}h/{FlightCycles:F0}循环 | 疲劳: {FatigueIndex:P2}";
        }
    }
    
    /// <summary>
    /// 电气信号磁滞（信号层面的迟滞）
    /// </summary>
    public class SignalHysteresis
    {
        public double UpperThreshold { get; set; }   // 上阈值
        public double LowerThreshold { get; set; }   // 下阈值
        public bool CurrentState { get; private set; }  // 当前输出状态
        
        /// <summary>
        /// 施密特触发器逻辑（迟滞比较）
        /// </summary>
        public bool Update(double input)
        {
            if (!CurrentState && input > UpperThreshold)
            {
                CurrentState = true;   // 超过上阈值才开启
            }
            else if (CurrentState && input < LowerThreshold)
            {
                CurrentState = false;  // 低于下阈值才关闭
            }
            return CurrentState;
        }
    }
}
