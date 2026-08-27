using System;

namespace AirCombatSim.Combat
{
    public class TurbofanEngine1D
    {
        public double BypassRatio { get; set; } = 0.3;
        public double OverallPressureRatio { get; set; } = 26;
        public double FanPressureRatio { get; set; } = 3.0;
        public double TurbineInletTemp { get; set; } = 1700;
        public double AirMassFlow { get; set; } = 120;
        public double AfterburnerTemp { get; set; } = 2000;
        public bool AfterburnerOn { get; set; } = false;
        
        public double T0, P0, T1, P1, T2, P2, T3, P3, T4, P4, T5, P5, T6, P6, T7, P7;
        public double Thrust { get; private set; }
        public double TSFC { get; private set; }
        public double ThermalEfficiency { get; private set; }
        public double PropulsiveEfficiency { get; private set; }
        public double OverallEfficiency { get; private set; }
        
        private const double GAMMA = 1.4;
        private const double R = 287.05;
        private const double CP = 1004.5;
        private const double FUEL_HEAT = 43e6;
        
        public void Calculate(double mach, double altitude, bool afterburner = false)
        {
            AfterburnerOn = afterburner;
            
            T0 = GetTemp(altitude);
            P0 = GetPressure(altitude);
            
            double ram = 1 + 0.2 * mach * mach;
            T1 = T0 * ram;
            P1 = P0 * Math.Pow(ram, 3.5) * 0.98;
            
            T2 = T1 * Math.Pow(FanPressureRatio, 0.286 / 0.88);
            P2 = P1 * FanPressureRatio;
            
            double compRatio = OverallPressureRatio / FanPressureRatio;
            T3 = T2 * Math.Pow(compRatio, 0.286 / 0.85);
            P3 = P2 * compRatio;
            
            T4 = TurbineInletTemp;
            P4 = P3 * 0.95;
            
            double fuelFlow = AirMassFlow * CP * (T4 - T3) / FUEL_HEAT;
            
            double compWork = CP * (T3 - T2) + CP * (T2 - T1);
            double turbWork = compWork / 0.99;
            T5 = T4 - turbWork / CP;
            P5 = P4 * Math.Pow(T5 / T4, 3.5 / 0.90);
            
            T6 = T5;
            P6 = P5 * 0.97;
            
            if (afterburner)
            {
                T7 = AfterburnerTemp;
                P7 = P6 * 0.92;
                fuelFlow += AirMassFlow * CP * (T7 - T6) / FUEL_HEAT;
            }
            else
            {
                T7 = T6;
                P7 = P6;
            }
            
            double exitV = Math.Sqrt(2 * CP * T7 * (1 - Math.Pow(P0 / P7, 0.286)));
            Thrust = AirMassFlow / (1 + BypassRatio) * exitV * 1.4 / 1000;
            TSFC = fuelFlow / (Thrust * 1000) * 3600;
            ThermalEfficiency = compWork / (fuelFlow * FUEL_HEAT);
            double inletV = mach * Math.Sqrt(GAMMA * R * T0);
            PropulsiveEfficiency = 2 / (1 + exitV / inletV);
            OverallEfficiency = ThermalEfficiency * PropulsiveEfficiency;
        }
        
        public void PrintReport(double mach, double altitude, bool ab = false)
        {
            Calculate(mach, altitude, ab);
            string mode = ab ? "加力" : "军推";
            
            Console.WriteLine("════ 涡扇发动机1D ════");
            Console.WriteLine("F119-PW-100 | M=" + mach + " | 高度" + altitude + "m | " + mode);
            Console.WriteLine();
            Console.WriteLine("站点      温度(K)   压力(kPa)");
            Console.WriteLine("站0远前方  " + T0.ToString("F1") + "    " + (P0/1000).ToString("F1"));
            Console.WriteLine("站1进气道  " + T1.ToString("F1") + "    " + (P1/1000).ToString("F1"));
            Console.WriteLine("站2风扇后  " + T2.ToString("F1") + "    " + (P2/1000).ToString("F1"));
            Console.WriteLine("站3压气机  " + T3.ToString("F1") + "    " + (P3/1000).ToString("F1"));
            Console.WriteLine("站4燃烧室  " + T4.ToString("F1") + "    " + (P4/1000).ToString("F1"));
            Console.WriteLine("站5涡轮后  " + T5.ToString("F1") + "    " + (P5/1000).ToString("F1"));
            Console.WriteLine("站6喷管后  " + T6.ToString("F1") + "    " + (P6/1000).ToString("F1"));
            if (ab) Console.WriteLine("站7加力后  " + T7.ToString("F1") + "    " + (P7/1000).ToString("F1"));
            Console.WriteLine();
            Console.WriteLine("推力: " + Thrust.ToString("F1") + " kN");
            Console.WriteLine("耗油率: " + TSFC.ToString("F4") + " kg/(N·h)");
            Console.WriteLine("总效率: " + OverallEfficiency.ToString("P1"));
        }
        
        private double GetTemp(double h) => h <= 11000 ? 288.15 - 0.0065*h : 216.65;
        private double GetPressure(double h) => h <= 11000 ? 101325*Math.Pow(1-0.0065*h/288.15,5.256) : 22632*Math.Exp(-(h-11000)/6342);
    }
}