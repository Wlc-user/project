using System;
using System.Collections.Generic;
using System.Linq;
using AeroCombat.Core.Events;

namespace AeroCombat.Core.Combat
{
    public enum BuffType
    {
        SpeedBoost,      // 速度提升
        ShieldBoost,     // 护盾增强
        WeaponOverdrive, // 武器过载
        StealthMode,     // 隐身模式
        ECMJammer,       // 电子干扰
        DamageOverTime,  // 持续伤害
        HealOverTime,    // 持续治疗
        ArmorPiercing,   // 穿甲
        EvasionBoost,    // 闪避提升
        SensorBoost      // 传感器增强
    }
    
    public enum BuffStackingType
    {
        None,           // 不堆叠
        Refresh,        // 刷新持续时间
        Stack,          // 叠加效果
        Extend          // 延长持续时间
    }
    
    [Serializable]
    public class CombatBuff
    {
        public BuffType Type { get; set; }
        public float Duration { get; set; }
        public float Magnitude { get; set; }
        public float RemainingTime { get; set; }
        public bool IsActive { get; set; }
        public BuffStackingType StackingType { get; set; }
        public int StackCount { get; set; }
        public int MaxStacks { get; set; } = 1;
        public int TargetId { get; set; }
        
        public Action<IBuffTarget> OnApply { get; set; }
        public Action<IBuffTarget, float> OnUpdate { get; set; }
        public Action<IBuffTarget> OnRemove { get; set; }
        
        public float GetEffectiveMagnitude()
        {
            return Magnitude * (StackingType == BuffStackingType.Stack ? StackCount : 1);
        }
    }
    
    public interface IBuffTarget
    {
        int TargetId { get; }
        float MaxSpeed { get; set; }
        float CurrentSpeed { get; set; }
        float ShieldStrength { get; set; }
        float WeaponDamage { get; set; }
        float EvasionChance { get; set; }
        float SensorRange { get; set; }
        float Health { get; set; }
        float MaxHealth { get; }
    }
    
    public class BuffManager
    {
        private readonly Dictionary<BuffType, List<CombatBuff>> _activeBuffs = new();
        private readonly Dictionary<int, IBuffTarget> _targets = new();
        private readonly object _lock = new();
        
        public void RegisterTarget(IBuffTarget target)
        {
            _targets[target.TargetId] = target;
        }
        
        public void UnregisterTarget(int targetId)
        {
            _targets.Remove(targetId);
        }
        
        public bool ApplyBuff(int targetId, CombatBuff buff)
        {
            lock (_lock)
            {
                if (!_targets.ContainsKey(targetId)) return false;
                
                var target = _targets[targetId];
                buff.TargetId = targetId;
                
                if (!_activeBuffs.ContainsKey(buff.Type))
                {
                    _activeBuffs[buff.Type] = new List<CombatBuff>();
                }
                
                // 检查堆叠规则
                var existingBuff = _activeBuffs[buff.Type]
                    .FirstOrDefault(b => b.IsActive && b.TargetId == targetId);
                
                if (existingBuff != null)
                {
                    switch (buff.StackingType)
                    {
                        case BuffStackingType.None:
                            return false;
                            
                        case BuffStackingType.Refresh:
                            existingBuff.RemainingTime = buff.Duration;
                            return true;
                            
                        case BuffStackingType.Stack:
                            if (existingBuff.StackCount < existingBuff.MaxStacks)
                            {
                                existingBuff.StackCount++;
                                existingBuff.RemainingTime = buff.Duration;
                                existingBuff.OnApply?.Invoke(target);
                            }
                            return true;
                            
                        case BuffStackingType.Extend:
                            existingBuff.RemainingTime += buff.Duration;
                            return true;
                    }
                }
                
                // 应用新buff
                buff.IsActive = true;
                buff.RemainingTime = buff.Duration;
                buff.StackCount = 1;
                _activeBuffs[buff.Type].Add(buff);
                
                buff.OnApply?.Invoke(target);
                ApplyBuffEffects(target, buff, true);
                
                // 发布事件
                EventBus.Instance.Publish(new BuffAppliedEvent
                {
                    TargetId = targetId,
                    BuffType = buff.Type.ToString(),
                    Duration = buff.Duration,
                    Magnitude = buff.Magnitude
                });
                
                return true;
            }
        }
        
        public bool RemoveBuff(int targetId, BuffType buffType)
        {
            lock (_lock)
            {
                if (!_activeBuffs.ContainsKey(buffType)) return false;
                
                var buff = _activeBuffs[buffType]
                    .FirstOrDefault(b => b.IsActive && b.TargetId == targetId);
                if (buff == null) return false;
                
                if (_targets.ContainsKey(targetId))
                {
                    var target = _targets[targetId];
                    buff.OnRemove?.Invoke(target);
                    ApplyBuffEffects(target, buff, false);
                }
                
                buff.IsActive = false;
                _activeBuffs[buffType].Remove(buff);
                
                return true;
            }
        }
        
        public void Update(float deltaTime)
        {
            lock (_lock)
            {
                var buffsToRemove = new List<(int targetId, BuffType buffType)>();
                
                foreach (var buffList in _activeBuffs.Values)
                {
                    foreach (var buff in buffList.Where(b => b.IsActive))
                    {
                        buff.RemainingTime -= deltaTime;
                        
                        if (_targets.ContainsKey(buff.TargetId))
                        {
                            var target = _targets[buff.TargetId];
                            buff.OnUpdate?.Invoke(target, deltaTime);
                            
                            // 处理持续效果
                            if (buff.Type == BuffType.DamageOverTime)
                            {
                                target.Health -= buff.Magnitude * deltaTime;
                            }
                            else if (buff.Type == BuffType.HealOverTime)
                            {
                                target.Health = Math.Min(
                                    target.Health + buff.Magnitude * deltaTime, 
                                    target.MaxHealth
                                );
                            }
                        }
                        
                        if (buff.RemainingTime <= 0)
                        {
                            buffsToRemove.Add((buff.TargetId, buff.Type));
                        }
                    }
                }
                
                // 移除过期的buff
                foreach (var (targetId, buffType) in buffsToRemove)
                {
                    RemoveBuff(targetId, buffType);
                }
            }
        }
        
        private void ApplyBuffEffects(IBuffTarget target, CombatBuff buff, bool isApplying)
        {
            float magnitude = buff.GetEffectiveMagnitude();
            float sign = isApplying ? 1 : -1;
            
            switch (buff.Type)
            {
                case BuffType.SpeedBoost:
                    target.MaxSpeed += sign * magnitude;
                    break;
                    
                case BuffType.ShieldBoost:
                    target.ShieldStrength += sign * magnitude;
                    break;
                    
                case BuffType.WeaponOverdrive:
                    target.WeaponDamage *= (1 + sign * magnitude);
                    break;
                    
                case BuffType.EvasionBoost:
                    target.EvasionChance += sign * magnitude;
                    break;
                    
                case BuffType.SensorBoost:
                    target.SensorRange *= (1 + sign * magnitude);
                    break;
            }
        }
        
        public List<CombatBuff> GetActiveBuffs(int targetId)
        {
            lock (_lock)
            {
                return _activeBuffs.Values
                    .SelectMany(list => list)
                    .Where(b => b.IsActive && b.TargetId == targetId)
                    .ToList();
            }
        }
        
        public void ClearAllBuffs()
        {
            lock (_lock)
            {
                foreach (var buffList in _activeBuffs.Values)
                {
                    foreach (var buff in buffList)
                    {
                        buff.IsActive = false;
                    }
                }
                _activeBuffs.Clear();
            }
        }
    }
}
