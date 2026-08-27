using System;

namespace AeroCombat.Core.Aerodynamics
{
    public class DatcomStyleAeroModel
    {
        public struct Geometry
        {
            public double WingArea;
            public double WingSpan;
            public double WingChord;
            public double AspectRatio;
            public double TaperRatio;
            public double SweepAngle;
            public double DihedralAngle;
            public double FuselageLength;
            public double FuselageDiameter;
            public double TailArea;
            public double TailArm;
            public double TailVolume;

            public static Geometry F22 => new Geometry
            {
                WingArea = 78.04,
                WingSpan = 13.56,
                WingChord = 5.75,
                AspectRatio = 2.36,
                TaperRatio = 0.2,
                SweepAngle = 42,
                DihedralAngle = -3,
                FuselageLength = 18.9,
                FuselageDiameter = 1.8,
                TailArea = 16.5,
                TailArm = 7.0,
                TailVolume = 0.35
            };
        }

        private Geometry _geom;
        private double _AR;
        private double _sweepRad;

        public DatcomStyleAeroModel(Geometry geometry)
        {
            _geom = geometry;
            _AR = geometry.AspectRatio;
            _sweepRad = DegToRad(geometry.SweepAngle);
        }

        private static double DegToRad(double deg) => deg * Math.PI / 180.0;

        public double CalculateCLAlpha(double mach)
        {
            double beta = Math.Sqrt(Math.Max(0.01, 1 - mach * mach));
            double tanSweep = Math.Tan(_sweepRad);
            double CL_alpha = 2 * Math.PI * _AR / 
                (2 + Math.Sqrt(4 + _AR * _AR * beta * beta * (1 + tanSweep * tanSweep / (beta * beta))));
            return CL_alpha;
        }

        public double CalculateCL(double alpha, double mach, double de, double altitude)
        {
            double alphaRad = DegToRad(alpha);
            double deRad = DegToRad(de);
            double CL_alpha = CalculateCLAlpha(mach);
            double CL_de = CL_alpha * 0.4;
            double CL = CL_alpha * alphaRad + CL_de * deRad;

            if (Math.Abs(alpha) > 20)
                CL *= 0.5;

            return CL;
        }

        public double CalculateCD(double alpha, double mach, double CL)
        {
            double CD0 = 0.015;
            if (mach > 0.8)
                CD0 += (mach - 0.8) * 0.1;

            double e = 0.8;
            double CDi = CL * CL / (Math.PI * _AR * e);
            double alphaRad = DegToRad(alpha);
            double CD_alpha = 0.5 * Math.Pow(Math.Sin(alphaRad), 3);

            return CD0 + CDi + CD_alpha;
        }

        public double CalculateCm(double alpha, double de, double CL)
        {
            double staticMargin = 0.1;
            double Cm_alpha = -staticMargin;
            double Cm_de = -0.02;
            return Cm_alpha * alpha + Cm_de * de;
        }

        public double CalculateCY(double beta, double dr)
        {
            return -0.5 * DegToRad(beta);
        }

        public double CalculateCl(double beta, double da, double dr, double p)
        {
            return -0.02 * beta + 0.03 * da - 0.3 * p;
        }

        public double CalculateCn(double beta, double dr, double r)
        {
            return 0.05 * beta - 0.02 * dr - 0.1 * r;
        }
    }
}
