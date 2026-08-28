using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace DroneSim.Simulation
{
    /// <summary>
    /// 仿真报告生成器
    /// 生成HTML格式报告
    /// </summary>
    public class ReportGenerator
    {
        /// <summary>
        /// 生成完整HTML报告
        /// </summary>
        public void GenerateHtmlReport(FlightData data, string fileName)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html><head><meta charset='UTF-8'><title>Drone Simulation Report</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: sans-serif; margin: 20px; background: #1a1a2e; color: #eee; }");
            sb.AppendLine("h1, h2 { color: #00d4ff; }");
            sb.AppendLine("table { border-collapse: collapse; width: 100%; margin: 10px 0; }");
            sb.AppendLine("th, td { border: 1px solid #333; padding: 8px; text-align: right; }");
            sb.AppendLine("th { background: #16213e; color: #00d4ff; }");
            sb.AppendLine(".metric { background: #16213e; padding: 15px; margin: 10px 0; border-radius: 5px; }");
            sb.AppendLine(".metric-value { font-size: 2em; color: #00d4ff; }");
            sb.AppendLine(".bar { background: #00d4ff; height: 20px; border-radius: 3px; }");
            sb.AppendLine("</style></head><body>");
            sb.AppendLine("<h1>无人机仿真报告</h1>");
            sb.AppendLine("<p>生成时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "</p>");
            
            // 关键指标
            sb.AppendLine("<h2>关键指标</h2>");
            sb.AppendLine("<div class='metric'>");
            sb.AppendLine("最大高度: <span class='metric-value'>" + data.MaxAltitude.ToString("F1") + "m</span><br>");
            sb.AppendLine("最大速度: <span class='metric-value'>" + data.MaxVelocity.ToString("F1") + "m/s</span><br>");
            sb.AppendLine("飞行时间: <span class='metric-value'>" + data.time[data.time.Count-1].ToString("F1") + "s</span>");
            sb.AppendLine("</div>");
            
            // 数据表
            sb.AppendLine("<h2>飞行数据</h2>");
            sb.AppendLine("<table><tr><th>时间(s)</th><th>高度(m)</th><th>速度(m/s)</th><th>油门</th></tr>");
            for (int i = 0; i < data.time.Count; i += Math.Max(1, data.time.Count / 50))
            {
                sb.AppendLine("<tr><td>" + data.time[i].ToString("F1") + "</td><td>" + 
                    data.altitude[i].ToString("F1") + "</td><td>" + 
                    data.velocity[i].ToString("F1") + "</td><td>" + 
                    (data.throttle[i] * 100).ToString("F0") + "%</td></tr>");
            }
            sb.AppendLine("</table>");
            
            sb.AppendLine("</body></html>");
            
            File.WriteAllText(fileName, sb.ToString());
            Console.WriteLine("[Report] Generated: " + fileName);
        }
        
        /// <summary>
        /// 生成文本报告
        /// </summary>
        public void GenerateTextReport(FlightData data, string fileName)
        {
            var sb = new StringBuilder();
            sb.AppendLine("==============================================");
            sb.AppendLine("  无人机仿真报告");
            sb.AppendLine("==============================================");
            sb.AppendLine();
            sb.AppendLine("  最大高度: " + data.MaxAltitude.ToString("F1") + " m");
            sb.AppendLine("  最大速度: " + data.MaxVelocity.ToString("F1") + " m/s");
            sb.AppendLine("  飞行时间: " + data.time[data.time.Count-1].ToString("F1") + " s");
            sb.AppendLine();
            sb.AppendLine("  数据点: " + data.time.Count);
            sb.AppendLine("==============================================");
            
            File.WriteAllText(fileName, sb.ToString());
            Console.WriteLine("[Report] Generated: " + fileName);
        }
    }
}