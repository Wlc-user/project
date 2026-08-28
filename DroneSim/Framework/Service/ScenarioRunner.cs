using System;
using System.Collections.Generic;

namespace DroneSim.Framework.Service
{
    /// <summary>
    /// 场景运行器（框架层）
    /// 统一管理所有场景的执行
    /// </summary>
    public class ScenarioRunner
    {
        private Dictionary<string, IScenario> scenarios = new();
        
        public void RegisterScenario(string name, IScenario scenario)
        {
            scenarios[name] = scenario;
        }
        
        public void RunAll()
        {
            Console.WriteLine("══════════════════════════════════════");
            Console.WriteLine("  场景批量执行");
            Console.WriteLine("══════════════════════════════════════");
            Console.WriteLine();
            
            foreach (var scenario in scenarios)
            {
                Console.WriteLine(">>> 运行: " + scenario.Key);
                Console.WriteLine();
                scenario.Value.Run();
                Console.WriteLine();
            }
        }
        
        public void RunOne(string name)
        {
            if (scenarios.ContainsKey(name))
                scenarios[name].Run();
            else
                Console.WriteLine("  [ERROR] 场景不存在: " + name);
        }
        
        public void ListScenarios()
        {
            Console.WriteLine("  可用场景:");
            foreach (var scenario in scenarios)
                Console.WriteLine("    - " + scenario.Key);
            Console.WriteLine();
        }
    }
    
    /// <summary>
    /// 场景接口（简单统一，不强制DDD）
    /// </summary>
    public interface IScenario
    {
        void Run();
    }
}