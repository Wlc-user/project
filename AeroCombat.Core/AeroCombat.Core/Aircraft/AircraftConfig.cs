using System;
using System.Collections.Generic;

namespace AeroCombat.Core.Aircraft
{
    [Serializable]
    public class AircraftConfig
    {
        // 基础信息
        public int AircraftId { get; set; }
        public string AircraftName { get; set; }
        public string AircraftType { get; set; }
        
        // 性能参数
        public float MaxSpeed { get; set; }
        public float AccelerationRate { get; set; }
        public float TurnRate { get; set; }
        public float ClimbRate { get; set; }
        
        // 战斗属性
        public float MaxHealth { get; set; }
        public float MaxShield { get; set; }
        public float WeaponDamage { get; set; }
        public float EvasionChance { get; set; }
        public float SensorRange { get; set; }
        
        // 武器配置
        public List<string> WeaponLoadout { get; set; }
        public int MaxMissiles { get; set; }
        public int MaxGunAmmo { get; set; }
        
        // 特殊能力
        public List<SpecialAbility> Abilities { get; set; }
        
        // 视觉配置
        public string ModelPath { get; set; }
        public string TexturePath { get; set; }
        
        public AircraftConfig()
        {
            WeaponLoadout = new List<string>();
            Abilities = new List<SpecialAbility>();
        }
        
        // 预设配置
        public static AircraftConfig CreateFighterConfig(int id)
        {
            return new AircraftConfig
            {
                AircraftId = id,
                AircraftName = "F-22 Raptor",
                AircraftType = "Air Superiority Fighter",
                MaxSpeed = 2410f, // km/h
                AccelerationRate = 15f,
                TurnRate = 20f,
                ClimbRate = 300f,
                MaxHealth = 100f,
                MaxShield = 50f,
                WeaponDamage = 30f,
                EvasionChance = 0.2f,
                SensorRange = 20000f,
                WeaponLoadout = new List<string> { "AIM-120", "AIM-9X", "M61A2" },
                MaxMissiles = 8,
                MaxGunAmmo = 480,
                Abilities = new List<SpecialAbility>
                {
                    new SpecialAbility { Name = "Supercruise", Description = "超音速巡航" },
                    new SpecialAbility { Name = "Stealth", Description = "隐身能力" }
                }
            };
        }
        
        public static AircraftConfig CreateInterceptorConfig(int id)
        {
            return new AircraftConfig
            {
                AircraftId = id,
                AircraftName = "MiG-31",
                AircraftType = "Interceptor",
                MaxSpeed = 3000f,
                AccelerationRate = 12f,
                TurnRate = 15f,
                ClimbRate = 350f,
                MaxHealth = 120f,
                MaxShield = 60f,
                WeaponDamage = 35f,
                EvasionChance = 0.15f,
                SensorRange = 25000f,
                WeaponLoadout = new List<string> { "R-33", "R-77", "GSh-6-23" },
                MaxMissiles = 6,
                MaxGunAmmo = 260,
                Abilities = new List<SpecialAbility>
                {
                    new SpecialAbility { Name = "High Speed", Description = "高速拦截" },
                    new SpecialAbility { Name = "Long Range", Description = "远程打击" }
                }
            };
        }
        
        public static AircraftConfig CreateMultiroleConfig(int id)
        {
            return new AircraftConfig
            {
                AircraftId = id,
                AircraftName = "F-35 Lightning II",
                AircraftType = "Multirole Fighter",
                MaxSpeed = 1930f,
                AccelerationRate = 14f,
                TurnRate = 18f,
                ClimbRate = 280f,
                MaxHealth = 110f,
                MaxShield = 55f,
                WeaponDamage = 32f,
                EvasionChance = 0.25f,
                SensorRange = 22000f,
                WeaponLoadout = new List<string> { "AIM-120", "AIM-9X", "GAU-22/A" },
                MaxMissiles = 10,
                MaxGunAmmo = 360,
                Abilities = new List<SpecialAbility>
                {
                    new SpecialAbility { Name = "Sensor Fusion", Description = "传感器融合" },
                    new SpecialAbility { Name = "Stealth", Description = "隐身能力" }
                }
            };
        }
    }
    
    [Serializable]
    public class SpecialAbility
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public float Cooldown { get; set; }
        public float Duration { get; set; }
        public float Magnitude { get; set; }
    }
}
