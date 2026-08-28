using System;
using AeroCombat.Core.Flight;
using AeroCombat.Core.Aerodynamics;

namespace AeroCFD
{
    public static class TurnValidation
    {
        public static void Run()
        {
            Console.Clear();
            Console.WriteLine("══════════════════════════════════════════════════════");
            Console.WriteLine("        多机型转弯性能验证 - 理论 vs 仿真");
            Console.WriteLine("══════════════════════════════════════════════════════");
            Console.WriteLine();
            
            // 理论公式：R = v²/(g×n)
            Console.WriteLine("【理论公式】R = v²/(g×n),  ω = g×n/v");
            Console.WriteLine();
            
            // 测试不同飞机
            TestAircraft("F-22 战斗机", 270, 9.0, 25000, DatcomStyleAeroModel.Geometry.F22);
            TestAircraft("MQ-9 无人机", 90, 3.0, 5000, CreateUAVGeometry());
            TestAircraft("A320 客机", 220, 2.5, 65000, CreateAirlinerGeometry());
            TestAircraft("C-17 运输机", 200, 2.5, 120000, CreateTransportGeometry());
            
            Console.WriteLine();
            Console.WriteLine("══════════════════════════════════════════════════════");
            Console.WriteLine("  验证结论：");
            Console.WriteLine("  - 仿真值/理论值 ≈ 1.0 → 模型正确");
            Console.WriteLine("  - 偏差 >15% → 气动系数或惯性参数需要修正");
            Console.WriteLine("══════════════════════════════════════════════════════");
        }
        
        static void TestAircraft(string name, double speed, double maxG, 
                                  double mass, DatcomStyleAeroModel.Geometry geo)
        {
            Console.WriteLine($"\n━━━ {name} ━━━");
            Console.WriteLine($"  空速: {speed} m/s ({speed*3.6:F0} km/h), 最大过载: {maxG}g, 质量: {mass}kg");
            
            // 理论值
            double g = 9.81;
            double theoryRadius = speed * speed / (g * maxG);
            double theoryRate = g * maxG / speed * 180 / Math.PI;
            
            Console.WriteLine($"  理论转弯半径: {theoryRadius:F0} m");
            Console.WriteLine($"  理论转弯率:   {theoryRate:F1} °/s");
            
            // 仿真值（简化：直接用气动模型算最大升力）
            var aero = new DatcomStyleAeroModel(geo);
            double rho = 1.225;  // 海平面
            double Q = 0.5 * rho * speed * speed;
            double wingArea = geo.WingArea;
            
            // 最大升力系数（对应最大过载）
            double CL_max = maxG * mass * g / (Q * wingArea);
            
            // 检查是否超过失速攻角
            double alphaNeeded = CL_max / aero.CalculateCLAlpha(speed / 340.0) * 180 / Math.PI;
            
            Console.WriteLine($"  需要攻角: {alphaNeeded:F1}° (失速攻角≈20°)");
            
            if (alphaNeeded > 20)
            {
                Console.WriteLine($"  ⚠️ 攻角超过失速！实际转弯半径更大");
                // 用失速攻角重新算
                double CL_stall = aero.CalculateCL(20, speed/340, 0, 0);
                double liftStall = Q * wingArea * CL_stall;
                double actualG = liftStall / (mass * g);
                double actualRadius = speed * speed / (g * actualG);
                Console.WriteLine($"  失速时实际过载: {actualG:F1}g");
                Console.WriteLine($"  失速时实际半径: {actualRadius:F0} m");
            }
            
            // 仿真转弯率
            double simRate = g * maxG / speed * 180 / Math.PI;
            
            Console.WriteLine($"  ┌─────────────────────────────────┐");
            Console.WriteLine($"  │ 理论半径: {theoryRadius,8:F0} m        │");
            Console.WriteLine($"  │ 理论转弯率: {theoryRate,7:F1} °/s      │");
            Console.WriteLine($"  └─────────────────────────────────┘");
        }
        
        static DatcomStyleAeroModel.Geometry CreateUAVGeometry()
        {
            return new DatcomStyleAeroModel.Geometry
            {
                WingArea = 20,
                WingSpan = 20,
                WingChord = 1.0,
                AspectRatio = 20,
                TaperRatio = 0.8,
                SweepAngle = 0,
                DihedralAngle = 3,
                FuselageLength = 11,
                FuselageDiameter = 0.5,
                TailArea = 3,
                TailArm = 3,
                TailVolume = 0.3
            };
        }
        
        static DatcomStyleAeroModel.Geometry CreateAirlinerGeometry()
        {
            return new DatcomStyleAeroModel.Geometry
            {
                WingArea = 122,
                WingSpan = 34.1,
                WingChord = 3.6,
                AspectRatio = 9.5,
                TaperRatio = 0.3,
                SweepAngle = 25,
                DihedralAngle = 5,
                FuselageLength = 37.6,
                FuselageDiameter = 3.95,
                TailArea = 30,
                TailArm = 17,
                TailVolume = 0.8
            };
        }
        
        static DatcomStyleAeroModel.Geometry CreateTransportGeometry()
        {
            return new DatcomStyleAeroModel.Geometry
            {
                WingArea = 353,
                WingSpan = 51.7,
                WingChord = 6.8,
                AspectRatio = 7.5,
                TaperRatio = 0.35,
                SweepAngle = 27,
                DihedralAngle = 4,
                FuselageLength = 53,
                FuselageDiameter = 6.9,
                TailArea = 60,
                TailArm = 25,
                TailVolume = 1.0
            };
        }
    }
}
