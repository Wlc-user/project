using System;
using UnityEngine;

namespace Aero
{
    /// <summary>
    /// DJI-style quadcopter flight dynamics model
    /// </summary>
    public struct DroneParams
    {
        // Physical properties
        public float mass;              // kg
        public float armLength;         // m (motor to center)
        public float motorMaxThrust;    // N per motor
        public float motorTimeConstant; // motor response time (s)
        public float dragCoeff;         // linear air drag
        public float angularDragCoeff;  // angular damping
        
        // Flight envelope limits (DJI-style)
        public float maxTiltAngle;      // degrees (P: 30, A: 35, S: 60)
        public float maxVerticalSpeed;  // m/s (P: 3, A: 5, S: 8)
        public float maxHorizontalSpeed;// m/s (P: 15, A: 18, S: 25)
        public float maxYawRate;        // deg/s (P: 150, A: 200, S: 300)
        
        // PID gains for attitude control
        public float kpAttitude;
        public float kiAttitude;
        public float kdAttitude;
        
        // PID gains for rate control (inner loop)
        public float kpRate;
        public float kiRate;
        public float kdRate;
        
        // PID gains for position control (outer loop)
        public float kpPosition;
        public float kiPosition;
        public float kdPosition;
        
        // Hover throttle (0-1)
        public float hoverThrottle;
        
        public static DroneParams DJI_Mavic3()
        {
            return new DroneParams
            {
                mass = 0.895f,              // Mavic 3 weight
                armLength = 0.17f,          // diagonal motor distance
                motorMaxThrust = 4.5f,      // ~450g thrust per motor
                motorTimeConstant = 0.05f,  // fast motor response
                dragCoeff = 0.3f,
                angularDragCoeff = 0.15f,
                
                // DJI P-mode limits
                maxTiltAngle = 30f,
                maxVerticalSpeed = 3f,
                maxHorizontalSpeed = 15f,
                maxYawRate = 150f,
                
                // Tuned PID for stable flight
                kpAttitude = 8f,
                kiAttitude = 0.5f,
                kdAttitude = 0.8f,
                
                kpRate = 12f,
                kiRate = 0.3f,
                kdRate = 0.5f,
                
                kpPosition = 2f,
                kiPosition = 0.1f,
                kdPosition = 1.5f,
                
                hoverThrottle = 0.5f
            };
        }
        
        public static DroneParams DJI_FPV_SMode()
        {
            var p = DJI_Mavic3();
            p.maxTiltAngle = 60f;
            p.maxVerticalSpeed = 8f;
            p.maxHorizontalSpeed = 25f;
            p.maxYawRate = 300f;
            p.kpAttitude = 6f;  // softer for sport mode
            p.kdAttitude = 0.6f;
            return p;
        }
    }

    /// <summary>
    /// DJI flight modes
    /// </summary>
    public enum DjiFlightMode
    {
        P_Mode,     // Position mode (GPS + vision)
        A_Mode,     // Attitude mode (no GPS)
        S_Mode,     // Sport mode
        Manual      // Manual mode (no stabilization)
    }

    /// <summary>
    /// Drone state
    /// </summary>
    public struct DroneState
    {
        public Vector3 position;
        public Vector3 velocity;
        public Quaternion rotation;
        public Vector3 angularVelocity;
        public Vector4 motorThrusts;  // per motor
        public float batteryVoltage;
        public float batteryPercent;
        public bool isFlying;
        public float flightTime;
    }

    /// <summary>
    /// DJI-style quadcopter core physics
    /// </summary>
    public static class DroneCore
    {
        private static Vector3 gravity = new Vector3(0f, -9.81f, 0f);
        
        /// <summary>
        /// Compute total thrust from 4 motors (X configuration)
        /// </summary>
        public static Vector3 ComputeThrust(in Vector4 motorThrusts, in Quaternion rotation)
        {
            float totalThrust = motorThrusts.x + motorThrusts.y + motorThrusts.z + motorThrusts.w;
            return rotation * Vector3.up * totalThrust;
        }
        
        /// <summary>
        /// Compute torque from motor thrusts (X configuration)
        /// </summary>
        public static Vector3 ComputeTorque(in Vector4 motorThrusts, float armLength)
        {
            // X configuration motor layout:
            //    M1 (front-right)  M2 (rear-left)
            //    M3 (front-left)   M4 (rear-right)
            float pitchTorque = (motorThrusts.x - motorThrusts.y - motorThrusts.z + motorThrusts.w) * armLength * 0.707f;
            float rollTorque = (motorThrusts.x - motorThrusts.y + motorThrusts.z - motorThrusts.w) * armLength * 0.707f;
            float yawTorque = (motorThrusts.x + motorThrusts.y - motorThrusts.z - motorThrusts.w) * armLength * 0.5f;
            
            return new Vector3(pitchTorque, yawTorque, rollTorque);
        }
        
        /// <summary>
        /// DJI-style motor mixing
        /// Input: throttle (0-1), pitch/roll/yaw commands (-1 to 1)
        /// Output: 4 motor thrusts
        /// </summary>
        public static Vector4 MotorMix(float throttle, float pitchCmd, float rollCmd, float yawCmd, in DroneParams p)
        {
            float baseThrust = throttle * p.motorMaxThrust;
            float halfRange = p.motorMaxThrust * 0.5f;
            
            // X configuration mixing
            float m1 = baseThrust + pitchCmd * halfRange - rollCmd * halfRange + yawCmd * halfRange;
            float m2 = baseThrust - pitchCmd * halfRange - rollCmd * halfRange - yawCmd * halfRange;
            float m3 = baseThrust + pitchCmd * halfRange + rollCmd * halfRange - yawCmd * halfRange;
            float m4 = baseThrust - pitchCmd * halfRange + rollCmd * halfRange + yawCmd * halfRange;
            
            // Clamp to valid range
            m1 = Mathf.Clamp(m1, 0f, p.motorMaxThrust);
            m2 = Mathf.Clamp(m2, 0f, p.motorMaxThrust);
            m3 = Mathf.Clamp(m3, 0f, p.motorMaxThrust);
            m4 = Mathf.Clamp(m4, 0f, p.motorMaxThrust);
            
            return new Vector4(m1, m2, m3, m4);
        }
        
        /// <summary>
        /// Apply DJI-style stick curves
        /// </summary>
        public static float ApplyStickCurve(float input, float expo = 0.3f)
        {
            // Exponential curve: softer in center, more aggressive at edges
            float absInput = Mathf.Abs(input);
            float sign = Mathf.Sign(input);
            return sign * (absInput * (1f - expo) + absInput * absInput * absInput * expo);
        }
        
        /// <summary>
        /// Apply throttle deadzone (50% = hover)
        /// </summary>
        public static float ApplyThrottleDeadzone(float stickInput, float hoverThrottle = 0.5f)
        {
            float deadzone = 0.05f;
            if (Mathf.Abs(stickInput - hoverThrottle) < deadzone)
                return hoverThrottle;
            return stickInput;
        }
        
        /// <summary>
        /// PID controller
        /// </summary>
        public struct PidController
        {
            public float kp, ki, kd;
            public float integral;
            public float prevError;
            public float maxIntegral;
            
            public PidController(float p, float i, float d, float maxI = 1f)
            {
                kp = p; ki = i; kd = d;
                integral = 0f;
                prevError = 0f;
                maxIntegral = maxI;
            }
            
            public float Update(float error, float dt)
            {
                integral += error * dt;
                integral = Mathf.Clamp(integral, -maxIntegral, maxIntegral);
                float derivative = (error - prevError) / Mathf.Max(dt, 0.001f);
                prevError = error;
                return kp * error + ki * integral + kd * derivative;
            }
            
            public void Reset()
            {
                integral = 0f;
                prevError = 0f;
            }
        }
        
        /// <summary>
        /// DJI attitude controller (outer loop)
        /// Converts desired attitude to desired angular rates
        /// </summary>
        public static Vector3 AttitudeController(
            in Quaternion currentRotation,
            in Quaternion desiredRotation,
            in PidController pid,
            float dt)
        {
            // Convert quaternions to euler angles for simpler control
            Vector3 currentEuler = currentRotation.eulerAngles;
            Vector3 desiredEuler = desiredRotation.eulerAngles;
            
            // Calculate angle error (shortest path)
            Vector3 angleError = new Vector3(
                Mathf.DeltaAngle(currentEuler.x, desiredEuler.x),
                Mathf.DeltaAngle(currentEuler.y, desiredEuler.y),
                Mathf.DeltaAngle(currentEuler.z, desiredEuler.z)
            );
            
            // Convert to radians and apply PID
            angleError *= Mathf.Deg2Rad;
            float pitchRate = pid.Update(angleError.x, dt);
            float yawRate = pid.Update(angleError.y, dt);
            float rollRate = pid.Update(angleError.z, dt);
            
            return new Vector3(pitchRate, yawRate, rollRate);
        }
        
        /// <summary>
        /// DJI rate controller (inner loop)
        /// Converts desired angular rates to motor commands
        /// </summary>
        public static Vector3 RateController(
            in Vector3 currentRate,
            in Vector3 desiredRate,
            in PidController pid,
            float dt)
        {
            Vector3 rateError = desiredRate - currentRate;
            float pitchCmd = pid.Update(rateError.x, dt);
            float yawCmd = pid.Update(rateError.y, dt);
            float rollCmd = pid.Update(rateError.z, dt);
            return new Vector3(pitchCmd, yawCmd, rollCmd);
        }
    }
}
