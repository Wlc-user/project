using System;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// 3x3 matrix for inertia tensor
    /// </summary>
    public class QuadcopterRigidBody
    {
        // Mass properties
        public float mass = 0.895f;          // kg (Mavic 3)
        public Matrix3x3 inertiaTensor = Matrix3x3.Diagonal(0.02f, 0.02f, 0.03f);
        
        // Propeller properties
        public float propellerDiameter = 0.238f;  // m
        public float propellerRadius => propellerDiameter / 2f;
        public float thrustCoefficient = 0.1f;    // C_T
        public float torqueCoefficient = 0.012f;  // C_Q
        public float airDensity = 1.225f;         // kg/m3
        
        // Motor positions (X configuration)
        private Vector3[] motorPositions = {
            new Vector3(0.12f, 0f, 0.12f),   // Front-right
            new Vector3(-0.12f, 0f, -0.12f), // Rear-left
            new Vector3(-0.12f, 0f, 0.12f),  // Front-left
            new Vector3(0.12f, 0f, -0.12f)   // Rear-right
        };
        
        // State
        public Vector3 position;
        public Vector3 velocity;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 angularVelocity;
        
        public Vector3 LinearAcceleration { get; private set; }
        public Vector3 AngularAcceleration { get; private set; }
        
        /// <summary>
        /// Compute propeller thrust from motor RPM and airspeed
        /// </summary>
        public float PropellerThrust(float rpm, Vector3 airspeed)
        {
            if (rpm <= 0f) return 0f;
            
            float omega = rpm * 2f * Mathf.PI / 60f;  // rad/s
            float tipSpeed = omega * propellerRadius;
            
            // Advance ratio (forward flight effect)
            float advanceRatio = tipSpeed > 0.1f ? airspeed.magnitude / tipSpeed : 0f;
            
            // Thrust decreases with forward speed
            float thrustFactor = 1f - 0.25f * Mathf.Clamp(advanceRatio, 0f, 1f);
            
            // T = ¦Ñ ¡Á C_T ¡Á D? ¡Á ¦¸2
            float D4 = Mathf.Pow(propellerDiameter, 4);
            return airDensity * thrustCoefficient * D4 * omega * omega * thrustFactor;
        }
        
        /// <summary>
        /// Compute propeller torque from motor RPM
        /// </summary>
        public float PropellerTorque(float rpm)
        {
            if (rpm <= 0f) return 0f;
            
            float omega = rpm * 2f * Mathf.PI / 60f;
            float D5 = Mathf.Pow(propellerDiameter, 5);
            return airDensity * torqueCoefficient * D5 * omega * omega;
        }
        
        /// <summary>
        /// Integrate dynamics using Newton-Euler equations
        /// </summary>
        public void Integrate(Vector4 motorThrusts, Vector3 windVelocity, float dt)
        {
            // Compute total thrust (body frame up)
            float totalThrust = motorThrusts.x + motorThrusts.y + motorThrusts.z + motorThrusts.w;
            Vector3 thrustBody = new Vector3(0f, totalThrust, 0f);
            Vector3 thrustWorld = rotation * thrustBody;
            
            // Compute aerodynamic drag (world frame)
            Vector3 airspeed = velocity - windVelocity;
            float dragCoeff = 0.4f;
            Vector3 dragForce = -airspeed * (dragCoeff * airspeed.magnitude);
            
            // Gravity
            Vector3 gravity = new Vector3(0f, -9.81f * mass, 0f);
            
            // Total force
            Vector3 totalForce = thrustWorld + dragForce + gravity;
            
            // Newton's second law: a = F / m
            LinearAcceleration = totalForce / mass;
            velocity += LinearAcceleration * dt;
            position += velocity * dt;
            
            // Compute torques from motor thrusts (X configuration)
            Vector3 totalTorque = Vector3.zero;
            float armLength = 0.17f;
            
            // Roll torque (x-axis) - difference between left and right motors
            float rollTorque = (motorThrusts.x + motorThrusts.w - motorThrusts.y - motorThrusts.z) * armLength * 0.707f;
            // Pitch torque (z-axis)
            float pitchTorque = (motorThrusts.x + motorThrusts.z - motorThrusts.y - motorThrusts.w) * armLength * 0.707f;
            // Yaw torque (y-axis) - from propeller torques
            float yawTorque = (motorThrusts.x + motorThrusts.y - motorThrusts.z - motorThrusts.w) * armLength * 0.3f;
            
            totalTorque = new Vector3(rollTorque, yawTorque, pitchTorque);
            
            // Add gyroscopic torques from propellers
            Vector3 motorGyroTorque = ComputeMotorGyroTorque(motorThrusts);
            totalTorque += motorGyroTorque;
            
            // Add aerodynamic angular damping
            Vector3 angularDamping = -angularVelocity * 0.1f;
            totalTorque += angularDamping;
            
            // Euler's rotation equations: I¡¤¦Á + ¦Ø¡Á(I¡¤¦Ø) = ¦Ó
            Matrix3x3 I_world = TransformInertiaToWorld();
            Vector3 gyroTerm = Vector3.Cross(angularVelocity, I_world * angularVelocity);
            
            AngularAcceleration = I_world.Inverse() * (totalTorque - gyroTerm);
            angularVelocity += AngularAcceleration * dt;
            
            // Update rotation (body rates to quaternion)
            Vector3 eulerDelta = angularVelocity * dt * Mathf.Rad2Deg;
            rotation = Quaternion.Euler(eulerDelta) * rotation;
            rotation = NormalizeQuaternion(rotation);
        }
        
        /// <summary>
        /// Gyroscopic torque from spinning propellers
        /// </summary>
        private Vector3 ComputeMotorGyroTorque(Vector4 motorThrusts)
        {
            // Estimate propeller RPM from thrust
            float rpm0 = EstimateRpm(motorThrusts.x);
            float rpm1 = EstimateRpm(motorThrusts.y);
            float rpm2 = EstimateRpm(motorThrusts.z);
            float rpm3 = EstimateRpm(motorThrusts.w);
            
            // Total rotor angular momentum (body frame)
            float totalOmega = rpm0 + rpm1 + rpm2 + rpm3;
            float rotorInertia = 0.0001f;  // kg¡¤m2 per propeller
            float rotorMomentum = rotorInertia * totalOmega;
            
            // Gyroscopic torque = ¦Ø ¡Á (rotor momentum)
            return Vector3.Cross(angularVelocity, new Vector3(0f, rotorMomentum, 0f));
        }
        
        private float EstimateRpm(float thrust)
        {
            if (thrust <= 0f) return 0f;
            float D4 = Mathf.Pow(propellerDiameter, 4);
            float omega2 = thrust / (airDensity * thrustCoefficient * D4);
            return Mathf.Sqrt(omega2) * 60f / (2f * Mathf.PI);
        }
        
        private Matrix3x3 TransformInertiaToWorld()
        {
            // Transform inertia tensor from body to world frame
            // I_world = R ¡Á I_body ¡Á R^T
            // Simplified for diagonal inertia
            Vector3 euler = rotation.eulerAngles;
            float cosRoll = Mathf.Cos(euler.z * Mathf.Deg2Rad);
            float sinRoll = Mathf.Sin(euler.z * Mathf.Deg2Rad);
            
            // For small angles, approximate
            return inertiaTensor;
        }
        
        private Quaternion NormalizeQuaternion(Quaternion q)
        {
            float mag = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            if (mag < 1e-6f) return Quaternion.identity;
            return new Quaternion(q.x / mag, q.y / mag, q.z / mag, q.w / mag);
        }
        
        public void Reset()
        {
            position = Vector3.zero;
            velocity = Vector3.zero;
            rotation = Quaternion.identity;
            angularVelocity = Vector3.zero;
            LinearAcceleration = Vector3.zero;
            AngularAcceleration = Vector3.zero;
        }
    }
}
