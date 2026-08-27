using System;
using System.Collections.Generic;
using AeroCombat.Core.Events;

namespace AeroCombat.Core.Weapons
{
    public enum WeaponType
    {
        Missile,
        Gun,
        Bomb,
        Laser,
        Rocket
    }
    
    public enum WeaponStatus
    {
        Ready,
        Reloading,
        Cooling,
        Empty,
        Malfunction
    }
    
    public abstract class WeaponBase
    {
        public int WeaponId { get; set; }
        public string WeaponName { get; set; } = "";
        public WeaponType Type { get; set; }
        public WeaponStatus Status { get; set; }
        
        public float Damage { get; set; }
        public float Range { get; set; }
        public float FireRate { get; set; }
        public float ReloadTime { get; set; }
        public float Accuracy { get; set; }
        public float ProjectileSpeed { get; set; }
        
        public int MaxAmmo { get; set; }
        public int CurrentAmmo { get; set; }
        public float CooldownTime { get; set; }
        public float CurrentCooldown { get; set; }
        
        public int OwnerId { get; set; }
        
        public bool IsReady => Status == WeaponStatus.Ready && 
                               CurrentAmmo > 0 && 
                               CurrentCooldown <= 0;
        
        public WeaponBase()
        {
            Status = WeaponStatus.Ready;
        }
        
        public virtual void Initialize(int weaponId, int ownerId)
        {
            WeaponId = weaponId;
            OwnerId = ownerId;
            CurrentAmmo = MaxAmmo;
        }
        
        public virtual void Update(float deltaTime)
        {
            if (CurrentCooldown > 0)
            {
                CurrentCooldown -= deltaTime;
                if (CurrentCooldown <= 0)
                {
                    CurrentCooldown = 0;
                    if (Status == WeaponStatus.Cooling)
                    {
                        Status = WeaponStatus.Ready;
                    }
                }
            }
        }
        
        public virtual bool Fire(object targetPosition)
        {
            if (!IsReady) return false;
            
            if (CurrentAmmo <= 0)
            {
                Status = WeaponStatus.Empty;
                return false;
            }
            
            bool fired = PerformFire(targetPosition);
            
            if (fired)
            {
                CurrentAmmo--;
                CurrentCooldown = FireRate;
                Status = WeaponStatus.Cooling;
            }
            
            return fired;
        }
        
        protected abstract bool PerformFire(object targetPosition);
        
        public virtual void Reload()
        {
            if (Status == WeaponStatus.Reloading) return;
            
            Status = WeaponStatus.Reloading;
            CurrentCooldown = ReloadTime;
            CurrentAmmo = MaxAmmo;
        }
        
        public virtual float CalculateDamage(float distance)
        {
            float falloff = Math.Max(0, 1 - (distance / Range) * 0.5f);
            return Damage * falloff;
        }
    }
    
    public class MissileSystem : WeaponBase
    {
        public float GuidanceAccuracy { get; set; }
        public float ExplosionRadius { get; set; }
        public bool IsHoming { get; set; }
        
        public MissileSystem()
        {
            Type = WeaponType.Missile;
            IsHoming = true;
            ExplosionRadius = 50f;
            GuidanceAccuracy = 0.9f;
        }
        
        protected override bool PerformFire(object targetPosition)
        {
            Console.WriteLine($"[MissileSystem] 导弹发射");
            return true;
        }
    }
    
    public class GunSystem : WeaponBase
    {
        public int BurstSize { get; set; }
        public float SpreadAngle { get; set; }
        
        public GunSystem()
        {
            Type = WeaponType.Gun;
            BurstSize = 10;
            SpreadAngle = 2f;
            Accuracy = 0.7f;
        }
        
        protected override bool PerformFire(object targetPosition)
        {
            Console.WriteLine($"[GunSystem] 机炮射击");
            return true;
        }
    }
    
    public class WeaponManager
    {
        private Dictionary<int, WeaponBase> _weapons;
        private Dictionary<int, List<int>> _ownerWeapons;
        
        public WeaponManager()
        {
            _weapons = new Dictionary<int, WeaponBase>();
            _ownerWeapons = new Dictionary<int, List<int>>();
        }
        
        public void RegisterWeapon(int ownerId, WeaponBase weapon)
        {
            _weapons[weapon.WeaponId] = weapon;
            
            if (!_ownerWeapons.ContainsKey(ownerId))
            {
                _ownerWeapons[ownerId] = new List<int>();
            }
            _ownerWeapons[ownerId].Add(weapon.WeaponId);
        }
        
        public bool FireWeapon(int weaponId, object targetPosition)
        {
            if (!_weapons.ContainsKey(weaponId)) return false;
            return _weapons[weaponId].Fire(targetPosition);
        }
        
        public bool FireAllWeapons(int ownerId, object targetPosition)
        {
            if (!_ownerWeapons.ContainsKey(ownerId)) return false;
            
            bool anyFired = false;
            foreach (var weaponId in _ownerWeapons[ownerId])
            {
                if (_weapons.ContainsKey(weaponId))
                {
                    anyFired |= _weapons[weaponId].Fire(targetPosition);
                }
            }
            return anyFired;
        }
        
        public List<WeaponBase> GetOwnerWeapons(int ownerId)
        {
            if (!_ownerWeapons.ContainsKey(ownerId)) return new List<WeaponBase>();
            
            var weapons = new List<WeaponBase>();
            foreach (var weaponId in _ownerWeapons[ownerId])
            {
                if (_weapons.ContainsKey(weaponId))
                {
                    weapons.Add(_weapons[weaponId]);
                }
            }
            return weapons;
        }
        
        public void Update(float deltaTime)
        {
            foreach (var weapon in _weapons.Values)
            {
                weapon.Update(deltaTime);
            }
        }
    }
}
