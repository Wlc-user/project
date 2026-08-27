using System;

namespace AeroCombat.Core.Electric
{
    /// <summary>
    /// 电池管理系统（BMS）
    /// </summary>
    public class BatteryManagementSystem
    {
        public int CellCount { get; set; } = 6;           // 6S锂电池
        public double FullVoltagePerCell { get; set; } = 4.2;    // V
        public double NominalVoltagePerCell { get; set; } = 3.7; // V
        public double CutoffVoltagePerCell { get; set; } = 3.3;  // V
        public double CapacityMah { get; set; } = 5000;    // mAh
        public double InternalResistance { get; set; } = 0.005;  // Ω per cell
        
        public double Voltage { get; private set; }
        public double SOC { get; private set; } = 1.0;     // State of Charge 0-1
        public double Current { get; private set; }         // A（正=放电）
        public double Temperature { get; private set; } = 25;
        
        public bool IsCutoff => Voltage < CellCount * CutoffVoltagePerCell;
        public bool IsOverheated => Temperature > 60;
        public double RemainingCapacityMah => SOC * CapacityMah;
        
        public void Initialize()
        {
            Voltage = CellCount * FullVoltagePerCell;
            SOC = 1.0;
            Temperature = 25;
        }
        
        /// <summary>
        /// 更新BMS状态
        /// </summary>
        /// <param name="loadCurrent">负载电流（A）</param>
        public void Update(double loadCurrent, double dt)
        {
            Current = loadCurrent;
            
            // 开路电压（随SOC变化）
            double ocvPerCell = 3.3 + SOC * 0.9;  // 3.3V(0%) → 4.2V(100%)
            
            // 内阻压降
            double voltageDrop = loadCurrent * InternalResistance * CellCount;
            Voltage = CellCount * ocvPerCell - voltageDrop;
            
            // SOC消耗（库伦计数）
            SOC -= loadCurrent * dt / (CapacityMah * 3.6);  // mAh → Coulomb
            SOC = Math.Clamp(SOC, 0, 1);
            
            // 温度（焦耳热）
            double heatPower = loadCurrent * loadCurrent * InternalResistance * CellCount;
            Temperature += heatPower * dt / (500 * CellCount);  // 热容量
            Temperature -= (Temperature - 25) * 0.005 * dt;      // 散热
            Temperature = Math.Max(25, Temperature);
        }
        
        public string GetStatus()
        {
            return $"BMS: {Voltage:F1}V ({Voltage/CellCount:F2}V/cell) | SOC: {SOC:P0} | {Temperature:F0}°C | {Current:F0}A";
        }
    }
    
    /// <summary>
    /// 电子调速器（ESC）
    /// </summary>
    public class ElectronicSpeedController
    {
        public double MaxCurrent { get; set; } = 200;      // A
        public double RampRate { get; set; } = 10;         // 响应速度（/秒）
        public double PWMFrequency { get; set; } = 24000;  // Hz
        
        public double TargetThrottle { get; set; }         // 输入 0-1
        public double ActualThrottle { get; private set; }  // 输出 0-1
        public double OutputCurrent { get; private set; }   // A
        
        /// <summary>
        /// ESC更新：把油门指令变成PWM输出
        /// </summary>
        public void Update(double dt, double batteryVoltage)
        {
            // 斜坡响应（不是瞬时！）
            ActualThrottle += (TargetThrottle - ActualThrottle) * RampRate * dt;
            ActualThrottle = Math.Clamp(ActualThrottle, 0, 1);
            
            // 电流 = 油门 × 最大电流
            OutputCurrent = ActualThrottle * MaxCurrent;
        }
        
        public string GetStatus()
        {
            return $"ESC: 目标{TargetThrottle:P0} → 实际{ActualThrottle:P0} | 电流{OutputCurrent:F0}A";
        }
    }
    
    /// <summary>
    /// 无刷电机
    /// </summary>
    public class BrushlessMotor
    {
        public double Kv { get; set; } = 200;              // RPM/V
        public double InternalResistance { get; set; } = 0.05;  // Ω
        public double NoLoadCurrent { get; set; } = 2;     // A
        public double MaxTemperature { get; set; } = 80;   // °C
        
        public double RPM { get; private set; }
        public double Temperature { get; private set; } = 25;
        public double Efficiency { get; private set; } = 0.85;
        
        /// <summary>
        /// 电机更新：电压+电流 → 转速
        /// </summary>
        public void Update(double dt, double voltage, double current)
        {
            // 反电动势
            double backEMF = RPM / Kv;
            
            // 有效电压
            double effectiveVoltage = voltage - backEMF - current * InternalResistance;
            
            // 转速变化
            RPM = effectiveVoltage * Kv;
            RPM = Math.Max(0, RPM);
            
            // 效率（负载相关）
            if (current > 0.1)
            {
                Efficiency = 1 - (NoLoadCurrent / current) - (current * InternalResistance / voltage);
                Efficiency = Math.Clamp(Efficiency, 0.3, 0.95);
            }
            
            // 温度
            double copperLoss = current * current * InternalResistance;
            Temperature += copperLoss * dt / 100;  // 热容量
            Temperature -= (Temperature - 25) * 0.01 * dt;
            Temperature = Math.Max(25, Temperature);
        }
        
        public string GetStatus()
        {
            return $"电机: {RPM:F0}RPM | 效率{Efficiency:P0} | {Temperature:F0}°C";
        }
    }
    
    /// <summary>
    /// 螺旋桨
    /// </summary>
    public class Propeller
    {
        public double Diameter { get; set; } = 0.5;    // m
        public double Pitch { get; set; } = 0.3;       // m
        public double Blades { get; set; } = 3;
        
        public double Thrust { get; private set; }     // N
        public double Torque { get; private set; }     // N·m
        public double Power { get; private set; }      // W
        
        /// <summary>
        /// 螺旋桨推力（简化模型）
        /// </summary>
        public void Update(double rpm, double airDensity)
        {
            // 螺旋桨推进力公式
            double n = rpm / 60.0;  // rev/s
            double D = Diameter;
            double Cp = 0.1;  // 功率系数
            
            Thrust = Cp * airDensity * n * n * D * D * D * D;
            Power = Cp * airDensity * n * n * n * D * D * D * D * D;
            Torque = Power / (rpm * 2 * Math.PI / 60);
        }
        
        public string GetStatus()
        {
            return $"螺旋桨: 推力{Thrust:F1}N | 功率{Power/1000:F2}kW";
        }
    }
    
    /// <summary>
    /// 完整电推进系统（BMS + ESC + 电机 + 螺旋桨）
    /// </summary>
    public class ElectricPropulsionSystem
    {
        public BatteryManagementSystem BMS { get; } = new BatteryManagementSystem();
        public ElectronicSpeedController ESC { get; } = new ElectronicSpeedController();
        public BrushlessMotor Motor { get; } = new BrushlessMotor();
        public Propeller Prop { get; } = new Propeller();
        
        public double TotalThrust => Prop.Thrust;
        
        public void Initialize()
        {
            BMS.Initialize();
        }
        
        /// <summary>
        /// 完整电控链更新
        /// </summary>
        public void Update(double dt, double airDensity)
        {
            // 1. ESC处理油门指令
            ESC.Update(dt, BMS.Voltage);
            
            // 2. BMS计算电池状态
            BMS.Update(ESC.OutputCurrent, dt);
            
            // 3. 欠压/过温保护
            if (BMS.IsCutoff || BMS.IsOverheated)
            {
                ESC.TargetThrottle = 0;
            }
            
            // 4. 电机响应
            Motor.Update(dt, BMS.Voltage, ESC.OutputCurrent);
            
            // 5. 螺旋桨产生推力
            Prop.Update(Motor.RPM, airDensity);
        }
        
        public string GetFullStatus()
        {
            return $"{BMS.GetStatus()}\n{ESC.GetStatus()}\n{Motor.GetStatus()}\n{Prop.GetStatus()}";
        }
    }
}
