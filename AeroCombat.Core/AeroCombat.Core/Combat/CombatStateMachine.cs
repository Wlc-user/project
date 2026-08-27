using System;
using System.Collections.Generic;
using AeroCombat.Core.Events;

namespace AeroCombat.Core.Combat
{
    public enum CombatState
    {
        Idle,           // 待机
        Patrol,         // 巡逻
        Engage,         // 交战
        Evade,          // 规避
        Pursuit,        // 追击
        Disengage,      // 脱离
        Return,         // 返航
        Destroyed       // 被击毁
    }
    
    public interface ICombatState
    {
        CombatState StateType { get; }
        void OnEnter();
        void OnUpdate(float deltaTime);
        void OnExit();
        bool CanTransitionTo(CombatState newState);
    }
    
    public class CombatStateMachine
    {
        private readonly Dictionary<CombatState, ICombatState> _states = new();
        private ICombatState _currentState;
        private readonly Dictionary<CombatState, HashSet<CombatState>> _validTransitions = new();
        
        public CombatState CurrentState => _currentState?.StateType ?? CombatState.Idle;
        public event Action<CombatState, CombatState> OnStateChanged;
        
        public void RegisterState(ICombatState state)
        {
            _states[state.StateType] = state;
        }
        
        public void RegisterTransition(CombatState from, CombatState to)
        {
            if (!_validTransitions.ContainsKey(from))
            {
                _validTransitions[from] = new HashSet<CombatState>();
            }
            _validTransitions[from].Add(to);
        }
        
        public void Initialize(CombatState initialState)
        {
            if (_states.ContainsKey(initialState))
            {
                TransitionTo(initialState);
            }
        }
        
        public void Update(float deltaTime)
        {
            _currentState?.OnUpdate(deltaTime);
        }
        
        public bool TransitionTo(CombatState newState)
        {
            var oldState = CurrentState;
            
            // 检查转换是否有效
            if (_currentState != null && 
                _validTransitions.ContainsKey(oldState) && 
                !_validTransitions[oldState].Contains(newState))
            {
                return false;
            }
            
            if (!_states.ContainsKey(newState))
            {
                return false;
            }
            
            // 执行转换
            _currentState?.OnExit();
            _currentState = _states[newState];
            _currentState.OnEnter();
            
            // 触发事件
            OnStateChanged?.Invoke(oldState, newState);
            EventBus.Instance.Publish(new StateChangedEvent
            {
                OldState = oldState.ToString(),
                NewState = newState.ToString()
            });
            
            return true;
        }
    }
    
    // 具体状态实现
    public class IdleState : ICombatState
    {
        public CombatState StateType => CombatState.Idle;
        
        public void OnEnter() { }
        public void OnUpdate(float deltaTime) { }
        public void OnExit() { }
        public bool CanTransitionTo(CombatState newState) => true;
    }
    
    public class PatrolState : ICombatState
    {
        public CombatState StateType => CombatState.Patrol;
        private Vector3[] _patrolPoints;
        private int _currentPointIndex;
        
        public void OnEnter()
        {
            // 初始化巡逻路径
            _patrolPoints = new[]
            {
                new Vector3(0, 1000, 0),
                new Vector3(5000, 1000, 5000),
                new Vector3(-5000, 1000, 5000),
                new Vector3(0, 1000, -5000)
            };
            _currentPointIndex = 0;
        }
        
        public void OnUpdate(float deltaTime)
        {
            // 沿巡逻路径移动
            // 检测敌人
        }
        
        public void OnExit() { }
        public bool CanTransitionTo(CombatState newState)
        {
            return newState == CombatState.Engage || 
                   newState == CombatState.Evade ||
                   newState == CombatState.Return;
        }
    }
    
    public class EngageState : ICombatState
    {
        public CombatState StateType => CombatState.Engage;
        
        public void OnEnter()
        {
            // 锁定目标，准备攻击
        }
        
        public void OnUpdate(float deltaTime)
        {
            // 攻击逻辑
            // 检查是否需要切换目标或脱离
        }
        
        public void OnExit() { }
        public bool CanTransitionTo(CombatState newState)
        {
            return newState == CombatState.Pursuit || 
                   newState == CombatState.Evade ||
                   newState == CombatState.Disengage;
        }
    }
    
    public class EvadeState : ICombatState
    {
        public CombatState StateType => CombatState.Evade;
        
        public void OnEnter()
        {
            // 开始规避机动
        }
        
        public void OnUpdate(float deltaTime)
        {
            // 执行规避动作
        }
        
        public void OnExit() { }
        public bool CanTransitionTo(CombatState newState)
        {
            return newState == CombatState.Engage || 
                   newState == CombatState.Disengage ||
                   newState == CombatState.Return;
        }
    }
    
    public class PursuitState : ICombatState
    {
        public CombatState StateType => CombatState.Pursuit;
        
        public void OnEnter()
        {
            // 开始追击目标
        }
        
        public void OnUpdate(float deltaTime)
        {
            // 追击逻辑
        }
        
        public void OnExit() { }
        public bool CanTransitionTo(CombatState newState)
        {
            return newState == CombatState.Engage || 
                   newState == CombatState.Evade ||
                   newState == CombatState.Disengage;
        }
    }
    
    public class DisengageState : ICombatState
    {
        public CombatState StateType => CombatState.Disengage;
        
        public void OnEnter()
        {
            // 脱离战斗
        }
        
        public void OnUpdate(float deltaTime)
        {
            // 脱离逻辑
        }
        
        public void OnExit() { }
        public bool CanTransitionTo(CombatState newState)
        {
            return newState == CombatState.Return || 
                   newState == CombatState.Patrol;
        }
    }
    
    public class ReturnState : ICombatState
    {
        public CombatState StateType => CombatState.Return;
        
        public void OnEnter()
        {
            // 返航
        }
        
        public void OnUpdate(float deltaTime)
        {
            // 返航逻辑
        }
        
        public void OnExit() { }
        public bool CanTransitionTo(CombatState newState)
        {
            return newState == CombatState.Patrol || 
                   newState == CombatState.Idle;
        }
    }
    
    public class DestroyedState : ICombatState
    {
        public CombatState StateType => CombatState.Destroyed;
        
        public void OnEnter()
        {
            // 被击毁处理
        }
        
        public void OnUpdate(float deltaTime)
        {
            // 等待重生
        }
        
        public void OnExit() { }
        public bool CanTransitionTo(CombatState newState)
        {
            return newState == CombatState.Idle;
        }
    }
    
    // Vector3 简易实现（避免Unity依赖）
    public struct Vector3
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        
        public Vector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        
        public static Vector3 Zero => new Vector3(0, 0, 0);
    }
}
