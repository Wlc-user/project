using System;
using UnityEngine;

namespace DroneSim.UI
{
    public class FlightVisualizer
    {
        private int chartWidth = 70;
        private int chartHeight = 30;
        
        public void VisualizeFlight(Simulation.FlightData data)
        {
            Console.Clear();
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Drone Flight Visualization (ASCII)");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            float maxAlt = Mathf.Max(data.MaxAltitude, 1f);
            DrawAltitudeCurve(data, maxAlt);
            Console.WriteLine();
            DrawStatusBar(data);
            Console.WriteLine();
        }
        
        private void DrawAltitudeCurve(Simulation.FlightData data, float maxAlt)
        {
            for (int row = chartHeight; row >= 0; row--)
            {
                float altitude = row * maxAlt / chartHeight;
                Console.Write("  " + altitude.ToString("F0").PadLeft(5) + " |");
                
                for (int col = 0; col < chartWidth; col++)
                {
                    int dataIndex = col * data.altitude.Count / chartWidth;
                    if (dataIndex >= data.altitude.Count) dataIndex = data.altitude.Count - 1;
                    
                    float actualAlt = data.altitude[dataIndex];
                    int actualRow = (int)(actualAlt / maxAlt * chartHeight);
                    
                    if (row == actualRow)
                        Console.Write("#");
                    else if (row == 0)
                        Console.Write("-");
                    else
                        Console.Write(" ");
                }
                Console.WriteLine("|");
            }
            
            Console.Write("       +");
            Console.WriteLine(new string('-', chartWidth));
            Console.Write("        ");
            for (int i = 0; i <= 5; i++)
            {
                string label = (i * data.time[data.time.Count - 1] / 5f).ToString("F0") + "s";
                Console.Write(label.PadLeft(chartWidth / 5));
            }
            Console.WriteLine();
        }
        
        private void DrawStatusBar(Simulation.FlightData data)
        {
            int lastIndex = data.altitude.Count - 1;
            float currentAlt = data.altitude[lastIndex];
            float currentVel = data.velocity[lastIndex];
            float currentThr = data.throttle[lastIndex];
            
            Console.WriteLine("  +-----------------------------------------------------------+");
            Console.WriteLine("  |  Flight Status                                             |");
            Console.WriteLine("  +-----------------------------------------------------------+");
            Console.WriteLine("  |  Altitude: " + currentAlt.ToString("F1").PadLeft(8) + " m    Velocity: " + currentVel.ToString("F1").PadLeft(8) + " m/s  |");
            Console.WriteLine("  |  Throttle: " + (currentThr * 100).ToString("F0").PadLeft(6) + " %    Time: " + data.time[lastIndex].ToString("F1").PadLeft(6) + " s  |");
            Console.WriteLine("  +-----------------------------------------------------------+");
        }
        
        public void AnimateFlight(Simulation.FlightData data, int fps = 10)
        {
            int frames = data.time.Count;
            int step = Math.Max(1, frames / (fps * 10));
            
            for (int i = 0; i < frames; i += step)
            {
                Console.SetCursorPosition(0, 0);
                Console.WriteLine("==============================================================");
                Console.WriteLine("  Drone Flight Animation");
                Console.WriteLine("==============================================================");
                Console.WriteLine();
                
                float alt = data.altitude[i];
                float vel = data.velocity[i];
                float thr = data.throttle[i];
                float time = data.time[i];
                
                int barLength = (int)(alt / 100f * 50f);
                barLength = Math.Clamp(barLength, 0, 50);
                string bar = new string('#', barLength);
                Console.WriteLine("  Altitude: " + bar + " " + alt.ToString("F1") + "m");
                
                int velLength = (int)(Math.Abs(vel) / 20f * 50f);
                velLength = Math.Clamp(velLength, 0, 50);
                string velBar = new string('*', velLength);
                string velDir = vel >= 0 ? "UP" : "DN";
                Console.WriteLine("  Velocity: " + velBar + " " + velDir + " " + vel.ToString("F1") + "m/s");
                
                int thrLength = (int)(thr * 100f / 2f);
                thrLength = Math.Clamp(thrLength, 0, 50);
                string thrBar = new string('=', thrLength);
                Console.WriteLine("  Throttle: " + thrBar + " " + (thr * 100).ToString("F0") + "%");
                
                Console.WriteLine();
                Console.WriteLine("  Time: " + time.ToString("F1") + "s");
                Console.WriteLine();
                Console.WriteLine("  Press Ctrl+C to stop");
                
                System.Threading.Thread.Sleep(1000 / fps);
            }
        }
    }
}