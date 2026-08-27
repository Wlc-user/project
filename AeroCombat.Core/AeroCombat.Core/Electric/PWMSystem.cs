using System;

namespace AeroCombat.Core.Electric
{
    /// <summary>
    /// PWM信号定义（遥控器/飞控输出）
    /// </summary>
    public class PWMSignal
    {
        // 标准RC PWM
        public const double PWM_MIN_US = 1000;   // 最小脉宽（油门0%）
        public const double PWM_MAX_US = 2000;   // 最大脉宽（油门100%）
        public const double PWM_CENTER_US = 1500; // 中立（油门50%）
        public const double PWM_FREQUENCY = 50;   // 50Hz（标准RC）
        
        /// <summary>
        /// 油门百分比 → PWM脉宽（μs）
        /// </summary>
        public static double ThrottleToPWM(double throttle01)
        {
            throttle01 = Math.Clamp(throttle01, 0, 1);
            return PWM_MIN_US + throttle01 * (PWM_MAX_US - PWM_MIN_US);
        }
        
        /// <summary>
        /// PWM脉宽 → 油门百分比
        /// </summary>
        public static double PWMToThrottle(double pwmUs)
        {
            return (pwmUs - PWM_MIN_US) / (PWM_MAX_US - PWM_MIN_US);
        }
    }
    
    /// <summary>
    /// ESC（电子调速器）- PWM解码 + 电机PWM输出
    /// </summary>
    public class ESC_PWM
    {
        // 输入：RC PWM信号（1000-2000μs @ 50Hz）
        public double InputPWM { get; set; } = 1000;  // μs
        public double PWMInputFrequency { get; set; } = 50;  // Hz
        
        // 输出：电机PWM（0-100%占空比 @ 高频）
        public double MotorPWMDutyCycle { get; private set; }  // 0-1
        public double MotorPWMFrequency { get; set; } = 24000;  // 24kHz（无刷电机）
        
        // ESC参数
        public double RampRate { get; set; } = 500;  // μs/秒（PWM变化速率）
        public double DeadZone { get; set; } = 10;   // μs（死区）
        
        private double _currentPWM = 1000;  // 实际输出PWM
        
        /// <summary>
        /// ESC更新：解码RC PWM → 输出电机PWM
        /// </summary>
        public void Update(double dt)
        {
            // 死区过滤
            double targetPWM = InputPWM;
            if (Math.Abs(targetPWM - _currentPWM) < DeadZone)
            {
                targetPWM = _currentPWM;  // 死区内不响应
            }
            
            // 斜坡限制（PWM变化速度有限）
            double maxChange = RampRate * dt;
            _currentPWM += Math.Clamp(targetPWM - _currentPWM, -maxChange, maxChange);
            _currentPWM = Math.Clamp(_currentPWM, PWMSignal.PWM_MIN_US, PWMSignal.PWM_MAX_US);
            
            // PWM → 占空比
            MotorPWMDutyCycle = PWMSignal.PWMToThrottle(_currentPWM);
        }
        
        public string GetStatus()
        {
            return $"ESC-PWM: 输入{InputPWM:F0}μs → 输出{_currentPWM:F0}μs | 占空比{MotorPWMDutyCycle:P0}";
        }
    }
    
    /// <summary>
    /// 无刷电机 - PWM驱动
    /// </summary>
    public class BrushlessMotor_PWM
    {
        public double Kv { get; set; } = 200;            // RPM/V
        public double RotorInertia { get; set; } = 0.01; // kg·m²
        public double MaxRPM { get; set; } = 50000;
        public double InternalResistance { get; set; } = 0.05;
        
        public double RPM { get; private set; }
        public double Current { get; private set; }
        public double Voltage { get; set; } = 22.2;
        
        /// <summary>
        /// 电机更新：PWM占空比 + 电压 → RPM（含惯量）
        /// </summary>
        public void Update(double dt, double pwmDutyCycle, double batteryVoltage)
        {
            Voltage = batteryVoltage;
            
            // 有效电压 = 占空比 × 电池电压
            double effectiveVoltage = pwmDutyCycle * batteryVoltage;
            
            // 目标转速（考虑反电动势和电阻）
            double backEMF = RPM / Kv;
            double current = (effectiveVoltage - backEMF) / InternalResistance;
            Current = Math.Max(0, current);
            
            // 转矩
            double torque = Current / Kv;  // 简化：T = I/Kv
            double targetRPM = effectiveVoltage * Kv;
            targetRPM = Math.Clamp(targetRPM, 0, MaxRPM);
            
            // 转子惯量：转速不能突变
            double rpmChangeRate = 3000;  // RPM/秒
            double rpmDiff = targetRPM - RPM;
            RPM += Math.Clamp(rpmDiff, -rpmChangeRate * dt, rpmChangeRate * dt);
            RPM = Math.Max(0, RPM);
        }
        
        public string GetStatus()
        {
            return $"电机: {RPM:F0}RPM | {Current:F0}A | {Voltage:F1}V";
        }
    }
    
    /// <summary>
    /// 完整PWM电控链
    /// 摇杆→PWM→ESC→电机PWM→转速→推力
    /// </summary>
    public class PWMElectricSystem
    {
        public PWMSignal Signal { get; } = new PWMSignal();
        public ESC_PWM ESC { get; } = new ESC_PWM();
        public BrushlessMotor_PWM Motor { get; } = new BrushlessMotor_PWM();
        public BatteryManagementSystem BMS { get; } = new BatteryManagementSystem();
        public Propeller Prop { get; } = new Propeller();
        
        public double TotalThrust => Prop.Thrust;
        
        public void Initialize()
        {
            BMS.Initialize();
        }
        
        /// <summary>
        /// 摇杆输入 → PWM → ESC → 电机 → 螺旋桨 → 推力
        /// </summary>
        public void Update(double stickInput, double dt, double airDensity)
        {
            // 1. 摇杆 → PWM信号
            ESC.InputPWM = PWMSignal.ThrottleToPWM(stickInput);
            
            // 2. ESC解码
            ESC.Update(dt);
            
            // 3. BMS供电
            BMS.Update(Motor.Current, dt);
            
            // 4. 电机响应（PWM占空比 → RPM）
            Motor.Update(dt, ESC.MotorPWMDutyCycle, BMS.Voltage);
            
            // 5. 螺旋桨推力
            Prop.Update(Motor.RPM, airDensity);
        }
        
        public string GetFullStatus()
        {
            return $"{ESC.GetStatus()}\n{Motor.GetStatus()}\n{BMS.GetStatus()}\n{Prop.GetStatus()}";
        }
    }
}
