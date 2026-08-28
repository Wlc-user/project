using System;
using UnityEngine;
using DroneSim.Domain.Environment;

namespace DroneSim.Application
{
    /// <summary>
    /// 环境服务（应用层）
    /// 提供气象、地形、大气领域的用例
    /// </summary>
    public class EnvironmentService
    {
        private FlightEnvironment environment;
        
        public EnvironmentService()
        {
            environment = new FlightEnvironment();
        }
        
        /// <summary>
        /// 获取飞行条件评估
        /// </summary>
        public FlightConditionReport AssessFlightCondition(Vector3 position)
        {
            float altitude = position.y;
            float density = environment.Atmosphere.GetAirDensity(altitude);
            Vector3 wind = environment.Wind.GetWindVector(altitude);
            float terrainHeight = environment.Terrain.GetHeight(position.x, position.z);
            float agl = altitude - terrainHeight;
            
            var report = new FlightConditionReport
            {
                Altitude = altitude,
                AirDensity = density,
                WindSpeed = wind.magnitude,
                TerrainHeight = terrainHeight,
                Agl = agl
            };
            
            // 评估
            if (agl < 10f) report.Safety = "危险：离地过低";
            else if (agl < 30f) report.Safety = "注意：低空飞行";
            else if (wind.magnitude > 12f) report.Safety = "危险：风过大";
            else if (wind.magnitude > 8f) report.Safety = "注意：风速较高";
            else report.Safety = "安全：适合飞行";
            
            return report;
        }
        
        /// <summary>
        /// 获取航线沿途的气象摘要
        /// </summary>
        public void PrintRouteWeather(Vector3 start, Vector3 end)
        {
            Console.WriteLine("══════════════════════════════════════════");
            Console.WriteLine("  航线气象摘要");
            Console.WriteLine("══════════════════════════════════════════");
            Console.WriteLine();
            
            int checkpoints = 5;
            Console.WriteLine("Checkpoint  Alt(m)   Density    Wind     Terrain   AGL");
            Console.WriteLine("----------  ------   -------    ------   -------   ---");
            
            for (int i = 0; i <= checkpoints; i++)
            {
                float t = i / (float)checkpoints;
                Vector3 point = Vector3.Lerp(start, end, t);
                
                float density = environment.Atmosphere.GetAirDensity(point.y);
                Vector3 wind = environment.Wind.GetWindVector(point.y);
                float terrainH = environment.Terrain.GetHeight(point.x, point.z);
                float agl = point.y - terrainH;
                
                Console.WriteLine(
                    ("CP" + i).PadRight(11) +
                    point.y.ToString("F0").PadLeft(6) + "  " +
                    density.ToString("F3").PadLeft(7) + "  " +
                    wind.magnitude.ToString("F1").PadLeft(5) + "  " +
                    terrainH.ToString("F0").PadLeft(6) + "  " +
                    agl.ToString("F0").PadLeft(4));
            }
            Console.WriteLine();
        }
    }
    
    /// <summary>
    /// 飞行条件报告
    /// </summary>
    public class FlightConditionReport
    {
        public float Altitude;
        public float AirDensity;
        public float WindSpeed;
        public float TerrainHeight;
        public float Agl;
        public string Safety;
        
        public void Print()
        {
            Console.WriteLine("  飞行条件:");
            Console.WriteLine("    高度: " + Altitude.ToString("F0") + "m");
            Console.WriteLine("    空气密度: " + AirDensity.ToString("F3") + " kg/m3");
            Console.WriteLine("    风速: " + WindSpeed.ToString("F1") + " m/s");
            Console.WriteLine("    地形高度: " + TerrainHeight.ToString("F0") + "m");
            Console.WriteLine("    离地高度(AGL): " + Agl.ToString("F0") + "m");
            Console.WriteLine("    评估: " + Safety);
            Console.WriteLine();
        }
    }
}