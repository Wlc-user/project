using System;
using System.Threading.Tasks;

namespace ShipSim
{
    /// <summary>
    /// 数值分析优化 - 位运算/查表/并行/预计算
    /// </summary>
    public class NumericalOptimization
    {
        // ============ 三角函数查表（4096点） ============
        private float[] _sinTable;
        private const int TABLE_SIZE = 4096;
        private const int TABLE_MASK = 4095;
        private const float RAD_TO_IDX = TABLE_SIZE / (2f * 3.14159265f);
        
        public void InitTrigTable()
        {
            _sinTable = new float[TABLE_SIZE];
            for (int i = 0; i < TABLE_SIZE; i++)
                _sinTable[i] = (float)Math.Sin(i * 2.0 * Math.PI / TABLE_SIZE);
        }
        
        public float FastSin(float radians)
        {
            int idx = (int)(radians * RAD_TO_IDX) & TABLE_MASK;
            return _sinTable[idx];
        }
        
        public float FastCos(float radians)
        {
            return FastSin(radians + 1.5707963f);  // +PI/2
        }
        
        // ============ 快速反平方根（Quake III） ============
        public float FastInvSqrt(float x)
        {
            int i = BitConverter.SingleToInt32Bits(x);
            i = 0x5f3759df - (i >> 1);
            float y = BitConverter.Int32BitsToSingle(i);
            return y * (1.5f - 0.5f * x * y * y);
        }
        
        // ============ 3x3矩阵解析求逆 ============
        public void Invert3x3(double[,] m, double[,] inv)
        {
            double a = m[0,0], b = m[0,1], c = m[0,2];
            double d = m[1,0], e = m[1,1], f = m[1,2];
            double g = m[2,0], h = m[2,1], i = m[2,2];
            
            double det = a*(e*i - f*h) - b*(d*i - f*g) + c*(d*h - e*g);
            double invDet = 1.0 / det;
            
            inv[0,0] = (e*i - f*h) * invDet;
            inv[0,1] = (c*h - b*i) * invDet;
            inv[0,2] = (b*f - c*e) * invDet;
            inv[1,0] = (f*g - d*i) * invDet;
            inv[1,1] = (a*i - c*g) * invDet;
            inv[1,2] = (c*d - a*f) * invDet;
            inv[2,0] = (d*h - e*g) * invDet;
            inv[2,1] = (b*g - a*h) * invDet;
            inv[2,2] = (a*e - b*d) * invDet;
        }
        
        // ============ 气动系数三维查表 ============
        private double[,,] _clTable;
        private double[] _alphaGrid, _machGrid, _elevGrid;
        
        public void PrecomputeAeroTable(
            double[] alphas, double[] machs, double[] elevators,
            Func<double, double, double, double> clFunction)
        {
            _alphaGrid = alphas;
            _machGrid = machs;
            _elevGrid = elevators;
            _clTable = new double[alphas.Length, machs.Length, elevators.Length];
            
            for (int i = 0; i < alphas.Length; i++)
                for (int j = 0; j < machs.Length; j++)
                    for (int k = 0; k < elevators.Length; k++)
                        _clTable[i,j,k] = clFunction(alphas[i], machs[j], elevators[k]);
        }
        
        /// <summary>
        /// 三线性插值查表
        /// </summary>
        public double LookupCL(double alpha, double mach, double elev)
        {
            int i = FindIndex(_alphaGrid, alpha);
            int j = FindIndex(_machGrid, mach);
            int k = FindIndex(_elevGrid, elev);
            
            double ta = (alpha - _alphaGrid[i]) / (_alphaGrid[i+1] - _alphaGrid[i]);
            double tm = (mach - _machGrid[j]) / (_machGrid[j+1] - _machGrid[j]);
            double te = (elev - _elevGrid[k]) / (_elevGrid[k+1] - _elevGrid[k]);
            
            double c000 = _clTable[i,j,k];
            double c100 = _clTable[i+1,j,k];
            double c010 = _clTable[i,j+1,k];
            double c110 = _clTable[i+1,j+1,k];
            double c001 = _clTable[i,j,k+1];
            double c101 = _clTable[i+1,j,k+1];
            double c011 = _clTable[i,j+1,k+1];
            double c111 = _clTable[i+1,j+1,k+1];
            
            double c00 = c000*(1-ta) + c100*ta;
            double c10 = c010*(1-ta) + c110*ta;
            double c01 = c001*(1-ta) + c101*ta;
            double c11 = c011*(1-ta) + c111*ta;
            
            double c0 = c00*(1-tm) + c10*tm;
            double c1 = c01*(1-tm) + c11*tm;
            
            return c0*(1-te) + c1*te;
        }
        
        private int FindIndex(double[] grid, double value)
        {
            for (int i = 0; i < grid.Length - 1; i++)
                if (value >= grid[i] && value <= grid[i+1]) return i;
            return grid.Length - 2;
        }
        
        // ============ 蒙特卡洛并行 ============
        public double[] ParallelMonteCarlo(int iterations, Func<double> singleRun)
        {
            var results = new double[iterations];
            Parallel.For(0, iterations, i => results[i] = singleRun());
            return results;
        }
        
        // ============ 状态机位掩码 ============
        [Flags]
        public enum ShipStateFlags
        {
            None = 0,
            Docked = 1 << 0,
            Taxiing = 1 << 1,
            Cruising = 1 << 2,
            Engaging = 1 << 3,
            Evading = 1 << 4,
            Returning = 1 << 5,
            Destroyed = 1 << 6
        }
        
        public bool IsCombatState(ShipStateFlags state)
        {
            return (state & (ShipStateFlags.Engaging | ShipStateFlags.Evading)) != 0;
        }
        
        // ============ 性能对比测试 ============
        public void Benchmark()
        {
            Console.WriteLine("======== 数值优化性能对比 ========");
            Console.WriteLine();
            
            // 1. 三角函数
            InitTrigTable();
            var sw = new System.Diagnostics.Stopwatch();
            
            sw.Start();
            float sum1 = 0;
            for (int i = 0; i < 1000000; i++)
                sum1 += (float)Math.Sin(i * 0.001);
            sw.Stop();
            long mathTime = sw.ElapsedMilliseconds;
            
            sw.Restart();
            float sum2 = 0;
            for (int i = 0; i < 1000000; i++)
                sum2 += FastSin(i * 0.001f);
            sw.Stop();
            long tableTime = sw.ElapsedMilliseconds;
            
            Console.WriteLine($"三角函数: Math.Sin={mathTime}ms, 查表={tableTime}ms, 加速={mathTime/(double)Math.Max(1,tableTime):F1}x");
            
            // 2. 反平方根
            sw.Restart();
            float inv1 = 0;
            for (int i = 0; i < 1000000; i++)
                inv1 = 1.0f / (float)Math.Sqrt(i + 1);
            sw.Stop();
            long sqrtTime = sw.ElapsedMilliseconds;
            
            sw.Restart();
            float inv2 = 0;
            for (int i = 0; i < 1000000; i++)
                inv2 = FastInvSqrt(i + 1);
            sw.Stop();
            long fastSqrtTime = sw.ElapsedMilliseconds;
            
            Console.WriteLine($"反平方根: Math.Sqrt={sqrtTime}ms, QuakeIII={fastSqrtTime}ms, 加速={sqrtTime/(double)Math.Max(1,fastSqrtTime):F1}x");
            
            // 3. 查表vs在线计算
            var alphas = new[] {-10.0, -5, 0, 5, 10, 15, 20, 25, 30};
            var machs = new[] {0.3, 0.5, 0.8, 1.0, 1.2, 1.5, 2.0};
            var elevs = new[] {-20.0, -10, 0, 10, 20};
            
            PrecomputeAeroTable(alphas, machs, elevs, (a, m, e) => 2*Math.PI*a*Math.PI/180*(1+0.2*m));
            
            sw.Restart();
            double cl1 = 0;
            for (int i = 0; i < 100000; i++)
                cl1 = 2*Math.PI*(i%20)*Math.PI/180*(1+0.2*((i%7)*0.1));
            sw.Stop();
            long calcTime = sw.ElapsedMilliseconds;
            
            sw.Restart();
            double cl2 = 0;
            for (int i = 0; i < 100000; i++)
                cl2 = LookupCL(i%20-5, (i%7)*0.1+0.3, (i%5-2)*10);
            sw.Stop();
            long lookupTime = sw.ElapsedMilliseconds;
            
            Console.WriteLine($"气动系数: 在线计算={calcTime}ms, 查表插值={lookupTime}ms, 加速={calcTime/(double)Math.Max(1,lookupTime):F1}x");
        }
    }
}