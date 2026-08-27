using System;
using System.Collections.Generic;

namespace AeroCombat.Core.Combat
{
    [Serializable]
    public class CombatConfig
    {
        public string SharedMemoryName { get; set; } = "AeroCombatSharedMemory";
        public int MaxPlayers { get; set; } = 16;
        public float UpdateRate { get; set; } = 60f; // Hz
        public float SyncRate { get; set; } = 10f;   // Hz
        public float CombatAreaRadius { get; set; } = 50000f; // 50km
        public float CombatAreaHeight { get; set; } = 20000f; // 20km
        public bool EnableDataLake { get; set; } = true;
        public bool EnableReplay { get; set; } = true;
        public LogLevel LogLevel { get; set; } = LogLevel.Info;
        
        // 战斗规则
        public CombatRules Rules { get; set; } = new CombatRules();
    }
    
    public class CombatRules
    {
        public float RespawnTime { get; set; } = 30f;
        public int MaxKills { get; set; } = 10;
        public float MatchDuration { get; set; } = 600f; // 10分钟
        public bool FriendlyFire { get; set; } = false;
        public float DamageMultiplier { get; set; } = 1.0f;
    }
    
    public enum LogLevel
    {
        Debug,
        Info,
        Warning,
        Error,
        Critical
    }
}
