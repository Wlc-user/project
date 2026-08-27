using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Linq;

namespace AeroCombat.Core.Data
{
    public class DataLakeManager
    {
        private string _dataLakePath;
        private readonly object _writeLock = new object();
        private Queue<CombatDataRecord> _writeQueue;
        private bool _isProcessing;
        
        public DataLakeManager(string dataLakePath = null)
        {
            _dataLakePath = dataLakePath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "datalake");
            _writeQueue = new Queue<CombatDataRecord>();
            
            // 确保目录存在
            Directory.CreateDirectory(_dataLakePath);
        }
        
        public async Task WriteDataAsync(CombatDataRecord record)
        {
            lock (_writeLock)
            {
                _writeQueue.Enqueue(record);
            }
            
            if (!_isProcessing)
            {
                await ProcessQueueAsync();
            }
        }
        
        private async Task ProcessQueueAsync()
        {
            _isProcessing = true;
            
            try
            {
                while (_writeQueue.Count > 0)
                {
                    CombatDataRecord record;
                    lock (_writeLock)
                    {
                        record = _writeQueue.Dequeue();
                    }
                    
                    await WriteRecordToFileAsync(record);
                }
            }
            finally
            {
                _isProcessing = false;
            }
        }
        
        private async Task WriteRecordToFileAsync(CombatDataRecord record)
        {
            // 按日期组织文件
            string dateFolder = record.Timestamp.ToString("yyyy-MM-dd");
            string categoryFolder = Path.Combine(_dataLakePath, dateFolder, record.Category);
            Directory.CreateDirectory(categoryFolder);
            
            string fileName = $"{record.RecordId}_{record.Timestamp:HH-mm-ss}.json";
            string filePath = Path.Combine(categoryFolder, fileName);
            
            var json = JsonSerializer.Serialize(record, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            
            await File.WriteAllTextAsync(filePath, json);
        }
        
        public List<CombatDataRecord> QueryData(DateTime startTime, DateTime endTime, string category = null)
        {
            var results = new List<CombatDataRecord>();
            
            for (var date = startTime.Date; date <= endTime.Date; date = date.AddDays(1))
            {
                string dateFolder = date.ToString("yyyy-MM-dd");
                string searchPath = Path.Combine(_dataLakePath, dateFolder);
                
                if (!Directory.Exists(searchPath)) continue;
                
                var files = Directory.GetFiles(searchPath, "*.json", SearchOption.AllDirectories);
                
                foreach (var file in files)
                {
                    try
                    {
                        var json = File.ReadAllText(file);
                        var record = JsonSerializer.Deserialize<CombatDataRecord>(json);
                        
                        if (record != null && 
                            record.Timestamp >= startTime && 
                            record.Timestamp <= endTime &&
                            (category == null || record.Category == category))
                        {
                            results.Add(record);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[DataLake] 读取文件失败: {file}, 错误: {ex.Message}");
                    }
                }
            }
            
            return results.OrderBy(r => r.Timestamp).ToList();
        }
        
        public void ExportToCSV(List<CombatDataRecord> records, string filePath)
        {
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("RecordId,Timestamp,Category,AircraftId,EventType,Data");
            
            foreach (var record in records)
            {
                csv.AppendLine($"{record.RecordId},{record.Timestamp:yyyy-MM-dd HH:mm:ss}," +
                              $"{record.Category},{record.AircraftId},{record.EventType}," +
                              $"{JsonSerializer.Serialize(record.Data)}");
            }
            
            File.WriteAllText(filePath, csv.ToString());
        }
        
        public void ClearData()
        {
            if (Directory.Exists(_dataLakePath))
            {
                Directory.Delete(_dataLakePath, true);
                Directory.CreateDirectory(_dataLakePath);
            }
        }
    }
    
    [Serializable]
    public class CombatDataRecord
    {
        public Guid RecordId { get; set; } = Guid.NewGuid();
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Category { get; set; } = "Combat";
        public int AircraftId { get; set; }
        public string EventType { get; set; }
        public Dictionary<string, object> Data { get; set; }
        
        public CombatDataRecord()
        {
            Data = new Dictionary<string, object>();
        }
    }
    
    // 数据分析引擎
    public class AnalyticsEngine
    {
        private DataLakeManager _dataLake;
        private Dictionary<string, List<double>> _metrics;
        
        public AnalyticsEngine(DataLakeManager dataLake)
        {
            _dataLake = dataLake;
            _metrics = new Dictionary<string, List<double>>();
        }
        
        public void ProcessRealTime(CombatDataRecord record)
        {
            // 实时处理数据
            if (!_metrics.ContainsKey(record.EventType))
            {
                _metrics[record.EventType] = new List<double>();
            }
            
            // 提取数值指标
            if (record.Data.ContainsKey("value"))
            {
                double value = Convert.ToDouble(record.Data["value"]);
                _metrics[record.EventType].Add(value);
            }
        }
        
        public CombatStatistics GenerateStatistics(DateTime startTime, DateTime endTime)
        {
            var stats = new CombatStatistics();
            var records = _dataLake.QueryData(startTime, endTime);
            
            stats.TotalEvents = records.Count;
            stats.TimeRange = endTime - startTime;
            
            // 统计各类型事件
            stats.EventCounts = records
                .GroupBy(r => r.EventType)
                .ToDictionary(g => g.Key, g => g.Count());
            
            // 统计参与飞机
            stats.AircraftCounts = records
                .Where(r => r.AircraftId > 0)
                .GroupBy(r => r.AircraftId)
                .ToDictionary(g => g.Key, g => g.Count());
            
            return stats;
        }
        
        public Dictionary<string, double> GetAverageMetrics()
        {
            var averages = new Dictionary<string, double>();
            
            foreach (var metric in _metrics)
            {
                if (metric.Value.Count > 0)
                {
                    averages[metric.Key] = metric.Value.Average();
                }
            }
            
            return averages;
        }
    }
    
    public class CombatStatistics
    {
        public int TotalEvents { get; set; }
        public TimeSpan TimeRange { get; set; }
        public Dictionary<string, int> EventCounts { get; set; }
        public Dictionary<int, int> AircraftCounts { get; set; }
        
        public double EventsPerSecond => TimeRange.TotalSeconds > 0 ? 
            TotalEvents / TimeRange.TotalSeconds : 0;
    }
    
    // 回放系统
    public class ReplaySystem
    {
        private DataLakeManager _dataLake;
        private List<CombatDataRecord> _replayData;
        private int _currentIndex;
        private bool _isReplaying;
        
        public ReplaySystem(DataLakeManager dataLake)
        {
            _dataLake = dataLake;
            _replayData = new List<CombatDataRecord>();
        }
        
        public void LoadReplay(DateTime startTime, DateTime endTime)
        {
            _replayData = _dataLake.QueryData(startTime, endTime);
            _currentIndex = 0;
            _isReplaying = true;
        }
        
        public CombatDataRecord GetNextRecord()
        {
            if (!_isReplaying || _currentIndex >= _replayData.Count)
            {
                _isReplaying = false;
                return null;
            }
            
            return _replayData[_currentIndex++];
        }
        
        public void PauseReplay()
        {
            _isReplaying = false;
        }
        
        public void ResumeReplay()
        {
            _isReplaying = true;
        }
        
        public void StopReplay()
        {
            _isReplaying = false;
            _currentIndex = 0;
        }
        
        public float GetReplayProgress()
        {
            if (_replayData.Count == 0) return 0;
            return (float)_currentIndex / _replayData.Count;
        }
    }
}
