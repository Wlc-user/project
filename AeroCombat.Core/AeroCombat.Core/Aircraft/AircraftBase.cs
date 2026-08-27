using System;
using AeroCombat.Core.Combat;
using AeroCombat.Core.Weapons;
using AeroCombat.Core.Sensors;

namespace AeroCombat.Core.Aircraft
{
    public class AircraftBase : IBuffTarget
    {
        public int AircraftId { get; set; }
        public string AircraftName { get; set; } = "";
        public string AircraftType { get; set; } = "";
        
        public Vector3 Position { get; set; }
        public Vector3 Velocity { get; set; }
        public Vector3 Rotation { get; set; }
        public Vector3 Acceleration { get; set; }
        
        public float MaxSpeed { get; set; }
        public float CurrentSpeed { get; set; }
        public float AccelerationRate { get; set; }
        public float TurnRate { get; set; }
        public float ClimbRate { get; set; }
        
        public float Health { get; set; }
        public float MaxHealth { get; set; }
        public float ShieldStrength { get; set; }
        public float MaxShield { get; set; }
        public float WeaponDamage { get; set; }
        public float EvasionChance { get; set; }
        public float SensorRange { get; set; }
        
        public CombatState CurrentState { get; set; }
        public bool IsAlive => Health > 0;
        public bool IsShieldActive => ShieldStrength > 0;
        
        public WeaponManager WeaponSystem { get; set; } = new WeaponManager();
        public SensorManager SensorSystem { get; set; } = new SensorManager();
        
        public int TargetId => AircraftId;
        float IBuffTarget.MaxSpeed { get => MaxSpeed; set => MaxSpeed = value; }
        float IBuffTarget.CurrentSpeed { get => CurrentSpeed; set => CurrentSpeed = value; }
        float IBuffTarget.ShieldStrength { get => ShieldStrength; set => ShieldStrength = value; }
        float IBuffTarget.WeaponDamage { get => WeaponDamage; set => WeaponDamage = value; }
        float IBuffTarget.EvasionChance { get => EvasionChance; set => EvasionChance = value; }
        float IBuffTarget.SensorRange { get => SensorRange; set => SensorRange = value; }
        float IBuffTarget.Health { get => Health; set => Health = value; }
        float IBuffTarget.MaxHealth => MaxHealth;
        
        public AircraftBase()
        {
            Position = Vector3.Zero;
            Velocity = Vector3.Zero;
            Rotation = Vector3.Zero;
            Acceleration = Vector3.Zero;
            
            Health = 100;
            MaxHealth = 100;
            ShieldStrength = 0;
            MaxShield = 0;
            WeaponDamage = 10;
            EvasionChance = 0.1f;
            SensorRange = 10000;
            
            CurrentState = CombatState.Idle;
        }
        
        public virtual void Initialize(AircraftConfig config)
        {
            AircraftId = config.AircraftId;
            AircraftName = config.AircraftName;
            AircraftType = config.AircraftType;
            MaxSpeed = config.MaxSpeed;
            AccelerationRate = config.AccelerationRate;
            TurnRate = config.TurnRate;
            ClimbRate = config.ClimbRate;
            MaxHealth = config.MaxHealth;
            Health = config.MaxHealth;
            MaxShield = config.MaxShield;
            ShieldStrength = config.MaxShield;
            WeaponDamage = config.WeaponDamage;
            EvasionChance = config.EvasionChance;
            SensorRange = config.SensorRange;
        }
        
        public virtual void Update(float deltaTime)
        {
            if (!IsAlive) return;
            
            UpdatePhysics(deltaTime);
            UpdateShieldRecovery(deltaTime);
            WeaponSystem?.Update(deltaTime);
            SensorSystem?.Update(deltaTime);
        }
        
        protected virtual void UpdatePhysics(float deltaTime)
        {
            Velocity += Acceleration * deltaTime;
            
            if (Velocity.Length() > MaxSpeed)
            {
                Velocity = Velocity.Normalized() * MaxSpeed;
            }
            
            Position += Velocity * deltaTime;
            CurrentSpeed = Velocity.Length();
        }
        
        protected virtual void UpdateShieldRecovery(float deltaTime)
        {
            if (ShieldStrength < MaxShield)
            {
                ShieldStrength = Math.Min(MaxShield, ShieldStrength + MaxShield * 0.01f * deltaTime);
            }
        }
        
        public virtual void TakeDamage(float damage)
        {
            if (!IsAlive) return;
            
            if (ShieldStrength > 0)
            {
                float shieldDamage = Math.Min(ShieldStrength, damage);
                ShieldStrength -= shieldDamage;
                damage -= shieldDamage;
            }
            
            if (damage > 0)
            {
                Health -= damage;
                
                if (Health <= 0)
                {
                    Health = 0;
                    OnDestroyed();
                }
            }
        }
        
        public virtual void Heal(float amount)
        {
            Health = Math.Min(MaxHealth, Health + amount);
        }
        
        public virtual void FireWeapon(object targetPosition)
        {
            WeaponSystem?.FireAllWeapons(AircraftId, targetPosition);
        }
        
        protected virtual void OnDestroyed()
        {
            CurrentState = CombatState.Destroyed;
            Console.WriteLine($"[AircraftBase] 飞行器 {AircraftId} 被击毁");
        }
        
        public virtual void Respawn(Vector3 spawnPosition)
        {
            Position = spawnPosition;
            Velocity = Vector3.Zero;
            Acceleration = Vector3.Zero;
            Health = MaxHealth;
            ShieldStrength = MaxShield;
            CurrentState = CombatState.Idle;
        }
    }
    
    public struct Vector3
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        
        public Vector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        
        public static Vector3 Zero => new Vector3(0, 0, 0);
        
        public float Length()
        {
            return (float)Math.Sqrt(X * X + Y * Y + Z * Z);
        }
        
        public Vector3 Normalized()
        {
            float len = Length();
            return len > 0 ? new Vector3(X / len, Y / len, Z / len) : Zero;
        }
        
        public static Vector3 operator +(Vector3 a, Vector3 b)
        {
            return new Vector3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        }
        
        public static Vector3 operator -(Vector3 a, Vector3 b)
        {
            return new Vector3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        }
        
        public static Vector3 operator *(Vector3 a, float scalar)
        {
            return new Vector3(a.X * scalar, a.Y * scalar, a.Z * scalar);
        }
        
        public override string ToString()
        {
            return $"({X:F2}, {Y:F2}, {Z:F2})";
        }
    }
}
