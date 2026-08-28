using System;
using UnityEngine;

namespace DroneSim.Scenarios
{
    /// <summary>
    /// 分析不同条件下最少无人机数量的变化
    /// </summary>
    public class ConditionAnalysis : DroneSim.Framework.Service.IScenario
    {
        public void Run()
        {
            Console.WriteLine("══════════════════════════════════════════════");
            Console.WriteLine("  两架无人机覆盖的条件分析");
            Console.WriteLine("══════════════════════════════════════════════");
            Console.WriteLine();
            
            float R = 1000f;  // 区域半径
            
            // 条件1：覆盖半径 vs 最少无人机数
            Console.WriteLine("【条件1：覆盖半径影响】");
            Console.WriteLine("  r/R      覆盖半径   最少无人机(理论)  2架可行?");
            Console.WriteLine("  ------   --------   ----------------  --------");
            
            float[] ratios = { 0.3f, 0.5f, 0.6f, 0.707f, 0.8f, 1.0f };
            foreach (float ratio in ratios)
            {
                float r = ratio * R;
                int minDrones = Math.Max(1, (int)Math.Ceiling((R * R) / (r * r)));
                bool twoFeasible = r >= R / Mathf.Sqrt(2f);
                Console.WriteLine("  " + ratio.ToString("F2") + "     " + 
                    r.ToString("F0").PadLeft(6) + "m   " + 
                    minDrones.ToString().PadLeft(12) + "  " + 
                    (twoFeasible ? "✓ YES" : "✗ NO"));
            }
            Console.WriteLine();
            
            // 条件2：用户分布影响
            Console.WriteLine("【条件2：用户分布影响】");
            Console.WriteLine("  均匀圆形分布 → 最优解是对称放置");
            Console.WriteLine("  高斯聚集分布 → 最优解偏向用户密集区");
            Console.WriteLine("  随机分布     → 需要搜索算法");
            Console.WriteLine();
            
            // 条件3：信道影响
            Console.WriteLine("【条件3：信道条件影响】");
            Console.WriteLine("  自由空间模型  → 覆盖圆形");
            Console.WriteLine("  有阴影衰落    → 覆盖收缩约20-30%");
            Console.WriteLine("  有干扰        → 覆盖进一步收缩");
            Console.WriteLine("  有遮挡(城市)  → 覆盖不再是圆形！");
            Console.WriteLine();
            
            // 条件4：高度影响
            Console.WriteLine("【条件4：飞行高度影响】");
            Console.WriteLine("  Height(m)  覆盖半径(m)   2架可行?");
            Console.WriteLine("  ---------  ------------   --------");
            
            float txPower = 26f, sensitivity = -95f, freqMHz = 2400f;
            float maxPathLoss = txPower - sensitivity;
            
            foreach (float h in new float[] { 50f, 100f, 200f, 500f, 1000f })
            {
                float logTerm = (maxPathLoss - 20f * Mathf.Log10(freqMHz) - 32.44f) / 20f;
                float dMaxKm = Mathf.Pow(10f, logTerm);
                float dMaxM = dMaxKm * 1000f;
                float r = Mathf.Sqrt(Mathf.Max(dMaxM * dMaxM - h * h, 0f));
                bool feasible = r >= R / Mathf.Sqrt(2f);
                
                Console.WriteLine("  " + h.ToString("F0").PadLeft(6) + "  " + 
                    r.ToString("F0").PadLeft(9) + "m   " + 
                    (feasible ? "✓ YES" : "✗ NO"));
            }
            Console.WriteLine();
            
            // 总结
            Console.WriteLine("【总结：建模成立的完整条件】");
            Console.WriteLine();
            Console.WriteLine("  1. 几何条件：");
            Console.WriteLine("     覆盖半径 r ≥ R/√2（否则2架不够）");
            Console.WriteLine();
            Console.WriteLine("  2. 信道条件：");
            Console.WriteLine("     自由空间传播，无遮挡/衰落/干扰");
            Console.WriteLine();
            Console.WriteLine("  3. 用户条件：");
            Console.WriteLine("     用户均匀分布在圆形区域内");
            Console.WriteLine();
            Console.WriteLine("  4. 部署条件：");
            Console.WriteLine("     无人机可以精确放置在任何位置");
            Console.WriteLine();
            Console.WriteLine("  违反任何条件 → 答案从2架变为N架！");
            Console.WriteLine();
            Console.WriteLine("══════════════════════════════════════════════");
        }
    }
}