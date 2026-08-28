using System;
using UnityEngine;

namespace DroneSim.Core
{
    /// <summary>
    /// IMU传感器仿真（带噪声+偏置）
    /// </summary>
    public class ImuSensor
    {
        private System.Random rng = new(42);
        private Vector3 gyroBias = Vector3.zero;
        private Vector3 accelBias = Vector3.zero;
        
        public float GyroNoiseStd = 0.01f;   // rad/s
        public float AccelNoiseStd = 0.5f;   // m/s²
        public float BiasDrift = 0.0001f;    // rad/s²
        
        /// <summary>
        /// 读取陀螺仪（角速度，带噪声）
        /// </summary>
        public Vector3 ReadGyro(Vector3 trueAngularRate, float dt)
        {
            gyroBias += new Vector3(Gauss() * BiasDrift * dt, Gauss() * BiasDrift * dt, Gauss() * BiasDrift * dt);
            return trueAngularRate + gyroBias + new Vector3(Gauss() * GyroNoiseStd, Gauss() * GyroNoiseStd, Gauss() * GyroNoiseStd);
        }
        
        /// <summary>
        /// 读取加速度计（比力，带噪声）
        /// </summary>
        public Vector3 ReadAccel(Vector3 trueAccel, Quaternion rotation)
        {
            Vector3 gravity = Quaternion.Inverse(rotation) * new Vector3(0f, -9.81f, 0f);
            Vector3 specificForce = trueAccel + gravity;
            return specificForce + new Vector3(Gauss() * AccelNoiseStd, Gauss() * AccelNoiseStd, Gauss() * AccelNoiseStd);
        }
        
        private float Gauss()
        {
            double u1 = 1.0 - rng.NextDouble();
            double u2 = 1.0 - rng.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2));
        }
    }
    
    /// <summary>
    /// GPS传感器仿真（带误差）
    /// </summary>
    public class GpsSensor
    {
        private System.Random rng = new(123);
        public float PositionNoiseStd = 2f;  // meters
        
        public Vector3 ReadPosition(Vector3 truePosition)
        {
            return truePosition + new Vector3(Gauss() * PositionNoiseStd, Gauss() * PositionNoiseStd * 2f, Gauss() * PositionNoiseStd);
        }
        
        public float ReadAltitude(float trueAltitude)
        {
            return trueAltitude + Gauss() * 0.5f;
        }
        
        private float Gauss()
        {
            double u1 = 1.0 - rng.NextDouble();
            double u2 = 1.0 - rng.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2));
        }
    }
}