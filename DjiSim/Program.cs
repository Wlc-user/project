using System;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;
using Aero;
using Aero.Sim;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// DJI drone simulator - 60Hz physics loop with shared memory output
    /// </summary>
    public static class Program
    {
        // Drone state
        private static Vector3 position = new Vector3(0f, 10f, 0f);  // Start at 10m altitude
        private static Vector3 velocity = Vector3.zero;
        private static Quaternion rotation = Quaternion.identity;
        private static Vector3 angularVelocity = Vector3.zero;
        private static Vector4 motorThrusts = Vector4.zero;
        
        // Flight controller
        private static DjiFlightController flightController = new DjiFlightController();
        
        // Current control input
        private static ControlInput currentInput = new ControlInput
        {
            Sequence = 2,
            Pitch = 0f,
            Roll = 0f,
            Yaw = 0f,
            Throttle = 0.5f,  // Hover throttle
            Brake = 0,
            Reset = 0,
            Reserved = 0
        };
        
        private static DroneState droneState;
    private static UdpInputReceiver? udpReceiver;
        private static long totalIterations;
        
        public static void Main(string[] args)
        {
            Console.WriteLine($"[DjiSim] DJI Drone Simulator PID={Environment.ProcessId}");
            Console.WriteLine("[DjiSim] Fixed step 60Hz (dt=16.67ms)");
            Console.WriteLine("[DjiSim] Flight modes: 1=P-Mode, 2=S-Mode, 3=A-Mode, 4=Manual");
            Console.WriteLine();
            
            // Initialize flight controller
            flightController.SetHome(position);
            
            // Create shared memory
            using var stateMm = MemoryMappedFile.CreateOrOpen(SimChannel.StateMapName, SimChannel.StateMapSize);
            using var inputMm = MemoryMappedFile.CreateOrOpen(SimChannel.InputMapName, SimChannel.InputMapSize);
            using var stateAccessor = stateMm.CreateViewAccessor();
            using var inputAccessor = inputMm.CreateViewAccessor();
            
            Console.WriteLine("[DjiSim] Shared memory ready");
            Console.WriteLine("[DjiSim] Waiting for control input...");
            Console.WriteLine();
            Console.WriteLine("Controls (AeroLine or AeroView):");
            Console.WriteLine("  W/S = Forward/Backward (pitch)");
            Console.WriteLine("  A/D = Left/Right (roll)");
            Console.WriteLine("  Q/E = Rotate (yaw)");
            Console.WriteLine("  R/F = Throttle up/down");
            Console.WriteLine("  Space = Brake/Emergency");
            Console.WriteLine("  Backspace = Reset position");
            Console.WriteLine("  ESC = Exit");
            Console.WriteLine();
            
                        // Start UDP input receiver (port 5010)
            udpReceiver = new UdpInputReceiver(5010);
            udpReceiver.Start();
            Console.WriteLine("[DjiSim] UDP input receiver on port 5010");
            Console.WriteLine();

            RunSimLoop(stateAccessor, inputAccessor);
        }
        
        private static void RunSimLoop(
            MemoryMappedViewAccessor stateAccessor,
            MemoryMappedViewAccessor inputAccessor)
        {
            const double fixedDt = 1.0 / 60.0;  // 60Hz physics
            const double maxSubSteps = 5;
            const double idleSleepMs = 2.0;
            
            var sw = Stopwatch.StartNew();
            double simTimeSec = 0;
            long lastTicks = sw.ElapsedTicks;
            double ticksPerSec = Stopwatch.Frequency;
            
            while (true)
            {
                long nowTicks = sw.ElapsedTicks;
                double wallSec = nowTicks / ticksPerSec;
                double lastWallSec = lastTicks / ticksPerSec;
                lastTicks = nowTicks;
                
                double lagSec = wallSec - simTimeSec;
                if (lagSec > maxSubSteps * fixedDt)
                    lagSec = maxSubSteps * fixedDt;
                if (lagSec < 0)
                    lagSec = 0;
                
                int stepsToDo = (int)(lagSec / fixedDt);
                if (stepsToDo <= 0)
                {
                    Thread.Sleep((int)idleSleepMs);
                    continue;
                }
                
                for (int i = 0; i < stepsToDo; i++)
                {
                    // Read control input
                    ControlInput input = udpReceiver.GetLatestInput();
                    currentInput = input;
                    
                    if (input.Reset == 1)
                    {
                        ResetDrone();
                    }
                    
                    // Check for flight mode changes
                    CheckModeChange();
                    
                    // Process flight controller
                    motorThrusts = flightController.ProcessInput(input, droneState, (float)fixedDt);
                    
                    // Physics integration
                    IntegratePhysics((float)fixedDt);
                    
                    // Update drone state
                    UpdateDroneState(simTimeSec);
                    
                    // Write state to shared memory
                    WriteStateStruct(stateAccessor);
                    
                    simTimeSec += fixedDt;
                    totalIterations++;
                }
                
                // Console status update (every 2 seconds)
                if (totalIterations % 120 == 0)
                {
                    Console.WriteLine($"[DjiSim] Pos=({position.x:F1},{position.y:F1},{position.z:F1}) " +
                                    $"Vel=({velocity.x:F1},{velocity.y:F1},{velocity.z:F1}) " +
                                    $"Mode={flightController.CurrentMode} " +
                                    $"Thrust=({motorThrusts.x:F1},{motorThrusts.y:F1},{motorThrusts.z:F1},{motorThrusts.w:F1})");
                }
            }
        }
        
        private static void IntegratePhysics(float dt)
        {
            // Compute forces
            Vector3 totalThrust = DroneCore.ComputeThrust(motorThrusts, rotation);
            Vector3 gravity = new Vector3(0f, -9.81f, 0f);
            Vector3 drag = -velocity * 0.3f;  // Simple linear drag
            
            Vector3 totalForce = totalThrust + gravity + drag;
            
            // Compute torques
            Vector3 totalTorque = DroneCore.ComputeTorque(motorThrusts, 0.17f);  // arm length
            Vector3 angularDrag = -angularVelocity * 0.15f;
            Vector3 totalTorqueWithDrag = totalTorque + angularDrag;
            
            // Integrate linear motion
            velocity += totalForce * dt;
            position += velocity * dt;
            
            // Integrate angular motion (simplified)
            angularVelocity += totalTorqueWithDrag * dt;
            
            // Update rotation from angular velocity
            Vector3 eulerDelta = angularVelocity * dt * Mathf.Rad2Deg;
            Vector3 currentEuler = rotation.eulerAngles;
            Vector3 newEuler = currentEuler + eulerDelta;
            rotation = Quaternion.Euler(newEuler.x, newEuler.y, newEuler.z);
            
            // Ground collision
            if (position.y < 0.1f)
            {
                position.y = 0.1f;
                if (velocity.y < 0)
                    velocity.y = 0;
            }
        }
        
        private static void UpdateDroneState(double simTimeSec)
        {
            droneState.position = position;
            droneState.velocity = velocity;
            droneState.rotation = rotation;
            droneState.angularVelocity = angularVelocity;
            droneState.motorThrusts = motorThrusts;
            droneState.batteryVoltage = 11.4f;  // 3S LiPo
            droneState.batteryPercent = 100f;
            droneState.isFlying = position.y > 0.5f;
            droneState.flightTime = (float)simTimeSec;
        }
        
        private static void ResetDrone()
        {
            Console.WriteLine("[DjiSim] Reset drone");
            position = new Vector3(0f, 10f, 0f);
            velocity = Vector3.zero;
            rotation = Quaternion.identity;
            angularVelocity = Vector3.zero;
            motorThrusts = Vector4.zero;
            flightController.SetHome(position);
        }
        
        private static void CheckModeChange()
        {
            // Mode change via console keys (simplified)
            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(true).Key;
                switch (key)
                {
                    case ConsoleKey.D1:
                        flightController.SetMode(DjiFlightMode.P_Mode);
                        Console.WriteLine("[DjiSim] Mode: P-Mode (Position)");
                        break;
                    case ConsoleKey.D2:
                        flightController.SetMode(DjiFlightMode.S_Mode);
                        Console.WriteLine("[DjiSim] Mode: S-Mode (Sport)");
                        break;
                    case ConsoleKey.D3:
                        flightController.SetMode(DjiFlightMode.A_Mode);
                        Console.WriteLine("[DjiSim] Mode: A-Mode (Attitude)");
                        break;
                    case ConsoleKey.D4:
                        flightController.SetMode(DjiFlightMode.Manual);
                        Console.WriteLine("[DjiSim] Mode: Manual");
                        break;
                    case ConsoleKey.H:
                        flightController.ReturnToHome();
                        Console.WriteLine("[DjiSim] Return to Home initiated");
                        break;
                }
            }
        }
        
        private static ControlInput ReadInputStruct(MemoryMappedViewAccessor accessor)
        {
            accessor.Read(0, out ControlInput input);
            return input;
        }
        
        private static void WriteStateStruct(MemoryMappedViewAccessor accessor)
        {
            FlightState state = new FlightState
            {
                Sequence = (uint)totalIterations,
                TimeMs = totalIterations * (1000.0 / 60.0),
                PosX = position.x,
                PosY = position.y,
                PosZ = position.z,
                QuatX = rotation.x,
                QuatY = rotation.y,
                QuatZ = rotation.z,
                QuatW = rotation.w,
                VelX = velocity.x,
                VelY = velocity.y,
                VelZ = velocity.z,
                AngVelX = angularVelocity.x,
                AngVelY = angularVelocity.y,
                AngVelZ = angularVelocity.z,
                AoADeg = 0,
                BetaDeg = 0,
                Cl = 0,
                Cd = 0,
                Cy = 0,
                Throttle = currentInput.Throttle,
                Airspeed = velocity.magnitude,
                Mach = 0,
                Altitude = position.y,
                AirDensity = 1.225f,
                GroundEffect = 1f,
                ElevatorRad = 0,
                AileronRad = 0,
                RudderRad = 0,
                MomentPitch = 0,
                MomentYaw = 0,
                MomentRoll = 0,
                MotionSurge = 0,
                MotionSway = 0,
                MotionHeave = 0,
                MotionPitch = 0,
                MotionYaw = 0,
                MotionRoll = 0,
                BodyAccelX = 0,
                BodyAccelY = 0,
                BodyAccelZ = 0,
                Reserved = 0
            };
            
            accessor.Write(0, ref state);
        }
    }
}
