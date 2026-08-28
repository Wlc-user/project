using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace DroneSim.Simulation
{
    /// <summary>
    /// 仿真数据湖（Data Lake）
    /// 统一存储所有仿真数据，供各系统互通
    /// </summary>
    public class DataHub
    {
        private string dataLakePath = "datalake";
        
        public DataHub()
        {
            if (!Directory.Exists(dataLakePath))
                Directory.CreateDirectory(dataLakePath);
        }
        
        /// <summary>
        /// 发布仿真结果到数据湖
        /// </summary>
        public void PublishSimulationResult(SimulationRecord record)
        {
            string json = JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true });
            string fileName = Path.Combine(dataLakePath, record.SimulationId + ".json");
            File.WriteAllText(fileName, json);
            Console.WriteLine("[DataLake] Published: " + record.SimulationId);
        }
        
        /// <summary>
        /// 从数据湖查询所有仿真记录
        /// </summary>
        public List<SimulationRecord> QueryAll()
        {
            var records = new List<SimulationRecord>();
            foreach (string file in Directory.GetFiles(dataLakePath, "*.json"))
            {
                string json = File.ReadAllText(file);
                var record = JsonSerializer.Deserialize<SimulationRecord>(json);
                if (record != null) records.Add(record);
            }
            return records;
        }
        
        /// <summary>
        /// 按任务类型查询
        /// </summary>
        public List<SimulationRecord> QueryByType(string missionType)
        {
            return QueryAll().FindAll(r => r.MissionType == missionType);
        }
        
        /// <summary>
        /// 导出全量数据为CSV（供BI/Excel/MATLAB）
        /// </summary>
        public void ExportToCsv(string fileName)
        {
            var records = QueryAll();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("simulation_id,mission_type,timestamp,duration,max_altitude,max_speed,success");
            
            foreach (var r in records)
            {
                sb.AppendLine(
                    r.SimulationId + "," +
                    r.MissionType + "," +
                    r.Timestamp + "," +
                    r.Duration + "," +
                    r.MaxAltitude + "," +
                    r.MaxSpeed + "," +
                    r.Success);
            }
            
            File.WriteAllText(fileName, sb.ToString());
            Console.WriteLine("[DataLake] Exported " + records.Count + " records to " + fileName);
        }
        
        /// <summary>
        /// 数据湖统计
        /// </summary>
        public void PrintStats()
        {
            var records = QueryAll();
            Console.WriteLine("══════════════════════════════════════");
            Console.WriteLine("  数据湖统计");
            Console.WriteLine("══════════════════════════════════════");
            Console.WriteLine("  总仿真记录: " + records.Count);
            Console.WriteLine();
            
            // 按类型分组
            var byType = new Dictionary<string, int>();
            var bySuccess = new Dictionary<string, int>();
            
            foreach (var r in records)
            {
                if (!byType.ContainsKey(r.MissionType)) byType[r.MissionType] = 0;
                byType[r.MissionType]++;
                
                string successKey = r.Success ? "成功" : "失败";
                if (!bySuccess.ContainsKey(successKey)) bySuccess[successKey] = 0;
                bySuccess[successKey]++;
            }
            
            Console.WriteLine("  按类型:");
            foreach (var group in byType)
                Console.WriteLine("    " + group.Key + ": " + group.Value);
            
            Console.WriteLine();
            Console.WriteLine("  按结果:");
            foreach (var group in bySuccess)
                Console.WriteLine("    " + group.Key + ": " + group.Value);
            Console.WriteLine("══════════════════════════════════════");
        }
    }
    
    /// <summary>
    /// 仿真记录（数据湖存储单元）
    /// </summary>
    [Serializable]
    public class SimulationRecord
    {
        public string SimulationId { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        public string MissionType { get; set; } = "";
        public string Timestamp { get; set; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        public float Duration { get; set; }
        public float MaxAltitude { get; set; }
        public float MaxSpeed { get; set; }
        public bool Success { get; set; }
        public string Notes { get; set; } = "";
    }
}