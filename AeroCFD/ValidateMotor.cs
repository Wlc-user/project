using System;
using AeroCombat.Core.Electric;

namespace AeroCFD
{
    public static class ValidateMotor
    {
        public static void Run()
        {
            Console.Clear();
            Console.WriteLine("════ 电机-螺旋桨-破空验证 ════");
            Console.WriteLine();
            
            BreakAirAnalysis.Analyze(30, 1.225);
            
            Console.WriteLine();
            Console.WriteLine("════ 完整电推进链 ════");
            Console.WriteLine();
            
            var system = new CompleteElectricPropulsion();
            // BMS初始化在构造函数中自动完成
            
            // 模拟10秒推杆
            for (int i = 0; i <= 100; i++)
            {
                double stick = i / 100.0;
                system.Update(stick, 0.1, 30, 1.225);
                
                if (i % 10 == 0)
                {
                    Console.WriteLine($"t={i*0.1:F1}s 油门={stick:P0} | {system.Motor.RPM:F0}RPM | 推力={system.Propeller.DynamicThrust:F1}N | {system.BMS.Voltage:F1}V");
                }
            }
        }
    }
}

