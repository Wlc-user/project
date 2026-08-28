using System;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// IMU (Inertial Measurement Unit) simulator
    /// Models gyroscope + accelerometer with realistic noise
    /// </summary>
    public class IMUSimulator
    {
        private float gyroNoiseStd;
        private float accelNoiseStd;
        private float gyroBiasDrift;
        private Vector3 gyroBias;
        private System.Random rng;
        
        public IMUSimulator(float gyroNoiseDeg = 0.01f, float accelNoiseMg = 2.5f)
        {
            gyroNoiseStd = gyroNoiseDeg * Mathf.Deg2Rad;
            accelNoiseStd = accelNoiseMg * 0.001f * 9.81f;
            gyroBiasDrift = 0.0001f;
            gyroBias = Vector3.zero;
            rng = new System.Random(42);
        }
        
        public Vector3 ReadGyro(Vector3 trueAngularRate, float dt)
        {
            gyroBias += new Vector3(
                Gaussian() * gyroBiasDrift * dt,
                Gaussian() * gyroBiasDrift * dt,
                Gaussian() * gyroBiasDrift * dt
            );
            
            return trueAngularRate + gyroBias + new Vector3(
                Gaussian() * gyroNoiseStd,
                Gaussian() * gyroNoiseStd,
                Gaussian() * gyroNoiseStd
            );
        }
        
        public Vector3 ReadAccel(Vector3 trueAcceleration, Quaternion rotation)
        {
            Vector3 gravityBody = Quaternion.Inverse(rotation) * new Vector3(0f, -9.81f, 0f);
            Vector3 specificForce = trueAcceleration + gravityBody;
            return specificForce + new Vector3(
                Gaussian() * accelNoiseStd,
                Gaussian() * accelNoiseStd,
                Gaussian() * accelNoiseStd
            );
        }
        
        private float Gaussian()
        {
            double u1 = 1.0 - rng.NextDouble();
            double u2 = 1.0 - rng.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2));
        }
        
        public void Reset()
        {
            gyroBias = Vector3.zero;
        }
    }
    
    /// <summary>
    /// GPS + Barometer simulator
    /// </summary>
    public class NavigationSensors
    {
        private float gpsNoiseStd;
        private float baroNoiseStd;
        private float _timeSeconds = 0f;
        private System.Random rng;
        
        public NavigationSensors(float gpsNoise = 1.5f, float baroNoise = 0.3f)
        {
            gpsNoiseStd = gpsNoise;
            baroNoiseStd = baroNoise;
            rng = new System.Random(123);
        }
        
        public Vector3 ReadGPS(Vector3 truePosition)
        {
            var noisy = truePosition + new Vector3(
                Gaussian() * gpsNoiseStd,
                Gaussian() * gpsNoiseStd * 2f,
                Gaussian() * gpsNoiseStd
            );
            
            return new Vector3(
                MathF.Round(noisy.x * 10f) / 10f,
                MathF.Round(noisy.y * 10f) / 10f,
                MathF.Round(noisy.z * 10f) / 10f
            );
        }
        
        public float ReadBaroAltitude(float trueAltitude, float dt)
        {
            _timeSeconds += dt;
            float drift = Mathf.Sin(_timeSeconds * 0.01f) * 0.2f;
            return trueAltitude + drift + Gaussian() * baroNoiseStd;
        }
        
        private float Gaussian()
        {
            double u1 = 1.0 - rng.NextDouble();
            double u2 = 1.0 - rng.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2));
        }
    }
}
