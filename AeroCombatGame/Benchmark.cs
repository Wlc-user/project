using System;
using System.Diagnostics;
using System.Collections.Generic;

namespace AeroCombatGame
{
    public static class PerformanceBenchmark
    {
        public static void RunAll()
        {
            Console.WriteLine("=== 性能基准测试 ===");
            Console.WriteLine();
            
            TestTrigFunctions();
            TestObjectCreation();
            TestCollisionDetection();
            TestMemoryAccess();
            
            Console.WriteLine("=== 测试完成 ===");
            Console.ReadKey();
        }
        
        static void TestTrigFunctions()
        {
            Console.WriteLine("[1] 三角函数性能");
            
            // 直接计算
            var sw1 = Stopwatch.StartNew();
            float sum1 = 0;
            for (int i = 0; i < 1_000_000; i++)
            {
                sum1 += MathF.Sin(i * 0.1f) + MathF.Cos(i * 0.1f);
            }
            sw1.Stop();
            
            // 查表
            float[] sinTable = new float[3600];
            float[] cosTable = new float[3600];
            for (int i = 0; i < 3600; i++)
            {
                sinTable[i] = MathF.Sin(i * 0.1f * MathF.PI / 180f);
                cosTable[i] = MathF.Cos(i * 0.1f * MathF.PI / 180f);
            }
            
            var sw2 = Stopwatch.StartNew();
            float sum2 = 0;
            for (int i = 0; i < 1_000_000; i++)
            {
                int idx = (int)(i * 0.1f * 10) % 3600;
                sum2 += sinTable[idx] + cosTable[idx];
            }
            sw2.Stop();
            
            Console.WriteLine($"  直接计算: {sw1.ElapsedMilliseconds}ms");
            Console.WriteLine($"  查表:     {sw2.ElapsedMilliseconds}ms");
            Console.WriteLine($"  加速:     {sw1.ElapsedMilliseconds / (double)sw2.ElapsedMilliseconds:F1}x");
            Console.WriteLine();
        }
        
        static void TestObjectCreation()
        {
            Console.WriteLine("[2] 对象创建性能");
            
            // 每次new
            var sw1 = Stopwatch.StartNew();
            for (int i = 0; i < 1_000_000; i++)
            {
                var obj = new TestObject { X = i, Y = i * 2, Z = i * 3 };
            }
            sw1.Stop();
            
            // 对象池
            var pool = new Stack<TestObject>();
            var sw2 = Stopwatch.StartNew();
            for (int i = 0; i < 1_000_000; i++)
            {
                TestObject obj;
                if (pool.Count > 0)
                    obj = pool.Pop();
                else
                    obj = new TestObject();
                
                obj.X = i; obj.Y = i * 2; obj.Z = i * 3;
                pool.Push(obj);
            }
            sw2.Stop();
            
            Console.WriteLine($"  直接new: {sw1.ElapsedMilliseconds}ms");
            Console.WriteLine($"  对象池:  {sw2.ElapsedMilliseconds}ms");
            Console.WriteLine($"  加速:    {sw1.ElapsedMilliseconds / (double)sw2.ElapsedMilliseconds:F1}x");
            Console.WriteLine();
        }
        
        static void TestCollisionDetection()
        {
            Console.WriteLine("[3] 碰撞检测性能");
            
            int n = 1000;
            var positions = new (float X, float Y)[n];
            var rand = new Random(42);
            for (int i = 0; i < n; i++)
                positions[i] = (rand.Next(10000), rand.Next(10000));
            
            // O(n²) 暴力
            var sw1 = Stopwatch.StartNew();
            int hits1 = 0;
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (Math.Abs(positions[i].X - positions[j].X) < 100 &&
                        Math.Abs(positions[i].Y - positions[j].Y) < 100)
                        hits1++;
            sw1.Stop();
            
            // 网格分区
            var sw2 = Stopwatch.StartNew();
            int hits2 = 0;
            int gridSize = 100;
            var grid = new Dictionary<(int,int), List<int>>();
            for (int i = 0; i < n; i++)
            {
                var key = ((int)positions[i].X / gridSize, (int)positions[i].Y / gridSize);
                if (!grid.ContainsKey(key)) grid[key] = new List<int>();
                grid[key].Add(i);
            }
            
            foreach (var cell in grid.Values)
            {
                for (int a = 0; a < cell.Count; a++)
                    for (int b = a + 1; b < cell.Count; b++)
                        if (Math.Abs(positions[cell[a]].X - positions[cell[b]].X) < 100 &&
                            Math.Abs(positions[cell[a]].Y - positions[cell[b]].Y) < 100)
                            hits2++;
            }
            sw2.Stop();
            
            Console.WriteLine($"  O(n²)暴力: {sw1.ElapsedMilliseconds}ms (命中: {hits1})");
            Console.WriteLine($"  网格分区:  {sw2.ElapsedMilliseconds}ms (命中: {hits2})");
            Console.WriteLine($"  加速:      {sw1.ElapsedMilliseconds / (double)sw2.ElapsedMilliseconds:F1}x");
            Console.WriteLine();
        }
        
        static void TestMemoryAccess()
        {
            Console.WriteLine("[4] 内存访问模式");
            
            int n = 1_000_000;
            float[] data = new float[n];
            
            // 顺序访问
            var sw1 = Stopwatch.StartNew();
            float sum1 = 0;
            for (int i = 0; i < n; i++)
                sum1 += data[i];
            sw1.Stop();
            
            // 跳跃访问（步长1000）
            var sw2 = Stopwatch.StartNew();
            float sum2 = 0;
            for (int i = 0; i < n; i += 1000)
                sum2 += data[i];
            sw2.Stop();
            
            Console.WriteLine($"  顺序访问: {sw1.ElapsedMilliseconds}ms");
            Console.WriteLine($"  跳跃访问: {sw2.ElapsedMilliseconds}ms");
            Console.WriteLine();
        }
    }
    
    class TestObject
    {
        public float X, Y, Z;
    }
}
