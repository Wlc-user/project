using System;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// Cascaded PID flight controller
    /// Position → Velocity → Attitude → Angular Rate → Motor
    /// Each layer runs at different frequency (like real DJI)
    /// </summary>
    public class CascadedFlightController
    {
        // ========== Control layers ==========
        private PidController positionPidX;      // 50Hz
        private PidController positionPidY;      // 50Hz
        private PidController positionPidZ;      // 50Hz
        
        private PidController velocityPidX;      // 100Hz
        private PidController velocityPidY;      // 100Hz
        private PidController velocityPidZ;      // 100Hz
        
        private PidController attitudePidRoll;   // 250Hz
        private PidController attitudePidPitch;  // 250Hz
        private PidController attitudePidYaw;    // 250Hz
        
        private PidController ratePidRoll;       // 1000Hz
        private PidController ratePidPitch;      // 1000Hz
        private PidController ratePidYaw;        // 1000Hz
        
        // ========== Control limits ==========
        private float maxTiltAngle;        // deg
        private float maxAngularRate;      // deg/s
        private float maxVerticalSpeed;    // m/s
        private float maxHorizontalSpeed;  // m/s
        
        // ========== Mode parameters ==========
        public FlightModeParams CurrentMode { get; private set; }
        
        // ========== Target state ==========
        private Vector3 targetPosition;
        private Vector3 targetVelocity;
        private Quaternion targetAttitude;
        private float targetYawRate;
        private float targetAltitude;
        
        public CascadedFlightController()
        {
            InitializePids();
        }
        
        private void InitializePids()
        {
            // Position PID (outer loop, low frequency)
            positionPidX = new PidController(1.5f, 0.05f, 0.2f, 2f);
            positionPidY = new PidController(1.5f, 0.05f, 0.2f, 2f);
            positionPidZ = new PidController(2.0f, 0.1f, 0.3f, 2f);
            
            // Velocity PID (middle loop)
            velocityPidX = new PidController(3f, 0.1f, 0.3f, 3f);
            velocityPidY = new PidController(3f, 0.1f, 0.3f, 3f);
            velocityPidZ = new PidController(4f, 0.15f, 0.4f, 3f);
            
            // Attitude PID (inner loop)
            attitudePidRoll = new PidController(8f, 0.5f, 0.8f, 5f);
            attitudePidPitch = new PidController(8f, 0.5f, 0.8f, 5f);
            attitudePidYaw = new PidController(6f, 0.3f, 0.5f, 3f);
            
            // Rate PID (innermost loop, highest frequency)
            ratePidRoll = new PidController(12f, 0.3f, 0.5f, 8f);
            ratePidPitch = new PidController(12f, 0.3f, 0.5f, 8f);
            ratePidYaw = new PidController(10f, 0.2f, 0.4f, 6f);
        }
        
        /// <summary>
        /// Set flight mode (updates limits)
        /// </summary>
        public void SetMode(FlightModeParams mode)
        {
            CurrentMode = mode;
            maxTiltAngle = mode.maxTiltAngle;
            maxAngularRate = mode.maxYawRate;
            maxVerticalSpeed = mode.maxVerticalSpeed;
            maxHorizontalSpeed = mode.maxVelocity;
            
            // Reset PIDs for mode change
            ResetAllPids();
        }
        
        /// <summary>
        /// Set target position (for autonomous flight)
        /// </summary>
        public void SetTargetPosition(Vector3 position)
        {
            targetPosition = position;
        }
        
        /// <summary>
        /// Set target velocity (for manual control)
        /// </summary>
        public void SetTargetVelocity(Vector3 velocity)
        {
            targetVelocity = velocity;
        }
        
        /// <summary>
        /// Set target altitude (for altitude hold)
        /// </summary>
        public void SetTargetAltitude(float altitude)
        {
            targetAltitude = altitude;
        }
        
        /// <summary>
        /// Main control update - computes motor commands from current state
        /// </summary>
        public Vector4 Update(DroneState state, ControlInput input, float dt)
        {
            // ========== 1. Position control (50Hz) ==========
            Vector3 desiredVelocity = Vector3.zero;
            
            if (input.Reset == 1)
            {
                targetPosition = state.position;
                targetAltitude = state.position.y;
            }
            
            // Horizontal position hold (if sticks centered)
            if (Mathf.Abs(input.Roll) < 0.05f && Mathf.Abs(input.Pitch) < 0.05f)
            {
                Vector3 posError = targetPosition - state.position;
                desiredVelocity.x = positionPidX.Update(posError.x, dt);
                desiredVelocity.z = positionPidZ.Update(posError.z, dt);
                desiredVelocity.x = Mathf.Clamp(desiredVelocity.x, -maxHorizontalSpeed, maxHorizontalSpeed);
                desiredVelocity.z = Mathf.Clamp(desiredVelocity.z, -maxHorizontalSpeed, maxHorizontalSpeed);
            }
            else
            {
                // Manual velocity control from sticks
                desiredVelocity.x = input.Roll * maxHorizontalSpeed;
                desiredVelocity.z = input.Pitch * maxHorizontalSpeed;
                targetPosition = state.position;  // Update hold position
            }
            
            // Altitude control
            if (Mathf.Abs(input.Throttle - 0.5f) < 0.05f)
            {
                // Altitude hold
                float altError = targetAltitude - state.position.y;
                desiredVelocity.y = positionPidY.Update(altError, dt);
                desiredVelocity.y = Mathf.Clamp(desiredVelocity.y, -maxVerticalSpeed, maxVerticalSpeed);
            }
            else
            {
                // Manual throttle
                desiredVelocity.y = (input.Throttle - 0.5f) * 2f * maxVerticalSpeed;
                targetAltitude = state.position.y;
            }
            
            // ========== 2. Attitude control (250Hz) ==========
            // Convert desired velocity to desired attitude
            float desiredPitch = Mathf.Atan2(desiredVelocity.z, 9.81f) * Mathf.Rad2Deg;
            float desiredRoll = -Mathf.Atan2(desiredVelocity.x, 9.81f) * Mathf.Rad2Deg;
            
            desiredPitch = Mathf.Clamp(desiredPitch, -maxTiltAngle, maxTiltAngle);
            desiredRoll = Mathf.Clamp(desiredRoll, -maxTiltAngle, maxTiltAngle);
            
            // Yaw control
            float desiredYawRate = input.Yaw * maxAngularRate;
            targetAttitude = Quaternion.Euler(desiredPitch, state.rotation.eulerAngles.y + desiredYawRate * dt, desiredRoll);
            
            // Compute attitude error
            Vector3 currentEuler = state.rotation.eulerAngles;
            Vector3 targetEuler = targetAttitude.eulerAngles;
            float rollError = Mathf.DeltaAngle(currentEuler.z, targetEuler.z);
            float pitchError = Mathf.DeltaAngle(currentEuler.x, targetEuler.x);
            float yawError = Mathf.DeltaAngle(currentEuler.y, targetEuler.y);
            
            // ========== 3. Rate control (1000Hz) ==========
            // Compute desired angular rates from attitude errors
            float desiredRollRate = attitudePidRoll.Update(rollError * Mathf.Deg2Rad, dt);
            float desiredPitchRate = attitudePidPitch.Update(pitchError * Mathf.Deg2Rad, dt);
            float desiredYawRateCtrl = attitudePidYaw.Update(yawError * Mathf.Deg2Rad, dt);
            
            // Rate errors
            float rollRateError = desiredRollRate - state.angularVelocity.z;
            float pitchRateError = desiredPitchRate - state.angularVelocity.x;
            float yawRateError = desiredYawRateCtrl - state.angularVelocity.y;
            
            // ========== 4. Motor mixing ==========
            float rollCmd = ratePidRoll.Update(rollRateError, dt);
            float pitchCmd = ratePidPitch.Update(pitchRateError, dt);
            float yawCmd = ratePidYaw.Update(yawRateError, dt);
            
            // Throttle from altitude control
            float throttle = Mathf.Clamp(0.5f + desiredVelocity.y / (maxVerticalSpeed * 2f), 0f, 1f);
            
            // X configuration motor mixing
            float m1 = throttle + pitchCmd - rollCmd + yawCmd;
            float m2 = throttle - pitchCmd - rollCmd - yawCmd;
            float m3 = throttle + pitchCmd + rollCmd - yawCmd;
            float m4 = throttle - pitchCmd + rollCmd + yawCmd;
            
            m1 = Mathf.Clamp(m1, 0f, 1f);
            m2 = Mathf.Clamp(m2, 0f, 1f);
            m3 = Mathf.Clamp(m3, 0f, 1f);
            m4 = Mathf.Clamp(m4, 0f, 1f);
            
            return new Vector4(m1, m2, m3, m4);
        }
        
        private void ResetAllPids()
        {
            positionPidX.Reset();
            positionPidY.Reset();
            positionPidZ.Reset();
            velocityPidX.Reset();
            velocityPidY.Reset();
            velocityPidZ.Reset();
            attitudePidRoll.Reset();
            attitudePidPitch.Reset();
            attitudePidYaw.Reset();
            ratePidRoll.Reset();
            ratePidPitch.Reset();
            ratePidYaw.Reset();
        }
    }
    
    /// <summary>
    /// PID controller with anti-windup
    /// </summary>
    public class PidController
    {
        public float Kp { get; set; }
        public float Ki { get; set; }
        public float Kd { get; set; }
        public float MaxIntegral { get; set; }
        
        private float integral;
        private float prevError;
        private bool firstUpdate = true;
        
        public PidController(float kp, float ki, float kd, float maxIntegral = 1f)
        {
            Kp = kp;
            Ki = ki;
            Kd = kd;
            MaxIntegral = maxIntegral;
            Reset();
        }
        
        public float Update(float error, float dt)
        {
            if (firstUpdate)
            {
                prevError = error;
                firstUpdate = false;
            }
            
            // Integral with anti-windup
            integral += error * dt;
            integral = Mathf.Clamp(integral, -MaxIntegral, MaxIntegral);
            
            // Derivative with filtering
            float derivative = (error - prevError) / Mathf.Max(dt, 0.0001f);
            prevError = error;
            
            return Kp * error + Ki * integral + Kd * derivative;
        }
        
        public void Reset()
        {
            integral = 0f;
            prevError = 0f;
            firstUpdate = true;
        }
    }
}
