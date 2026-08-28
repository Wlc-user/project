using System;
using DroneSim.Framework.Service;
using DroneSim.Scenarios;

namespace DroneSim
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            
            Console.WriteLine("==========================================================");
            Console.WriteLine("  无人机覆盖问题 - 条件分析");
            Console.WriteLine("==========================================================");
            Console.WriteLine();
            
            var analysis = new ConditionAnalysis();
            analysis.Run();
            
            Console.WriteLine();
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}