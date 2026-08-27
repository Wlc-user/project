using System;
using System.Collections.Generic;
using System.Linq;

namespace AeroCombat.Core.Domain
{
    /// <summary>
    /// 飞行上下文（状态机判断用）
    /// </summary>
    public class FlightContext
    {
        // 飞行状态
        public double Altitude { get; set; }
        public double Speed { get; set; }
        public double FuelPercent { get; set; }
        public double HealthPercent { get; set; }
        
        // 环境
        public bool EnemyDetected { get; set; }
        public double DistanceToEnemy { get; set; }
        public bool MissionComplete { get; set; }
        public bool EngineFailure { get; set; }
        public bool LandingClearance { get; set; }
        public double RunwayDistance { get; set; }
        
        // 控制
        public double TargetAltitude { get; set; }
        public double TargetSpeed { get; set; }
        public double Throttle { get; set; }
        public double Elevator { get; set; }
        
        // 时间
        public double TimeInState { get; set; }
    }
    
    /// <summary>
    /// 状态转换定义
    /// </summary>
    public class StateTransition
    {
        public FullFlightState Target { get; set; }
        public Func<FlightContext, bool> Guard { get; set; }
        public string Description { get; set; }
    }
    
    /// <summary>
    /// 状态定义
    /// </summary>
    public class StateDefinition
    {
        public FullFlightState State { get; set; }
        public string Name { get; set; }
        
        // 状态内行为（设置目标值）
        public Action<FlightContext> OnEnter { get; set; }
        public Action<FlightContext, double> OnUpdate { get; set; }
        public Action<FlightContext> OnExit { get; set; }
        
        // 转换列表
        public List<StateTransition> Transitions { get; } = new();
    }
    
    /// <summary>
    /// 自动状态机（带守卫条件）
    /// </summary>
    public class AutoStateMachine
    {
        private Dictionary<FullFlightState, StateDefinition> _states = new();
        private FullFlightState _current = FullFlightState.Parked;
        private double _timeInState = 0;
        
        public FullFlightState Current => _current;
        
        public AutoStateMachine()
        {
            InitializeStates();
        }
        
        private void InitializeStates()
        {
            // ============ 停放 ============
            AddState(FullFlightState.Parked, "停放",
                onEnter: ctx => { ctx.Throttle = 0; },
                transitions: new[]
                {
                    Transition(FullFlightState.Taxiing, 
                        ctx => ctx.LandingClearance, "获得放行许可")
                });
            
            // ============ 滑行 ============
            AddState(FullFlightState.Taxiing, "滑行",
                onEnter: ctx => { ctx.TargetSpeed = 10; ctx.Throttle = 0.3; },
                transitions: new[]
                {
                    Transition(FullFlightState.TakeoffRun, 
                        ctx => ctx.RunwayDistance < 100, "到达跑道头"),
                    Transition(FullFlightState.Parked, 
                        ctx => ctx.FuelPercent < 5, "燃油不足返场")
                });
            
            // ============ 起飞滑跑 ============
            AddState(FullFlightState.TakeoffRun, "起飞滑跑",
                onEnter: ctx => { ctx.Throttle = 1.0; ctx.TargetSpeed = 80; },
                transitions: new[]
                {
                    Transition(FullFlightState.Rotation, 
                        ctx => ctx.Speed > 75, "达到抬头速度(Vr=75m/s)"),
                    Transition(FullFlightState.Parked, 
                        ctx => ctx.EngineFailure, "发动机故障中止起飞")
                });
            
            // ============ 抬头 ============
            AddState(FullFlightState.Rotation, "抬头",
                onEnter: ctx => { ctx.Elevator = -10; ctx.TargetSpeed = 85; },
                transitions: new[]
                {
                    Transition(FullFlightState.Climbout, 
                        ctx => ctx.Altitude > 10, "离地"),
                    Transition(FullFlightState.Touchdown, 
                        ctx => ctx.Speed < 70, "速度不足")
                });
            
            // ============ 初始爬升 ============
            AddState(FullFlightState.Climbout, "初始爬升",
                onEnter: ctx => { ctx.TargetAltitude = 500; ctx.TargetSpeed = 100; },
                transitions: new[]
                {
                    Transition(FullFlightState.Climb, 
                        ctx => ctx.Altitude > 400, "到达400m"),
                    Transition(FullFlightState.EmergencyDescent, 
                        ctx => ctx.EngineFailure, "发动机故障")
                });
            
            // ============ 爬升 ============
            AddState(FullFlightState.Climb, "爬升",
                onEnter: ctx => { ctx.TargetAltitude = 10000; ctx.TargetSpeed = 250; },
                transitions: new[]
                {
                    Transition(FullFlightState.Cruise, 
                        ctx => ctx.Altitude >= 10000, "到达巡航高度"),
                    Transition(FullFlightState.EmergencyDescent, 
                        ctx => ctx.EngineFailure, "发动机故障")
                });
            
            // ============ 巡航 ============
            AddState(FullFlightState.Cruise, "巡航",
                onEnter: ctx => { ctx.TargetAltitude = 10000; ctx.TargetSpeed = 450; },
                transitions: new[]
                {
                    Transition(FullFlightState.Engage, 
                        ctx => ctx.EnemyDetected && ctx.DistanceToEnemy < 10000, 
                        "发现敌人且距离<10km"),
                    Transition(FullFlightState.Recon, 
                        ctx => ctx.TargetAltitude < 3000 && ctx.Speed < 100, 
                        "低空低速侦察"),
                    Transition(FullFlightState.ReturnNav, 
                        ctx => ctx.FuelPercent < 20 || ctx.MissionComplete, 
                        "燃油<20%或任务完成"),
                    Transition(FullFlightState.EmergencyDescent, 
                        ctx => ctx.EngineFailure, "发动机故障")
                });
            
            // ============ 交战 ============
            AddState(FullFlightState.Engage, "交战",
                onEnter: ctx => { ctx.TargetSpeed = 500; },
                transitions: new[]
                {
                    Transition(FullFlightState.Evade, 
                        ctx => ctx.HealthPercent < 30, "血量<30%规避"),
                    Transition(FullFlightState.Cruise, 
                        ctx => !ctx.EnemyDetected, "敌机消失"),
                    Transition(FullFlightState.ReturnNav, 
                        ctx => ctx.MissionComplete || ctx.FuelPercent < 15, 
                        "任务完成或燃油不足")
                });
            
            // ============ 规避 ============
            AddState(FullFlightState.Evade, "规避",
                onEnter: ctx => { ctx.TargetSpeed = 600; ctx.Elevator = -15; },
                transitions: new[]
                {
                    Transition(FullFlightState.Engage, 
                        ctx => ctx.HealthPercent > 50 && ctx.EnemyDetected, 
                        "恢复后重新交战"),
                    Transition(FullFlightState.ReturnNav, 
                        ctx => ctx.HealthPercent < 15, "严重损伤返航")
                });
            
            // ============ 侦察 ============
            AddState(FullFlightState.Recon, "侦察",
                onEnter: ctx => { ctx.TargetAltitude = 2000; ctx.TargetSpeed = 80; },
                transitions: new[]
                {
                    Transition(FullFlightState.Cruise, 
                        ctx => ctx.MissionComplete, "侦察完成"),
                    Transition(FullFlightState.Engage, 
                        ctx => ctx.EnemyDetected, "发现敌人")
                });
            
            // ============ 返航导航 ============
            AddState(FullFlightState.ReturnNav, "返航导航",
                onEnter: ctx => { ctx.TargetAltitude = 5000; ctx.TargetSpeed = 300; },
                transitions: new[]
                {
                    Transition(FullFlightState.Approach, 
                        ctx => ctx.RunwayDistance < 20000, "接近机场"),
                    Transition(FullFlightState.EmergencyDescent, 
                        ctx => ctx.EngineFailure, "发动机故障")
                });
            
            // ============ 进近 ============
            AddState(FullFlightState.Approach, "进近",
                onEnter: ctx => { ctx.TargetAltitude = 500; ctx.TargetSpeed = 120; },
                transitions: new[]
                {
                    Transition(FullFlightState.Landing, 
                        ctx => ctx.LandingClearance && ctx.RunwayDistance < 5000, 
                        "获得着陆许可"),
                    Transition(FullFlightState.Cruise, 
                        ctx => ctx.FuelPercent < 10, "复飞")
                });
            
            // ============ 着陆 ============
            AddState(FullFlightState.Landing, "着陆",
                onEnter: ctx => { ctx.TargetSpeed = 80; ctx.Elevator = 5; },
                transitions: new[]
                {
                    Transition(FullFlightState.Touchdown, 
                        ctx => ctx.Altitude <= 0, "接地")
                });
            
            // ============ 接地 ============
            AddState(FullFlightState.Touchdown, "接地",
                onEnter: ctx => { ctx.Throttle = 0; },
                transitions: new[]
                {
                    Transition(FullFlightState.Rollout, 
                        ctx => ctx.Speed < 60, "减速")
                });
            
            // ============ 滑跑减速 ============
            AddState(FullFlightState.Rollout, "滑跑减速",
                onEnter: ctx => { ctx.Throttle = 0; ctx.TargetSpeed = 0; },
                transitions: new[]
                {
                    Transition(FullFlightState.Taxiing, 
                        ctx => ctx.Speed < 10, "减速到滑行速度")
                });
            
            // ============ 应急下降 ============
            AddState(FullFlightState.EmergencyDescent, "应急下降",
                onEnter: ctx => { ctx.TargetAltitude = 3000; ctx.TargetSpeed = 400; },
                transitions: new[]
                {
                    Transition(FullFlightState.Approach, 
                        ctx => ctx.Altitude < 4000, "下降到安全高度"),
                    Transition(FullFlightState.Crashed, 
                        ctx => ctx.Altitude <= 0, "坠毁")
                });
        }
        
        private void AddState(FullFlightState state, string name, 
                              Action<FlightContext> onEnter = null,
                              StateTransition[] transitions = null)
        {
            var def = new StateDefinition
            {
                State = state,
                Name = name,
                OnEnter = onEnter
            };
            
            if (transitions != null)
            {
                foreach (var t in transitions)
                    def.Transitions.Add(t);
            }
            
            _states[state] = def;
        }
        
        private StateTransition Transition(FullFlightState target, 
                                           Func<FlightContext, bool> guard, 
                                           string description)
        {
            return new StateTransition
            {
                Target = target,
                Guard = guard,
                Description = description
            };
        }
        
        /// <summary>
        /// 自动更新：检查转换条件并自动切换状态
        /// </summary>
        public FullFlightState Update(FlightContext ctx, double dt)
        {
            _timeInState += dt;
            ctx.TimeInState = _timeInState;
            
            var currentDef = _states[_current];
            currentDef.OnUpdate?.Invoke(ctx, dt);
            
            // 检查所有转换
            foreach (var transition in currentDef.Transitions)
            {
                if (transition.Guard(ctx))
                {
                    TransitionTo(transition.Target, transition.Description);
                    break;
                }
            }
            
            return _current;
        }
        
        private void TransitionTo(FullFlightState target, string reason)
        {
            var oldState = _current;
            _states[oldState].OnExit?.Invoke(new FlightContext());
            
            _current = target;
            _timeInState = 0;
            
            _states[target].OnEnter?.Invoke(new FlightContext());
            
            Console.WriteLine($"  [{oldState}] -> [{target}] : {reason}");
        }
        
        /// <summary>
        /// 打印当前状态的所有可能转换
        /// </summary>
        public void PrintTransitions()
        {
            var def = _states[_current];
            Console.WriteLine($"当前状态: {def.Name}");
            Console.WriteLine("可能的转换:");
            foreach (var t in def.Transitions)
            {
                Console.WriteLine($"  -> {_states[t.Target].Name}: {t.Description}");
            }
        }
    }
}
