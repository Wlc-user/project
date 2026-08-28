using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// Unified simulation engine
    /// Integrates all existing modules into a coherent system
    /// </summary>
    public class DjiSimulationEngine
    {
        // ========== Environment ==========
        public AtmosphereModel Atmosphere { get; private set; }
        public WindModel Wind { get; private set; }
        
        // ========== Equipment ==========
        public DroneSpecs Specs { get; private set; }
        public QuadcopterRigidBody RigidBody { get; private set; }
        public MotorArray Motors { get; private set; }
        
        // ========== Sensors ==========
        public IMUSimulator Imu { get; private set; }
        public NavigationSensors NavSensors { get; private set; }
        
        // ========== Control ==========
        public DjiFlightController FlightController { get; private set; }
        public FeelParameters Feel { get; private set; }
        
        // ========== State ==========
        public FlightPhase CurrentPhase { get; private set; } = FlightPhase.Idle;
        public float SimTime { get; private set; } = 0f;
        
        // ========== Data logging ==========
        private List<FlightLogEntry> flightLog = new();
        public IReadOnlyList<FlightLogEntry> FlightLog => flightLog;
        
        // ========== Events ==========
        public event Action<FlightPhase, FlightPhase> OnPhaseChange;
        public event Action<string> OnWarning;
        public event Action<string> OnError;
        
        public DjiSimulationEngine(DroneSpecs specs, FeelParameters feel)
        {
            Specs = specs;
            Feel = feel;
            
            // Initialize environment
            Atmosphere = new AtmosphereModel();
            Wind = new WindModel(feel.meanWindSpeed, feel.gustSpeed, feel.turbulenceIntensity);
            
            // Initialize equipment
            RigidBody = new QuadcopterRigidBody();
            Motors = new MotorArray();
            
            // Initialize sensors
            Imu = new IMUSimulator(feel.gyroNoiseDeg, feel.accelNoiseMg);
            NavSensors = new NavigationSensors(feel.gpsNoiseM, feel.baroNoiseM);
            
            // Initialize control
            FlightController = new DjiFlightController();
        }
        
        /// <summary>
        /// Main simulation step (call at 1000Hz for best results)
        /// </summary>
        public void Step(float dt)
        {
            SimTime += dt;
            
            // 1. Update environment
            float altitude = RigidBody.position.y;
            float airDensity = Atmosphere.GetDensity(altitude);
            Vector3 windVelocity = Wind.Update(dt, altitude);
            
            // 2. Read sensors
            Vector3 measuredGyro = Imu.ReadGyro(RigidBody.angularVelocity, dt);
            Vector3 measuredAccel = Imu.ReadAccel(RigidBody.LinearAcceleration, RigidBody.rotation);
            Vector3 measuredGPS = NavSensors.ReadGPS(RigidBody.position);
            float measuredAltitude = NavSensors.ReadBaroAltitude(altitude, dt);
            
            // 3. Flight controller
            var sensorData = new SensorData
            {
                gyro = measuredGyro,
                accel = measuredAccel,
                gpsPosition = measuredGPS,
                altitude = measuredAltitude
            };
            
            Vector4 motorCmds = FlightController.ProcessInput(currentInput, sensorData, dt);
            
            // 4. Motors (with response delay)
            Motors.SetCommands(motorCmds, dt);
            Vector4 motorThrusts = Motors.Update(dt);
            
            // 5. Rigid body physics (with wind)
            RigidBody.Integrate(motorThrusts, windVelocity, dt);
            
            // 6. State machine
            UpdatePhase(dt);
            
            // 7. Log data
            LogFlightData(dt);
        }
        
        private ControlInput currentInput;
        
        public void SetControlInput(ControlInput input)
        {
            currentInput = input;
        }
        
        private void UpdatePhase(float dt)
        {
            var newPhase = CurrentPhase;
            
            switch (CurrentPhase)
            {
                case FlightPhase.Idle:
                    if (RigidBody.position.y > 0.5f)
                        newPhase = FlightPhase.Takeoff;
                    break;
                    
                case FlightPhase.Takeoff:
                    if (RigidBody.position.y > 2f)
                        newPhase = FlightPhase.Climb;
                    break;
                    
                case FlightPhase.Climb:
                    if (Mathf.Abs(RigidBody.velocity.y) < 0.5f)
                        newPhase = FlightPhase.Hover;
                    break;
                    
                case FlightPhase.Hover:
                    if (RigidBody.velocity.magnitude > 2f)
                        newPhase = FlightPhase.Cruise;
                    else if (RigidBody.position.y < 1f)
                        newPhase = FlightPhase.Landing;
                    break;
                    
                case FlightPhase.Cruise:
                    if (RigidBody.velocity.magnitude < 1f)
                        newPhase = FlightPhase.Hover;
                    break;
                    
                case FlightPhase.Landing:
                    if (RigidBody.position.y < 0.1f)
                        newPhase = FlightPhase.Idle;
                    break;
            }
            
            if (newPhase != CurrentPhase)
            {
                var oldPhase = CurrentPhase;
                CurrentPhase = newPhase;
                OnPhaseChange?.Invoke(oldPhase, newPhase);
            }
        }
        
        private void LogFlightData(float dt)
        {
            var logEntry = new FlightLogEntry
            {
                time = SimTime,
                position = RigidBody.position,
                velocity = RigidBody.velocity,
                attitude = RigidBody.rotation,
                phase = CurrentPhase,
                motorThrusts = RigidBody.LinearAcceleration,
                altitude = RigidBody.position.y
            };
            
            flightLog.Add(logEntry);
            
            // Keep log manageable
            if (flightLog.Count > 10000)
                flightLog.RemoveAt(0);
        }
        
        public void Reset()
        {
            RigidBody.Reset();
            Motors.Reset();
            Imu.Reset();
            Wind.Reset();
            SimTime = 0f;
            CurrentPhase = FlightPhase.Idle;
            flightLog.Clear();
        }
    }
    
    /// <summary>
    /// Flight phases
    /// </summary>
    public enum FlightPhase
    {
        Idle,
        Takeoff,
        Climb,
        Hover,
        Cruise,
        Descent,
        Landing,
        Emergency,
        Failsafe
    }
    
    /// <summary>
    /// Sensor data bundle
    /// </summary>
    public struct SensorData
    {
        public Vector3 gyro;
        public Vector3 accel;
        public Vector3 gpsPosition;
        public float altitude;
    }
    
    /// <summary>
    /// Flight log entry
    /// </summary>
    public struct FlightLogEntry
    {
        public float time;
        public Vector3 position;
        public Vector3 velocity;
        public Quaternion attitude;
        public FlightPhase phase;
        public Vector3 motorThrusts;
        public float altitude;
    }
}
