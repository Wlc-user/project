using System;
using UnityEngine;
using DroneSim.Simulation;

namespace DroneSim.UI
{
    public class FullDashboard
    {
        private TerrainModel terrain;
        private WeatherModel weather;
        
        public FullDashboard()
        {
            terrain = new TerrainModel();
            weather = new WeatherModel();
        }
        
        public void AnimateMission(Vector3 start, Vector3 end, int fps = 5)
        {
            int steps = 20;
            
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector3 dronePos = new Vector3(
                    Mathf.Lerp(start.x, end.x, t),
                    Mathf.Lerp(start.y, end.y, t),
                    Mathf.Lerp(start.z, end.z, t));
                
                // 确保高于地形
                float safeAlt = terrain.GetSafeAltitude(dronePos.x, dronePos.z, 30f);
                dronePos.y = Mathf.Max(dronePos.y, safeAlt);
                
                float battery = 100f - i * (80f / steps);  // 飞完用80%电
                
                Console.Clear();
                DrawDashboard(dronePos, battery, i, steps);
                System.Threading.Thread.Sleep(1000 / fps);
            }
        }
        
        private void DrawDashboard(Vector3 dronePos, float battery, int step, int totalSteps)
        {
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine("  无人机任务仪表板  -  进度: " + step + "/" + totalSteps);
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine();
            
            // 横向剖面图（x轴为水平距离，y轴为高度）
            DrawProfile(dronePos);
            
            Console.WriteLine();
            
            // 状态栏
            DrawStatus(dronePos, battery);
            
            Console.WriteLine();
            Console.WriteLine("══════════════════════════════════════════════════════════════");
        }
        
        private void DrawProfile(Vector3 dronePos)
        {
            int width = 60;
            int height = 15;
            float maxAlt = 150f;
            
            Console.WriteLine("  高度(m)");
            Console.WriteLine("  ^");
            
            for (int row = height; row >= 0; row--)
            {
                float alt = row * maxAlt / height;
                Console.Write("  " + alt.ToString("F0").PadLeft(5) + "│");
                
                for (int col = 0; col < width; col++)
                {
                    float worldX = col * 15f;  // 15m per column
                    float worldZ = dronePos.z;
                    
                    float terrainH = terrain.GetHeight(worldX, worldZ);
                    float droneH = dronePos.y;
                    float droneX = dronePos.x;
                    
                    if (Mathf.Abs(col * 15f - droneX) < 15f && Mathf.Abs(alt - droneH) < 5f)
                        Console.Write("D");  // 无人机位置
                    else if (terrainH > alt)
                        Console.Write("█");  // 地形
                    else if (terrainH > alt - 5f)
                        Console.Write("▀");  // 地形表面
                    else
                        Console.Write(" ");
                }
                Console.WriteLine("│");
            }
            
            Console.Write("       └");
            Console.WriteLine(new string('─', width));
            Console.Write("        0m");
            Console.Write(new string(' ', width - 12));
            Console.WriteLine((width * 15f).ToString("F0") + "m");
        }
        
        private void DrawStatus(Vector3 dronePos, float battery)
        {
            Console.WriteLine("  ┌─────────────────────────────────────────────────────┐");
            Console.WriteLine("  │  飞行状态                                           │");
            Console.WriteLine("  ├─────────────────────────────────────────────────────┤");
            Console.WriteLine("  │  X: " + dronePos.x.ToString("F0").PadLeft(6) + "m   Y(高度): " + dronePos.y.ToString("F0").PadLeft(6) + "m   Z: " + dronePos.z.ToString("F0").PadLeft(6) + "m │");
            
            int batteryBars = (int)(battery / 100f * 30f);
            batteryBars = Math.Clamp(batteryBars, 0, 30);
            string batteryBar = new string('▓', batteryBars) + new string('░', 30 - batteryBars);
            Console.WriteLine("  │  电池: [" + batteryBar + "] " + battery.ToString("F0") + "%    │");
            
            float agl = dronePos.y - terrain.GetHeight(dronePos.x, dronePos.z);
            Console.WriteLine("  │  离地高度(AGL): " + agl.ToString("F0").PadLeft(5) + "m                          │");
            
            Console.WriteLine("  │  风速: " + weather.windSpeed.ToString("F1") + " m/s   温度: " + weather.temperature.ToString("F0") + "°C   能见度: " + (weather.visibility/1000f).ToString("F1") + "km │");
            Console.WriteLine("  └─────────────────────────────────────────────────────┘");
        }
    }
}