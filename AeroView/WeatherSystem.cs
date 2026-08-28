using System;
using Aero.Sim;

namespace Aero.View
{
    /// <summary>
    /// 简化天气系统（AeroView 端，无 AeroSim 改动）
    ///   - gust：阵风强度（0..1），每 8-15 秒一次阵风事件
    ///   - turbulence：湍流强度（0..1），由 gust 派生（高频扰动）
    ///   - rainIntensity：雨量（0..1），天气模式预设
    ///   - visibility：能见度（米），影响雾效
    ///
    /// 注：这是纯视觉层的"Flash 式"天气模拟。如果要让阵风真正影响飞行力学，
    /// 需要在 AeroSim 端读取这个时间序列，把 gust 作为额外风力叠加到气动力上。
    /// </summary>
    public sealed class WeatherSystem
    {
        public enum WeatherMode
        {
            Clear,         // 晴朗（无雨，偶有轻微阵风）
            Cloudy,        // 多云（无雨，阵风中等）
            Rainy,         // 小雨（雨量 0.5，能见度下降）
            Storm          // 暴雨（雨量 1.0，强阵风）
        }

        public WeatherMode Mode { get; private set; } = WeatherMode.Clear;

        // 当前帧输出
        public float Gust { get; private set; }         // 0..1，阵风瞬时强度
        public float Turbulence { get; private set; }  // 0..1，湍流强度
        public float RainIntensity { get; private set; }  // 0..1
        public float Visibility { get; private set; } = 10000f;   // 米

        // 阵风事件状态
        private double nextGustTime = 5.0;
        private double gustEndTime;
        private float gustPeak;
        private readonly Random rng = new Random(0xA1B2);

        // 雨滴粒子（屏幕空间）
        public const int RainDropMax = 300;
        public readonly float[] RainX = new float[RainDropMax];
        public readonly float[] RainY = new float[RainDropMax];
        public readonly float[] RainSpeed = new float[RainDropMax];
        public readonly float[] RainLen = new float[RainDropMax];
        private bool rainInited;

        public void SetMode(WeatherMode mode)
        {
            Mode = mode;
            switch (mode)
            {
                case WeatherMode.Clear:
                    RainIntensity = 0f; Visibility = 12000f;
                    break;
                case WeatherMode.Cloudy:
                    RainIntensity = 0f; Visibility = 8000f;
                    break;
                case WeatherMode.Rainy:
                    RainIntensity = 0.5f; Visibility = 4000f;
                    break;
                case WeatherMode.Storm:
                    RainIntensity = 1.0f; Visibility = 1500f;
                    break;
            }
            Console.WriteLine($"[Weather] 模式={mode}, 雨={RainIntensity:F2}, 能见度={Visibility:F0}m");
        }

        public void Update(double simTimeMs, float dt)
        {
            double t = simTimeMs * 0.001;

            // === 阵风事件 ===
            if (t > nextGustTime)
            {
                // 触发新阵风
                gustEndTime = t + 0.8 + rng.NextDouble() * 1.5;
                gustPeak = 0.4f + (float)rng.NextDouble() * 0.5f;
                if (Mode == WeatherMode.Storm) gustPeak = Math.Min(1f, gustPeak * 1.5f);
                nextGustTime = t + 6.0 + rng.NextDouble() * 9.0;
            }

            if (t < gustEndTime)
            {
                // 阵风包络（钟形）
                double dur = gustEndTime - (nextGustTime - 6.0 - rng.NextDouble() * 9.0);  // 简化
                double progress = (gustEndTime - t) / 1.5;
                float env = (float)Math.Sin(progress * Math.PI);
                env = Math.Clamp(env, 0f, 1f);
                Gust = gustPeak * env;
            }
            else
            {
                Gust *= (1f - dt * 2f);   // 衰减
            }

            // 湍流：gust + 高频抖动
            float baseTurb = Mode == WeatherMode.Storm ? 0.6f :
                             Mode == WeatherMode.Rainy ? 0.3f :
                             Mode == WeatherMode.Cloudy ? 0.15f : 0.05f;
            float jitter = (float)(rng.NextDouble() - 0.5) * 2f;
            Turbulence = Math.Clamp(baseTurb + Gust * 0.5f + jitter * 0.1f, 0f, 1f);

            // === 雨滴粒子（屏幕空间，仅下雨时活跃）===
            if (RainIntensity > 0.01f)
            {
                if (!rainInited) InitRain();
                UpdateRain(dt);
            }
        }

        private void InitRain()
        {
            for (int i = 0; i < RainDropMax; i++)
            {
                RainX[i] = (float)rng.NextDouble();
                RainY[i] = (float)rng.NextDouble();
                RainSpeed[i] = 0.8f + (float)rng.NextDouble() * 0.5f;
                RainLen[i] = 0.02f + (float)rng.NextDouble() * 0.04f;
            }
            rainInited = true;
        }

        private void UpdateRain(float dt)
        {
            for (int i = 0; i < RainDropMax; i++)
            {
                // 雨滴下落（屏幕归一化坐标）
                RainY[i] -= RainSpeed[i] * dt;
                // 风影响 X 漂移（飞行时风挡相对运动）
                RainX[i] -= 0.1f * dt * (1f + Gust);
                // 出界则重置到顶部
                if (RainY[i] < 0f)
                {
                    RainY[i] = 1f;
                    RainX[i] = (float)rng.NextDouble();
                }
                if (RainX[i] < 0f) RainX[i] += 1f;
            }
        }
    }
}
