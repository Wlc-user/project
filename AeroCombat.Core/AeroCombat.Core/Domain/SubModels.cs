using System;

namespace AeroCombat.Core.Domain
{
    /// <summary>
    /// 气动模型（领域实体）
    /// </summary>
    public class AerodynamicModel
    {
        public double LiftCoefficient { get; set; }
        public double DragCoefficient { get; set; }
        public double MomentCoefficient { get; set; }
        public double ReferenceArea { get; set; }
        public double AspectRatio { get; set; }
        
        public double CalculateLift(double alphaDeg, double mach, double airDensity, double velocity)
        {
            double alphaRad = alphaDeg * Math.PI / 180;
            double CL = 2 * Math.PI * alphaRad * (1 + 0.2 * mach);
            double Q = 0.5 * airDensity * velocity * velocity;
            return Q * ReferenceArea * CL;
        }
        
        public double CalculateDrag(double alphaDeg, double mach, double CL)
        {
            double CD0 = 0.015;
            double CDi = CL * CL / (Math.PI * AspectRatio * 0.8);
            double CDw = mach > 0.8 ? (mach - 0.8) * 0.1 : 0;
            return CD0 + CDi + CDw;
        }
    }
    
    /// <summary>
    /// 动力模型（领域实体）
    /// </summary>
    public class PropulsionModel
    {
        public double MaxThrust { get; set; }       // N
        public double SpecificFuelConsumption { get; set; }  // kg/(N·s)
        public double ThrottleSetting { get; set; }  // 0-1
        
        public double CalculateThrust(double altitude, double velocity)
        {
            double rho = 1.225 * Math.Exp(-altitude / 8500);
            double thrust = MaxThrust * ThrottleSetting * (rho / 1.225);
            // 冲压效应
            thrust *= (1 + 0.3 * velocity / 340);
            return thrust;
        }
        
        public double CalculateFuelFlow(double thrust)
        {
            return thrust * SpecificFuelConsumption;
        }
    }
    
    /// <summary>
    /// 结构模型（领域实体）
    /// </summary>
    public class StructuralModel
    {
        public double EmptyWeight { get; set; }      // kg
        public double MaxLoadFactor { get; set; }    // g
        public double MaxDynamicPressure { get; set; }  // Pa
        public double FatigueDamage { get; set; }    // 0-1
        
        public bool IsOverstressed(double loadFactor, double dynamicPressure)
        {
            if (loadFactor > MaxLoadFactor) return true;
            if (dynamicPressure > MaxDynamicPressure) return true;
            return false;
        }
        
        public void AccumulateFatigue(double stressAmplitude, double cycles)
        {
            // Miner累积损伤
            double fatigueLimit = 159e6;
            if (stressAmplitude > fatigueLimit)
            {
                double Nf = 0.5 * Math.Pow(stressAmplitude / 900e6, -1.0 / 0.11);
                FatigueDamage += cycles / Nf;
            }
        }
        
        public bool IsStructurallyFailed => FatigueDamage >= 1.0;
    }
    
    /// <summary>
    /// 传感器模型（领域实体）
    /// </summary>
    public class SensorModel
    {
        public double RadarRange { get; set; }       // m
        public double RadarFOV { get; set; }         // 度
        public double IRRange { get; set; }          // m
        public double DetectionProbability { get; set; }
        
        public bool DetectTarget(double distance, double rcs)
        {
            double maxRange = RadarRange * Math.Pow(rcs, 0.25);
            return distance < maxRange;
        }
    }
    
    /// <summary>
    /// 武器模型（领域实体）
    /// </summary>
    public class WeaponModel
    {
        public string WeaponType { get; set; }
        public int AmmoCount { get; set; }
        public double Damage { get; set; }
        public double Range { get; set; }
        public double ReloadTime { get; set; }
        
        public bool CanFire(double distance)
        {
            return AmmoCount > 0 && distance < Range;
        }
        
        public void Fire(double distance)
        {
            if (CanFire(distance))
            {
                AmmoCount--;
            }
        }
    }
}
