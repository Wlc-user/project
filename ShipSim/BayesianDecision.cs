using System;
using System.Linq;
using System.Collections.Generic;

namespace ShipSim
{
    /// <summary>
    /// 基于朴素贝叶斯的聚类-分类-状态-决策链
    /// </summary>
    public class BayesianStateDecision
    {
        // ============ 1. 离散化 ============
        public int Discretize(double value, double[] thresholds)
        {
            for (int i = 0; i < thresholds.Length; i++)
                if (value < thresholds[i]) return i;
            return thresholds.Length;
        }
        
        // ============ 2. K-means聚类 ============
        public class ClusterResult
        {
            public int[] Assignments;
            public double[][] Centroids;
        }
        
        public ClusterResult KMeans(double[][] data, int k, int maxIter = 100)
        {
            int n = data.Length;
            int dim = data[0].Length;
            var rand = new Random(42);
            
            // 初始化质心（随机选k个点）
            var centroids = new double[k][];
            for (int c = 0; c < k; c++)
            {
                centroids[c] = (double[])data[rand.Next(n)].Clone();
            }
            
            var assignments = new int[n];
            
            for (int iter = 0; iter < maxIter; iter++)
            {
                bool changed = false;
                
                // 分配
                for (int i = 0; i < n; i++)
                {
                    int nearest = NearestCentroid(data[i], centroids);
                    if (assignments[i] != nearest)
                    {
                        assignments[i] = nearest;
                        changed = true;
                    }
                }
                
                if (!changed) break;
                
                // 更新质心
                for (int c = 0; c < k; c++)
                {
                    var members = Enumerable.Range(0, n).Where(i => assignments[i] == c).ToArray();
                    if (members.Length == 0) continue;
                    
                    for (int d = 0; d < dim; d++)
                    {
                        centroids[c][d] = members.Average(i => data[i][d]);
                    }
                }
            }
            
            return new ClusterResult { Assignments = assignments, Centroids = centroids };
        }
        
        private int NearestCentroid(double[] point, double[][] centroids)
        {
            int nearest = 0;
            double minDist = double.MaxValue;
            
            for (int c = 0; c < centroids.Length; c++)
            {
                double dist = 0;
                for (int d = 0; d < point.Length; d++)
                {
                    double diff = point[d] - centroids[c][d];
                    dist += diff * diff;
                }
                if (dist < minDist) { minDist = dist; nearest = c; }
            }
            return nearest;
        }
        
        // ============ 3. 朴素贝叶斯分类 ============
        public class BayesianModel
        {
            public double[][] ClassMeans;   // 各类均值
            public double[][] ClassStds;    // 各类标准差
            public double[] Priors;          // 先验概率
        }
        
        public BayesianModel TrainBayesian(double[][] data, int[] labels, int numClasses)
        {
            int n = data.Length;
            int dim = data[0].Length;
            
            var means = new double[numClasses][];
            var stds = new double[numClasses][];
            var priors = new double[numClasses];
            
            for (int c = 0; c < numClasses; c++)
            {
                var members = Enumerable.Range(0, n).Where(i => labels[i] == c).ToArray();
                priors[c] = (double)members.Length / n;
                
                means[c] = new double[dim];
                stds[c] = new double[dim];
                
                if (members.Length == 0) continue;
                
                for (int d = 0; d < dim; d++)
                {
                    means[c][d] = members.Average(i => data[i][d]);
                    double var = members.Average(i => Math.Pow(data[i][d] - means[c][d], 2));
                    stds[c][d] = Math.Sqrt(var + 1e-6);
                }
            }
            
            return new BayesianModel { ClassMeans = means, ClassStds = stds, Priors = priors };
        }
        
        public int BayesianClassify(double[] observation, BayesianModel model)
        {
            int numClasses = model.Priors.Length;
            var logPosteriors = new double[numClasses];
            
            for (int c = 0; c < numClasses; c++)
            {
                double logPost = Math.Log(model.Priors[c] + 1e-10);
                for (int d = 0; d < observation.Length; d++)
                {
                    double mean = model.ClassMeans[c][d];
                    double std = model.ClassStds[c][d];
                    double z = (observation[d] - mean) / std;
                    logPost += -0.5 * z * z - Math.Log(std + 1e-10);
                }
                logPosteriors[c] = logPost;
            }
            
            return ArgMax(logPosteriors);
        }
        
        private int ArgMax(double[] values)
        {
            int maxIdx = 0;
            for (int i = 1; i < values.Length; i++)
                if (values[i] > values[maxIdx]) maxIdx = i;
            return maxIdx;
        }
        
        // ============ 4. 状态映射 ============
        public enum CombatState
        {
            Patrol,     // 0
            Attack,     // 1
            Evade,      // 2
            Retreat     // 3
        }
        
        public CombatState StateFromClass(int classId)
        {
            return classId switch
            {
                0 => CombatState.Patrol,
                1 => CombatState.Attack,
                2 => CombatState.Evade,
                3 => CombatState.Retreat,
                _ => CombatState.Patrol
            };
        }
        
        // ============ 5. 决策 ============
        public string Decide(CombatState state)
        {
            return state switch
            {
                CombatState.Patrol => "搜索/巡逻",
                CombatState.Attack => "攻击机动",
                CombatState.Evade => "规避机动",
                CombatState.Retreat => "撤退",
                _ => "巡航"
            };
        }
        
        // ============ 完整推演 ============
        public void RunBayesianDemo()
        {
            Console.WriteLine("======== 贝叶斯状态决策链 ========");
            Console.WriteLine();
            
            // === 训练阶段 ===
            Console.WriteLine("-- 阶段1: 聚类初始化 --");
            
            // 训练数据（距离, 速度, 威胁）
            double[][] trainingData = {
                new[] {200.0, 400.0, 10.0},  // 巡逻
                new[] {180.0, 450.0, 15.0},  // 巡逻
                new[] {150.0, 500.0, 25.0},  // 攻击
                new[] {120.0, 550.0, 40.0},  // 攻击
                new[] {80.0, 600.0, 60.0},   // 规避
                new[] {60.0, 650.0, 75.0},   // 规避
                new[] {40.0, 700.0, 90.0},   // 撤退
                new[] {30.0, 650.0, 85.0},   // 撤退
            };
            
            var clusters = KMeans(trainingData, 4);
            Console.WriteLine("K-means聚类完成：");
            for (int i = 0; i < trainingData.Length; i++)
            {
                Console.WriteLine($"  样本{i}: ({trainingData[i][0]:F0}, {trainingData[i][1]:F0}, {trainingData[i][2]:F0}) → 类{clusters.Assignments[i]}");
            }
            Console.WriteLine();
            
            // === 训练贝叶斯 ===
            Console.WriteLine("-- 阶段2: 贝叶斯训练 --");
            var model = TrainBayesian(trainingData, clusters.Assignments, 4);
            
            Console.WriteLine("各类先验：");
            for (int c = 0; c < 4; c++)
                Console.WriteLine($"  类{c}: P={model.Priors[c]:F2} (均值: [{string.Join(", ", model.ClassMeans[c].Select(m => m.ToString("F0")))}])");
            Console.WriteLine();
            
            // === 推理阶段 ===
            Console.WriteLine("-- 阶段3: 推理决策 --");
            
            double[][] testObservations = {
                new[] {190.0, 420.0, 12.0},  // 应该=巡逻
                new[] {130.0, 530.0, 35.0},  // 应该=攻击
                new[] {70.0, 620.0, 65.0},   // 应该=规避
                new[] {35.0, 680.0, 88.0},   // 应该=撤退
                new[] {100.0, 560.0, 50.0},  // 模糊（攻击or规避）
            };
            
            foreach (var obs in testObservations)
            {
                int classId = BayesianClassify(obs, model);
                var state = StateFromClass(classId);
                string decision = Decide(state);
                
                Console.WriteLine($"观测({obs[0]:F0}, {obs[1]:F0}, {obs[2]:F0}) → 类{classId} → {state} → {decision}");
            }
            
            Console.WriteLine();
            Console.WriteLine("-- 对比: 传统阈值规则 --");
            Console.WriteLine("传统: if(威胁>70)撤退; elif(威胁>40)规避; elif(距离<150)攻击; else巡逻");
            Console.WriteLine("贝叶斯: 基于数据统计概率，自动学习类别边界");
            Console.WriteLine();
            Console.WriteLine("优势: 数据驱动+概率输出+可量化不确定性");
        }
    }
}