using System;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// Extended Kalman Filter for sensor fusion
    /// Fuses IMU + GPS + Barometer data
    /// </summary>
    public class SensorFusion
    {
        // State vector: [position(3), velocity(3), attitude(3)]
        private Vector3 position;
        private Vector3 velocity;
        private Vector3 attitude;
        
        // Covariance matrix (simplified)
        private float posCovariance = 1f;
        private float velCovariance = 1f;
        private float attCovariance = 0.1f;
        
        // Noise parameters
        private float gpsNoise = 1.5f;
        private float baroNoise = 0.3f;
        private float imuNoise = 0.01f;
        
        // Bias estimates
        private Vector3 gyroBias = Vector3.zero;
        private Vector3 accelBias = Vector3.zero;
        
        public Vector3 EstimatedPosition => position;
        public Vector3 EstimatedVelocity => velocity;
        public Vector3 EstimatedAttitude => attitude;
        public Vector3 EstimatedGyroBias => gyroBias;
        
        /// <summary>
        /// Prediction step (IMU)
        /// </summary>
        public void Predict(Vector3 gyro, Vector3 accel, float dt)
        {
            // Remove bias
            Vector3 correctedGyro = gyro - gyroBias;
            Vector3 correctedAccel = accel - accelBias;
            
            // Integrate attitude from gyro
            attitude += correctedGyro * dt * Mathf.Rad2Deg;
            
            // Integrate velocity from accel (minus gravity)
            Vector3 gravity = new Vector3(0f, -9.81f, 0f);
            velocity += correctedAccel * dt + gravity * dt;
            
            // Integrate position from velocity
            position += velocity * dt;
            
            // Covariance grows with time
            posCovariance += 0.1f * dt;
            velCovariance += 0.05f * dt;
            attCovariance += 0.01f * dt;
        }
        
        /// <summary>
        /// Update step (GPS)
        /// </summary>
        public void UpdateGPS(Vector3 gpsPosition)
        {
            // Kalman gain
            float gain = posCovariance / (posCovariance + gpsNoise * gpsNoise);
            
            // Update position
            position += (gpsPosition - position) * gain;
            
            // Update covariance
            posCovariance *= (1f - gain);
        }
        
        /// <summary>
        /// Update step (Barometer)
        /// </summary>
        public void UpdateBaro(float measuredAltitude)
        {
            float gain = posCovariance / (posCovariance + baroNoise * baroNoise);
            position.y += (measuredAltitude - position.y) * gain;
            posCovariance *= (1f - gain);
        }
        
        /// <summary>
        /// Update step (Magnetometer - heading)
        /// </summary>
        public void UpdateMag(float measuredHeading)
        {
            float gain = attCovariance / (attCovariance + 2f * 2f);
            attitude.y += Mathf.DeltaAngle(attitude.y, measuredHeading) * gain;
            attCovariance *= (1f - gain);
        }
        
        /// <summary>
        /// Estimate gyro bias (during static moments)
        /// </summary>
        public void EstimateBias(Vector3 measuredGyro, float dt)
        {
            // If angular rate is small, it's likely bias
            if (measuredGyro.magnitude < 0.05f)
            {
                gyroBias = Vector3.Lerp(gyroBias, measuredGyro, dt * 0.1f);
            }
        }
        
        public void Reset()
        {
            position = Vector3.zero;
            velocity = Vector3.zero;
            attitude = Vector3.zero;
            gyroBias = Vector3.zero;
            accelBias = Vector3.zero;
            posCovariance = 1f;
            velCovariance = 1f;
            attCovariance = 0.1f;
        }
        
        /// <summary>
        /// Get position accuracy estimate
        /// </summary>
        public float GetPositionAccuracy()
        {
            return Mathf.Sqrt(posCovariance);
        }
    }
}
