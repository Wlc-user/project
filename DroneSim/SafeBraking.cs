using System;
using UnityEngine;

namespace Aero.DroneSim
{
    public class SafeBrakingPlanner
    {
        public float Mass = 0.895f;
        public float MaxThrust = 18f;
        public float MaxSpeed = 21f;
        public float MaxTiltAngle = 60f;
        public float AirDensity = 1.225f;
        public float WindSpeed = 0f;
        public float BrakeDistance { get; private set; }
        public float BrakeTime { get; private set; }
        public float SafetyMargin { get; private set; }
        
        public void CalculateBraking(float initialSpeed, float altitude)
        {
            float density = GetAirDensity(altitude);
            AirDensity = density;
            float maxBrakeForce = MaxThrust * Mathf.Sin(MaxTiltAngle * Mathf.Deg2Rad);
            float brakeDecel = maxBrakeForce / Mass;
            float dragCoeff = 0.8f;
            float frontalArea = 0.05f;
            float dragDecel = 0.5f * density * dragCoeff * frontalArea * initialSpeed * initialSpeed / Mass;
            float totalDecel = brakeDecel + dragDecel;
            BrakeTime = initialSpeed / totalDecel;
            BrakeDistance = initialSpeed * BrakeTime - 0.5f * totalDecel * BrakeTime * BrakeTime;
            float windFactor = 1f + WindSpeed / 10f;
            SafetyMargin = BrakeDistance * (windFactor - 1f);
        }
        
        private float GetAirDensity(float altitude)
        {
            float temp = 288.15f - 0.0065f * Mathf.Max(altitude, 0f);
            float pressure = 101325f * Mathf.Pow(temp / 288.15f, 5.256f);
            return pressure / (287.05f * temp);
        }
        
        public void PrintBrakingTable(float altitude)
        {
            Console.WriteLine("================================================");
            Console.WriteLine("  Brake Distance Analysis at altitude=" + altitude + "m");
            Console.WriteLine("  Air Density: " + GetAirDensity(altitude).ToString("F3") + " kg/m3");
            Console.WriteLine("================================================");
            Console.WriteLine();
            Console.WriteLine("Speed(m/s)  BrakeDist(m)  BrakeTime(s)  SafetyMargin(m)");
            Console.WriteLine("----------  ------------  ------------  ---------------");
            for (float speed = 1f; speed <= MaxSpeed; speed += 2f)
            {
                CalculateBraking(speed, altitude);
                Console.WriteLine(
                    speed.ToString("F1").PadLeft(8) + "  " +
                    BrakeDistance.ToString("F1").PadLeft(10) + "  " +
                    BrakeTime.ToString("F2").PadLeft(10) + "  " +
                    SafetyMargin.ToString("F1").PadLeft(12));
            }
            Console.WriteLine();
        }
        
        public void PrintAltitudeTable(float speed)
        {
            Console.WriteLine("================================================");
            Console.WriteLine("  Brake Distance vs Altitude at speed=" + speed + "m/s");
            Console.WriteLine("================================================");
            Console.WriteLine();
            Console.WriteLine("Altitude(m)  Density(kg/m3)  BrakeDist(m)  BrakeTime(s)");
            Console.WriteLine("-----------  -------------  ------------  ------------");
            float[] altitudes = { 0f, 50f, 100f, 200f, 300f, 500f, 1000f };
            foreach (float alt in altitudes)
            {
                CalculateBraking(speed, alt);
                Console.WriteLine(
                    alt.ToString("F0").PadLeft(9) + "  " +
                    AirDensity.ToString("F3").PadLeft(11) + "  " +
                    BrakeDistance.ToString("F1").PadLeft(10) + "  " +
                    BrakeTime.ToString("F2").PadLeft(10));
            }
            Console.WriteLine();
        }
    }
    
    public class PropulsionSystem
    {
        public float MotorMaxPower = 125f;
        public float MotorEfficiency = 0.75f;
        public float PropellerEfficiency = 0.65f;
        public float BatteryVoltage = 11.4f;
        public float BatteryCapacityAh = 6.75f;
        public float BatteryPercent = 100f;
        
        public float CalculateHoverPower(float weight)
        {
            return weight / (MotorEfficiency * PropellerEfficiency);
        }
        
        public float CalculateClimbPower(float weight, float climbSpeed)
        {
            float hoverPower = CalculateHoverPower(weight);
            float climbPower = weight * climbSpeed / PropellerEfficiency;
            return hoverPower + climbPower;
        }
        
        public float CalculateEndurance(float weight, float climbSpeed)
        {
            float totalEnergyWh = BatteryVoltage * BatteryCapacityAh;
            float powerDraw = CalculateClimbPower(weight, climbSpeed);
            return totalEnergyWh / powerDraw * 60f;
        }
        
        public void PrintPerformance(float weight)
        {
            Console.WriteLine("================================================");
            Console.WriteLine("  Propulsion System Performance");
            Console.WriteLine("================================================");
            Console.WriteLine();
            float hoverPower = CalculateHoverPower(weight);
            float maxPower = MotorMaxPower * 4;
            float totalEnergy = BatteryVoltage * BatteryCapacityAh;
            Console.WriteLine("  Hover Power:     " + hoverPower.ToString("F1") + " W");
            Console.WriteLine("  Max Power:       " + maxPower.ToString("F1") + " W");
            Console.WriteLine("  Battery Energy:  " + totalEnergy.ToString("F1") + " Wh");
            Console.WriteLine("  Hover Endurance: " + (totalEnergy / hoverPower * 60).ToString("F1") + " min");
            Console.WriteLine();
            Console.WriteLine("Climb(m/s)  Power(W)  Endurance(min)");
            Console.WriteLine("----------  --------  -------------");
            for (float climbSpeed = 0f; climbSpeed <= 8f; climbSpeed += 1f)
            {
                float power = CalculateClimbPower(weight, climbSpeed);
                float endurance = totalEnergy / power * 60f;
                Console.WriteLine(
                    climbSpeed.ToString("F1").PadLeft(8) + "  " +
                    power.ToString("F1").PadLeft(6) + "  " +
                    endurance.ToString("F1").PadLeft(10));
            }
            Console.WriteLine();
        }
    }
    
    public class AirspacePlanner
    {
        public struct RestrictedZone
        {
            public string name;
            public Vector3 center;
            public float radius;
            public float maxAltitude;
        }
        
        private System.Collections.Generic.List<RestrictedZone> zones = new System.Collections.Generic.List<RestrictedZone>();
        
        public void AddZone(string name, Vector3 center, float radius, float maxAlt)
        {
            zones.Add(new RestrictedZone { name = name, center = center, radius = radius, maxAltitude = maxAlt });
        }
        
        public bool CheckRestricted(Vector3 position)
        {
            foreach (var zone in zones)
            {
                float horizontalDist = Mathf.Sqrt(
                    (position.x - zone.center.x) * (position.x - zone.center.x) +
                    (position.z - zone.center.z) * (position.z - zone.center.z));
                if (horizontalDist < zone.radius && position.y < zone.maxAltitude)
                    return true;
            }
            return false;
        }
        
        public float DistanceToNearestZone(Vector3 position)
        {
            float minDist = float.MaxValue;
            foreach (var zone in zones)
            {
                float horizontalDist = Mathf.Sqrt(
                    (position.x - zone.center.x) * (position.x - zone.center.x) +
                    (position.z - zone.center.z) * (position.z - zone.center.z));
                minDist = Mathf.Min(minDist, horizontalDist - zone.radius);
            }
            return minDist;
        }
        
        public float CalculateSafeSpeed(Vector3 position, float brakingDecel)
        {
            float distToZone = DistanceToNearestZone(position);
            if (distToZone < 0f) return 0f;
            return Mathf.Sqrt(2f * brakingDecel * distToZone);
        }
    }
}