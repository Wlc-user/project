using System;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// Brushless motor + ESC + propeller model
    /// Simulates realistic motor response with time delay
    /// </summary>
    public class MotorModel
    {
        // Motor parameters (Mavic 3 class)
        public float maxThrust;         // N (per motor)
        public float timeConstant;      // s (first-order response)
        public float pwmFrequency;      // Hz (ESC update rate)
        public float minPwm;            // 0-1 (arming threshold)
        
        // State
        private float currentThrust;
        private float targetThrust;
        private float escTimer;
        private System.Random rng = new System.Random();
        
        public MotorModel(float maxThrustN = 4.5f, float responseTimeMs = 25f)
        {
            maxThrust = maxThrustN;
            timeConstant = responseTimeMs / 1000f;
            pwmFrequency = 400f;  // Typical ESC frequency
            minPwm = 0.05f;
            currentThrust = 0f;
            targetThrust = 0f;
            escTimer = 0f;
        }
        
        /// <summary>
        /// Set motor command (0-1 throttle)
        /// </summary>
        public void SetCommand(float throttle, float dt)
        {
            // ESC updates at PWM frequency
            escTimer += dt;
            float escPeriod = 1f / pwmFrequency;
            
            if (escTimer >= escPeriod)
            {
                escTimer -= escPeriod;
                
                // Deadzone
                float cmd = throttle;
                if (cmd < minPwm && cmd > 0f)
                    cmd = 0f;
                
                targetThrust = cmd * maxThrust;
            }
        }
        
        /// <summary>
        /// Update motor dynamics (first-order response)
        /// </summary>
        public float Update(float dt)
        {
            // First-order lag: thrust approaches target
            float alpha = 1f - Mathf.Exp(-dt / timeConstant);
            currentThrust += (targetThrust - currentThrust) * alpha;
            
            // Add small vibration noise (motor imbalance)
            float vibration = (float)(rng.NextDouble() - 0.5) * 0.01f * currentThrust;
            
            return currentThrust + vibration;
        }
        
        /// <summary>
        /// Get current RPM (approximate from thrust)
        /// Thrust = ρ × C_T × D⁴ × RPM²
        /// For DJI 9450 prop: C_T ≈ 0.1, D = 0.238m
        /// </summary>
        public float GetRPM()
        {
            if (currentThrust <= 0f) return 0f;
            
            float rho = 1.225f;       // air density
            float CT = 0.1f;          // thrust coefficient
            float D = 0.238f;         // propeller diameter (m)
            float D4 = D * D * D * D;
            
            float rpm2 = currentThrust / (rho * CT * D4);
            return Mathf.Sqrt(rpm2) * 60f;  // RPM
        }
        
        public void Reset()
        {
            currentThrust = 0f;
            targetThrust = 0f;
            escTimer = 0f;
        }
    }
    
    /// <summary>
    /// 4-motor quadcopter motor array
    /// </summary>
    public class MotorArray
    {
        public MotorModel[] motors = new MotorModel[4];
        
        public MotorArray()
        {
            for (int i = 0; i < 4; i++)
            {
                motors[i] = new MotorModel();
            }
        }
        
        /// <summary>
        /// Apply motor commands (0-1 for each motor)
        /// </summary>
        public void SetCommands(Vector4 throttleCmds, float dt)
        {
            motors[0].SetCommand(throttleCmds.x, dt);
            motors[1].SetCommand(throttleCmds.y, dt);
            motors[2].SetCommand(throttleCmds.z, dt);
            motors[3].SetCommand(throttleCmds.w, dt);
        }
        
        /// <summary>
        /// Update all motors and get thrust vector
        /// </summary>
        public Vector4 Update(float dt)
        {
            return new Vector4(
                motors[0].Update(dt),
                motors[1].Update(dt),
                motors[2].Update(dt),
                motors[3].Update(dt)
            );
        }
        
        public void Reset()
        {
            foreach (var motor in motors)
                motor.Reset();
        }
    }
}
