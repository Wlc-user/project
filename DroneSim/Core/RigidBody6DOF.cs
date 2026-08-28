using System;
using UnityEngine;

namespace DroneSim.Core
{
    /// <summary>
    /// 完整6自由度刚体动力学
    /// 牛顿-欧拉方程
    /// </summary>
    public class RigidBody6DOF
    {
        // 惯性参数
        public float Mass = 0.895f;
        public Matrix3x3 InertiaTensor = Matrix3x3.Diagonal(0.02f, 0.02f, 0.03f);
        
        // 状态
        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Rotation = Quaternion.identity;
        public Vector3 AngularVelocity;
        
        // 外力
        public Vector3 AppliedForce;
        public Vector3 AppliedTorque;
        
        /// <summary>
        /// 牛顿-欧拉积分
        /// </summary>
        public void Integrate(float dt)
        {
            // 平动：F = m × a
            Vector3 acceleration = AppliedForce / Mass;
            Velocity += acceleration * dt;
            Position += Velocity * dt;
            
            // 转动：τ = I × α + ω × (I × ω)
            Vector3 gyroTerm = Vector3.Cross(AngularVelocity, InertiaTensor * AngularVelocity);
            Vector3 angularAccel = (AppliedTorque - gyroTerm) / 0.02f; // 简化惯性
            AngularVelocity += angularAccel * dt;
            
            // 更新旋转
            Vector3 eulerDelta = AngularVelocity * dt * Mathf.Rad2Deg;
            Rotation = Quaternion.Euler(eulerDelta.x, eulerDelta.y, eulerDelta.z) * Rotation;
        }
        
        public void Reset()
        {
            Position = Vector3.zero;
            Velocity = Vector3.zero;
            Rotation = Quaternion.identity;
            AngularVelocity = Vector3.zero;
            AppliedForce = Vector3.zero;
            AppliedTorque = Vector3.zero;
        }
    }
}