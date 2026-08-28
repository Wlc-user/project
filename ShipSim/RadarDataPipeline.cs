using System;
using System.Collections.Generic;
using System.Linq;

namespace ShipSim
{
    /// <summary>
    /// 雷达数据处理管线
    /// 原始观测 → 去噪 → 卡尔曼 → 曲率 → 特征
    /// </summary>
    public class RadarDataPipeline
    {
        // ============ 1. 滑动平均去噪 ============
        public double[] Denoise(double[] raw, int windowSize)
        {
            var result = new double[raw.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                int start = Math.Max(0, i - windowSize / 2);
                int end = Math.Min(raw.Length - 1, i + windowSize / 2);
                result[i] = raw.Skip(start).Take(end - start + 1).Average();
            }
            return result;
        }
        
        // ============ 2. α-β滤波（简化卡尔曼） ============
        public class AlphaBetaFilter
        {
            private double _alpha = 0.3;  // 位置平滑
            private double _beta = 0.1;   // 速度平滑
            
            private double _x, _y, _z;
            private double _vx, _vy, _vz;
            private bool _initialized = false;
            
            public void Update(double obsX, double obsY, double obsZ, double dt)
            {
                if (!_initialized)
                {
                    _x = obsX; _y = obsY; _z = obsZ;
                    _vx = 0; _vy = 0; _vz = 0;
                    _initialized = true;
                    return;
                }
                
                // 预测
                double px = _x + _vx * dt;
                double py = _y + _vy * dt;
                double pz = _z + _vz * dt;
                
                // 更新
                _x = px + _alpha * (obsX - px);
                _y = py + _alpha * (obsY - py);
                _z = pz + _alpha * (obsZ - pz);
                
                _vx += _beta / dt * (obsX - px);
                _vy += _beta / dt * (obsY - py);
                _vz += _beta / dt * (obsZ - pz);
            }
            
            public (double x, double y, double z, double vx, double vy, double vz) GetState()
            {
                return (_x, _y, _z, _vx, _vy, _vz);
            }
        }
        
        // ============ 3. 孤立点剔除 ============
        public List<double> RemoveOutliers(List<double> values, double threshold = 2.5)
        {
            double mean = values.Average();
            double std = StdDev(values);
            return values.Where(v => Math.Abs(v - mean) < threshold * std).ToList();
        }
        
        private double StdDev(List<double> values)
        {
            double mean = values.Average();
            double sumSq = values.Sum(v => (v - mean) * (v - mean));
            return Math.Sqrt(sumSq / values.Count);
        }
        
        // ============ 4. 平滑后计算转弯率 ============
        public double SmoothedTurnRate(List<(double x, double y, double z)> smoothedPositions, double dt)
        {
            int n = smoothedPositions.Count;
            if (n < 3) return 0;
            
            double totalAngle = 0;
            for (int i = 1; i < n - 1; i++)
            {
                double dx1 = smoothedPositions[i].x - smoothedPositions[i-1].x;
                double dy1 = smoothedPositions[i].y - smoothedPositions[i-1].y;
                double dz1 = smoothedPositions[i].z - smoothedPositions[i-1].z;
                
                double dx2 = smoothedPositions[i+1].x - smoothedPositions[i].x;
                double dy2 = smoothedPositions[i+1].y - smoothedPositions[i].y;
                double dz2 = smoothedPositions[i+1].z - smoothedPositions[i].z;
                
                double dot = dx1*dx2 + dy1*dy2 + dz1*dz2;
                double mag1 = Math.Sqrt(dx1*dx1 + dy1*dy1 + dz1*dz1);
                double mag2 = Math.Sqrt(dx2*dx2 + dy2*dy2 + dz2*dz2);
                
                if (mag1 > 0 && mag2 > 0)
                {
                    double cosAngle = Math.Clamp(dot / (mag1 * mag2), -1, 1);
                    totalAngle += Math.Acos(cosAngle);
                }
            }
            
            double totalTime = (n - 2) * dt;
            return totalAngle / totalTime * 180 / Math.PI;
        }
        
        // ============ 5. 完整处理链 ============
        public void RunPipelineDemo()
        {
            Console.WriteLine("======== 雷达数据处理管线 ========");
            Console.WriteLine();
            
            var rand = new Random(42);
            
            // 模拟原始观测（直线飞行+噪声）
            double trueSpeed = 500;
            double heading = Math.Atan2(-300, -400);  // 方向角
            
            int frames = 20;
            var rawPositions = new List<(double x, double y, double z, double t)>();
            var noisyPositions = new List<(double x, double y, double z)>();
            
            Console.WriteLine("-- 原始观测（含噪声） --");
            Console.WriteLine($"{"帧",-4} {"X(m)",-10} {"Y(m)",-10} {"Z(m)",-10} {"噪声偏移"}");
            
            for (int i = 0; i < frames; i++)
            {
                double t = i * 0.5;
                double tx = 50000 + trueSpeed * Math.Cos(heading) * t;
                double ty = 30000 + trueSpeed * Math.Sin(heading) * t;
                double tz = 8000;
                
                // 加噪声（±50m）
                double nx = tx + (rand.NextDouble() - 0.5) * 100;
                double ny = ty + (rand.NextDouble() - 0.5) * 100;
                double nz = tz + (rand.NextDouble() - 0.5) * 100;
                
                noisyPositions.Add((nx, ny, nz));
                double offset = Math.Sqrt((nx-tx)*(nx-tx) + (ny-ty)*(ny-ty) + (nz-tz)*(nz-tz));
                Console.WriteLine($"帧{i,-4} {nx,-10:F0} {ny,-10:F0} {nz,-10:F0} {offset:F0}m");
            }
            
            Console.WriteLine();
            
            // === 去噪（滑动平均） ===
            var xs = noisyPositions.Select(p => p.x).ToArray();
            var ys = noisyPositions.Select(p => p.y).ToArray();
            var zs = noisyPositions.Select(p => p.z).ToArray();
            
            var smoothedXs = Denoise(xs, 5);
            var smoothedYs = Denoise(ys, 5);
            var smoothedZs = Denoise(zs, 5);
            
            Console.WriteLine("-- 去噪后（滑动平均5帧） --");
            Console.WriteLine($"{"帧",-4} {"X(m)",-10} {"Y(m)",-10} {"Z(m)",-10}");
            for (int i = 0; i < frames; i++)
                Console.WriteLine($"帧{i,-4} {smoothedXs[i],-10:F0} {smoothedYs[i],-10:F0} {smoothedZs[i],-10:F0}");
            
            Console.WriteLine();
            
            // === α-β滤波 ===
            var filter = new AlphaBetaFilter();
            var filteredPositions = new List<(double x, double y, double z)>();
            
            for (int i = 0; i < frames; i++)
            {
                filter.Update(smoothedXs[i], smoothedYs[i], smoothedZs[i], 0.5);
                var state = filter.GetState();
                filteredPositions.Add((state.x, state.y, state.z));
            }
            
            Console.WriteLine("-- α-β滤波后 --");
            Console.WriteLine($"{"帧",-4} {"X(m)",-10} {"Y(m)",-10} {"Z(m)",-10} {"速度(m/s)"}");
            for (int i = 0; i < frames; i += 3)
            {
                var state = filter.GetState();
                Console.WriteLine($"帧{i,-4} {filteredPositions[i].x,-10:F0} {filteredPositions[i].y,-10:F0} {filteredPositions[i].z,-10:F0} {Math.Sqrt(state.vx*state.vx + state.vy*state.vy + state.vz*state.vz):F0}");
            }
            
            Console.WriteLine();
            
            // === 平滑后转弯率 ===
            double rawTurnRate = SmoothedTurnRate(noisyPositions, 0.5);
            double filteredTurnRate = SmoothedTurnRate(filteredPositions, 0.5);
            
            Console.WriteLine("-- 转弯率对比 --");
            Console.WriteLine($"原始噪声数据: {rawTurnRate:F1} deg/s (伪曲率)");
            Console.WriteLine($"滤波后数据:   {filteredTurnRate:F1} deg/s (真实≈0)");
            Console.WriteLine();
            
            // === 最终速度估计 ===
            var finalState = filter.GetState();
            double estimatedSpeed = Math.Sqrt(finalState.vx*finalState.vx + finalState.vy*finalState.vy + finalState.vz*finalState.vz);
            
            Console.WriteLine("-- 最终估计 --");
            Console.WriteLine($"真实速度: {trueSpeed}F0 m/s");
            Console.WriteLine($"估计速度: {estimatedSpeed:F0} m/s");
            Console.WriteLine($"误差: {Math.Abs(estimatedSpeed - trueSpeed):F0} m/s");
            Console.WriteLine($"转弯率: {filteredTurnRate:F1} deg/s (真实0)");
        }
    }
}