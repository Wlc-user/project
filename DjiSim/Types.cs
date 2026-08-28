using System;
using UnityEngine;

namespace Aero.DjiSim
{
    // Drone specifications
    public struct DroneSpecs
    {
        public string modelName;
        public float mass;
        public float motorMaxThrust;
        public float propellerDiameter;
        public float armLength;
        public float bodyWidth;
        public float bodyHeight;
        public float batteryCapacity;
        public float maxPowerDraw;
        
        public float Weight => mass * 9.81f;
        public float TotalThrust => motorMaxThrust * 4f;
        public float ThrustWeightRatio => TotalThrust / Weight;
        
        public static DroneSpecs Mavic3 => new DroneSpecs
        {
            modelName = "Mavic 3",
            mass = 0.895f,
            motorMaxThrust = 4.5f,
            propellerDiameter = 0.238f,
            armLength = 0.17f,
            bodyWidth = 0.22f,
            bodyHeight = 0.04f,
            batteryCapacity = 77f,
            maxPowerDraw = 500f
        };
    }
    
    // Flight mode parameters
    public struct FlightModeParams
    {
        public string modeName;
        public float maxTiltAngle;
        public float maxVelocity;
        public float maxYawRate;
        public float stickExpo;
        public float sensitivityGain;
        public float brakeDecel;
        public float maxVerticalSpeed;
        public string derivedFromRequirement;
        public string constrainedByPhysical;
    }
    
    // Atmosphere model
    public class AtmosphereModel
    {
        public float GetDensity(float altitude)
        {
            // ISA simplified
            float temp = 288.15f - 0.0065f * Mathf.Max(altitude, 0f);
            float pressure = 101325f * Mathf.Pow(temp / 288.15f, 5.256f);
            return pressure / (287.05f * temp);
        }
    }
    
    // Drone state
    public struct DroneState
    {
        public Vector3 position;
        public Vector3 velocity;
        public Quaternion rotation;
        public Vector3 angularVelocity;
        public Vector4 motorThrusts;
        public float batteryVoltage;
        public float batteryPercent;
        public bool isFlying;
        public float flightTime;
    }
}