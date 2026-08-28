using System;
using UnityEngine;
using DroneSim.Equipment;

namespace DroneSim.Simulation
{
    public class UnifiedAnalyzer
    {
        private DroneModel drone;
        private const float Dt = 0.001f;
        
        public UnifiedAnalyzer()
        {
            drone = new DroneModel();
        }
        
        public FlightData RunFlightSimulation(float throttleProfile, float duration)
        {
            drone.Initialize();
            var data = new FlightData();
            
            for (float t = 0f; t < duration; t += Dt)
            {
                float throttle = GetThrottle(t, throttleProfile);
                drone.Update(Dt, new Equipment.ControlInput { throttle = throttle });
                data.Record(t, drone.Position.y, drone.Velocity.y, throttle);
            }
            
            return data;
        }
        
        public FlightData RunMissionSimulation(float duration)
        {
            drone.Initialize();
            var data = new FlightData();
            
            for (float t = 0f; t < duration; t += Dt)
            {
                float throttle;
                if (t < 3f) throttle = 0.8f;           // 起飞（>悬停油门）
                else if (t < 8f) throttle = 0.75f;      // 爬升
                else if (t < 20f) throttle = 0.7f;      // 悬停（=HoverThrottle）
                else if (t < 25f) throttle = 0.6f;      // 下降
                else throttle = 0.7f;                   // 恢复悬停
                
                drone.Update(Dt, new Equipment.ControlInput { throttle = throttle });
                data.Record(t, drone.Position.y, drone.Velocity.y, throttle);
            }
            
            return data;
        }
        
        private float GetThrottle(float t, float profile)
        {
            if (profile == 0f) return DroneModel.HoverThrottle;  // 悬停
            else if (profile == 1f) return 0.8f;                  // 爬升
            else if (profile == 0.5f) return 0.75f;               // 温和爬升
            else return 0.6f;                                      // 下降
        }
    }
    
    public class FlightData
    {
        public System.Collections.Generic.List<float> time = new();
        public System.Collections.Generic.List<float> altitude = new();
        public System.Collections.Generic.List<float> velocity = new();
        public System.Collections.Generic.List<float> throttle = new();
        
        public void Record(float t, float alt, float vel, float thr)
        {
            time.Add(t); altitude.Add(alt); velocity.Add(vel); throttle.Add(thr);
        }
        
        public float MaxAltitude
        {
            get { float max = float.MinValue; foreach (float a in altitude) max = Mathf.Max(max, a); return max; }
        }
        public float MaxVelocity
        {
            get { float max = float.MinValue; foreach (float v in velocity) max = Mathf.Max(max, Mathf.Abs(v)); return max; }
        }
        public float FinalAltitude => altitude.Count > 0 ? altitude[altitude.Count-1] : 0f;
    }
}