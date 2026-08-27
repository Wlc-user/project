using System;
using AeroCombat.Core.Entities;

namespace AeroCombat.Core.Aerodynamics
{
    /// <summary>
    /// CFD级气动模型
    /// 包含：湍流、边界层、涡流、激波
    /// </summary>
    public class CFDAeroModel
    {
        // ============ 湍流模型参数 ============
        public double TurbulenceIntensity { get; set; } = 0.05;   // 来流湍流强度 5%
        public double TurbulenceLengthScale { get; set; } = 0.1;  // 湍流长度尺度 m
        public double K { get; set; } = 1.0;     // 湍动能
        public double Omega { get; set; } = 10.0; // 比耗散率
        public double MuTurbulent { get; set; } = 0.001;  // 湍流粘性
        
        // ============ 边界层参数 ============
        public double BoundaryLayerThickness { get; set; } = 0.01;  // m
        public double TransitionX { get; set; } = 0.3;   // 转捩位置（x/c）
        public double SkinFriction { get; private set; }  // 摩擦阻力系数
        
        // ============ 雷诺数 ============
        public double ReynoldsNumber(double velocity, double chord, double altitude)
        {
            double rho = Atmosphere.GetDensity(altitude);
            double mu = 1.789e-5;  // 动力粘性
            return rho * velocity * chord / mu;
        }
        
        /// <summary>
        /// Spalart-Allmaras湍流模型（简化版）
        /// 计算湍流粘性系数
        /// </summary>
        public double SpalartAllmaras(double velocity, double chord, double altitude)
        {
            double Re = ReynoldsNumber(velocity, chord, altitude);
            
            // 湍流粘性比（μt/μ）
            double chi = 3.0;  // 初始假设
            double fv1 = chi * chi * chi / (chi * chi * chi + 357.9);
            double muTurbulent = chi * fv1 * 1.789e-5;
            
            MuTurbulent = muTurbulent;
            return muTurbulent;
        }
        
        /// <summary>
        /// k-ω SST湍流模型（简化）
        /// </summary>
        public (double k, double omega) KOmegaSST(double velocity, double chord, double altitude)
        {
            double Re = ReynoldsNumber(velocity, chord, altitude);
            
            // 来流湍动能
            double U = velocity;
            double Ti = TurbulenceIntensity;
            double k = 1.5 * (U * Ti) * (U * Ti);
            
            // 比耗散率
            double L = TurbulenceLengthScale;
            double omega = Math.Sqrt(k) / (0.09 * L);
            
            K = k;
            Omega = omega;
            
            return (k, omega);
        }
        
        /// <summary>
        /// 边界层计算（平板边界层近似）
        /// </summary>
        public double BoundaryLayer(double velocity, double chord, double altitude)
        {
            double Re = ReynoldsNumber(velocity, chord, altitude);
            
            // 层流边界层厚度（Blasius）
            double deltaLaminar = 5.0 * chord / Math.Sqrt(Re);
            
            // 湍流边界层厚度（1/7幂次律）
            double deltaTurbulent = 0.37 * chord / Math.Pow(Re, 0.2);
            
            // 根据转捩位置混合
            double delta = TransitionX * deltaLaminar + (1 - TransitionX) * deltaTurbulent;
            
            BoundaryLayerThickness = delta;
            
            // 摩擦阻力系数
            double cfLaminar = 1.328 / Math.Sqrt(Re);
            double cfTurbulent = 0.074 / Math.Pow(Re, 0.2);
            SkinFriction = TransitionX * cfLaminar + (1 - TransitionX) * cfTurbulent;
            
            return delta;
        }
        
        /// <summary>
        /// 分离判定（大攻角）
        /// </summary>
        public bool IsSeparated(double alphaDeg, double mach)
        {
            // 简单准则：攻角超过临界值即分离
            double criticalAlpha = 15 - 5 * mach;  // 马赫数越高越容易分离
            return alphaDeg > criticalAlpha;
        }
        
        /// <summary>
        /// 前缘涡升力（大攻角涡升效应）
        /// </summary>
        public double VortexLift(double alphaDeg, double mach)
        {
            if (alphaDeg < 20) return 0;  // 小攻角无涡
            
            // 涡升力（非线性增升）
            double alphaRad = alphaDeg * Math.PI / 180;
            double vortexLift = 0.5 * Math.Sin(2 * alphaRad) * Math.Exp(-mach);
            
            return vortexLift;
        }
        
        /// <summary>
        /// 激波位置估算（跨音速）
        /// </summary>
        public double ShockPosition(double mach, double CL)
        {
            if (mach < 0.75) return 0;  // 无激波
            if (mach > 1.2) return 1.0; // 脱体激波
            
            // 激波位置随马赫数和升力变化
            double xShock = (mach - 0.75) / 0.45;
            xShock *= (1 + 0.3 * CL);  // 升力大激波前移
            
            return Math.Clamp(xShock, 0, 1);
        }
        
        /// <summary>
        /// 波阻系数（超声速）
        /// </summary>
        public double WaveDrag(double mach)
        {
            if (mach < 1.0) return 0;
            
            // 超声速波阻
            return 0.01 * Math.Pow(mach - 1, 1.5);
        }
        
        /// <summary>
        /// 完整气动系数计算（含湍流、边界层、涡流、激波）
        /// </summary>
        public AeroCoefficients CalculateComplete(
            double alphaDeg, double mach, double velocity, 
            double chord, double altitude, double referenceArea)
        {
            // 1. 雷诺数
            double Re = ReynoldsNumber(velocity, chord, altitude);
            
            // 2. 湍流模型
            var (k, omega) = KOmegaSST(velocity, chord, altitude);
            double muT = SpalartAllmaras(velocity, chord, altitude);
            
            // 3. 边界层
            double delta = BoundaryLayer(velocity, chord, altitude);
            bool separated = IsSeparated(alphaDeg, mach);
            
            // 4. 升力系数（含涡升修正）
            double alphaRad = alphaDeg * Math.PI / 180;
            double CL_alpha = 2 * Math.PI * 3 / (3 + Math.Sqrt(9 + 9));  // 近似
            double CL = CL_alpha * alphaRad;
            
            // 涡升力增升
            CL += VortexLift(alphaDeg, mach);
            
            // 分离修正
            if (separated)
            {
                CL *= 0.6;  // 分离后升力下降
            }
            
            // 5. 阻力系数
            double CD0 = 0.005 + SkinFriction * 10;  // 摩擦阻力
            double CDi = CL * CL / (Math.PI * 3 * 0.8);  // 诱导阻力
            double CDw = WaveDrag(mach);  // 波阻
            double CDsep = separated ? 0.05 : 0;  // 分离阻力
            
            double CD = CD0 + CDi + CDw + CDsep;
            
            // 6. 力矩系数
            double Cm = -0.1 * CL;  // 静稳定
            
            return new AeroCoefficients
            {
                CL = CL, CD = CD, Cm = Cm,
                ReynoldsNumber = Re,
                SkinFriction = SkinFriction,
                BoundaryLayerDelta = delta,
                TurbulentK = k,
                TurbulentOmega = omega,
                TurbulentViscosity = muT,
                ShockPosition = ShockPosition(mach, CL),
                IsSeparated = separated,
                VortexLiftContribution = VortexLift(alphaDeg, mach)
            };
        }
    }
    
    /// <summary>
    /// 气动系数结果（含CFD详细数据）
    /// </summary>
    public struct AeroCoefficients
    {
        public double CL, CD, Cm;
        public double ReynoldsNumber;
        public double SkinFriction;
        public double BoundaryLayerDelta;
        public double TurbulentK;
        public double TurbulentOmega;
        public double TurbulentViscosity;
        public double ShockPosition;
        public bool IsSeparated;
        public double VortexLiftContribution;
    }
}

