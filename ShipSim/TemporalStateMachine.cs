using System;
using System.Collections.Generic;
using System.Linq;

namespace ShipSim
{
    /// <summary>
    /// 时序状态机：HMM + 递归贝叶斯
    /// 状态不仅取决于当前观测，还取决于历史序列
    /// </summary>
    public class TemporalStateMachine
    {
        // ============ 隐状态定义 ============
        public enum HiddenState
        {
            Cruise,     // 巡航
            Approach,   // 接近
            Attack,     // 攻击
            Evade,      // 规避
            Retreat     // 撤退
        }
        
        // ============ 观测定义 ============
        public enum Observation
        {
            Far,        // 距离远
            Medium,     // 距离中
            Near,       // 距离近
            Fast,       // 速度快
            Slow,       // 速度慢
            HighThreat, // 高威胁
            LowThreat   // 低威胁
        }
        
        // ============ HMM参数 ============
        // 状态转移概率 P(s_t | s_{t-1})
        private double[,] _transitionMatrix = new double[5, 5]
        {
            // Cruise→Cruise, Approach, Attack, Evade, Retreat
            { 0.80, 0.15, 0.02, 0.02, 0.01 },  // Cruise
            { 0.10, 0.65, 0.20, 0.03, 0.02 },  // Approach
            { 0.02, 0.08, 0.70, 0.15, 0.05 },  // Attack
            { 0.05, 0.02, 0.08, 0.60, 0.25 },  // Evade
            { 0.05, 0.01, 0.02, 0.07, 0.85 },  // Retreat
        };
        
        // 发射概率 P(o | s) —— 简化（距离相关）
        private double[,] _emissionMatrix = new double[5, 3]
        {
            // Far, Medium, Near
            { 0.80, 0.15, 0.05 },  // Cruise: 通常远
            { 0.30, 0.50, 0.20 },  // Approach: 中距离
            { 0.05, 0.25, 0.70 },  // Attack: 近距
            { 0.30, 0.40, 0.30 },  // Evade: 不定
            { 0.70, 0.25, 0.05 },  // Retreat: 远离=远
        };
        
        // 初始状态分布
        private double[] _initialState = { 0.70, 0.20, 0.05, 0.03, 0.02 };
        
        /// <summary>
        /// 前向算法：计算P(o_1...o_t)和滤波分布
        /// </summary>
        public double[] ForwardFilter(double[] alphaPrev, int observation)
        {
            int numStates = 5;
            double[] alpha = new double[numStates];
            double sum = 0;
            
            for (int j = 0; j < numStates; j++)
            {
                double sumTrans = 0;
                for (int i = 0; i < numStates; i++)
                {
                    sumTrans += alphaPrev[i] * _transitionMatrix[i, j];
                }
                alpha[j] = sumTrans * _emissionMatrix[j, observation];
                sum += alpha[j];
            }
            
            // 归一化
            if (sum > 0)
                for (int j = 0; j < numStates; j++)
                    alpha[j] /= sum;
            
            return alpha;
        }
        
        /// <summary>
        /// Viterbi解码：最可能的状态序列
        /// </summary>
        public List<HiddenState> ViterbiDecode(int[] observations)
        {
            int T = observations.Length;
            int N = 5;
            
            double[,] viterbi = new double[T, N];
            int[,] backpointer = new int[T, N];
            
            // 初始化
            for (int s = 0; s < N; s++)
            {
                viterbi[0, s] = _initialState[s] * _emissionMatrix[s, observations[0]];
                backpointer[0, s] = 0;
            }
            
            // 递推
            for (int t = 1; t < T; t++)
            {
                for (int s = 0; s < N; s++)
                {
                    double maxVal = double.MinValue;
                    int maxState = 0;
                    
                    for (int prev = 0; prev < N; prev++)
                    {
                        double val = viterbi[t-1, prev] * _transitionMatrix[prev, s];
                        if (val > maxVal)
                        {
                            maxVal = val;
                            maxState = prev;
                        }
                    }
                    
                    viterbi[t, s] = maxVal * _emissionMatrix[s, observations[t]];
                    backpointer[t, s] = maxState;
                }
            }
            
            // 回溯
            var states = new HiddenState[T];
            int bestFinal = ArgMax(Enumerable.Range(0, N).Select(s => viterbi[T-1, s]).ToArray());
            states[T-1] = (HiddenState)bestFinal;
            
            for (int t = T - 1; t > 0; t--)
            {
                states[t-1] = (HiddenState)backpointer[t, states[t].GetHashCode() % N];
            }
            
            return states.ToList();
        }
        
        private int ArgMax(double[] values)
        {
            int maxIdx = 0;
            for (int i = 1; i < values.Length; i++)
                if (values[i] > values[maxIdx]) maxIdx = i;
            return maxIdx;
        }
        
        /// <summary>
        /// 观测离散化
        /// </summary>
        public int DiscretizeDistance(double distance)
        {
            if (distance < 30000) return 2;  // Near
            if (distance < 60000) return 1;  // Medium
            return 0;                        // Far
        }
        
        /// <summary>
        /// 完整时序推演
        /// </summary>
        public void RunTemporalDemo()
        {
            Console.WriteLine("======== 时序状态机（HMM） ========");
            Console.WriteLine();
            
            // 模拟观测序列（目标从远到近再到远）
            double[] distances = { 90000, 80000, 70000, 60000, 50000, 40000, 30000, 25000, 30000, 40000, 50000, 60000 };
            int[] observations = distances.Select(d => DiscretizeDistance(d)).ToArray();
            
            Console.WriteLine("观测序列（距离）:");
            foreach (double d in distances)
                Console.Write($"{d/1000:F0}km ");
            Console.WriteLine();
            Console.WriteLine();
            
            // 前向滤波（实时递推）
            Console.WriteLine("── 实时滤波（前向算法） ──");
            Console.WriteLine($"{"帧",-4} {"观测",-8} {"巡航",-8} {"接近",-8} {"攻击",-8} {"规避",-8} {"撤退"}");
            Console.WriteLine(new string('-', 55));
            
            double[] alpha = (double[])_initialState.Clone();
            
            for (int t = 0; t < observations.Length; t++)
            {
                alpha = ForwardFilter(alpha, observations[t]);
                
                Console.WriteLine($"{t,-4} {(observations[t]==0?"远":observations[t]==1?"中":"近"),-8} " +
                    $"{alpha[0],-8:F2} {alpha[1],-8:F2} {alpha[2],-8:F2} {alpha[3],-8:F2} {alpha[4]:F2}");
            }
            
            Console.WriteLine();
            
            // Viterbi解码（离线最可能序列）
            Console.WriteLine("── Viterbi解码（最可能状态序列） ──");
            var decoded = ViterbiDecode(observations);
            
            for (int t = 0; t < decoded.Count; t++)
            {
                Console.WriteLine($"帧{t}: {decoded[t]} (距离{distances[t]/1000:F0}km)");
            }
            
            Console.WriteLine();
            Console.WriteLine("── 时序 vs 非时序对比 ──");
            Console.WriteLine("非时序（规则if-else）：");
            Console.WriteLine("  每帧独立判断，距离<30km→攻击");
            Console.WriteLine("  可能误判：突然接近可能是规避不是攻击");
            Console.WriteLine();
            Console.WriteLine("时序（HMM）：");
            Console.WriteLine("  考虑状态转移概率，累积推断");
            Console.WriteLine("  巡航→接近→攻击（自然过渡）");
            Console.WriteLine("  攻击→规避（连续规避后确认）");
        }
    }
}