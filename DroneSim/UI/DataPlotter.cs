using System;
using UnityEngine;
using DroneSim.Simulation;

namespace DroneSim.UI
{
    /// <summary>
    /// ASCII数据曲线绘制器
    /// 在cmd窗口画时间序列曲线
    /// </summary>
    public class DataPlotter
    {
        /// <summary>
        /// 绘制高度-时间曲线
        /// </summary>
        public void PlotAltitude(FlightData data, int width = 60, int height = 20)
        {
            Console.WriteLine("  高度曲线 (Altitude vs Time)");
            Console.WriteLine();
            
            float maxAlt = data.MaxAltitude;
            float minAlt = Mathf.Min(0f, data.FinalAltitude);
            float range = maxAlt - minAlt;
            if (range < 1f) range = 1f;
            
            for (int row = height; row >= 0; row--)
            {
                float alt = minAlt + row * range / height;
                Console.Write("  " + alt.ToString("F0").PadLeft(5) + " |");
                
                for (int col = 0; col < width; col++)
                {
                    int dataIndex = col * data.time.Count / width;
                    if (dataIndex >= data.time.Count) dataIndex = data.time.Count - 1;
                    
                    float actualAlt = data.altitude[dataIndex];
                    int actualRow = (int)((actualAlt - minAlt) / range * height);
                    
                    if (row == actualRow)
                        Console.Write("*");
                    else if (row == 0)
                        Console.Write("-");
                    else
                        Console.Write(" ");
                }
                Console.WriteLine();
            }
            
            Console.Write("       +");
            Console.WriteLine(new string('-', width));
            Console.Write("        ");
            for (int i = 0; i <= 4; i++)
            {
                float t = data.time[data.time.Count-1] * i / 4f;
                Console.Write(t.ToString("F0").PadLeft(width / 4));
            }
            Console.WriteLine("  (s)");
            Console.WriteLine();
        }
        
        /// <summary>
        /// 绘制速度-时间曲线
        /// </summary>
        public void PlotVelocity(FlightData data, int width = 60, int height = 10)
        {
            Console.WriteLine("  速度曲线 (Velocity vs Time)");
            Console.WriteLine();
            
            float maxVel = data.MaxVelocity;
            if (maxVel < 1f) maxVel = 1f;
            
            for (int row = height; row >= 0; row--)
            {
                float vel = row * maxVel / height;
                Console.Write("  " + vel.ToString("F1").PadLeft(5) + " |");
                
                for (int col = 0; col < width; col++)
                {
                    int dataIndex = col * data.time.Count / width;
                    if (dataIndex >= data.time.Count) dataIndex = data.time.Count - 1;
                    
                    float actualVel = Mathf.Abs(data.velocity[dataIndex]);
                    int actualRow = (int)(actualVel / maxVel * height);
                    
                    if (row == actualRow) Console.Write("+");
                    else if (row == 0) Console.Write("-");
                    else Console.Write(" ");
                }
                Console.WriteLine();
            }
            Console.Write("       +" + new string('-', width));
            Console.WriteLine();
            Console.WriteLine();
        }
        
        /// <summary>
        /// 绘制能耗柱状图（对比不同策略）
        /// </summary>
        public void PlotEnergyComparison(params (string name, float energy)[] strategies)
        {
            Console.WriteLine("  能耗对比 (Energy Comparison)");
            Console.WriteLine();
            
            float maxEnergy = 0f;
            foreach (var s in strategies) maxEnergy = Mathf.Max(maxEnergy, s.energy);
            if (maxEnergy < 1f) maxEnergy = 1f;
            
            foreach (var strategy in strategies)
            {
                int bars = (int)(strategy.energy / maxEnergy * 30f);
                bars = Math.Clamp(bars, 1, 30);
                string bar = new string('#', bars);
                Console.WriteLine("  " + strategy.name.PadRight(18) + " |" + bar.PadRight(30) + "| " + strategy.energy.ToString("F0") + "J");
            }
            Console.WriteLine();
        }
        
        /// <summary>
        /// 绘制完整分析报告（带图表）
        /// </summary>
        public void DrawFullAnalysis(FlightData data)
        {
            Console.Clear();
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine("  飞行数据完整分析报告");
            Console.WriteLine("══════════════════════════════════════════════════════════════");
            Console.WriteLine();
            
            PlotAltitude(data);
            Console.WriteLine();
            
            PlotVelocity(data);
            Console.WriteLine();
            
            Console.WriteLine("  关键指标:");
            Console.WriteLine("    最大高度: " + data.MaxAltitude.ToString("F1") + " m");
            Console.WriteLine("    最大速度: " + data.MaxVelocity.ToString("F1") + " m/s");
            Console.WriteLine("    最终高度: " + data.FinalAltitude.ToString("F1") + " m");
            Console.WriteLine();
        }
    }
}