using System;
using System.Collections.Generic;

namespace AeroCombat.Core.Lifecycle
{
    /// <summary>
    /// 转弯疲劳分析（独立实现，不依赖Materials）
    /// </summary>
    public class TurnFatigueIntegration
    {
        private double _aircraftMass = 25000;
        
        public TurnFatigueIntegration() { }
        
        public TurnFatigueIntegration(double mass)
        {
            _aircraftMass = mass;
        }
        
        public double CalculateWingStress(double gLoad)
        {
            double lift = _aircraftMass * gLoad * 9.81;
            double wingSpan = 13.56;
            double bendingMoment = lift * wingSpan / 4;
            double sectionModulus = 5.75 * 0.3 * 0.3 / 6;
            return bendingMoment / sectionModulus;
        }
        
        public double FatigueLife(double stressAmplitude)
        {
            double fatigueLimit = 159e6;
            if (stressAmplitude <= fatigueLimit) return double.PositiveInfinity;
            
            double sigmaF = 900e6;
            double b = -0.11;
            return 0.5 * Math.Pow(stressAmplitude / sigmaF, 1.0 / b);
        }
        
        public double CalculateTurnDamage(double gLoad)
        {
            double stress = CalculateWingStress(gLoad);
            double N = FatigueLife(stress / 2);
            if (double.IsInfinity(N)) return 0;
            return 1.0 / N;
        }
        
        public void PrintReport()
        {
            Console.WriteLine("════════ 空战机动疲劳分析 ════════");
            Console.WriteLine();
            Console.WriteLine($"{"机动",-12} {"过载g",-8} {"应力MPa",-10} {"损伤",-12} {"累计"}");
            Console.WriteLine(new string('-', 55));
            
            var maneuvers = new (string name, double g)[]
            {
                ("起飞", 1.2), ("爬升", 2.0), ("巡航", 1.0),
                ("中转弯", 4.0), ("强转弯", 6.0), ("极限转弯", 8.0),
                ("规避", 7.5), ("极限转弯", 9.0), ("脱离", 5.0),
                ("返航", 1.5), ("降落", 1.3)
            };
            
            double total = 0;
            foreach (var (name, g) in maneuvers)
            {
                double stress = CalculateWingStress(g) / 1e6;
                double damage = CalculateTurnDamage(g);
                total += damage;
                Console.WriteLine($"{name,-12} {g,-8:F1} {stress,-10:F1} {damage:E2}     {total:E2}");
            }
            
            Console.WriteLine();
            Console.WriteLine($"总损伤: {total:E2} ({total*100:F4}%)");
            if (total > 0)
                Console.WriteLine($"预计可飞行: {1.0/total:N0} 次任务");
            else
                Console.WriteLine("寿命: 无限");
        }
    }
}
