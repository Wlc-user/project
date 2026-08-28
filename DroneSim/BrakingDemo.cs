using System;
using UnityEngine;

namespace Aero.DroneSim
{
    public static class BrakingDemo
    {
        public static void Run()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            
            var braking = new SafeBrakingPlanner();
            braking.WindSpeed = 0f;
            braking.PrintBrakingTable(100f);
            
            Console.WriteLine();
            Console.WriteLine("Press Enter for altitude analysis...");
            Console.ReadLine();
            
            braking.PrintAltitudeTable(21f);
            
            Console.WriteLine();
            Console.WriteLine("Press Enter for propulsion analysis...");
            Console.ReadLine();
            
            var propulsion = new PropulsionSystem();
            propulsion.PrintPerformance(0.895f * 9.81f);
            
            Console.WriteLine();
            Console.WriteLine("Press Enter for airspace planning...");
            Console.ReadLine();
            
            var airspace = new AirspacePlanner();
            airspace.AddZone("Airport", new Vector3(0f, 0f, 0f), 500f, 120f);
            airspace.AddZone("Military Base", new Vector3(1000f, 0f, 500f), 300f, 60f);
            
            Vector3 dronePos = new Vector3(800f, 100f, 0f);
            float dist = airspace.DistanceToNearestZone(dronePos);
            Console.WriteLine("Drone at " + dronePos.ToString() + " - Distance to restricted zone: " + dist.ToString("F0") + "m");
            
            float brakeDecel = 18f * Mathf.Sin(60f * Mathf.Deg2Rad) / 0.895f;
            float safeSpeed = airspace.CalculateSafeSpeed(dronePos, brakeDecel);
            Console.WriteLine("Safe speed at this position: " + safeSpeed.ToString("F1") + " m/s");
            Console.WriteLine("Current drone max speed: 21 m/s");
            Console.WriteLine("Warning: " + (safeSpeed < 21f ? "MUST SLOW DOWN!" : "Safe to proceed"));
            
            Console.WriteLine();
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}