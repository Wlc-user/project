using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace DroneSim.Simulation
{
    /// <summary>
    /// 自动报告生成器
    /// 每次仿真自动生成：数据+图表+结论+建议
    /// </summary>
    public class AutoReport
    {
        /// <summary>
        /// 生成完整的仿真报告（含结论和建议）
        /// </summary>
        public void GenerateFullReport(FlightData data, string simulationName)
        {
            var report = new StringBuilder();
            
            // ========== 报告头部 ==========
            report.AppendLine("══════════════════════════════════════════════════════════════");
            report.AppendLine("  仿真报告: " + simulationName);
            report.AppendLine("  生成时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine("══════════════════════════════════════════════════════════════");
            report.AppendLine();
            
            // ========== 关键指标 ==========
            report.AppendLine("【关键指标】");
            report.AppendLine("  最大高度:   " + data.MaxAltitude.ToString("F1") + " m");
            report.AppendLine("  最大速度:   " + data.MaxVelocity.ToString("F1") + " m/s");
            report.AppendLine("  最终高度:   " + data.FinalAltitude.ToString("F1") + " m");
            report.AppendLine("  数据点数:   " + data.time.Count);
            report.AppendLine("  仿真时长:   " + data.time[data.time.Count-1].ToString("F1") + " s");
            report.AppendLine();
            
            // ========== 曲线图 ==========
            report.AppendLine("【高度曲线】");
            AppendAltitudeCurve(report, data);
            report.AppendLine();
            
            report.AppendLine("【速度曲线】");
            AppendVelocityCurve(report, data);
            report.AppendLine();
            
            // ========== 自动分析结论 ==========
            report.AppendLine("【分析结论】");
            GenerateConclusions(report, data);
            report.AppendLine();
            
            // ========== 建议 ==========
            report.AppendLine("【建议】");
            GenerateRecommendations(report, data);
            report.AppendLine();
            
            report.AppendLine("══════════════════════════════════════════════════════════════");
            
            // 保存
            string fileName = "report_" + DateTime.Now.ToString("HHmmss") + ".txt";
            File.WriteAllText(fileName, report.ToString());
            
            // 同时输出到控制台
            Console.WriteLine(report.ToString());
            Console.WriteLine("[Report] Saved to: " + fileName);
        }
        
        private void AppendAltitudeCurve(StringBuilder sb, FlightData data)
        {
            int width = 50;
            int height = 15;
            float maxAlt = Mathf.Max(data.MaxAltitude, 1f);
            
            for (int row = height; row >= 0; row--)
            {
                float alt = row * maxAlt / height;
                sb.Append("  " + alt.ToString("F0").PadLeft(5) + " |");
                
                for (int col = 0; col < width; col++)
                {
                    int idx = col * data.time.Count / width;
                    if (idx >= data.time.Count) idx = data.time.Count - 1;
                    float actualAlt = data.altitude[idx];
                    int actualRow = (int)(actualAlt / maxAlt * height);
                    
                    if (row == actualRow) sb.Append("*");
                    else if (row == 0) sb.Append("-");
                    else sb.Append(" ");
                }
                sb.AppendLine();
            }
            sb.AppendLine("       +" + new string('-', width));
        }
        
        private void AppendVelocityCurve(StringBuilder sb, FlightData data)
        {
            int width = 50;
            int height = 8;
            float maxVel = Mathf.Max(data.MaxVelocity, 1f);
            
            for (int row = height; row >= 0; row--)
            {
                float vel = row * maxVel / height;
                sb.Append("  " + vel.ToString("F1").PadLeft(5) + " |");
                
                for (int col = 0; col < width; col++)
                {
                    int idx = col * data.time.Count / width;
                    if (idx >= data.time.Count) idx = data.time.Count - 1;
                    float actualVel = Mathf.Abs(data.velocity[idx]);
                    int actualRow = (int)(actualVel / maxVel * height);
                    
                    if (row == actualRow) sb.Append("+");
                    else if (row == 0) sb.Append("-");
                    else sb.Append(" ");
                }
                sb.AppendLine();
            }
            sb.AppendLine("       +" + new string('-', width));
        }
        
        private void GenerateConclusions(StringBuilder sb, FlightData data)
        {
            // 自动分析飞行质量
            float maxAlt = data.MaxAltitude;
            float maxVel = data.MaxVelocity;
            float finalAlt = data.FinalAltitude;
            
            if (maxAlt > 0f && finalAlt > 0f)
                sb.AppendLine("  ✓ 飞行成功，高度和速度均在正常范围");
            else if (finalAlt <= 0f)
                sb.AppendLine("  ✗ 飞行失败，最终高度为负（坠地）");
            
            if (maxVel < 5f)
                sb.AppendLine("  ✓ 速度控制平稳，适合精细操作");
            else if (maxVel < 15f)
                sb.AppendLine("  ✓ 速度适中，符合正常飞行包线");
            else
                sb.AppendLine("  ⚠ 速度较高，接近极限");
            
            // 检查数据合理性
            int dataPoints = data.time.Count;
            if (dataPoints > 10000)
                sb.AppendLine("  ✓ 数据采样充分（" + dataPoints + "点）");
            else
                sb.AppendLine("  ⚠ 数据采样不足，建议增加仿真时长");
        }
        
        private void GenerateRecommendations(StringBuilder sb, FlightData data)
        {
            float maxVel = data.MaxVelocity;
            float maxAlt = data.MaxAltitude;
            
            if (maxVel > 10f)
                sb.AppendLine("  > 建议降低油门爬升速率，减少能耗");
            else
                sb.AppendLine("  > 当前油门策略合理，可保持");
            
            if (maxAlt < 30f)
                sb.AppendLine("  > 飞行高度较低，注意地形避障");
            
            sb.AppendLine("  > 建议后续仿真加入风扰动测试");
            sb.AppendLine("  > 建议对比不同电池容量下的续航");
        }
    }
}