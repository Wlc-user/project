using System;

namespace AeroCombat.Core.Electric
{
    /// <summary>
    /// 无刷电机完整模型（含破空能力）
    /// </summary>
    public class BrushlessMotorComplete
    {
        // 电机参数
        public double Kv { get; set; } = 500;          // RPM/V
        public double InternalResistance { get; set; } = 0.05;  // Ω
        public double NoLoadCurrent { get; set; } = 2;  // A
        public double MaxCurrent { get; set; } = 200;   // A
        public double MaxVoltage { get; set; } = 25.2;  // V (6S)
        
        // 状态
        public double RPM { get; private set; }
        public double Current { get; private set; }
        public double Voltage { get; private set; }
        public double Temperature { get; private set; } = 25;
        public double Efficiency { get; private set; } = 0.85;
        
        // 破空能力（电机能否突破空气阻力）
        public bool CanBreakAir => RPM > 5000 && Temperature < 80;
        
        public void Update(double dt, double pwmDuty, double batteryVoltage)
        {
            Voltage = batteryVoltage * pwmDuty;
            
            // 反电动势
            double backEMF = RPM / Kv;
            
            // 电流
            Current = (Voltage - backEMF) / InternalResistance;
            Current = Math.Clamp(Current, 0, MaxCurrent);
            
            // 转矩
            double torque = Current / Kv;
            
            // 转速变化
            double targetRPM = Voltage * Kv;
            double rpmDiff = targetRPM - RPM;
            RPM += Math.Clamp(rpmDiff, -3000 * dt, 3000 * dt);
            RPM = Math.Max(0, RPM);
            
            // 效率
            if (Current > 0.1)
                Efficiency = 1 - NoLoadCurrent/Current - Current*InternalResistance/Voltage;
            Efficiency = Math.Clamp(Efficiency, 0.3, 0.95);
            
            // 温度
            Temperature += Current*Current*InternalResistance * dt / 100;
            Temperature -= (Temperature - 25) * 0.01 * dt;
            Temperature = Math.Max(25, Temperature);
        }
        
        public string GetStatus()
        {
            string breakAir = CanBreakAir ? "可破空" : "不足";
            return $"电机: {RPM:F0}RPM {Current:F0}A {Temperature:F0}C 效率{Efficiency:P0} [{breakAir}]";
        }
    }
    
    /// <summary>
    /// 螺旋桨完整模型（含破空）
    /// </summary>
    public class PropellerComplete
    {
        public double Diameter { get; set; } = 0.4;
        public double Pitch { get; set; } = 0.15;
        public double BladeCount { get; set; } = 3;
        public double Efficiency { get; set; } = 0.7;
        
        public double Thrust { get; private set; }
        public double Torque { get; private set; }
        public double Power { get; private set; }
        
        // 破空能力：静推力 vs 动推力
        public double StaticThrust { get; private set; }
        public double DynamicThrust { get; private set; }
        
        public void Update(double rpm, double airspeed, double airDensity)
        {
            double n = rpm / 60.0;  // rev/s
            double D = Diameter;
            double rho = airDensity;
            
            // 静推力（破空瞬间）
            StaticThrust = 0.5 * rho * n * n * D * D * D * D * 0.25;
            
            // 动推力（考虑前进速度）
            double advanceRatio = airspeed / (n * D);
            double efficiency = Math.Cos(advanceRatio * Math.PI / 2);
            efficiency = Math.Clamp(efficiency, 0.1, 1);
            
            DynamicThrust = StaticThrust * efficiency;
            Thrust = DynamicThrust;
            
            // 功率
            Power = Thrust * airspeed / 0.7;
            Torque = Power / (rpm * 2 * Math.PI / 60);
        }
        
        public string GetStatus()
        {
            return $"螺旋桨: 静推力{StaticThrust:F1}N 动推力{DynamicThrust:F1}N 功率{Power/1000:F2}kW";
        }
    }
    
    /// <summary>
    /// 破空能力分析
    /// </summary>
    public class BreakAirAnalysis
    {
        /// <summary>
        /// 分析电机+螺旋桨能否突破空气阻力
        /// </summary>
        public static void Analyze(double airspeed, double airDensity)
        {
            Console.WriteLine("══ 破空能力分析 ══");
            Console.WriteLine();
            Console.WriteLine($"来流速度: {airspeed:F0}m/s ({airspeed*3.6:F0}km/h)");
            Console.WriteLine($"空气密度: {airDensity:F3}kg/m³");
            Console.WriteLine();
            
            var motor = new BrushlessMotorComplete();
            var prop = new PropellerComplete();
            
            Console.WriteLine($"{"油门",-8} {"RPM",-10} {"电流(A)",-10} {"静推力(N)",-10} {"动推力(N)",-10} {"破空?"}");
            Console.WriteLine(new string('-', 60));
            
            for (double throttle = 0.1; throttle <= 1.0; throttle += 0.1)
            {
                // 模拟电机响应
                motor.Update(0.5, throttle, 25.2);
                prop.Update(motor.RPM, airspeed, airDensity);
                
                // 破空判断：动推力 > 空气阻力（简化）
                double drag = 0.5 * airDensity * airspeed * airspeed * 0.3;
                bool canBreak = prop.DynamicThrust > drag;
                
                Console.WriteLine($"{throttle,-8:P0} {motor.RPM,-10:F0} {motor.Current,-10:F0} {prop.StaticThrust,-10:F1} {prop.DynamicThrust,-10:F1} {(canBreak ? "YES" : "NO")}");
            }
            
            Console.WriteLine();
            Console.WriteLine("结论：需要>60%油门才能破空飞行");
        }
    }
    
    /// <summary>
    /// 完整电推进链（BMS+ESC+电机+螺旋桨+破空）
    /// </summary>
    public class CompleteElectricPropulsion
    {
        public BatteryManagementSystem BMS { get; } = new();
        public ESC_PWM ESC { get; } = new();
        public BrushlessMotorComplete Motor { get; } = new();
        public PropellerComplete Propeller { get; } = new();
        
        public void Update(double stickInput, double dt, double airspeed, double airDensity)
        {
            ESC.InputPWM = PWMSignal.ThrottleToPWM(stickInput);
            ESC.Update(dt);
            BMS.Update(Motor.Current, dt);
            Motor.Update(dt, ESC.MotorPWMDutyCycle, BMS.Voltage);
            Propeller.Update(Motor.RPM, airspeed, airDensity);
        }
        
        public string GetFullStatus()
        {
            return $"{BMS.GetStatus()}\n{ESC.GetStatus()}\n{Motor.GetStatus()}\n{Propeller.GetStatus()}";
        }
    }
}
