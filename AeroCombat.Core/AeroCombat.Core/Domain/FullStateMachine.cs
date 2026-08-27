using System;

namespace AeroCombat.Core.Domain
{
    /// <summary>
    /// 完整飞行状态机（比之前多很多状态）
    /// </summary>
    public enum FullFlightState
    {
        // 地面
        Parked,          // 停放
        Taxiing,         // 滑行
        TakeoffRun,      // 起飞滑跑
        Rotation,        // 抬头
        Climbout,        // 初始爬升
        
        // 任务
        Climb,           // 爬升
        Cruise,          // 巡航
        Patrol,          // 巡逻
        Recon,           // 侦察
        Tanker,          // 加油
        Engage,          // 交战
        Evade,           // 规避
        Strike,          // 打击
        
        // 应急
        EngineFailure,   // 发动机故障
        Stall,           // 失速
        Spin,            // 尾旋
        EmergencyDescent, // 紧急下降
        
        // 返航
        ReturnNav,       // 返航导航
        Approach,        // 进近
        Landing,         // 着陆
        Touchdown,       // 接地
        Rollout,         // 滑跑减速
        
        // 结束
        Destroyed,       // 摧毁
        Crashed          // 坠毁
    }
    
    /// <summary>
    /// 完整状态机
    /// </summary>
    public class FullStateMachine
    {
        private FullFlightState _current = FullFlightState.Parked;
        private Dictionary<FullFlightState, HashSet<FullFlightState>> _transitions;
        
        public FullFlightState Current => _current;
        
        public FullStateMachine()
        {
            InitializeTransitions();
        }
        
        private void InitializeTransitions()
        {
            _transitions = new Dictionary<FullFlightState, HashSet<FullFlightState>>
            {
                { FullFlightState.Parked, new() { FullFlightState.Taxiing } },
                { FullFlightState.Taxiing, new() { FullFlightState.TakeoffRun, FullFlightState.Parked } },
                { FullFlightState.TakeoffRun, new() { FullFlightState.Rotation, FullFlightState.Parked } },
                { FullFlightState.Rotation, new() { FullFlightState.Climbout, FullFlightState.Touchdown } },
                { FullFlightState.Climbout, new() { FullFlightState.Climb, FullFlightState.Approach } },
                { FullFlightState.Climb, new() { FullFlightState.Cruise } },
                { FullFlightState.Cruise, new() { FullFlightState.Patrol, FullFlightState.Engage, FullFlightState.ReturnNav, FullFlightState.EmergencyDescent } },
                { FullFlightState.Patrol, new() { FullFlightState.Engage, FullFlightState.ReturnNav } },
                { FullFlightState.Recon, new() { FullFlightState.ReturnNav, FullFlightState.Engage } },
                { FullFlightState.Engage, new() { FullFlightState.Evade, FullFlightState.Strike, FullFlightState.Cruise } },
                { FullFlightState.Evade, new() { FullFlightState.Engage, FullFlightState.ReturnNav } },
                { FullFlightState.Strike, new() { FullFlightState.Cruise, FullFlightState.ReturnNav } },
                { FullFlightState.EngineFailure, new() { FullFlightState.EmergencyDescent } },
                { FullFlightState.Stall, new() { FullFlightState.Spin, FullFlightState.EmergencyDescent } },
                { FullFlightState.Spin, new() { FullFlightState.EmergencyDescent, FullFlightState.Crashed } },
                { FullFlightState.EmergencyDescent, new() { FullFlightState.Approach, FullFlightState.Crashed } },
                { FullFlightState.ReturnNav, new() { FullFlightState.Approach, FullFlightState.Tanker } },
                { FullFlightState.Approach, new() { FullFlightState.Landing, FullFlightState.Cruise } },
                { FullFlightState.Landing, new() { FullFlightState.Touchdown } },
                { FullFlightState.Touchdown, new() { FullFlightState.Rollout } },
                { FullFlightState.Rollout, new() { FullFlightState.Taxiing } },
            };
        }
        
        public bool CanTransitionTo(FullFlightState target)
        {
            return _transitions.ContainsKey(_current) && _transitions[_current].Contains(target);
        }
        
        public bool TransitionTo(FullFlightState target)
        {
            if (!CanTransitionTo(target)) return false;
            _current = target;
            return true;
        }
    }
}
