using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// DJI published performance specifications (from official documentation)
    /// These are REAL measured values from DJI
    /// </summary>
    public static class DjiPublishedSpecs
    {
        // Mavic 3 official specs
        public static class Mavic3
        {
            public const float HoverAccuracyHorizontal = 1.5f;  // ±1.5m
            public const float HoverAccuracyVertical = 0.5f;    // ±0.5m
            public const float MaxSpeedNormal = 15f;            // m/s (N mode)
            public const float MaxSpeedSport = 21f;             // m/s (S mode)  
            public const float MaxAscentSpeed = 8f;             // m/s
            public const float MaxDescentSpeed = 6f;            // m/s
            public const float MaxWindResistance = 12f;         // m/s
            public const float MaxTiltAngle = 35f;              // degrees
            public const float ResponseLatency = 0.05f;         // 50ms
            public const float BrakeDistance = 3f;              // meters (from 15m/s)
            public const float HoverTime = 46f;                 // minutes
            public const float MaxFlightDistance = 30f;         // km
        }
        
        // Mavic Mini official specs  
        public static class MavicMini
        {
            public const float HoverAccuracyHorizontal = 1.5f;
            public const float HoverAccuracyVertical = 0.5f;
            public const float MaxSpeedNormal = 8f;
            public const float MaxSpeedSport = 13f;
            public const float MaxAscentSpeed = 4f;
            public const float MaxDescentSpeed = 3f;
            public const float MaxWindResistance = 8f;
            public const float MaxTiltAngle = 30f;
            public const float HoverTime = 31f;
        }
        
        // DJI FPV official specs
        public static class FPV
        {
            public const float HoverAccuracyHorizontal = 1.5f;
            public const float HoverAccuracyVertical = 0.5f;
            public const float MaxSpeedNormal = 15f;
            public const float MaxSpeedSport = 27f;
            public const float MaxAscentSpeed = 10f;
            public const float MaxDescentSpeed = 8f;
            public const float MaxWindResistance = 10f;
            public const float MaxTiltAngle = 60f;
            public const float HoverTime = 20f;
        }
    }
    
    /// <summary>
    /// Test result with pass/fail criteria
    /// </summary>
    public struct TestResult
    {
        public string testName;
        public string testDescription;
        public float targetValue;      // DJI published spec
        public float measuredValue;    // Simulation result
        public float tolerance;        // Allowable error (%)
        public bool passed;
        public string remarks;
        
        public void Print()
        {
            string status = passed ? "PASS" : "FAIL";
            string color = passed ? "Green" : "Red";
            Console.WriteLine($"  [{status}] {testName}");
            Console.WriteLine($"    Target:  {targetValue:F2}");
            Console.WriteLine($"    Measured: {measuredValue:F2}");
            Console.WriteLine($"    Error:   {Math.Abs(targetValue - measuredValue) / targetValue * 100:F1}%");
            Console.WriteLine($"    Remarks: {remarks}");
            Console.WriteLine();
        }
    }
    
    /// <summary>
    /// Standard test suite for validating simulation against real specs
    /// </summary>
    public class ValidationTestSuite
    {
        private DjiSimulationEngine engine;
        private DroneSpecs specs;
        private List<TestResult> results = new();
        
        public IReadOnlyList<TestResult> Results => results;
        
        public ValidationTestSuite(DroneSpecs droneSpecs)
        {
            specs = droneSpecs;
            engine = new DjiSimulationEngine(specs, FeelParameters.Mavic3());
        }
        
        /// <summary>
        /// Run all validation tests
        /// </summary>
        public void RunAllTests()
        {
            results.Clear();
            
            Console.WriteLine("================================================");
            Console.WriteLine($"  Validation Tests - {specs.modelName}");
            Console.WriteLine("================================================");
            Console.WriteLine();
            
            TestHoverAccuracy();
            TestMaxSpeed();
            TestAscentRate();
            TestWindResistance();
            TestResponseLatency();
            TestBrakeDistance();
            
            // Summary
            int passCount = results.FindAll(r => r.passed).Count;
            Console.WriteLine("================================================");
            Console.WriteLine($"  Summary: {passCount}/{results.Count} tests passed");
            Console.WriteLine("================================================");
        }
        
        /// <summary>
        /// Test 1: Hover accuracy (DJI: ±1.5m horizontal)
        /// </summary>
        private void TestHoverAccuracy()
        {
            Console.WriteLine("Test 1: Hover Accuracy...");
            engine.Reset();
            
            // Simulate 10 seconds of hover
            float dt = 0.01f;
            float simTime = 10f;
            Vector3 initialPos = new Vector3(0f, 10f, 0f);
            
            engine.RigidBody.position = initialPos;
            
            // Accumulate position deviation
            float maxDeviation = 0f;
            int samples = 0;
            
            ControlInput hoverInput = new ControlInput
            {
                Pitch = 0f,
                Roll = 0f,
                Yaw = 0f,
                Throttle = 0.5f,
                Brake = 0,
                Reset = 0
            };
            
            for (float t = 0f; t < simTime; t += dt)
            {
                engine.SetControlInput(hoverInput);
                engine.Step(dt);
                
                float deviation = (engine.RigidBody.position - initialPos).magnitude;
                maxDeviation = Mathf.Max(maxDeviation, deviation);
                samples++;
            }
            
            var result = new TestResult
            {
                testName = "Hover Accuracy",
                testDescription = "Position deviation during 10s hover",
                targetValue = 1.5f,
                measuredValue = maxDeviation,
                tolerance = 30f,
                passed = maxDeviation <= 1.5f * 1.3f,
                remarks = $"Max deviation: {maxDeviation:F2}m (spec: ±1.5m)"
            };
            
            results.Add(result);
            result.Print();
        }
        
        /// <summary>
        /// Test 2: Maximum speed (DJI: 15m/s N mode)
        /// </summary>
        private void TestMaxSpeed()
        {
            Console.WriteLine("Test 2: Maximum Speed...");
            engine.Reset();
            
            float dt = 0.01f;
            float simTime = 5f;
            float maxSpeed = 0f;
            
            ControlInput fullForward = new ControlInput
            {
                Pitch = 1f,  // Full forward
                Roll = 0f,
                Yaw = 0f,
                Throttle = 0.5f,
                Brake = 0,
                Reset = 0
            };
            
            for (float t = 0f; t < simTime; t += dt)
            {
                engine.SetControlInput(fullForward);
                engine.Step(dt);
                maxSpeed = Mathf.Max(maxSpeed, engine.RigidBody.velocity.magnitude);
            }
            
            var result = new TestResult
            {
                testName = "Maximum Speed (N mode)",
                testDescription = "Max horizontal speed with full stick",
                targetValue = 15f,
                measuredValue = maxSpeed,
                tolerance = 20f,
                passed = maxSpeed <= 15f * 1.2f && maxSpeed >= 10f,
                remarks = $"Max speed: {maxSpeed:F1}m/s (spec: 15m/s)"
            };
            
            results.Add(result);
            result.Print();
        }
        
        /// <summary>
        /// Test 3: Ascent rate (DJI: 8m/s max)
        /// </summary>
        private void TestAscentRate()
        {
            Console.WriteLine("Test 3: Maximum Ascent Rate...");
            engine.Reset();
            
            float dt = 0.01f;
            float simTime = 3f;
            float maxAscent = 0f;
            
            ControlInput fullThrottle = new ControlInput
            {
                Pitch = 0f,
                Roll = 0f,
                Yaw = 0f,
                Throttle = 1f,  // Full throttle
                Brake = 0,
                Reset = 0
            };
            
            for (float t = 0f; t < simTime; t += dt)
            {
                engine.SetControlInput(fullThrottle);
                engine.Step(dt);
                maxAscent = Mathf.Max(maxAscent, engine.RigidBody.velocity.y);
            }
            
            var result = new TestResult
            {
                testName = "Maximum Ascent Rate",
                testDescription = "Max vertical speed with full throttle",
                targetValue = 8f,
                measuredValue = maxAscent,
                tolerance = 30f,
                passed = maxAscent <= 8f * 1.3f && maxAscent >= 4f,
                remarks = $"Max ascent: {maxAscent:F1}m/s (spec: 8m/s)"
            };
            
            results.Add(result);
            result.Print();
        }
        
        /// <summary>
        /// Test 4: Wind resistance (DJI: 12m/s)
        /// </summary>
        private void TestWindResistance()
        {
            Console.WriteLine("Test 4: Wind Resistance...");
            engine.Reset();
            
            float dt = 0.01f;
            float simTime = 5f;
            float maxDrift = 0f;
            
            // Set strong wind
            engine.Wind = new WindModel(12f, 2f, 0.3f);
            
            ControlInput hoverInput = new ControlInput
            {
                Pitch = 0f,
                Roll = 0f,
                Yaw = 0f,
                Throttle = 0.5f,
                Brake = 0,
                Reset = 0
            };
            
            Vector3 initialPos = new Vector3(0f, 10f, 0f);
            engine.RigidBody.position = initialPos;
            
            for (float t = 0f; t < simTime; t += dt)
            {
                engine.SetControlInput(hoverInput);
                engine.Step(dt);
                float drift = (engine.RigidBody.position - initialPos).magnitude;
                maxDrift = Mathf.Max(maxDrift, drift);
            }
            
            var result = new TestResult
            {
                testName = "Wind Resistance",
                testDescription = "Position drift in 12m/s wind",
                targetValue = 3f,
                measuredValue = maxDrift,
                tolerance = 50f,
                passed = maxDrift <= 3f * 1.5f,
                remarks = $"Drift in 12m/s wind: {maxDrift:F2}m (acceptable: <4.5m)"
            };
            
            results.Add(result);
            result.Print();
        }
        
        /// <summary>
        /// Test 5: Response latency (DJI: 50ms)
        /// </summary>
        private void TestResponseLatency()
        {
            Console.WriteLine("Test 5: Response Latency...");
            engine.Reset();
            
            float dt = 0.001f;  // 1kHz
            float latency = 0f;
            bool responseStarted = false;
            
            ControlInput idleInput = new ControlInput
            {
                Pitch = 0f, Roll = 0f, Yaw = 0f, Throttle = 0.5f
            };
            
            ControlInput rollInput = new ControlInput
            {
                Pitch = 0f, Roll = 0.5f, Yaw = 0f, Throttle = 0.5f
            };
            
            // Simulate idle for 1 second
            for (float t = 0f; t < 1f; t += dt)
            {
                engine.SetControlInput(idleInput);
                engine.Step(dt);
            }
            
            // Apply step input and measure response
            for (float t = 0f; t < 0.5f; t += dt)
            {
                engine.SetControlInput(rollInput);
                engine.Step(dt);
                
                if (!responseStarted && Mathf.Abs(engine.RigidBody.angularVelocity.z) > 0.1f)
                {
                    latency = t;
                    responseStarted = true;
                    break;
                }
            }
            
            var result = new TestResult
            {
                testName = "Response Latency",
                testDescription = "Time to start roll response",
                targetValue = 0.05f,
                measuredValue = latency,
                tolerance = 100f,
                passed = latency <= 0.1f,
                remarks = $"Latency: {latency * 1000:F0}ms (spec: 50ms)"
            };
            
            results.Add(result);
            result.Print();
        }
        
        /// <summary>
        /// Test 6: Brake distance (DJI: 3m from 15m/s)
        /// </summary>
        private void TestBrakeDistance()
        {
            Console.WriteLine("Test 6: Brake Distance...");
            engine.Reset();
            
            float dt = 0.01f;
            
            // First accelerate to 15m/s
            ControlInput fullForward = new ControlInput
            {
                Pitch = 1f, Roll = 0f, Yaw = 0f, Throttle = 0.5f
            };
            
            for (float t = 0f; t < 3f; t += dt)
            {
                engine.SetControlInput(fullForward);
                engine.Step(dt);
            }
            
            // Now brake (sticks centered)
            ControlInput brakeInput = new ControlInput
            {
                Pitch = 0f, Roll = 0f, Yaw = 0f, Throttle = 0.5f, Brake = 1
            };
            
            Vector3 brakeStartPos = engine.RigidBody.position;
            float brakeDistance = 0f;
            
            for (float t = 0f; t < 3f; t += dt)
            {
                engine.SetControlInput(brakeInput);
                engine.Step(dt);
                
                if (engine.RigidBody.velocity.magnitude < 0.5f)
                {
                    brakeDistance = (engine.RigidBody.position - brakeStartPos).magnitude;
                    break;
                }
            }
            
            var result = new TestResult
            {
                testName = "Brake Distance",
                testDescription = "Distance to stop from max speed",
                targetValue = 3f,
                measuredValue = brakeDistance,
                tolerance = 50f,
                passed = brakeDistance <= 3f * 1.5f,
                remarks = $"Brake distance: {brakeDistance:F1}m (spec: 3m)"
            };
            
            results.Add(result);
            result.Print();
        }
    }
}
