using System;
using UnityEngine;

namespace Aero.DroneSim
{
    /// <summary>
    /// 破空升力计算 - 多旋翼 vs 垂直起降固定翼
    /// 定量对比：升力公式、能耗、续航
    /// </summary>
    public class LiftEnergyComparison
    {
        // ============================================
        // 多旋翼参数（DJI Mavic 3）
        // ============================================
        public float DroneMass = 0.895f;           // kg
        public float DronePropDiameter = 0.238f;   // m
        public float DroneMotorMaxThrust = 4.5f;   // N per motor
        public float DroneBatteryWh = 77f;          // Wh
        public float DroneMotorEfficiency = 0.75f;
        public float DronePropEfficiency = 0.65f;
        
        // ============================================
        // 垂直起降固定翼参数（典型VTOL）
        // ============================================
        public float VtolMass = 5.0f;              // kg（典型物流VTOL）
        public float VtolWingArea = 0.8f;          // m²
        public float VtolWingSpan = 2.5f;          // m
        public float VtolClMax = 1.5f;             // 最大升力系数
        public float VtolLiftDragRatio = 12f;      // 升阻比
        public float VtolBatteryWh = 500f;          // Wh
        public float VtolCruiseSpeed = 20f;         // m/s
        public float VtolPropEfficiency = 0.8f;    // 巡航螺旋桨效率
        
        // ============================================
        // 环境参数
        // ============================================
        public float AirDensity = 1.225f;  // kg/m³ at sea level
        
        /// <summary>
        /// 计算多旋翼悬停升力
        /// 使用动量理论（Momentum Theory）
        /// </summary>
        public float CalculateDroneHoverLift()
        {
            float weight = DroneMass * 9.81f;
            // 悬停时：推力 = 重力
            return weight;
        }
        
        /// <summary>
        /// 计算多旋翼悬停功率
        /// P = T × v_i（诱导速度）
        /// v_i = sqrt(T / (2 × ρ × A))
        /// </summary>
        public float CalculateDroneHoverPower()
        {
            float thrust = CalculateDroneHoverLift();
            float totalDiscArea = 4f * Mathf.PI * DronePropDiameter * DronePropDiameter / 4f;
            float inducedVelocity = Mathf.Sqrt(thrust / (2f * AirDensity * totalDiscArea));
            float idealPower = thrust * inducedVelocity;
            return idealPower / (DroneMotorEfficiency * DronePropEfficiency);
        }
        
        /// <summary>
        /// 计算多旋翼续航
        /// </summary>
        public float CalculateDroneEndurance()
        {
            float power = CalculateDroneHoverPower();
            return DroneBatteryWh / power * 60f;  // minutes
        }
        
        /// <summary>
        /// 计算固定翼巡航升力
        /// L = ½ × ρ × V² × S × Cl
        /// </summary>
        public float CalculateVtolLift(float speed)
        {
            return 0.5f * AirDensity * speed * speed * VtolWingArea * VtolClMax * 0.5f;
        }
        
        /// <summary>
        /// 计算固定翼最小平飞速度（失速速度）
        /// V_stall = sqrt(2W / (ρ × S × Cl_max))
        /// </summary>
        public float CalculateVtolStallSpeed()
        {
            float weight = VtolMass * 9.81f;
            return Mathf.Sqrt(2f * weight / (AirDensity * VtolWingArea * VtolClMax));
        }
        
        /// <summary>
        /// 计算固定翼巡航功率
        /// P = D × V = (W / L/D) × V
        /// </summary>
        public float CalculateVtolCruisePower(float speed)
        {
            float weight = VtolMass * 9.81f;
            float drag = weight / VtolLiftDragRatio;
            return drag * speed / VtolPropEfficiency;
        }
        
        /// <summary>
        /// 计算固定翼续航
        /// </summary>
        public float CalculateVtolEndurance()
        {
            float power = CalculateVtolCruisePower(VtolCruiseSpeed);
            return VtolBatteryWh / power * 60f;  // minutes
        }
        
        /// <summary>
        /// 计算固定翼飞行距离
        /// </summary>
        public float CalculateVtolRange()
        {
            float enduranceHours = CalculateVtolEndurance() / 60f;
            return VtolCruiseSpeed * enduranceHours * 3600f / 1000f;  // km
        }
        
        /// <summary>
        /// 对比燃油动力
        /// 燃油能量密度：汽油 ~12,000 Wh/kg
        /// 锂电池能量密度：~250 Wh/kg
        /// </summary>
        public void CompareWithFuel()
        {
            float gasEnergyDensity = 12000f;   // Wh/kg
            float liionEnergyDensity = 250f;   // Wh/kg
            float gasEfficiency = 0.3f;         // 内燃机效率
            float electricEfficiency = 0.8f;    // 电机效率
            
            float gasUsefulEnergy = gasEnergyDensity * gasEfficiency;    // 3600 Wh/kg
            float electricUsefulEnergy = liionEnergyDensity * electricEfficiency;  // 200 Wh/kg
            
            Console.WriteLine("  Energy Density Comparison:");
            Console.WriteLine("    Gasoline (useful): " + gasUsefulEnergy + " Wh/kg");
            Console.WriteLine("    Li-ion (useful):   " + electricUsefulEnergy + " Wh/kg");
            Console.WriteLine("    Ratio: gasoline is " + (gasUsefulEnergy / electricUsefulEnergy).ToString("F1") + "x more energy dense");
            Console.WriteLine();
        }
        
        /// <summary>
        /// 打印完整对比表
        /// </summary>
        public void PrintFullComparison()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Lift and Energy Comparison: Multirotor vs VTOL Fixed Wing");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            // 多旋翼
            float droneHoverLift = CalculateDroneHoverLift();
            float droneHoverPower = CalculateDroneHoverPower();
            float droneEndurance = CalculateDroneEndurance();
            
            Console.WriteLine("--- Multirotor (DJI Mavic 3) ---");
            Console.WriteLine("  Hover Lift (Thrust): " + droneHoverLift.ToString("F1") + " N");
            Console.WriteLine("  Hover Power:         " + droneHoverPower.ToString("F1") + " W");
            Console.WriteLine("  Endurance:           " + droneEndurance.ToString("F1") + " min");
            Console.WriteLine();
            
            // 固定翼
            float stallSpeed = CalculateVtolStallSpeed();
            float cruiseLift = CalculateVtolLift(VtolCruiseSpeed);
            float cruisePower = CalculateVtolCruisePower(VtolCruiseSpeed);
            float vtolEndurance = CalculateVtolEndurance();
            float vtolRange = CalculateVtolRange();
            
            Console.WriteLine("--- VTOL Fixed Wing ---");
            Console.WriteLine("  Stall Speed:         " + stallSpeed.ToString("F1") + " m/s");
            Console.WriteLine("  Cruise Speed:        " + VtolCruiseSpeed + " m/s");
            Console.WriteLine("  Cruise Lift:         " + cruiseLift.ToString("F1") + " N");
            Console.WriteLine("  Cruise Power:        " + cruisePower.ToString("F1") + " W");
            Console.WriteLine("  Endurance:           " + vtolEndurance.ToString("F1") + " min");
            Console.WriteLine("  Range:               " + vtolRange.ToString("F1") + " km");
            Console.WriteLine();
            
            // 对比
            Console.WriteLine("--- Efficiency Comparison ---");
            Console.WriteLine("  Lift/Weight - Drone: " + (droneHoverLift / (DroneMass * 9.81f)).ToString("F2"));
            Console.WriteLine("  Lift/Weight - VTOL:  " + (cruiseLift / (VtolMass * 9.81f)).ToString("F2"));
            Console.WriteLine("  Power/Weight - Drone: " + (droneHoverPower / DroneMass).ToString("F1") + " W/kg");
            Console.WriteLine("  Power/Weight - VTOL:  " + (cruisePower / VtolMass).ToString("F1") + " W/kg");
            Console.WriteLine("  Endurance ratio (VTOL/Drone): " + (vtolEndurance / droneEndurance).ToString("F1") + "x");
            Console.WriteLine();
            
            CompareWithFuel();
            
            Console.WriteLine("==============================================================");
        }
        
        /// <summary>
        /// 打印不同速度下的升力和功率
        /// </summary>
        public void PrintSpeedSweep()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  VTOL Fixed Wing: Speed Sweep");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            Console.WriteLine("Speed(m/s)  Lift(N)    Power(W)   L/D Ratio");
            Console.WriteLine("----------  --------   --------   ---------");
            
            for (float speed = 5f; speed <= 40f; speed += 5f)
            {
                float lift = CalculateVtolLift(speed);
                float power = CalculateVtolCruisePower(speed);
                float ldRatio = lift / (power / speed);
                Console.WriteLine(
                    speed.ToString("F0").PadLeft(8) + "  " +
                    lift.ToString("F1").PadLeft(7) + "  " +
                    power.ToString("F1").PadLeft(7) + "  " +
                    ldRatio.ToString("F1").PadLeft(8));
            }
            Console.WriteLine();
        }
        
        /// <summary>
        /// 打印不同高度下的升力变化
        /// </summary>
        public void PrintAltitudeSweep()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Lift vs Altitude (density effect)");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            Console.WriteLine("Altitude(m)  Density(kg/m3)  DronePower(W)  VTOLPower(W)");
            Console.WriteLine("-----------  --------------  -------------  ------------");
            
            float[] altitudes = { 0f, 100f, 500f, 1000f, 2000f, 3000f, 5000f };
            float savedDensity = AirDensity;
            
            foreach (float alt in altitudes)
            {
                // Update density
                float temp = 288.15f - 0.0065f * Mathf.Max(alt, 0f);
                float pressure = 101325f * Mathf.Pow(temp / 288.15f, 5.256f);
                AirDensity = pressure / (287.05f * temp);
                
                float dronePower = CalculateDroneHoverPower();
                float vtolPower = CalculateVtolCruisePower(VtolCruiseSpeed);
                
                Console.WriteLine(
                    alt.ToString("F0").PadLeft(9) + "  " +
                    AirDensity.ToString("F3").PadLeft(11) + "  " +
                    dronePower.ToString("F1").PadLeft(10) + "  " +
                    vtolPower.ToString("F1").PadLeft(10));
            }
            
            AirDensity = savedDensity;
            Console.WriteLine();
        }
    }
}