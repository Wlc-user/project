using System;
using UnityEngine;

namespace Aero.DroneSim
{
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
            
            integral += error * dt;
            integral = Mathf.Clamp(integral, -MaxIntegral, MaxIntegral);
            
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