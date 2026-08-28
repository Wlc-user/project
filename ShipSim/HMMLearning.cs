using System;
using System.Collections.Generic;
using System.Linq;

namespace ShipSim
{
    /// <summary>
    /// Baum-Welch算法：从数据学习HMM参数
    /// 替代手工设定的转移/发射概率
    /// </summary>
    public class HMMLearning
    {
        private Random _rand = new Random(42);
        
        /// <summary>
        /// 前向算法：P(o_1...o_t, s_t=j)
        /// </summary>
        private double[,] Forward(double[,] A, double[,] B, double[] pi, int[] obs)
        {
            int T = obs.Length;
            int N = A.GetLength(0);
            double[,] alpha = new double[T, N];
            
            // 初始化
            for (int j = 0; j < N; j++)
                alpha[0, j] = pi[j] * B[j, obs[0]];
            
            // 递推
            for (int t = 1; t < T; t++)
            {
                for (int j = 0; j < N; j++)
                {
                    double sum = 0;
                    for (int i = 0; i < N; i++)
                        sum += alpha[t-1, i] * A[i, j];
                    alpha[t, j] = sum * B[j, obs[t]];
                }
            }
            
            return alpha;
        }
        
        /// <summary>
        /// 后向算法：P(o_{t+1}...o_T | s_t=i)
        /// </summary>
        private double[,] Backward(double[,] A, double[,] B, int[] obs)
        {
            int T = obs.Length;
            int N = A.GetLength(0);
            double[,] beta = new double[T, N];
            
            // 初始化
            for (int i = 0; i < N; i++)
                beta[T-1, i] = 1.0;
            
            // 递推
            for (int t = T - 2; t >= 0; t--)
            {
                for (int i = 0; i < N; i++)
                {
                    double sum = 0;
                    for (int j = 0; j < N; j++)
                        sum += A[i, j] * B[j, obs[t+1]] * beta[t+1, j];
                    beta[t, i] = sum;
                }
            }
            
            return beta;
        }
        
        /// <summary>
        /// Baum-Welch算法（EM用于HMM）
        /// </summary>
        public (double[,] transition, double[,] emission, double[] initial) 
            LearnParameters(List<int[]> sequences, int numStates, int numObservations, int maxIterations = 100, double tolerance = 1e-4)
        {
            int N = numStates;
            int M = numObservations;
            
            // ============ 随机初始化 ============
            double[,] A = new double[N, N];
            double[,] B = new double[N, M];
            double[] pi = new double[N];
            
            // A: 状态转移（行归一化）
            for (int i = 0; i < N; i++)
            {
                double[] row = new double[N];
                double sum = 0;
                for (int j = 0; j < N; j++)
                {
                    row[j] = _rand.NextDouble() + 0.1;
                    sum += row[j];
                }
                for (int j = 0; j < N; j++) A[i, j] = row[j] / sum;
            }
            
            // B: 发射概率（行归一化）
            for (int i = 0; i < N; i++)
            {
                double[] row = new double[M];
                double sum = 0;
                for (int j = 0; j < M; j++)
                {
                    row[j] = _rand.NextDouble() + 0.1;
                    sum += row[j];
                }
                for (int j = 0; j < M; j++) B[i, j] = row[j] / sum;
            }
            
            // pi: 初始状态
            for (int i = 0; i < N; i++) pi[i] = 1.0 / N;
            
            // ============ EM迭代 ============
            double prevLogLikelihood = double.NegativeInfinity;
            
            for (int iter = 0; iter < maxIterations; iter++)
            {
                // 累积统计量
                double[,] expectedTransitions = new double[N, N];
                double[,] expectedEmissions = new double[N, M];
                double[] expectedInitial = new double[N];
                double totalLogLikelihood = 0;
                
                // 对每个序列做E步
                foreach (var obs in sequences)
                {
                    int T = obs.Length;
                    
                    var alpha = Forward(A, B, pi, obs);
                    var beta = Backward(A, B, obs);
                    
                    // 序列概率 P(O|lambda)
                    double seqProb = 0;
                    for (int i = 0; i < N; i++) seqProb += alpha[T-1, i];
                    if (seqProb < 1e-10) seqProb = 1e-10;
                    
                    totalLogLikelihood += Math.Log(seqProb);
                    
                    // gamma_t(i) = P(s_t=i | O, lambda)
                    double[,] gamma = new double[T, N];
                    for (int t = 0; t < T; t++)
                    {
                        double sum = 0;
                        for (int i = 0; i < N; i++)
                        {
                            gamma[t, i] = alpha[t, i] * beta[t, i] / seqProb;
                            sum += gamma[t, i];
                        }
                        // 数值稳定性
                        if (sum > 0)
                            for (int i = 0; i < N; i++) gamma[t, i] /= sum;
                    }
                    
                    // xi_t(i,j) = P(s_t=i, s_{t+1}=j | O, lambda)
                    for (int t = 0; t < T - 1; t++)
                    {
                        double xiSum = 0;
                        double[,] xi = new double[N, N];
                        
                        for (int i = 0; i < N; i++)
                        {
                            for (int j = 0; j < N; j++)
                            {
                                xi[i, j] = alpha[t, i] * A[i, j] * B[j, obs[t+1]] * beta[t+1, j] / seqProb;
                                xiSum += xi[i, j];
                            }
                        }
                        
                        // 累积期望转移
                        for (int i = 0; i < N; i++)
                            for (int j = 0; j < N; j++)
                                expectedTransitions[i, j] += xi[i, j] / Math.Max(1e-10, xiSum);
                    }
                    
                    // 累积期望发射
                    for (int t = 0; t < T; t++)
                        for (int i = 0; i < N; i++)
                            expectedEmissions[i, obs[t]] += gamma[t, i];
                    
                    // 累积期望初始
                    for (int i = 0; i < N; i++)
                        expectedInitial[i] += gamma[0, i];
                }
                
                // ============ M步：更新参数 ============
                // 更新A
                for (int i = 0; i < N; i++)
                {
                    double rowSum = 0;
                    for (int j = 0; j < N; j++) rowSum += expectedTransitions[i, j];
                    if (rowSum < 1e-10) rowSum = 1e-10;
                    for (int j = 0; j < N; j++) A[i, j] = expectedTransitions[i, j] / rowSum;
                }
                
                // 更新B
                for (int i = 0; i < N; i++)
                {
                    double rowSum = 0;
                    for (int j = 0; j < M; j++) rowSum += expectedEmissions[i, j];
                    if (rowSum < 1e-10) rowSum = 1e-10;
                    for (int j = 0; j < M; j++) B[i, j] = expectedEmissions[i, j] / rowSum;
                }
                
                // 更新pi
                double piSum = expectedInitial.Sum();
                if (piSum < 1e-10) piSum = 1e-10;
                for (int i = 0; i < N; i++) pi[i] = expectedInitial[i] / piSum;
                
                // 收敛检查
                if (Math.Abs(totalLogLikelihood - prevLogLikelihood) < tolerance)
                    break;
                prevLogLikelihood = totalLogLikelihood;
            }
            
            return (A, B, pi);
        }
        
        /// <summary>
        /// 演示：从模拟数据学习
        /// </summary>
        public void RunDemo()
        {
            Console.WriteLine("======== Baum-Welch参数学习 ========");
            Console.WriteLine();
            
            // 生成模拟训练数据（5个状态，3个观测）
            var trainingData = GenerateSyntheticSequences(50, 20);
            
            Console.WriteLine($"训练数据: {trainingData.Count}个序列");
            Console.WriteLine($"状态数: 5, 观测数: 3");
            Console.WriteLine();
            
            // 学习参数
            var (A, B, pi) = LearnParameters(trainingData, 5, 3, maxIterations: 50);
            
            Console.WriteLine("-- 学习到的转移矩阵A --");
            Console.WriteLine($"{"",-8} {"巡航",-8} {"接近",-8} {"攻击",-8} {"规避",-8} {"撤退"}");
            for (int i = 0; i < 5; i++)
            {
                string name = i == 0 ? "巡航" : i == 1 ? "接近" : i == 2 ? "攻击" : i == 3 ? "规避" : "撤退";
                Console.Write($"{name,-8} ");
                for (int j = 0; j < 5; j++)
                    Console.Write($"{A[i,j],-8:F2}");
                Console.WriteLine();
            }
            
            Console.WriteLine();
            Console.WriteLine("-- 学习到的发射矩阵B --");
            Console.WriteLine($"{"",-8} {"远",-8} {"中",-8} {"近"}");
            for (int i = 0; i < 5; i++)
            {
                string name = i == 0 ? "巡航" : i == 1 ? "接近" : i == 2 ? "攻击" : i == 3 ? "规避" : "撤退";
                Console.Write($"{name,-8} ");
                for (int j = 0; j < 3; j++)
                    Console.Write($"{B[i,j],-8:F2}");
                Console.WriteLine();
            }
            
            Console.WriteLine();
            Console.WriteLine("-- 学习到的初始分布pi --");
            for (int i = 0; i < 5; i++)
                Console.WriteLine($"  {pi[i]:F3}");
            
            Console.WriteLine();
            Console.WriteLine("对比: 手工设定 vs 数据学习");
            Console.WriteLine("  手工: 凭经验猜概率");
            Console.WriteLine("  学习: 从推演数据中统计");
            Console.WriteLine("  → 学习到的参数更符合实际推演");
        }
        
        /// <summary>
        /// 生成合成训练序列（模拟真实机动模式）
        /// </summary>
        private List<int[]> GenerateSyntheticSequences(int numSequences, int sequenceLength)
        {
            var sequences = new List<int[]>();
            
            // 真实转移（用于生成数据）
            double[,] trueA = {
                {0.80, 0.15, 0.03, 0.01, 0.01},  // 巡航
                {0.10, 0.60, 0.25, 0.03, 0.02},  // 接近
                {0.02, 0.05, 0.70, 0.18, 0.05},  // 攻击
                {0.03, 0.02, 0.10, 0.55, 0.30},  // 规避
                {0.05, 0.01, 0.02, 0.07, 0.85}   // 撤退
            };
            
            double[,] trueB = {
                {0.80, 0.15, 0.05},  // 巡航→远
                {0.30, 0.50, 0.20},  // 接近→中
                {0.05, 0.25, 0.70},  // 攻击→近
                {0.30, 0.40, 0.30},  // 规避
                {0.70, 0.25, 0.05}   // 撤退→远
            };
            
            for (int s = 0; s < numSequences; s++)
            {
                var obs = new int[sequenceLength];
                int state = 0;  // 从巡航开始
                
                for (int t = 0; t < sequenceLength; t++)
                {
                    // 从发射概率采样观测
                    double r1 = _rand.NextDouble();
                    double cum1 = 0;
                    int observation = 0;
                    for (int j = 0; j < 3; j++)
                    {
                        cum1 += trueB[state, j];
                        if (r1 < cum1) { observation = j; break; }
                    }
                    obs[t] = observation;
                    
                    // 从转移概率采样下一状态
                    double r2 = _rand.NextDouble();
                    double cum2 = 0;
                    for (int j = 0; j < 5; j++)
                    {
                        cum2 += trueA[state, j];
                        if (r2 < cum2) { state = j; break; }
                    }
                }
                
                sequences.Add(obs);
            }
            
            return sequences;
        }
    }
}