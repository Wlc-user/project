using System;
using UnityEngine;

namespace DroneSim.Domain.Environment
{
    /// <summary>
    /// 环境聚合根
    /// </summary>
    public class FlightEnvironment
    {
        public Atmosphere Atmosphere { get; private set; }
        public WindField Wind { get; private set; }
        public Terrain Terrain { get; private set; }
        
        public FlightEnvironment()
        {
            Atmosphere = new Atmosphere();
            Wind = new WindField();
            Terrain = new Terrain();
        }
    }
    
    public class Atmosphere
    {
        public float GetAirDensity(float altitude)
        {
            float temp = 288.15f - 0.0065f * Mathf.Max(altitude, 0f);
            float pressure = 101325f * Mathf.Pow(temp / 288.15f, 5.256f);
            return pressure / (287.05f * temp);
        }
    }
    
    public class WindField
    {
        public float Speed { get; set; } = 3f;
        public float Direction { get; set; } = 0f;
        
        public Vector3 GetWindVector(float altitude)
        {
            float factor = Mathf.Pow(Mathf.Max(altitude, 1f) / 50f, 0.2f);
            float speed = Speed * factor;
            float rad = Direction * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad) * speed, 0f, Mathf.Sin(rad) * speed);
        }
    }
    
    public class Terrain
    {
        public float GetHeight(float x, float z)
        {
            // 简化地形
            return 10f * Mathf.Sin(x * 0.01f) * Mathf.Cos(z * 0.01f);
        }
    }
}