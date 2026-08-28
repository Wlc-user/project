using System;
using System.Collections.Generic;
using AeroCombat.Core.Domain;

namespace AeroCFD
{
    /// <summary>
    /// 交互式仿真控制台
    /// 可选飞机、选任务、选天气、跑仿真、看结果
    /// </summary>
    public class InteractiveConsole
    {
        private static List<AircraftParameters> _aircrafts = new()
        {
            new AircraftParameters { Model = "F-22", Mass = 25000, WingArea = 78, WingSpan = 13.56, MaxG = 9, MaxSpeed = 670, ServiceCeiling = 20000 },
            new AircraftParameters { Model = "A320", Mass = 65000, WingArea = 122, WingSpan = 34, MaxG = 2.5, MaxSpeed = 250, ServiceCeiling = 12000 },
            new AircraftParameters { Model = "MQ-9", Mass = 2223, WingArea = 20, WingSpan = 20, MaxG = 3, MaxSpeed = 90, ServiceCeiling = 15000 },
            new AircraftParameters { Model = "C-17", Mass = 120000, WingArea = 353, WingSpan = 51, MaxG = 2.5, MaxSpeed = 230, ServiceCeiling = 13000 }
        };
        
        private static AircraftParameters _selectedAircraft;
        private static MissionType _selectedMission;
        private static FullStateMachine _stateMachine = new();
        
        public static void Run()
        {
            while (true)
            {
                Console.Clear();
                ShowMainMenu();
                
                var key = Console.ReadKey().KeyChar;
                switch (key)
                {
                    case '1': SelectAircraft(); break;
                    case '2': SelectMission(); break;
                    case '3': ConfigureWeather(); break;
                    case '4': RunSimulation(); break;
                    case '5': ShowStateMachine(); break;
                    case '6': CompareAllAircrafts(); break;
                    case 'q': return;
                }
            }
        }
        
        static void ShowMainMenu()
        {
            Console.WriteLine("════════ 交互式空战仿真控制台 ════════");
            Console.WriteLine();
            Console.WriteLine($"  当前飞机: {(_selectedAircraft?.Model ?? "未选择")}");
            Console.WriteLine($"  当前任务: {_selectedMission}");
            Console.WriteLine($"  当前状态: {_stateMachine.Current}");
            Console.WriteLine();
            Console.WriteLine("  [1] 选择飞机（装备选型）");
            Console.WriteLine("  [2] 选择任务");
            Console.WriteLine("  [3] 配置天气");
            Console.WriteLine("  [4] 运行仿真");
            Console.WriteLine("  [5] 查看状态机");
            Console.WriteLine("  [6] 全部飞机对比");
            Console.WriteLine("  [Q] 退出");
            Console.WriteLine();
            Console.Write("选择: ");
        }
        
        static void SelectAircraft()
        {
            Console.Clear();
            Console.WriteLine("── 装备选型 ──");
            Console.WriteLine();
            Console.WriteLine($"{"编号",-5} {"型号",-8} {"质量kg",-10} {"翼展m",-8} {"过载",-5} {"速度m/s",-8} {"升限m"}");
            Console.WriteLine(new string('-', 60));
            
            for (int i = 0; i < _aircrafts.Count; i++)
            {
                var a = _aircrafts[i];
                Console.WriteLine($"{i+1,-5} {a.Model,-8} {a.Mass,-10:F0} {a.WingSpan,-8:F1} {a.MaxG,-5:F1} {a.MaxSpeed,-8:F0} {a.ServiceCeiling:F0}");
            }
            
            Console.WriteLine();
            Console.Write("选择飞机编号(1-4): ");
            if (int.TryParse(Console.ReadLine(), out int idx) && idx >= 1 && idx <= _aircrafts.Count)
            {
                _selectedAircraft = _aircrafts[idx - 1];
                Console.WriteLine($"\n✅ 已选择: {_selectedAircraft.Model}");
            }
            Pause();
        }
        
        static void SelectMission()
        {
            Console.Clear();
            Console.WriteLine("── 选择任务 ──");
            Console.WriteLine();
            Console.WriteLine("  [1] 侦察任务（低空渗透）");
            Console.WriteLine("  [2] 巡逻任务（高空巡航）");
            Console.WriteLine("  [3] 拦截任务（高速追击）");
            Console.WriteLine("  [4] 训练任务（转弯性能）");
            Console.WriteLine();
            Console.Write("选择: ");
            
            switch (Console.ReadKey().KeyChar)
            {
                case '1': _selectedMission = MissionType.Reconnaissance; Console.WriteLine(" → 侦察"); break;
                case '2': _selectedMission = MissionType.Patrol; Console.WriteLine(" → 巡逻"); break;
                case '3': _selectedMission = MissionType.Intercept; Console.WriteLine(" → 拦截"); break;
                case '4': _selectedMission = MissionType.Training; Console.WriteLine(" → 训练"); break;
            }
            Pause();
        }
        
        static void ConfigureWeather()
        {
            Console.Clear();
            Console.WriteLine("── 天气配置 ──");
            Console.WriteLine("  风速: 10 m/s");
            Console.WriteLine("  湍流: 中等");
            Console.WriteLine("  能见度: 20km");
            Pause();
        }
        
        static void RunSimulation()
        {
            if (_selectedAircraft == null)
            {
                Console.WriteLine("⚠️ 请先选择飞机！");
                Pause();
                return;
            }
            
            Console.Clear();
            Console.WriteLine($"════ 仿真运行: {_selectedAircraft.Model} - {_selectedMission} ════");
            Console.WriteLine();
            
            // 模拟状态推进
            var states = GetMissionStates(_selectedMission);
            foreach (var state in states)
            {
                if (_stateMachine.TransitionTo(state))
                {
                    Console.WriteLine($"  → {state}");
                    System.Threading.Thread.Sleep(200);
                }
                else
                {
                    Console.WriteLine($"  ❌ 无法转换到 {state}");
                }
            }
            
            Console.WriteLine();
            Console.WriteLine("✅ 仿真完成！");
            ShowResults();
            Pause();
        }
        
        static List<FullFlightState> GetMissionStates(MissionType type)
        {
            return type switch
            {
                MissionType.Reconnaissance => new() { FullFlightState.Parked, FullFlightState.Taxiing, FullFlightState.TakeoffRun, FullFlightState.Rotation, FullFlightState.Climbout, FullFlightState.Climb, FullFlightState.Cruise, FullFlightState.Recon, FullFlightState.ReturnNav, FullFlightState.Approach, FullFlightState.Landing, FullFlightState.Touchdown, FullFlightState.Rollout, FullFlightState.Taxiing, FullFlightState.Parked },
                MissionType.Patrol => new() { FullFlightState.Parked, FullFlightState.Taxiing, FullFlightState.TakeoffRun, FullFlightState.Rotation, FullFlightState.Climbout, FullFlightState.Climb, FullFlightState.Cruise, FullFlightState.Patrol, FullFlightState.ReturnNav, FullFlightState.Approach, FullFlightState.Landing, FullFlightState.Touchdown, FullFlightState.Rollout, FullFlightState.Taxiing, FullFlightState.Parked },
                MissionType.Intercept => new() { FullFlightState.Parked, FullFlightState.Taxiing, FullFlightState.TakeoffRun, FullFlightState.Rotation, FullFlightState.Climbout, FullFlightState.Climb, FullFlightState.Cruise, FullFlightState.Engage, FullFlightState.Evade, FullFlightState.Engage, FullFlightState.ReturnNav, FullFlightState.Approach, FullFlightState.Landing, FullFlightState.Touchdown, FullFlightState.Rollout, FullFlightState.Taxiing, FullFlightState.Parked },
                MissionType.Training => new() { FullFlightState.Parked, FullFlightState.Taxiing, FullFlightState.TakeoffRun, FullFlightState.Rotation, FullFlightState.Climbout, FullFlightState.Climb, FullFlightState.Cruise, FullFlightState.Engage, FullFlightState.Evade, FullFlightState.Engage, FullFlightState.ReturnNav, FullFlightState.Approach, FullFlightState.Landing, FullFlightState.Touchdown, FullFlightState.Rollout, FullFlightState.Taxiing, FullFlightState.Parked },
                _ => new() { FullFlightState.Parked, FullFlightState.TakeoffRun, FullFlightState.Cruise, FullFlightState.Landing, FullFlightState.Parked }
            };
        }
        
        static void ShowResults()
        {
            Console.WriteLine();
            Console.WriteLine("── 仿真结果 ──");
            Console.WriteLine($"  飞机: {_selectedAircraft.Model}");
            Console.WriteLine($"  任务: {_selectedMission}");
            Console.WriteLine($"  最大速度: {_selectedAircraft.MaxSpeed} m/s");
            Console.WriteLine($"  最大过载: {_selectedAircraft.MaxG}g");
            Console.WriteLine($"  升限: {_selectedAircraft.ServiceCeiling}m");
            Console.WriteLine($"  翼载: {_selectedAircraft.Mass / _selectedAircraft.WingArea:F1} kg/m²");
            Console.WriteLine($"  推重比(估算): {(670/_selectedAircraft.MaxSpeed):F2}");
        }
        
        static void ShowStateMachine()
        {
            Console.Clear();
            Console.WriteLine("══ 完整状态机（28个状态）══");
            Console.WriteLine();
            Console.WriteLine("  地面: Parked → Taxiing → TakeoffRun → Rotation");
            Console.WriteLine("  起飞: Climbout → Climb → Cruise");
            Console.WriteLine("  任务: Patrol / Recon / Engage / Evade / Strike / Tanker");
            Console.WriteLine("  应急: EngineFailure / Stall / Spin / EmergencyDescent");
            Console.WriteLine("  返航: ReturnNav → Approach → Landing → Touchdown → Rollout");
            Console.WriteLine("  结束: Destroyed / Crashed");
            Console.WriteLine();
            Console.WriteLine($"  当前状态: {_stateMachine.Current}");
            Pause();
        }
        
        static void CompareAllAircrafts()
        {
            Console.Clear();
            Console.WriteLine("══ 装备选型对比 ══");
            Console.WriteLine();
            Console.WriteLine($"{"型号",-8} {"翼载",-10} {"速度",-8} {"过载",-6} {"升限",-8} {"机动性",-8} {"适合任务"}");
            Console.WriteLine(new string('-', 60));
            
            foreach (var a in _aircrafts)
            {
                double wingLoad = a.Mass / a.WingArea;
                string maneuverability = a.MaxG >= 9 ? "极高" : a.MaxG >= 5 ? "高" : a.MaxG >= 3 ? "中" : "低";
                string suitable = a.MaxG >= 9 ? "空战" : a.MaxSpeed < 150 ? "侦察" : "运输";
                
                Console.WriteLine($"{a.Model,-8} {wingLoad,-10:F1} {a.MaxSpeed,-8:F0} {a.MaxG,-6:F1} {a.ServiceCeiling,-8:F0} {maneuverability,-8} {suitable}");
            }
            Pause();
        }
        
        static void Pause()
        {
            Console.WriteLine("\n按任意键返回...");
            Console.ReadKey();
        }
    }
}
