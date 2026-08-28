using System;
using UnityEngine;

namespace DroneSim.Simulation
{
    /// <summary>
    /// 简单单元测试框架
    /// </summary>
    public static class UnitTests
    {
        public static void RunAll()
        {
            Console.WriteLine("══════════════════════════════════════════");
            Console.WriteLine("  单元测试");
            Console.WriteLine("══════════════════════════════════════════");
            Console.WriteLine();
            
            TestVectorMath();
            TestPidController();
            TestMissionCreation();
            TestTerrainModel();
            TestWeatherModel();
            
            Console.WriteLine();
            Console.WriteLine("  全部测试通过！");
            Console.WriteLine("══════════════════════════════════════════");
        }
        
        private static void TestVectorMath()
        {
            var a = new Vector3(1f, 2f, 3f);
            var b = new Vector3(4f, 5f, 6f);
            var sum = a + b;
            AssertEqual(sum.x, 5f, "Vector addition");
            AssertEqual(Vector3.Distance(a, a), 0f, "Distance zero");
            Console.WriteLine("  [PASS] Vector3 math");
        }
        
        private static void TestPidController()
        {
            var pid = new Core.PidController(1f, 0.1f, 0.01f);
            float output = pid.Update(1f, 0.01f);
            AssertTrue(output > 0f, "PID positive output");
            Console.WriteLine("  [PASS] PidController");
        }
        
        private static void TestMissionCreation()
        {
            var mission = new Domain.Mission.Mission("Test");
            mission.AddWaypoint(Vector3.zero, 0f);
            mission.AddWaypoint(new Vector3(100f, 50f, 0f), 50f);
            AssertEqual(mission.Waypoints.Count, 2, "Waypoint count");
            Console.WriteLine("  [PASS] Mission creation");
        }
        
        private static void TestTerrainModel()
        {
            var terrain = new TerrainModel();
            float h1 = terrain.GetHeight(0f, 0f);
            float h2 = terrain.GetHeight(500f, 500f);
            AssertTrue(h1 >= 0f, "Terrain height non-negative");
            AssertTrue(h2 >= 0f, "Terrain height non-negative");
            Console.WriteLine("  [PASS] Terrain model");
        }
        
        private static void TestWeatherModel()
        {
            var weather = new WeatherModel();
            var wind = weather.GetWindVector(100f);
            AssertTrue(wind.magnitude > 0f, "Wind vector non-zero");
            Console.WriteLine("  [PASS] Weather model");
        }
        
        private static void AssertEqual(float actual, float expected, string name)
        {
            if (Mathf.Abs(actual - expected) > 0.01f)
                throw new Exception(name + " FAILED: expected " + expected + " got " + actual);
        }
        
        private static void AssertTrue(bool condition, string name)
        {
            if (!condition)
                throw new Exception(name + " FAILED");
        }
    }
}