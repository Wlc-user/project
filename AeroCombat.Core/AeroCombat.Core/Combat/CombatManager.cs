using System;
using System.Collections.Generic;
using System.Linq;
using AeroCombat.Core.Events;
using AeroCombat.Core.Network;
using AeroCombat.Core.Aircraft;
using AeroCombat.Core.Weapons;
using AeroCombat.Core.Sensors;

namespace AeroCombat.Core.Combat
{
    public class CombatManager
    {
        private static CombatManager _instance;
        public static CombatManager Instance => _instance ??= new CombatManager();
        
        private CombatStateMachine _stateMachine;
        private BuffManager _buffManager;
        private SharedMemoryCombatSystem _sharedMemory;
        private EventBus _eventBus;
        
        private Dictionary<int, AircraftBase> _aircrafts;
        private Dictionary<int, WeaponBase> _weapons;
        private Dictionary<int, SensorSystem> _sensors;
        
        public CombatConfig Config { get; private set; }
        public List<AircraftConfig> AvailableAircrafts { get; private set; }
        
        private CombatPhase _currentPhase;
        private float _combatTime;
        private int _killCount;
        private bool _isCombatActive;
        
        public CombatPhase CurrentPhase => _currentPhase;
        public float CombatTime => _combatTime;
        public bool IsCombatActive => _isCombatActive;
        
        public enum CombatPhase
        {
            Waiting,
            Starting,
            Active,
            Ending,
            Completed
        }
        
        private CombatManager()
        {
            _aircrafts = new Dictionary<int, AircraftBase>();
            _weapons = new Dictionary<int, WeaponBase>();
            _sensors = new Dictionary<int, SensorSystem>();
            AvailableAircrafts = new List<AircraftConfig>();
            _eventBus = EventBus.Instance;
        }
        
        public void Initialize(CombatConfig config)
        {
            Config = config;
            
            _sharedMemory = new SharedMemoryCombatSystem(
                config.SharedMemoryName,
                config.MaxPlayers
            );
            
            _buffManager = new BuffManager();
            _stateMachine = new CombatStateMachine();
            
            _currentPhase = CombatPhase.Waiting;
            _isCombatActive = true;
            
            Console.WriteLine($"[CombatManager] 战斗系统初始化完成");
        }
        
        public void Update(float deltaTime)
        {
            if (!_isCombatActive) return;
            
            _combatTime += deltaTime;
            
            _stateMachine?.Update(deltaTime);
            _buffManager?.Update(deltaTime);
            
            foreach (var aircraft in _aircrafts.Values)
            {
                aircraft.Update(deltaTime);
            }
            
            SyncSharedMemory();
            CheckCombatEnd();
        }
        
        private void SyncSharedMemory()
        {
            if (_sharedMemory == null) return;
            
            foreach (var aircraft in _aircrafts.Values)
            {
                var packet = new CombatDataPacket
                {
                    PlayerId = aircraft.AircraftId,
                    PositionX = aircraft.Position.X,
                    PositionY = aircraft.Position.Y,
                    PositionZ = aircraft.Position.Z,
                    Health = aircraft.Health,
                    Shield = aircraft.ShieldStrength,
                    CurrentState = (int)aircraft.CurrentState,
                    Timestamp = DateTime.Now.Ticks
                };
                
                _sharedMemory.WriteData(aircraft.AircraftId, packet);
            }
        }
        
        private void CheckCombatEnd()
        {
            if (_currentPhase != CombatPhase.Active) return;
            
            if (_killCount >= Config.Rules.MaxKills)
            {
                EndCombat("达到最大击杀数");
            }
            else if (_combatTime >= Config.Rules.MatchDuration)
            {
                EndCombat("达到时间限制");
            }
        }
        
        public void StartCombat()
        {
            if (_currentPhase != CombatPhase.Waiting) return;
            
            _currentPhase = CombatPhase.Starting;
            _combatTime = 0;
            _killCount = 0;
            
            Console.WriteLine("[CombatManager] 战斗开始！");
            
            _currentPhase = CombatPhase.Active;
            _stateMachine?.TransitionTo(CombatState.Patrol);
        }
        
        public void EndCombat(string reason)
        {
            _currentPhase = CombatPhase.Ending;
            _isCombatActive = false;
            
            Console.WriteLine($"[CombatManager] 战斗结束 - {reason}");
            Console.WriteLine($"[CombatManager] 总时间: {_combatTime:F2}秒");
            Console.WriteLine($"[CombatManager] 总击杀: {_killCount}");
            
            _currentPhase = CombatPhase.Completed;
        }
        
        public int RegisterAircraft(AircraftBase aircraft)
        {
            _aircrafts[aircraft.AircraftId] = aircraft;
            _sharedMemory?.RegisterPlayer(aircraft.AircraftId);
            return aircraft.AircraftId;
        }
        
        public void UnregisterAircraft(int aircraftId)
        {
            _aircrafts.Remove(aircraftId);
            _buffManager?.UnregisterTarget(aircraftId);
        }
        
        public AircraftBase GetAircraft(int aircraftId)
        {
            return _aircrafts.ContainsKey(aircraftId) ? _aircrafts[aircraftId] : null;
        }
        
        public List<AircraftBase> GetAllAircrafts()
        {
            return _aircrafts.Values.ToList();
        }
        
        public bool ApplyBuff(int targetId, CombatBuff buff)
        {
            return _buffManager?.ApplyBuff(targetId, buff) ?? false;
        }
        
        public bool TransitionState(CombatState newState)
        {
            return _stateMachine?.TransitionTo(newState) ?? false;
        }
        
        public void Shutdown()
        {
            _isCombatActive = false;
            _sharedMemory?.Dispose();
            _eventBus?.Clear();
            Console.WriteLine("[CombatManager] 战斗系统已关闭");
        }
    }
}
