using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using DroneSim.Domain.Mission;

namespace DroneSim.Application
{
    /// <summary>
    /// 任务仓储（Repository Pattern）
    /// 持久化任务和结果到JSON文件
    /// </summary>
    public class MissionRepository
    {
        private string storagePath = "missions";
        
        public MissionRepository()
        {
            if (!Directory.Exists(storagePath))
                Directory.CreateDirectory(storagePath);
        }
        
        /// <summary>
        /// 保存任务
        /// </summary>
        public void SaveMission(Mission mission)
        {
            var dto = new MissionDto
            {
                missionId = mission.MissionId,
                missionName = mission.MissionName,
                status = mission.Status.ToString(),
                waypoints = new List<WaypointDto>()
            };
            
            foreach (var wp in mission.Waypoints)
            {
                dto.waypoints.Add(new WaypointDto
                {
                    x = wp.Position.x,
                    y = wp.Position.y,
                    z = wp.Position.z,
                    altitude = wp.RequiredAltitude
                });
            }
            
            string json = JsonSerializer.Serialize(dto, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(Path.Combine(storagePath, mission.MissionId + ".json"), json);
            Console.WriteLine("[Repo] Mission saved: " + mission.MissionId);
        }
        
        /// <summary>
        /// 加载所有已保存的任务
        /// </summary>
        public List<MissionDto> LoadAllMissions()
        {
            var missions = new List<MissionDto>();
            
            if (!Directory.Exists(storagePath)) return missions;
            
            foreach (string file in Directory.GetFiles(storagePath, "*.json"))
            {
                string json = File.ReadAllText(file);
                var dto = JsonSerializer.Deserialize<MissionDto>(json);
                if (dto != null) missions.Add(dto);
            }
            
            return missions;
        }
        
        /// <summary>
        /// 列出所有已保存任务
        /// </summary>
        public void ListAllMissions()
        {
            var missions = LoadAllMissions();
            
            Console.WriteLine("══════════════════════════════════════════");
            Console.WriteLine("  已保存的任务 (" + missions.Count + ")");
            Console.WriteLine("══════════════════════════════════════════");
            Console.WriteLine();
            
            if (missions.Count == 0)
            {
                Console.WriteLine("  (无保存的任务)");
                Console.WriteLine();
                return;
            }
            
            Console.WriteLine("ID          Name                Status       Waypoints");
            Console.WriteLine("----------  ------------------  -----------  ---------");
            
            foreach (var m in missions)
            {
                Console.WriteLine(
                    m.missionId.PadRight(10) + "  " +
                    m.missionName.PadRight(17) + "  " +
                    m.status.PadRight(10) + "  " +
                    m.waypoints.Count.ToString().PadLeft(7));
            }
            Console.WriteLine();
        }
    }
    
    [Serializable]
    public class MissionDto
    {
        public string missionId { get; set; } = "";
        public string missionName { get; set; } = "";
        public string status { get; set; } = "";
        public List<WaypointDto> waypoints { get; set; } = new();
    }
    
    [Serializable]
    public class WaypointDto
    {
        public float x { get; set; }
        public float y { get; set; }
        public float z { get; set; }
        public float altitude { get; set; }
    }
}