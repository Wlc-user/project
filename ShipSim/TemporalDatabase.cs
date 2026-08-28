using System;
using System.Collections.Generic;
using System.Linq;

namespace ShipSim
{
    /// <summary>
    /// 时序状态机数据库
    /// 模拟数据库操作（不依赖真实DB，用内存数据结构演示）
    /// </summary>
    public class TemporalDatabase
    {
        // ============ 表结构 ============
        
        /// <summary>
        /// 观测表（时序数据）
        /// </summary>
        public class ObservationRecord
        {
            public long Timestamp;       // 纳秒
            public int FrameId;
            public double Range;
            public double Azimuth;
            public double Elevation;
            public double Doppler;
            public double RCS;
            public int ThreatLevel;
        }
        
        /// <summary>
        /// 状态序列表
        /// </summary>
        public class StateRecord
        {
            public long Timestamp;
            public int FrameId;
            public string State;
            public double Probability;
            public int StateId;
        }
        
        /// <summary>
        /// 状态转移统计表
        /// </summary>
        public class TransitionRecord
        {
            public string FromState;
            public string ToState;
            public int Count;
            public double Probability;
        }
        
        /// <summary>
        /// 装备参数表
        /// </summary>
        public class AircraftRecord
        {
            public string Name;
            public double Speed;
            public double RCS;
            public double TurnRate;
            public double RadarRange;
            public int Missiles;
        }
        
        // ============ 内存数据库 ============
        private List<ObservationRecord> _observations = new();
        private List<StateRecord> _states = new();
        private List<TransitionRecord> _transitions = new();
        private List<AircraftRecord> _aircrafts = new();
        
        // ============ 1. 写入观测 ============
        public void InsertObservation(ObservationRecord obs)
        {
            _observations.Add(obs);
        }
        
        // ============ 2. 写入状态 ============
        public void InsertState(StateRecord state)
        {
            _states.Add(state);
        }
        
        // ============ 3. 统计状态转移 ============
        public void UpdateTransition(string fromState, string toState)
        {
            var existing = _transitions.FirstOrDefault(t => 
                t.FromState == fromState && t.ToState == toState);
            
            if (existing != null)
                existing.Count++;
            else
                _transitions.Add(new TransitionRecord { FromState = fromState, ToState = toState, Count = 1 });
            
            // 重新计算概率
            foreach (var from in _transitions.Select(t => t.FromState).Distinct())
            {
                int total = _transitions.Where(t => t.FromState == from).Sum(t => t.Count);
                foreach (var t in _transitions.Where(t => t.FromState == from))
                    t.Probability = (double)t.Count / total;
            }
        }
        
        // ============ 4. 查询时序数据 ============
        public List<ObservationRecord> QueryObservations(long startTime, long endTime)
        {
            return _observations.Where(o => o.Timestamp >= startTime && o.Timestamp <= endTime).ToList();
        }
        
        // ============ 5. 查询状态序列 ============
        public List<StateRecord> QueryStateSequence(int startFrame, int endFrame)
        {
            return _states.Where(s => s.FrameId >= startFrame && s.FrameId <= endFrame)
                          .OrderBy(s => s.FrameId).ToList();
        }
        
        // ============ 6. 查询转移概率 ============
        public double GetTransitionProbability(string fromState, string toState)
        {
            var t = _transitions.FirstOrDefault(x => x.FromState == fromState && x.ToState == toState);
            return t?.Probability ?? 0;
        }
        
        // ============ 7. 装备CRUD ============
        public void InsertAircraft(AircraftRecord aircraft)
        {
            _aircrafts.Add(aircraft);
        }
        
        public AircraftRecord QueryAircraft(string name)
        {
            return _aircrafts.FirstOrDefault(a => a.Name == name);
        }
        
        // ============ 数据库构建演示 ============
        public void RunDatabaseDemo()
        {
            Console.WriteLine("======== 时序状态机数据库 ========");
            Console.WriteLine();
            
            // 1. 初始化装备表
            Console.WriteLine("-- 1. 装备参数表 --");
            InsertAircraft(new AircraftRecord { Name="F-22", Speed=670, RCS=0.0001, TurnRate=20, RadarRange=200, Missiles=8 });
            InsertAircraft(new AircraftRecord { Name="Su-57", Speed=550, RCS=0.1, TurnRate=21, RadarRange=150, Missiles=6 });
            
            var f22 = QueryAircraft("F-22");
            Console.WriteLine($"  {f22.Name}: 速度{f22.Speed}, RCS={f22.RCS}, 雷达{f22.RadarRange}km");
            Console.WriteLine();
            
            // 2. 写入时序观测
            Console.WriteLine("-- 2. 观测时序表 --");
            var rand = new Random(42);
            string[] states = { "巡航", "巡航", "接近", "接近", "攻击", "攻击", "规避", "规避", "撤退", "撤退" };
            
            for (int frame = 0; frame < 20; frame++)
            {
                var obs = new ObservationRecord
                {
                    Timestamp = DateTime.Now.Ticks + frame * 1000000,
                    FrameId = frame,
                    Range = 90000 - frame * 4000 + rand.Next(-1000, 1000),
                    Azimuth = 0.5 + rand.NextDouble() * 0.1,
                    Doppler = 30000 + rand.Next(-500, 500),
                    RCS = 3.0 + rand.NextDouble(),
                    ThreatLevel = frame < 10 ? 1 : frame < 15 ? 2 : 3
                };
                InsertObservation(obs);
                
                // 状态序列（HMM推断结果）
                string state = states[Math.Min(frame, states.Length-1)];
                InsertState(new StateRecord { Timestamp=obs.Timestamp, FrameId=frame, State=state, Probability=0.8+rand.NextDouble()*0.15, StateId=frame%5 });
            }
            
            Console.WriteLine($"  写入{_observations.Count}条观测记录");
            Console.WriteLine($"  写入{_states.Count}条状态记录");
            Console.WriteLine();
            
            // 3. 状态转移统计
            Console.WriteLine("-- 3. 状态转移表 --");
            for (int i = 1; i < states.Length; i++)
                UpdateTransition(states[i-1], states[i]);
            
            Console.WriteLine($"  {"转移",-15} {"概率",-8} {"次数"}");
            foreach (var t in _transitions.OrderByDescending(x => x.Probability))
                Console.WriteLine($"  {t.FromState}→{t.ToState,-8} {t.Probability,-8:F2} {t.Count}");
            Console.WriteLine();
            
            // 4. 时序查询
            Console.WriteLine("-- 4. 时序查询 --");
            var recentObs = QueryObservations(_observations[10].Timestamp, _observations[19].Timestamp);
            Console.WriteLine($"  查询最近10帧: {recentObs.Count}条");
            
            var stateSeq = QueryStateSequence(5, 15);
            Console.WriteLine($"  查询状态序列帧5-15:");
            foreach (var s in stateSeq)
                Console.WriteLine($"    帧{s.FrameId}: {s.State} (P={s.Probability:F2})");
            Console.WriteLine();
            
            // 5. 转移概率查询
            Console.WriteLine("-- 5. 转移概率查询 --");
            Console.WriteLine($"  P(攻击|接近) = {GetTransitionProbability("接近", "攻击"):F2}");
            Console.WriteLine($"  P(撤退|攻击) = {GetTransitionProbability("攻击", "撤退"):F2}");
            Console.WriteLine();
            
            // 6. 统计汇总
            Console.WriteLine("-- 6. 数据库统计 --");
            Console.WriteLine($"  装备: {_aircrafts.Count}种");
            Console.WriteLine($"  观测: {_observations.Count}条");
            Console.WriteLine($"  状态: {_states.Count}条");
            Console.WriteLine($"  转移: {_transitions.Count}种");
        }
    }
}