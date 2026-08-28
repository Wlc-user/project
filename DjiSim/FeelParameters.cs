using System;

namespace Aero.DjiSim
{
    /// <summary>
    /// Flight feel parameters - determines how "real" the simulation feels
    /// Based on DJI Mavic 3 published specs + physics derivation
    /// </summary>
    [Serializable]
    public struct FeelParameters
    {
        // === Control feel ===
        public float stickExpo;           // Exponential curve (0=linear, 1=aggressive)
        public float stickDeadzone;       // Deadzone (0-0.2)
        public float stickSensitivity;    // Overall gain
        
        // === Response delays (milliseconds) ===
        public float motorResponseMs;     // Motor spin-up time
        public float escLatencyMs;        // ESC signal latency
        public float radioLatencyMs;      // Radio link latency
        public float videoLatencyMs;      // Video feed latency
        
        // === Sensor noise ===
        public float gyroNoiseDeg;        // deg/s per sqrt(Hz)
        public float accelNoiseMg;        // milli-g
        public float gpsNoiseM;           // meters
        public float baroNoiseM;          // meters
        
        // === Wind disturbance ===
        public float meanWindSpeed;       // m/s
        public float gustSpeed;           // m/s (peak)
        public float turbulenceIntensity; // 0-1
        
        /// <summary>
        /// DJI Mavic 3 default feel
        /// </summary>
        public static FeelParameters Mavic3()
        {
            return new FeelParameters
            {
                stickExpo = 0.35f,
                stickDeadzone = 0.03f,
                stickSensitivity = 1.0f,
                
                motorResponseMs = 25f,      // Brushless motor spin-up
                escLatencyMs = 5f,          // ESC PWM update
                radioLatencyMs = 12f,       // OcuSync 3
                videoLatencyMs = 130f,      // 1080p60 feed
                
                gyroNoiseDeg = 0.01f,       // BMI270 noise floor
                accelNoiseMg = 2.5f,        // Typical MEMS
                gpsNoiseM = 1.5f,           // GPS L1 C/A
                baroNoiseM = 0.3f,          // BMP388
                
                meanWindSpeed = 2.5f,
                gustSpeed = 1.0f,
                turbulenceIntensity = 0.25f
            };
        }
        
        /// <summary>
        /// Sport mode - more aggressive
        /// </summary>
        public static FeelParameters Mavic3Sport()
        {
            var p = Mavic3();
            p.stickExpo = 0.25f;
            p.stickSensitivity = 1.4f;
            p.motorResponseMs = 18f;  // Faster response
            return p;
        }
        
        /// <summary>
        /// Cinematic mode - very smooth
        /// </summary>
        public static FeelParameters Mavic3Cine()
        {
            var p = Mavic3();
            p.stickExpo = 0.5f;
            p.stickSensitivity = 0.6f;
            p.motorResponseMs = 40f;  // Slower, smoother
            return p;
        }
    }
}
