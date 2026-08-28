using System;

namespace ShipSim
{
    public class DimensionalShipDynamics
    {
        public double Length { get; set; } = 150;
        public double Beam { get; set; } = 20;
        public double Draft { get; set; } = 6;
        public double Displacement { get; set; } = 13000;
        public double BlockCoefficient { get; set; } = 0.45;
        public double GM { get; set; } = 2.5;
        public double PropellerDiameter { get; set; } = 6;
        public double PropellerRPM { get; set; } = 150;
        public double Throttle { get; set; } = 0.8;
        
        public double Speed { get; private set; } = 0;
        public double Heading { get; set; } = 0;
        public double PositionX { get; set; } = 0;
        public double PositionY { get; set; } = 0;
        
        public double FroudeNumber => Speed / Math.Sqrt(9.81 * Length);
        public double ReynoldsNumber => 1025 * Speed * Length / 1.1e-3;
        public double AdvanceRatio => Speed / (PropellerRPM/60 * PropellerDiameter);
        
        public void Update(double dt, double rudderAngleDeg)
        {
            double Fr = FroudeNumber;
            double Re = ReynoldsNumber;
            double J = AdvanceRatio;
            
            double Cw = Fr < 0.05 ? 0 : 0.07 * Math.Pow(Fr, 4) * Math.Exp(-0.5/Fr);
            double Cf = Re < 1e5 ? 0.01 : 0.075 / Math.Pow(Math.Log10(Re) - 2, 2);
            double CT = Cw + Cf * 1.3;
            double wettedArea = Length * Draft * 1.7;
            double resistance = 0.5 * 1025 * Speed * Speed * wettedArea * CT;
            
            double n = PropellerRPM / 60;
            double KT = Math.Max(0, 0.4 * (1 - 0.6 * J));
            double thrust = KT * 1025 * n * n * Math.Pow(PropellerDiameter, 4) * 0.8 * Throttle;
            
            double accel = (thrust - resistance) / (Displacement * 1000);
            Speed = Math.Clamp(Speed + accel * dt, 0, 15);
            
            double rudderArea = 0.02 * Length * Draft;
            double alpha = rudderAngleDeg * Math.PI / 180;
            double CL = 1.2 * Math.Sin(alpha);
            double rudderForce = 0.5 * 1025 * Speed * Speed * rudderArea * CL;
            double yawRate = rudderForce * Length * 0.3 / (Displacement * 1000 * Length * Length / 12);
            Heading += yawRate * dt * 180/Math.PI;
            
            double headingRad = Heading * Math.PI / 180;
            PositionX += Speed * Math.Cos(headingRad) * dt;
            PositionY += Speed * Math.Sin(headingRad) * dt;
        }
        
        public string GetDimensionalStatus()
        {
            double knots = Speed * 1.944;
            double Fr = FroudeNumber;
            double Re = ReynoldsNumber;
            double J = AdvanceRatio;
            double resistance = 0.5 * 1025 * Speed * Speed * Length * Draft * 1.7 * 
                (FroudeNumber < 0.05 ? 0 : 0.07 * Math.Pow(FroudeNumber,4)*Math.Exp(-0.5/FroudeNumber) + 0.075/Math.Pow(Math.Log10(Re)-2,2)*1.3);
            double n = PropellerRPM/60;
            double KT = Math.Max(0, 0.4*(1-0.6*J));
            double thrust = KT * 1025 * n*n * Math.Pow(PropellerDiameter,4) * 0.8 * Throttle;
            
            return $"速度:{knots:F1}节 | Fr={Fr:F4} | Re={Re/1e6:F1}M | J={J:F2} | 阻力:{resistance/1000:F0}kN | 推力:{thrust/1000:F0}kN";
        }
    }
}