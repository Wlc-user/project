using System;
using System.IO.MemoryMappedFiles;
using UnityEngine;
using DroneSim.Equipment;
using Aero.Sim;

namespace DroneSim.Simulation
{
    /// <summary>
    /// Interactive simulation with shared memory
    /// Connects to AeroLine (keyboard) and AeroView (3D)
    /// </summary>
    public class InteractiveSim
    {
        private DroneModel drone;
        private MemoryMappedFile stateMm;
        private MemoryMappedFile inputMm;
        private MemoryMappedViewAccessor stateAccessor;
        private MemoryMappedViewAccessor inputAccessor;
        
        private const float Dt = 0.016f;  // 60Hz like before
        
        public void Run()
        {
            drone = new DroneModel();
            drone.Initialize();
            
            // Create shared memory
            stateMm = MemoryMappedFile.CreateOrOpen(SimChannel.StateMapName, SimChannel.StateMapSize);
            inputMm = MemoryMappedFile.CreateOrOpen(SimChannel.InputMapName, SimChannel.InputMapSize);
            stateAccessor = stateMm.CreateViewAccessor();
            inputAccessor = inputMm.CreateViewAccessor();
            
            Console.WriteLine("[DroneSim] Shared memory created");
            Console.WriteLine("[DroneSim] Waiting for keyboard input from AeroLine...");
            Console.WriteLine();
            Console.WriteLine("Controls (in AeroLine window):");
            Console.WriteLine("  R/F = Throttle up/down");
            Console.WriteLine("  W/S = Forward/Backward");
            Console.WriteLine("  A/D = Left/Right");
            Console.WriteLine("  Backspace = Reset");
            Console.WriteLine();
            
            // Main loop
            while (true)
            {
                // Read input from AeroLine
                Aero.Sim.ControlInput input = ReadInput();
                
                // Update drone
                var droneInput = new Equipment.ControlInput
                {
                    throttle = input.Throttle,
                    pitch = input.Pitch,
                    roll = input.Roll,
                    yaw = input.Yaw,
                    reset = input.Reset == 1
                };
                
                drone.Update(Dt, droneInput);
                
                // Write state to shared memory
                WriteState();
                
                // Display status
                Console.SetCursorPosition(0, Console.CursorTop);
                Console.Write("\r  Alt: " + drone.Position.y.ToString("F1").PadLeft(6) + 
                    "m  Vel: " + drone.Velocity.y.ToString("F1").PadLeft(6) + 
                    "m/s  Throttle: " + (input.Throttle * 100).ToString("F0").PadLeft(3) + "%");
                
                System.Threading.Thread.Sleep(5);
            }
        }
        
        private Aero.Sim.ControlInput ReadInput()
        {
            Aero.Sim.ControlInput input;
            inputAccessor.Read(0, out input);
            return input;
        }
        
        private void WriteState()
        {
            var state = new FlightState
            {
                Sequence = (uint)Environment.TickCount,
                TimeMs = Environment.TickCount,
                PosX = drone.Position.x,
                PosY = drone.Position.y,
                PosZ = drone.Position.z,
                QuatX = 0f,
                QuatY = 0f,
                QuatZ = 0f,
                QuatW = 1f,
                VelX = drone.Velocity.x,
                VelY = drone.Velocity.y,
                VelZ = drone.Velocity.z,
                Throttle = 0.5f,
                Airspeed = drone.Velocity.y,
                Altitude = drone.Position.y,
                AirDensity = 1.225f,
                GroundEffect = 1f
            };
            
            stateAccessor.Write(0, ref state);
        }
    }
}