using System;
using System.Collections.Generic;

namespace AeroCombat.Core.Entities
{
    // ============ 材料物理特性 ============
    public enum MaterialType
    {
        Aluminum7075,    // 铝合金
        Titanium6Al4V,   // 钛合金
        CarbonComposite, // 碳纤维复合材料
        Steel            // 钢
    }
    
    public class MaterialProperties
    {
        public MaterialType Type { get; set; }
        public double Density { get; set; }          // kg/m³
        public double YoungsModulus { get; set; }    // Pa
        public double YieldStrength { get; set; }    // Pa
        public double ThermalConductivity { get; set; } // W/(m·K)
        public double MeltingPoint { get; set; }     // K
        
        public static MaterialProperties Get(MaterialType type) => type switch
        {
            MaterialType.Aluminum7075 => new MaterialProperties
            {
                Type = type, Density = 2810, YoungsModulus = 71.7e9,
                YieldStrength = 503e6, ThermalConductivity = 130, MeltingPoint = 750
            },
            MaterialType.Titanium6Al4V => new MaterialProperties
            {
                Type = type, Density = 4430, YoungsModulus = 113.8e9,
                YieldStrength = 880e6, ThermalConductivity = 6.7, MeltingPoint = 1900
            },
            MaterialType.CarbonComposite => new MaterialProperties
            {
                Type = type, Density = 1600, YoungsModulus = 70e9,
                YieldStrength = 600e6, ThermalConductivity = 5, MeltingPoint = 500
            },
            _ => new MaterialProperties
            {
                Type = type, Density = 7850, YoungsModulus = 200e9,
                YieldStrength = 500e6, ThermalConductivity = 50, MeltingPoint = 1700
            }
        };
    }
    
    // ============ 机体结构 ============
    public class Fuselage
    {
        public double Length { get; set; }           // m
        public double Diameter { get; set; }         // m
        public double CrossSectionArea { get; set; } // m²
        public double WettedArea { get; set; }       // m²
        public double FinenessRatio { get; set; }    // 长细比
        public MaterialType SkinMaterial { get; set; }
        public double SkinThickness { get; set; }    // m
        
        public double EstimateMass()
        {
            // 简化质量估算：表面积×厚度×密度
            var mat = MaterialProperties.Get(SkinMaterial);
            double surfaceArea = Math.PI * Diameter * Length;
            return surfaceArea * SkinThickness * mat.Density;
        }
    }
    
    // ============ 机翼 ============
    public class Wing
    {
        public double Area { get; set; }             // m²
        public double Span { get; set; }             // m
        public double RootChord { get; set; }        // m
        public double TipChord { get; set; }         // m
        public double AspectRatio { get; set; }
        public double TaperRatio { get; set; }
        public double SweepAngle { get; set; }       // 度
        public double DihedralAngle { get; set; }    // 度
        public double ThicknessRatio { get; set; }   // t/c
        public MaterialType Material { get; set; }
        
        public double MeanAerodynamicChord => (RootChord + TipChord) / 2;
        
        public double EstimateMass()
        {
            var mat = MaterialProperties.Get(Material);
            double volume = Area * MeanAerodynamicChord * ThicknessRatio;
            return volume * mat.Density;
        }
    }
    
    // ============ 发动机 ============
    public class TurbofanEngine
    {
        public string Model { get; set; }
        public double MaxThrustDry { get; set; }     // kN 军推
        public double MaxThrustWet { get; set; }     // kN 加力
        public double BypassRatio { get; set; }
        public double OverallPressureRatio { get; set; }
        public double TurbineInletTemp { get; set; }  // K
        public double DryWeight { get; set; }         // kg
        public double SpecificFuelConsumption { get; set; } // kg/(kN·h)
        
        public double CalculateThrust(double altitude, double mach, bool afterburner)
        {
            double rho = Atmosphere.GetDensity(altitude);
            double rho0 = 1.225;
            
            double baseThrust = afterburner ? MaxThrustWet : MaxThrustDry;
            
            // 密度修正
            double densityFactor = rho / rho0;
            
            // 速度修正（冲压效应）
            double ramFactor = 1 + 0.3 * mach * mach;
            
            return baseThrust * densityFactor * ramFactor;
        }
    }
    
    // ============ 武器系统 ============
    public class Gun
    {
        public string Model { get; set; }
        public double Caliber { get; set; }          // mm
        public double MuzzleVelocity { get; set; }   // m/s
        public int RateOfFire { get; set; }          // rounds/min
        public int AmmoCapacity { get; set; }
        public int CurrentAmmo { get; set; }
        public double ProjectileMass { get; set; }   // kg
        
        public double KineticEnergy => 0.5 * ProjectileMass * MuzzleVelocity * MuzzleVelocity;
    }
    
    public class Missile
    {
        public string Model { get; set; }
        public double Length { get; set; }
        public double Diameter { get; set; }
        public double Mass { get; set; }
        public double MaxSpeed { get; set; }         // m/s
        public double MaxRange { get; set; }         // m
        public double WarheadMass { get; set; }      // kg
        public double GuidanceAccuracy { get; set; } // CEP m
        public string GuidanceType { get; set; }     // "IR", "Radar", "GPS"
    }
    
    // ============ 雷达 ============
    public class Radar
    {
        public string Model { get; set; }
        public double Frequency { get; set; }        // GHz
        public double PeakPower { get; set; }        // kW
        public double AntennaGain { get; set; }      // dB
        public double MaxRange { get; set; }         // m
        public double FieldOfView { get; set; }      // 度
        public int MaxTrackTargets { get; set; }
        
        public double CalculateDetectionRange(double targetRCS)
        {
            // 雷达方程
            // R⁴ = (Pt × G² × λ² × σ) / ((4π)³ × Smin)
            double Pt = PeakPower * 1000;  // W
            double G = Math.Pow(10, AntennaGain / 10);
            double lambda = 3e8 / (Frequency * 1e9);
            double Smin = 1e-12;  // 最小可检测信号 W
            
            double R4 = (Pt * G * G * lambda * lambda * targetRCS) / 
                        (Math.Pow(4 * Math.PI, 3) * Smin);
            
            return Math.Pow(R4, 0.25);
        }
    }
    
    // ============ 完整飞行器实体 ============
    public class AircraftEntity
    {
        public string Name { get; set; }
        public string Role { get; set; }
        
        // 结构
        public Fuselage Fuselage { get; set; }
        public Wing Wing { get; set; }
        
        // 动力
        public List<TurbofanEngine> Engines { get; set; }
        
        // 武器
        public Gun Gun { get; set; }
        public List<Missile> Missiles { get; set; }
        
        // 雷达
        public Radar Radar { get; set; }
        
        // 质量特性
        public double EmptyWeight { get; set; }
        public double MaxTakeoffWeight { get; set; }
        public double FuelCapacity { get; set; }
        
        // 性能
        public double MaxSpeed { get; set; }         // m/s
        public double MaxMach { get; set; }
        public double ServiceCeiling { get; set; }   // m
        public double MaxG { get; set; }
        public double RCS { get; set; }              // m²
        
        public double EstimateTotalMass()
        {
            double mass = EmptyWeight;
            mass += Fuselage.EstimateMass();
            mass += Wing.EstimateMass();
            foreach (var eng in Engines)
                mass += eng.DryWeight;
            if (Gun != null)
                mass += Gun.AmmoCapacity * Gun.ProjectileMass;
            foreach (var m in Missiles)
                mass += m.Mass;
            return mass;
        }
    }
    
    // ============ F-22 实体 ============
    public static class F22Factory
    {
        public static AircraftEntity Create()
        {
            return new AircraftEntity
            {
                Name = "F-22 Raptor",
                Role = "空优战斗机",
                
                Fuselage = new Fuselage
                {
                    Length = 18.9,
                    Diameter = 1.8,
                    CrossSectionArea = 2.54,
                    WettedArea = 100,
                    FinenessRatio = 10.5,
                    SkinMaterial = MaterialType.Titanium6Al4V,
                    SkinThickness = 0.003
                },
                
                Wing = new Wing
                {
                    Area = 78.04,
                    Span = 13.56,
                    RootChord = 9.5,
                    TipChord = 2.5,
                    AspectRatio = 2.36,
                    TaperRatio = 0.26,
                    SweepAngle = 42,
                    DihedralAngle = -3,
                    ThicknessRatio = 0.05,
                    Material = MaterialType.CarbonComposite
                },
                
                Engines = new List<TurbofanEngine>
                {
                    new TurbofanEngine
                    {
                        Model = "F119-PW-100",
                        MaxThrustDry = 116,    // kN
                        MaxThrustWet = 156,    // kN
                        BypassRatio = 0.3,
                        OverallPressureRatio = 26,
                        TurbineInletTemp = 1700,
                        DryWeight = 1770,
                        SpecificFuelConsumption = 0.08
                    },
                    new TurbofanEngine
                    {
                        Model = "F119-PW-100",
                        MaxThrustDry = 116,
                        MaxThrustWet = 156,
                        BypassRatio = 0.3,
                        OverallPressureRatio = 26,
                        TurbineInletTemp = 1700,
                        DryWeight = 1770,
                        SpecificFuelConsumption = 0.08
                    }
                },
                
                Gun = new Gun
                {
                    Model = "M61A2 Vulcan",
                    Caliber = 20,
                    MuzzleVelocity = 1050,
                    RateOfFire = 6000,
                    AmmoCapacity = 480,
                    CurrentAmmo = 480,
                    ProjectileMass = 0.1
                },
                
                Missiles = new List<Missile>
                {
                    new Missile { Model = "AIM-120D", Length = 3.66, Diameter = 0.178, 
                                  Mass = 152, MaxSpeed = 1200, MaxRange = 160000, 
                                  WarheadMass = 22, GuidanceAccuracy = 1, GuidanceType = "主动雷达" },
                    new Missile { Model = "AIM-9X", Length = 3.02, Diameter = 0.127, 
                                  Mass = 85, MaxSpeed = 850, MaxRange = 35000, 
                                  WarheadMass = 9.4, GuidanceAccuracy = 0.5, GuidanceType = "红外成像" }
                },
                
                Radar = new Radar
                {
                    Model = "AN/APG-77",
                    Frequency = 10,
                    PeakPower = 20,
                    AntennaGain = 35,
                    MaxRange = 200000,
                    FieldOfView = 120,
                    MaxTrackTargets = 20
                },
                
                EmptyWeight = 19700,
                MaxTakeoffWeight = 38000,
                FuelCapacity = 8200,
                MaxSpeed = 670,
                MaxMach = 2.25,
                ServiceCeiling = 20000,
                MaxG = 9,
                RCS = 0.0001
            };
        }
    }
    
    // ============ 大气 ============
    public static class Atmosphere
    {
        public static double GetDensity(double altitude)
        {
            if (altitude <= 11000)
                return 1.225 * Math.Pow(1 - 0.0065 * altitude / 288.15, 4.256);
            else
                return 0.364 * Math.Exp(-(altitude - 11000) / 6342);
        }
        
        public static double GetTemperature(double altitude)
        {
            if (altitude <= 11000)
                return 288.15 - 0.0065 * altitude;
            else
                return 216.65;
        }
        
        public static double GetSoundSpeed(double altitude)
        {
            return Math.Sqrt(1.4 * 287.05 * GetTemperature(altitude));
        }
    }
}
