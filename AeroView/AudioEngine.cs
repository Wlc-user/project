using System;
using Aero.Sim;
using NAudio.Wave;

namespace Aero.View
{
    /// <summary>
    /// 程序化合成音效系统（无外部音频文件依赖）。
    /// 通过 NAudio + WASAPI 直接合成：
    ///   1) 引擎声：低频锯齿波 + 油门调制频率/音量
    ///   2) 风噪：白噪声低通滤波 + 速度调制音量
    ///   3) 接地"砰"：短促低频脉冲
    ///   4) 失速抖动：间歇噪声
    /// </summary>
    public sealed class AudioEngine : IDisposable
    {
        private readonly WaveOutEvent waveOut;
        private readonly MixerSampleProvider mixer;
        private readonly EngineSound engine;
        private readonly WindSound wind;
        private readonly ImpactSound impact;
        private readonly StallWarning stall;
        private readonly GustSound gust;
        private readonly RainSound rain;
        private readonly StallBuffetSound buffet;
        private readonly ConfigurationSound config;

        private bool disposed;
        private float prevAltitude;
        private float prevVerticalSpeed;
        private bool firstFrame = true;

        public AudioEngine(int sampleRate = 44100)
        {
            engine = new EngineSound(sampleRate);
            wind = new WindSound(sampleRate);
            impact = new ImpactSound(sampleRate);
            stall = new StallWarning(sampleRate);
            gust = new GustSound(sampleRate);
            rain = new RainSound(sampleRate);
            buffet = new StallBuffetSound(sampleRate);
            config = new ConfigurationSound(sampleRate);

            mixer = new MixerSampleProvider(sampleRate);
            mixer.AddSource(engine);
            mixer.AddSource(wind);
            mixer.AddSource(impact);
            mixer.AddSource(stall);
            mixer.AddSource(gust);
            mixer.AddSource(rain);
            mixer.AddSource(buffet);
            mixer.AddSource(config);

            waveOut = new WaveOutEvent { DesiredLatency = 100 };
            waveOut.Init(mixer);
            waveOut.Play();

            Console.WriteLine($"[AudioEngine] 已启动合成音效 ({sampleRate}Hz, WASAPI)");
        }

        public void Update(in FlightState s)
        {
            // 接地检测
            if (!firstFrame)
            {
                if (prevAltitude > 5f && s.PosY < 2f && s.VelY < -2f)
                {
                    float strength = Math.Min(Math.Abs(prevVerticalSpeed) * 0.15f, 1f);
                    impact.Trigger(strength);
                }
            }
            prevAltitude = s.PosY;
            prevVerticalSpeed = s.VelY;
            firstFrame = false;

            // 引擎声：油门 → 频率（0.4-1.0）+ 音量
            engine.SetThrottle(s.Throttle);

            // 风噪：空速 → 音量
            wind.SetAirspeed(s.Airspeed);

            // 失速警告：α > 15° 触发间歇性警报
            stall.SetActive(s.AoADeg > 15f, s.AoADeg / 15f - 1f);
            // 失速抖振：α > 12° 开始，气流分离产生的低频抖动
            buffet.SetActive(s.AoADeg > 12f, (s.AoADeg - 12f) / 8f, s.Airspeed);
        }

        /// <summary>外部触发襟翼/起落架机械声（用户按 G/F 键时调用）</summary>
        public void PlayConfigurationChange(bool isGear)
        {
            config.Trigger(isGear);
        }

        /// <summary>外部更新天气状态（阵风强度、雨量）</summary>
        public void UpdateWeather(float gustIntensity, float rainIntensity)
        {
            gust.SetIntensity(gustIntensity);
            rain.SetIntensity(rainIntensity);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try
            {
                waveOut.Stop();
                waveOut.Dispose();
            }
            catch { }
        }
    }

    /// <summary>合成音源基类</summary>
    internal abstract class SynthSound : ISampleProvider
    {
        public WaveFormat WaveFormat { get; }
        protected readonly int sampleRate;
        protected float phase;
        protected readonly Random rng = new Random(42);

        protected SynthSound(int sampleRate, int channels = 1)
        {
            this.sampleRate = sampleRate;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, channels);
        }

        public abstract int Read(float[] buffer, int offset, int count);
    }

    /// <summary>引擎声：锯齿波 + 多次谐波 + 油门调制（O: 不同油门段不同音色）</summary>
    internal sealed class EngineSound : SynthSound
    {
        private float throttle = 0.2f;
        private float currentFreq = 60f;
        private float currentAmp = 0.1f;

        public EngineSound(int sr) : base(sr) { }

        public void SetThrottle(float t)
        {
            throttle = Math.Clamp(t, 0f, 1f);
        }

        public override int Read(float[] buffer, int offset, int count)
        {
            // 目标频率：怠速 50Hz → 满油门 220Hz
            float targetFreq = 50f + throttle * 170f;
            // 目标音量：0.05 → 0.3
            float targetAmp = 0.05f + throttle * 0.25f;

            // 平滑（一阶低通）
            currentFreq += (targetFreq - currentFreq) * 0.02f;
            currentAmp += (targetAmp - currentAmp) * 0.05f;

            for (int i = 0; i < count; i++)
            {
                phase += currentFreq / sampleRate;
                if (phase >= 1f) phase -= 1f;

                // 基础锯齿波
                float sample = (2f * phase - 1f);
                // 二次谐波
                float h2 = 0.3f * (2f * (phase * 2 % 1f) - 1f);
                // 三次谐波（O 增强：油门大时更明显，模拟涡桨多级叶片）
                float h3 = (0.15f + throttle * 0.1f) * (2f * (phase * 3 % 1f) - 1f);
                // 四次谐波（O 增强：高速涡轮哨声）
                float h4 = throttle * 0.08f * (2f * (phase * 4 % 1f) - 1f);
                // 加少量噪声（涡轮粗糙感）
                float noise = (float)(rng.NextDouble() - 0.5) * 0.05f;

                buffer[offset + i] = (sample + h2 + h3 + h4 + noise) * currentAmp;
            }
            return count;
        }
    }

    /// <summary>风噪：白噪声 + 低通滤波近似（移动平均）</summary>
    internal sealed class WindSound : SynthSound
    {
        private float airspeed;
        private float currentAmp;
        private readonly float[] lowpassBuf = new float[8];
        private int lowpassIdx;

        public WindSound(int sr) : base(sr) { }

        public void SetAirspeed(float v)
        {
            airspeed = Math.Max(0f, v);
        }

        public override int Read(float[] buffer, int offset, int count)
        {
            // 目标音量：空速 < 30 → 0；30-150 线性 0~0.4
            float targetAmp = 0f;
            if (airspeed > 30f)
            {
                targetAmp = Math.Min((airspeed - 30f) / 120f, 1f) * 0.4f;
            }
            currentAmp += (targetAmp - currentAmp) * 0.02f;

            for (int i = 0; i < count; i++)
            {
                // 白噪声
                float white = (float)(rng.NextDouble() - 0.5) * 2f;
                // 低通滤波（移动平均，模拟风声的低频特性）
                lowpassBuf[lowpassIdx] = white;
                lowpassIdx = (lowpassIdx + 1) % lowpassBuf.Length;
                float filtered = 0f;
                for (int j = 0; j < lowpassBuf.Length; j++) filtered += lowpassBuf[j];
                filtered /= lowpassBuf.Length;

                buffer[offset + i] = filtered * currentAmp;
            }
            return count;
        }
    }

    /// <summary>接地"砰"：短促低频脉冲，带指数衰减</summary>
    internal sealed class ImpactSound : SynthSound
    {
        private float envelope;     // 衰减包络 0..1
        private float intensity;    // 触发强度

        public ImpactSound(int sr) : base(sr) { }

        public void Trigger(float strength)
        {
            intensity = Math.Clamp(strength, 0f, 1f);
            envelope = 1f;
        }

        public override int Read(float[] buffer, int offset, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (envelope > 0.001f)
                {
                    // 低频正弦（80Hz）+ 噪声
                    phase += 80f / sampleRate;
                    if (phase >= 1f) phase -= 1f;
                    float sine = (float)Math.Sin(2 * Math.PI * phase);
                    float noise = (float)(rng.NextDouble() - 0.5) * 1.5f;
                    buffer[offset + i] = (sine * 0.7f + noise * 0.3f) * envelope * intensity * 0.8f;
                    // 衰减（300ms 衰减到 1/e）
                    envelope *= (float)Math.Exp(-1f / (sampleRate * 0.3f));
                }
                else
                {
                    buffer[offset + i] = 0f;
                }
            }
            return count;
        }
    }

    /// <summary>失速警告：间歇性蜂鸣</summary>
    internal sealed class StallWarning : SynthSound
    {
        private bool active;
        private float severity;
        private float beepPhase;     // 蜂鸣启停周期
        private float beepFreq = 800f;

        public StallWarning(int sr) : base(sr) { }

        public void SetActive(bool on, float severity)
        {
            active = on;
            this.severity = Math.Clamp(severity, 0f, 1f);
        }

        public override int Read(float[] buffer, int offset, int count)
        {
            if (!active)
            {
                Array.Clear(buffer, offset, count);
                return count;
            }

            // 蜂鸣频率随严重程度升高（800-1500Hz）
            float targetFreq = 800f + severity * 700f;
            beepFreq += (targetFreq - beepFreq) * 0.05f;

            // 蜂鸣间隔随严重程度缩短（0.3s 响 / 0.3-1.0s 停）
            float beepOn = 0.3f;
            float beepOff = 1.0f - severity * 0.7f;
            float period = beepOn + beepOff;

            for (int i = 0; i < count; i++)
            {
                beepPhase += 1f / sampleRate;
                if (beepPhase >= period) beepPhase -= period;

                bool inBeep = beepPhase < beepOn;
                if (inBeep)
                {
                    phase += beepFreq / sampleRate;
                    if (phase >= 1f) phase -= 1f;
                    buffer[offset + i] = (float)Math.Sin(2 * Math.PI * phase) * 0.25f;
                }
                else
                {
                    buffer[offset + i] = 0f;
                }
            }
            return count;
        }
    }

    // ============== R: 阵风呼啸声 ==============
    // 阵风时风挡被冲击的呼啸声：白噪声 + 带通（200-800Hz）+ 强度调制
    internal sealed class GustSound : SynthSound
    {
        private float intensity;
        private float currentAmp;
        private readonly float[] bandBuf = new float[4];
        private int bandIdx;

        public GustSound(int sr) : base(sr) { }

        public void SetIntensity(float i)
        {
            intensity = Math.Clamp(i, 0f, 1f);
        }

        public override int Read(float[] buffer, int offset, int count)
        {
            float targetAmp = intensity * 0.6f;
            currentAmp += (targetAmp - currentAmp) * 0.05f;

            for (int i = 0; i < count; i++)
            {
                // 白噪声
                float white = (float)(rng.NextDouble() - 0.5) * 2f;
                // 简单带通：先低通（移动平均）
                bandBuf[bandIdx] = white;
                bandIdx = (bandIdx + 1) % bandBuf.Length;
                float lp = 0f;
                for (int j = 0; j < bandBuf.Length; j++) lp += bandBuf[j];
                lp /= bandBuf.Length;
                // 高通：减去更低通的低通
                float lp2 = (bandBuf[0] + bandBuf[1] + bandBuf[2] + bandBuf[3]) * 0.25f;
                float bp = lp - lp2 * 0.5f;

                buffer[offset + i] = bp * currentAmp * 2f;
            }
            return count;
        }
    }

    // ============== Q: 雨声（密集白噪声低通）==============
    internal sealed class RainSound : SynthSound
    {
        private float intensity;
        private float currentAmp;
        private readonly float[] lpBuf = new float[16];
        private int lpIdx;

        public RainSound(int sr) : base(sr) { }

        public void SetIntensity(float i)
        {
            intensity = Math.Clamp(i, 0f, 1f);
        }

        public override int Read(float[] buffer, int offset, int count)
        {
            float targetAmp = intensity * 0.3f;
            currentAmp += (targetAmp - currentAmp) * 0.05f;

            for (int i = 0; i < count; i++)
            {
                // 高频白噪声（雨打风挡的特征）
                float white = (float)(rng.NextDouble() - 0.5) * 2f;
                // 极轻低通（保留高频为主）
                lpBuf[lpIdx] = white;
                lpIdx = (lpIdx + 1) % lpBuf.Length;
                float out_ = white * 0.8f + lpBuf[lpIdx] * 0.2f;

                buffer[offset + i] = out_ * currentAmp;
            }
            return count;
        }
    }

    /// <summary>简单混音器：叠加多个音源</summary>
    internal sealed class MixerSampleProvider : ISampleProvider
    {
        private readonly System.Collections.Generic.List<ISampleProvider> sources = new();
        public WaveFormat WaveFormat { get; }

        public MixerSampleProvider(int sampleRate)
        {
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1);
        }

        public void AddSource(ISampleProvider source)
        {
            if (!source.WaveFormat.Equals(WaveFormat))
                throw new ArgumentException("音源格式与混音器不匹配");
            sources.Add(source);
        }

        public int Read(float[] buffer, int offset, int count)
        {
            // 清零
            Array.Clear(buffer, offset, count);
            if (sources.Count == 0) return count;

            float[] temp = new float[count];
            foreach (var src in sources)
            {
                int read = src.Read(temp, 0, count);
                for (int i = 0; i < read; i++)
                {
                    buffer[offset + i] += temp[i];
                }
            }

            // 防止削波
            for (int i = 0; i < count; i++)
            {
                float v = buffer[offset + i];
                if (v > 1f) buffer[offset + i] = 1f;
                else if (v < -1f) buffer[offset + i] = -1f;
            }
            return count;
        }
    }

    // ============== T: 失速抖振音（低频机身振动）==============
    // 气流分离时机身低频抖动：100-150Hz 不规则振动 + 噪声
    internal sealed class StallBuffetSound : SynthSound
    {
        private float severity;
        private float airspeed;
        private float currentAmp;

        public StallBuffetSound(int sr) : base(sr) { }

        public void SetActive(bool on, float severity, float airspeed)
        {
            this.severity = on ? Math.Clamp(severity, 0f, 1f) : 0f;
            this.airspeed = airspeed;
        }

        public override int Read(float[] buffer, int offset, int count)
        {
            float targetAmp = severity * Math.Clamp(airspeed / 80f, 0f, 1.5f) * 0.3f;
            currentAmp += (targetAmp - currentAmp) * 0.1f;

            for (int i = 0; i < count; i++)
            {
                // 100Hz 基础振动 + 不规则噪声调制
                phase += 110f / sampleRate;
                if (phase >= 1f) phase -= 1f;
                float baseVibe = (float)Math.Sin(2 * Math.PI * phase);
                // 加不规则噪声（模拟气流分离的湍流抖动）
                float turbulence = (float)(rng.NextDouble() - 0.5) * 1.5f;
                // 调幅：噪声包络
                float mod = 0.5f + 0.5f * (float)Math.Sin(phase * 7.3);
                buffer[offset + i] = (baseVibe * 0.6f + turbulence * 0.4f * mod) * currentAmp;
            }
            return count;
        }
    }

    // ============== P: 襟翼/起落架机械声 ==============
    // 触发式电机声：低频嗡嗡 + 机械咔嗒
    internal sealed class ConfigurationSound : SynthSound
    {
        private float envelope;       // 衰减包络
        private bool isGear;          // 起落架 vs 襟翼
        private float motorFreq;

        public ConfigurationSound(int sr) : base(sr) { }

        public void Trigger(bool gear)
        {
            isGear = gear;
            envelope = 1f;
            motorFreq = gear ? 60f : 120f;   // 起落架低频，襟翼高频
        }

        public override int Read(float[] buffer, int offset, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (envelope > 0.001f)
                {
                    // 电机嗡嗡声（基础正弦）
                    phase += motorFreq / sampleRate;
                    if (phase >= 1f) phase -= 1f;
                    float motor = (float)Math.Sin(2 * Math.PI * phase) * 0.4f;
                    // 加噪声（机械摩擦）
                    float noise = (float)(rng.NextDouble() - 0.5) * 0.4f;
                    // 包络：前 0.5s 渐强，后 1.5s 衰减
                    float envShape = envelope > 0.8f ? (1f - envelope) * 5f : envelope;
                    buffer[offset + i] = (motor + noise) * envShape * 0.4f;
                    envelope *= (float)Math.Exp(-1f / (sampleRate * 1.5f));
                }
                else
                {
                    buffer[offset + i] = 0f;
                }
            }
            return count;
        }
    }
}
