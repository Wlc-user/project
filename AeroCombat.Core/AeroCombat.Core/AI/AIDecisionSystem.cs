using System;
using System.Collections.Generic;
using System.Linq;
using AeroCombat.Core.Aircraft;
using AeroCombat.Core.Combat;

namespace AeroCombat.Core.AI
{
    public class AIDecisionSystem
    {
        private AircraftBase _controlledAircraft;
        private CombatManager _combatManager;
        
        public float Aggressiveness { get; set; } = 0.7f;
        public float RiskTolerance { get; set; } = 0.5f;
        public float SituationalAwareness { get; set; } = 0.8f;
        
        private object _currentTarget;
        private float _decisionTimer;
        private float _decisionInterval = 0.5f;
        private AIBehavior _currentBehavior;
        
        public enum AIBehavior
        {
            Search,
            Engage,
            Evade,
            Support,
            Retreat
        }
        
        public AIDecisionSystem(AircraftBase aircraft, CombatManager combatManager)
        {
            _controlledAircraft = aircraft;
            _combatManager = combatManager;
            _currentBehavior = AIBehavior.Search;
        }
        
        public void Update(float deltaTime)
        {
            _decisionTimer += deltaTime;
            if (_decisionTimer < _decisionInterval) return;
            
            _decisionTimer = 0;
            MakeDecision();
        }
        
        private void MakeDecision()
        {
            if (!_controlledAircraft.IsAlive) return;
            
            var situation = AnalyzeSituation();
            AIBehavior newBehavior = DetermineBehavior(situation);
            
            if (newBehavior != _currentBehavior)
            {
                _currentBehavior = newBehavior;
                Console.WriteLine($"[AIDecision] 行为改变: {_currentBehavior}");
            }
            
            ExecuteBehavior(situation);
        }
        
        private BattleSituation AnalyzeSituation()
        {
            var situation = new BattleSituation();
            
            var allAircrafts = _combatManager.GetAllAircrafts();
            var enemies = allAircrafts.Where(a => a.AircraftId != _controlledAircraft.AircraftId).ToList();
            
            situation.EnemyCount = enemies.Count;
            situation.FriendlyCount = 0;
            
            AircraftBase nearestEnemy = null;
            float nearestDistance = float.MaxValue;
            
            foreach (var enemy in enemies)
            {
                if (!enemy.IsAlive) continue;
                
                float distance = (enemy.Position - _controlledAircraft.Position).Length();
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestEnemy = enemy;
                }
            }
            
            situation.NearestEnemy = nearestEnemy;
            situation.NearestEnemyDistance = nearestDistance;
            situation.HealthPercent = _controlledAircraft.Health / _controlledAircraft.MaxHealth;
            situation.AmmoPercent = 1.0f;
            
            return situation;
        }
        
        private AIBehavior DetermineBehavior(BattleSituation situation)
        {
            if (situation.HealthPercent < 0.3f)
            {
                return AIBehavior.Retreat;
            }
            
            if (situation.EnemyCount == 0)
            {
                return AIBehavior.Search;
            }
            
            if (situation.NearestEnemyDistance < 1000f && RiskTolerance < 0.5f)
            {
                return AIBehavior.Evade;
            }
            
            if (situation.NearestEnemyDistance < _controlledAircraft.SensorRange)
            {
                return AIBehavior.Engage;
            }
            
            return AIBehavior.Search;
        }
        
        private void ExecuteBehavior(BattleSituation situation)
        {
            switch (_currentBehavior)
            {
                case AIBehavior.Search:
                    _combatManager.TransitionState(CombatState.Patrol);
                    Console.WriteLine($"[AIDecision] 搜索模式 - 巡逻中");
                    break;
                    
                case AIBehavior.Engage:
                    if (situation.NearestEnemy != null)
                    {
                        _currentTarget = situation.NearestEnemy.Position;
                        _combatManager.TransitionState(CombatState.Engage);
                        _controlledAircraft.FireWeapon(_currentTarget);
                        Console.WriteLine($"[AIDecision] 交战模式 - 目标距离: {situation.NearestEnemyDistance:F0}m");
                    }
                    break;
                    
                case AIBehavior.Evade:
                    _combatManager.TransitionState(CombatState.Evade);
                    Console.WriteLine($"[AIDecision] 规避模式");
                    break;
                    
                case AIBehavior.Retreat:
                    _combatManager.TransitionState(CombatState.Disengage);
                    Console.WriteLine($"[AIDecision] 撤退模式 - 血量: {situation.HealthPercent:P0}");
                    break;
                    
                case AIBehavior.Support:
                    Console.WriteLine($"[AIDecision] 支援模式");
                    break;
            }
        }
    }
    
    public class BattleSituation
    {
        public int EnemyCount { get; set; }
        public int FriendlyCount { get; set; }
        public AircraftBase NearestEnemy { get; set; }
        public float NearestEnemyDistance { get; set; }
        public float HealthPercent { get; set; }
        public float AmmoPercent { get; set; }
    }
}
