using System;
using UnityEngine;
using DroneSim.Core;

namespace DroneSim.Equipment
{
    public class DroneModel : IEquipment
    {
        public string EquipmentId => "DRONE-001";
        public string EquipmentName => "Mavic 3";
        public float Mass => 0.895f;
        public Vector3 Position { get; set; }
        public Vector3 Velocity { get; set; }
        
        private float motorRpm;
        private float motorTimeConstant = 0.025f;
        
        // Mavic 3 physics
        private const float MaxTotalThrust = 18f;   // 4 × 4.5N
        private const float MaxRpm = 8000f;
        private const float Gravity = 9.81f;
        
        // 悬停油门：sqrt(重量/最大推力) = sqrt(8.78/18) = 0.698
        public const float HoverThrottle = 0.7f;
        
        public void Initialize()
        {
            Position = new Vector3(0f, 10f, 0f);
            Velocity = Vector3.zero;
            motorRpm = 0f;
        }
        
        public void Update(float dt, ControlInput input)
        {
            // 用RK4积分
            float[] state = { Position.y, Velocity.y, motorRpm };
            float[] result = Rk4Solver.Step(
                (t, s) => Derivative(t, s, input.throttle),
                state, 0f, dt);
            
            Position = new Vector3(Position.x, result[0], Position.z);
            Velocity = new Vector3(Velocity.x, result[1], Velocity.z);
            motorRpm = result[2];
            
            // 地面碰撞
            if (Position.y < 0.1f)
            {
                Position = new Vector3(Position.x, 0.1f, Position.z);
                if (Velocity.y < 0f) Velocity = new Vector3(Velocity.x, 0f, Velocity.z);
            }
            
            if (input.reset) Initialize();
        }
        
        private float[] Derivative(float t, float[] state, float throttle)
        {
            float velocity = state[1];
            float rpm = state[2];
            
            // 电机动态
            float targetRpm = throttle * MaxRpm;
            float rpmDot = (targetRpm - rpm) / motorTimeConstant;
            
            // 推力 = 最大推力 × (RPM/最大RPM)²
            float rpmRatio = rpm / MaxRpm;
            float totalThrust = MaxTotalThrust * rpmRatio * rpmRatio;
            
            // 重力
            float weight = Mass * Gravity;
            
            // 阻力
            float drag = 0.1f * velocity * Mathf.Abs(velocity);
            
            // 加速度
            float accel = (totalThrust - weight - drag) / Mass;
            
            return new float[] { velocity, accel, rpmDot };
        }
        
        public void Reset() => Initialize();
        
        public string GetStatus()
        {
            return EquipmentName + ": Alt=" + Position.y.ToString("F1") + "m, Vel=" + Velocity.y.ToString("F1") + "m/s";
        }
    }
}
public partial class DroneModelExtensions
{
    public static void MoveTowards(DroneSim.Equipment.DroneModel drone, UnityEngine.Vector3 target, float dt)
    {
        var direction = target - drone.Position;
        float dist = direction.magnitude;
        if (dist < 0.5f) return;
        float step = Math.Min(15f * dt, dist);
        drone.Position = drone.Position + direction.normalized * step;
    }
}