using System;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// Realistic wind model with gusts and turbulence
    /// Based on Dryden wind turbulence model (MIL-STD-1797)
    /// </summary>
    public class WindModel
    {
        private float meanWindSpeed;
        private float gustSpeed;
        private float turbulenceIntensity;
        
        // Internal state
        private Vector3 currentWind;
        private Vector3 gustTarget;
        private float gustTimer;
        private float gustDuration;
        private System.Random rng;
        
        // Turbulence filters
        private float[] filterStates;
        private const float TurbulenceTimeConstant = 2.0f;
        
        public WindModel(float meanWind = 2.5f, float gust = 1.0f, float turbulence = 0.25f)
        {
            meanWindSpeed = meanWind;
            gustSpeed = gust;
            turbulenceIntensity = turbulence;
            rng = new System.Random(456);
            filterStates = new float[3];
            currentWind = Vector3.zero;
            gustTarget = Vector3.zero;
            gustTimer = 0f;
            gustDuration = 0f;
        }
        
        /// <summary>
        /// Update wind model
        /// </summary>
        public Vector3 Update(float dt, float altitude)
        {
            // Wind speed increases with altitude
            float altitudeFactor = Mathf.Pow(Mathf.Max(altitude, 1f) / 50f, 0.2f);
            float effectiveMeanWind = meanWindSpeed * altitudeFactor;
            
            // Update gusts
            gustTimer += dt;
            if (gustTimer >= gustDuration)
            {
                // New gust
                gustTimer = 0f;
                gustDuration = 2f + (float)rng.NextDouble() * 8f;
                
                float gustAngle = (float)rng.NextDouble() * 2f * Mathf.PI;
                float gustMagnitude = gustSpeed * (float)rng.NextDouble();
                gustTarget = new Vector3(
                    Mathf.Cos(gustAngle) * gustMagnitude,
                    0f,
                    Mathf.Sin(gustAngle) * gustMagnitude
                );
            }
            
            // Smooth gust transition
            float gustAlpha = dt / 1.5f;
            currentWind = LerpVector(currentWind, gustTarget, gustAlpha);
            
            // Add turbulence (filtered noise)
            Vector3 turbulence = new Vector3(
                UpdateTurbulence(0, dt),
                UpdateTurbulence(1, dt),
                UpdateTurbulence(2, dt)
            ) * turbulenceIntensity * effectiveMeanWind;
            
            // Mean wind direction
            Vector3 meanWindDir = new Vector3(1f, 0f, 0.3f).normalized;
            Vector3 meanWind = meanWindDir * effectiveMeanWind;
            
            return meanWind + currentWind + turbulence;
        }
        
        private static Vector3 LerpVector(Vector3 a, Vector3 b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return new Vector3(
                a.x + (b.x - a.x) * t,
                a.y + (b.y - a.y) * t,
                a.z + (b.z - a.z) * t
            );
        }
        
        private float UpdateTurbulence(int axis, float dt)
        {
            float noise = (float)(rng.NextDouble() - 0.5) * 2f;
            float alpha = dt / (TurbulenceTimeConstant + dt);
            filterStates[axis] = filterStates[axis] * (1f - alpha) + noise * alpha;
            return filterStates[axis];
        }
        
        public void Reset()
        {
            currentWind = Vector3.zero;
            gustTarget = Vector3.zero;
            gustTimer = 0f;
            gustDuration = 0f;
            filterStates = new float[3];
        }
    }
}
