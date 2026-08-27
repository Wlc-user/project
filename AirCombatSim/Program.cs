using System;
using AirCombatSim.Combat;

namespace AirCombatSim
{
    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            
            var engine = new TurbofanEngine1D();
            
            // 不同高度马赫数性能
            engine.PrintReport(0.8, 5000);
            Console.WriteLine();
            engine.PrintReport(1.5, 10000);
            Console.WriteLine();
            engine.PrintReport(2.0, 15000);
            
            Console.WriteLine();
            Console.WriteLine("按任意键退出...");
            Console.ReadKey();
        }
    }
}
