using System;
using UnityEngine;

namespace Aero.DroneSim
{
    /// <summary>
    /// ASCII图形仪表板
    /// 在cmd窗口中显示可视化数据
    /// </summary>
    public class AsciiDashboard
    {
        /// <summary>
        /// 画柱状图对比续航
        /// </summary>
        public void DrawEnduranceBarChart()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  续航时间对比 (分钟)");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            // 数据
            string[] names = { "Mavic 3", "M300 RTK", "物流VTOL", "侦察UAV", "载人eVTOL" };
            float[] endurances = { 46f, 55f, 180f, 600f, 30f };
            
            // 找最大值用于缩放
            float maxValue = 600f;
            int maxBarLength = 40;
            
            foreach (var name in names)
            {
                int index = Array.IndexOf(names, name);
                float value = endurances[index];
                int barLength = (int)(value / maxValue * maxBarLength);
                
                string bar = new string('#', barLength);
                Console.WriteLine("  " + name.PadRight(12) + " |" + bar.PadRight(maxBarLength) + "| " + value.ToString("F0") + "min");
            }
            Console.WriteLine();
            Console.WriteLine("  " + new string('-', maxBarLength + 20));
            Console.WriteLine("  Scale: each # = " + (maxValue / maxBarLength).ToString("F0") + "min");
            Console.WriteLine();
        }
        
        /// <summary>
        /// 画雷达图对比装备能力
        /// </summary>
        public void DrawRadarChart()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  装备能力雷达图");
            Console.WriteLine("  (航程 / 载荷 / 续航 / 性价比 / 成熟度)");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            // 雷达图坐标（简化5边形）
            string[] dimensions = { "航程", "载荷", "续航", "性价比", "成熟度" };
            
            // Mavic 3 评分（0-10）
            float[] mavic3 = { 3f, 1f, 4f, 9f, 9f };
            float[] vtol = { 8f, 5f, 7f, 5f, 4f };
            
            Console.WriteLine("  Mavic 3 vs 物流VTOL");
            Console.WriteLine();
            
            for (int i = 0; i < dimensions.Length; i++)
            {
                string mavicBar = new string('*', (int)(mavic3[i] * 2));
                string vtolBar = new string('#', (int)(vtol[i] * 2));
                Console.WriteLine(
                    "  " + dimensions[i].PadRight(5) + "  " +
                    "Mavic3[" + mavicBar.PadRight(20) + "] " + mavic3[i].ToString("F0") +
                    "  VTOL[" + vtolBar.PadRight(20) + "] " + vtol[i].ToString("F0"));
            }
            
            Console.WriteLine();
            Console.WriteLine("  * = Mavic 3    # = 物流VTOL");
            Console.WriteLine();
        }
        
        /// <summary>
        /// 画飞行剖面图
        /// </summary>
        public void DrawFlightProfile()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  飞行剖面图（高度 vs 时间）");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            int width = 60;
            int height = 20;
            
            // 剖面数据：起飞→爬升→巡航→下降→着陆
            string[] phases = { "起飞", "爬升", "巡航", "下降", "着陆" };
            int[] phaseDurations = { 2, 5, 15, 5, 2 };  // 分钟
            int[] phaseAltitudes = { 0, 100, 100, 0, 0 };
            
            // 画出高度刻度
            Console.WriteLine("  高度(m)");
            for (int row = height; row >= 0; row--)
            {
                int altitude = row * (120 / height);
                Console.Write("  " + altitude.ToString().PadLeft(4) + " |");
                
                for (int col = 0; col < width; col++)
                {
                    // 计算当前位置的期望高度
                    int totalTime = 0;
                    foreach (int d in phaseDurations) totalTime += d;
                    
                    int timeAtCol = col * totalTime / width;
                    int phaseIndex = GetPhaseIndex(timeAtCol, phaseDurations);
                    int expectedAltitude = phaseIndex >= 0 ? phaseAltitudes[phaseIndex] : 0;
                    
                    // 简化：只画巡航高度
                    if (phaseIndex == 1)  // 爬升
                    {
                        int timeInPhase = timeAtCol - SumDurations(phaseDurations, 0);
                        int phaseLen = phaseDurations[1];
                        expectedAltitude = timeInPhase * 100 / phaseLen;
                    }
                    else if (phaseIndex == 3)  // 下降
                    {
                        int timeInPhase = timeAtCol - SumDurations(phaseDurations, 3);
                        int phaseLen = phaseDurations[3];
                        expectedAltitude = 100 - timeInPhase * 100 / phaseLen;
                    }
                    
                    if (Mathf.Abs(altitude - expectedAltitude) < 3)
                        Console.Write("#");
                    else
                        Console.Write(" ");
                }
                Console.WriteLine("|");
            }
            
            Console.WriteLine("  " + new string('-', width + 10));
            Console.WriteLine("  时间(min): 0        5        10       15       20       25       29");
            Console.WriteLine();
            Console.WriteLine("  阶段: 起飞(0-2) 爬升(2-7) 巡航(7-22) 下降(22-27) 着陆(27-29)");
            Console.WriteLine();
        }
        
        private int GetPhaseIndex(int time, int[] durations)
        {
            int cumulative = 0;
            for (int i = 0; i < durations.Length; i++)
            {
                cumulative += durations[i];
                if (time < cumulative) return i;
            }
            return -1;
        }
        
        private int SumDurations(int[] durations, int endExclusive)
        {
            int sum = 0;
            for (int i = 0; i < endExclusive && i < durations.Length; i++)
                sum += durations[i];
            return sum;
        }
        
        /// <summary>
        /// 画仿真尺度金字塔
        /// </summary>
        public void DrawScalePyramid()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  仿真尺度金字塔");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            string[] scales = { "Fleet(编队)", "Mission(任务)", "System(整机)", "Subsystem(子系统)", "Component(部件)" };
            string[] descriptions = { "多机协同", "航线规划", "飞行包线", "动力/飞控", "电机/桨叶" };
            
            for (int i = 0; i < scales.Length; i++)
            {
                int width = (i + 1) * 8;
                string bar = new string('=', width);
                Console.WriteLine("  " + bar);
                Console.WriteLine("  " + scales[i].PadRight(width + 15) + descriptions[i]);
                Console.WriteLine();
            }
            Console.WriteLine("  ↑ 计算成本增加，保真度降低");
            Console.WriteLine();
        }
    }
}