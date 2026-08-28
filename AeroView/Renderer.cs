using System;
using System.Collections.Generic;
using Aero.Sim;
using OpenTK.Mathematics;

namespace Aero.View
{
    /// <summary>
    /// 渲染器：用 OpenGL 固定管线（compatibility profile）画飞机、网格、坐标轴、轨迹。
    /// 通过 Gl 类直接 P/Invoke opengl32.dll，不依赖 OpenTK.Graphics 的 GL 绑定。
    ///
    /// 坐标系：与 AeroSim 一致——
    ///   - 世界 X 向东（屏幕右）
    ///   - 世界 Y 向上
    ///   - 世界 Z 向南（屏幕外）
    ///   - 飞机机头朝 +X 时 quat ≈ Euler(0,-90,0)
    /// </summary>
    public sealed class Renderer
    {
        private const float GridHalf = 500f;
        private const float GridStep = 50f;

        // 轨迹：环形缓冲，最多 TrailMax 个点
        private const int TrailMax = 600;
        private readonly List<Vector3> trail = new List<Vector3>(TrailMax + 1);
        private Vector3 lastSamplePos = new Vector3(float.NaN);

        public void Render(in FlightState s)
        {
            DrawGrid();
            DrawWorldAxes();
            UpdateTrail(in s);
            DrawTrail();
            UpdateContrail(in s);
            DrawContrail(in s);
            DrawShadow(s);
            DrawAltitudeLine(s);
            DrawVelocityVector(s);
            DrawAircraft(s);
            DrawEngineFlame(s);
        }

        /// <summary>
        /// 屏幕空间特效：速度线 + 暗角 + Mini-map
        /// 在 3D 渲染完后调用（已切回正交投影）
        /// </summary>
        // 拉烟粒子（环形缓冲）
        private const int ContrailMax = 200;
        private readonly Vector3[] contrail = new Vector3[ContrailMax];
        private int contrailHead;
        private int contrailCount;
        private Vector3 lastContrailPos = new Vector3(float.NaN);

        private void UpdateContrail(in FlightState s)
        {
            Vector3 p = new Vector3(s.PosX, s.PosY, s.PosZ);
            // 高度 > 5000m（高湿度凝结）或油门 > 0.7
            bool emit = (s.PosY > 5000f) || (s.Throttle > 0.7f);
            if (!emit) { contrailCount = 0; return; }

            if (float.IsNaN(lastContrailPos.X) || (p - lastContrailPos).LengthSquared > 16f)
            {
                contrail[contrailHead] = p;
                contrailHead = (contrailHead + 1) % ContrailMax;
                if (contrailCount < ContrailMax) contrailCount++;
                lastContrailPos = p;
            }
        }

        private void DrawContrail(in FlightState s)
        {
            if (contrailCount < 2) return;
            Gl.glLineWidth(3f);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.glBegin(Gl.GL_LINE_STRIP);
            for (int i = 0; i < contrailCount; i++)
            {
                int idx = (contrailHead - contrailCount + i + ContrailMax) % ContrailMax;
                float t = (float)i / contrailCount;
                // 白色，越旧越透明
                Gl.glColor4f(1f, 1f, 1f, 0.6f * t);
                Gl.glVertex3f(contrail[idx].X, contrail[idx].Y, contrail[idx].Z);
            }
            Gl.glEnd();
            Gl.glLineWidth(1f);
        }

        // ============== E: 引擎尾焰 ==============
        // 油门大时飞机尾部画一团橙色发光
        private void DrawEngineFlame(in FlightState s)
        {
            if (s.Throttle < 0.3f) return;

            Quaternion q = new Quaternion(s.QuatX, s.QuatY, s.QuatZ, s.QuatW);
            Matrix3 m = Matrix3.CreateFromQuaternion(q);
            Vector3 pos = new Vector3(s.PosX, s.PosY, s.PosZ);
            // 飞机尾部 -X 方向 4m 处
            Vector3 tailLocal = new Vector3(-4f, 0f, 0f);
            Vector3 tailWorld = pos + m * tailLocal;
            Vector3 back = m * new Vector3(-1f, 0f, 0f);  // 飞机后方
            Vector3 up = m * Vector3.UnitY;

            float flameLen = 1f + s.Throttle * 3f;
            float flameR = 0.4f + s.Throttle * 0.6f;

            Gl.glPushMatrix();
            Gl.glTranslatef(tailWorld.X, tailWorld.Y, tailWorld.Z);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE);    // 加色混合（发光感）
            Gl.glBegin(Gl.GL_TRIANGLES);
            // 火焰三角片：从尾部向后延伸
            float baseY = flameR, tipY = -flameLen + 0.5f;
            // 外焰（橙色）
            Gl.glColor4f(1f, 0.4f, 0.1f, 0.7f * s.Throttle);
            Gl.glVertex3f(0, 0, 0);
            Gl.glVertex3f(-flameLen, baseY, 0);
            Gl.glVertex3f(-flameLen, 0, baseY);
            Gl.glVertex3f(0, 0, 0);
            Gl.glVertex3f(-flameLen, 0, baseY);
            Gl.glVertex3f(-flameLen, -baseY, 0);
            Gl.glVertex3f(0, 0, 0);
            Gl.glVertex3f(-flameLen, -baseY, 0);
            Gl.glVertex3f(-flameLen, 0, -baseY);
            Gl.glVertex3f(0, 0, 0);
            Gl.glVertex3f(-flameLen, 0, -baseY);
            Gl.glVertex3f(-flameLen, baseY, 0);
            // 内焰（黄白）
            Gl.glColor4f(1f, 1f, 0.6f, 0.9f * s.Throttle);
            float innerLen = flameLen * 0.6f;
            float innerR = flameR * 0.5f;
            Gl.glVertex3f(0, 0, 0);
            Gl.glVertex3f(-innerLen, innerR, 0);
            Gl.glVertex3f(-innerLen, 0, innerR);
            Gl.glVertex3f(0, 0, 0);
            Gl.glVertex3f(-innerLen, 0, innerR);
            Gl.glVertex3f(-innerLen, -innerR, 0);
            Gl.glVertex3f(0, 0, 0);
            Gl.glVertex3f(-innerLen, -innerR, 0);
            Gl.glVertex3f(-innerLen, 0, -innerR);
            Gl.glVertex3f(0, 0, 0);
            Gl.glVertex3f(-innerLen, 0, -innerR);
            Gl.glVertex3f(-innerLen, innerR, 0);
            Gl.glEnd();
            Gl.glDisable(Gl.GL_BLEND);
            Gl.glPopMatrix();
        }

        // ============== K: 太阳眩光 ==============
        // 飞机朝太阳方向时屏幕过曝（屏幕空间径向渐变）
        // 太阳位置：固定在世界 (-500, 800, -1500) 方向（向左上后方）
        private static readonly Vector3 SunDir = new Vector3(-0.3f, 0.6f, -0.9f).Normalized();

        public void RenderScreenSpace(in FlightState s, int vw, int vh, VisualFeedback feedback, WeatherSystem? weather = null)
        {
            DrawSpeedLines(in s, vw, vh, feedback);
            DrawVignette(vw, vh, feedback);
            DrawSunGlare(in s, vw, vh);
            DrawMotionBlur(vw, vh, feedback);
            if (weather != null) DrawRain(vw, vh, weather);
            DrawMiniMap(in s, vw, vh);
        }

        // ============== Q: 雨滴效果（屏幕空间）==============
        private void DrawRain(int vw, int vh, WeatherSystem weather)
        {
            if (weather.RainIntensity < 0.01f) return;

            // 实际绘制的雨滴数（按强度）
            int dropCount = (int)(WeatherSystem.RainDropMax * weather.RainIntensity);
            if (dropCount < 2) return;

            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.glOrtho(0, vw, 0, vh, -1, 1);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.Disable(Gl.GL_DEPTH_TEST);
            Gl.Disable(Gl.GL_TEXTURE_2D);
            Gl.Enable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.glLineWidth(1f);

            // 风挡倾角：雨滴略向右下倾斜
            float skew = 0.25f + weather.Gust * 0.5f;

            Gl.glBegin(Gl.GL_LINES);
            Gl.glColor4f(0.6f, 0.7f, 1f, 0.5f * weather.RainIntensity);
            for (int i = 0; i < dropCount; i++)
            {
                float x = weather.RainX[i] * vw;
                float y = weather.RainY[i] * vh;
                float len = weather.RainLen[i] * Math.Min(vw, vh);
                Gl.glVertex2f(x, y);
                Gl.glVertex2f(x + skew * len, y - len);
            }
            Gl.glEnd();

            // 暴雨时屏幕雾化（轻度白雾）
            if (weather.RainIntensity > 0.7f)
            {
                Gl.glColor4f(0.7f, 0.75f, 0.8f, (weather.RainIntensity - 0.7f) * 0.4f);
                Gl.glBegin(Gl.GL_QUADS);
                Gl.glVertex2f(0, 0); Gl.glVertex2f(vw, 0);
                Gl.glVertex2f(vw, vh); Gl.glVertex2f(0, vh);
                Gl.glEnd();
            }

            Gl.glDisable(Gl.GL_BLEND);
            Gl.Enable(Gl.GL_DEPTH_TEST);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
        }

        private void DrawSunGlare(in FlightState s, int vw, int vh)
        {
            // 飞机前向与世界太阳方向的夹角
            Quaternion q = new Quaternion(s.QuatX, s.QuatY, s.QuatZ, s.QuatW);
            Vector3 fwd = q * Vector3.UnitZ;
            float dot = Vector3.Dot(fwd.Normalized(), SunDir);

            // 朝太阳时 dot > 0.5 开始过曝
            if (dot < 0.4f) return;
            float intensity = Math.Clamp((dot - 0.4f) / 0.5f, 0f, 1f);

            // 屏幕中央偏太阳方向画一个大的径向发光圆
            // 简化：太阳投影到屏幕中心略偏移
            Vector2 center = new Vector2(vw * 0.5f + SunDir.X * 100f, vh * 0.5f + SunDir.Y * 100f);
            int maxR = Math.Max(vw, vh);

            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.glOrtho(0, vw, 0, vh, -1, 1);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.Disable(Gl.GL_DEPTH_TEST);
            Gl.Enable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE);    // 加色（发光）

            // 画 5 层渐变圆（从外到内）
            for (int i = 5; i >= 1; i--)
            {
                float r = maxR * 0.3f * i / 5f;
                float alpha = intensity * 0.15f * (6 - i) / 5f;
                Gl.glColor4f(1f, 0.95f, 0.8f, alpha);
                Gl.glBegin(Gl.GL_TRIANGLE_FAN);
                Gl.glVertex2f(center.X, center.Y);
                const int segs = 24;
                for (int j = 0; j <= segs; j++)
                {
                    float a = j * MathF.PI * 2 / segs;
                    Gl.glVertex2f(center.X + MathF.Cos(a) * r, center.Y + MathF.Sin(a) * r);
                }
                Gl.glEnd();
            }
            Gl.glDisable(Gl.GL_BLEND);
            Gl.Enable(Gl.GL_DEPTH_TEST);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
        }

        // ============== B: 运动模糊（近似）==============
        // 高角速度时屏幕中央叠加径向条纹（不是真模糊，但视觉冲击类似）
        private void DrawMotionBlur(int vw, int vh, VisualFeedback feedback)
        {
            // 仅在高 G 时叠加（黑视也意味着高角速度）
            float intensity = feedback.BlackoutIntensity * 0.5f;
            if (intensity < 0.05f) return;

            // 4 条径向条纹（从中心向外辐射）
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.glOrtho(0, vw, 0, vh, -1, 1);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.Disable(Gl.GL_DEPTH_TEST);
            Gl.Enable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);

            Vector2 center = new Vector2(vw * 0.5f, vh * 0.5f);
            int len = Math.Max(vw, vh);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * MathF.PI / 4;
                Vector2 dir = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                Gl.glColor4f(0.5f, 0.5f, 0.6f, intensity * 0.3f);
                Gl.glBegin(Gl.GL_QUADS);
                Vector2 p1 = center + dir * 30f;
                Vector2 p2 = center - dir * 30f;
                Vector2 perp = new Vector2(-dir.Y, dir.X) * 5f;
                Gl.glVertex2f(p1.X + perp.X, p1.Y + perp.Y);
                Gl.glVertex2f(p1.X - perp.X, p1.Y - perp.Y);
                Gl.glVertex2f(p2.X - perp.X, p2.Y - perp.Y);
                Gl.glVertex2f(p2.X + perp.X, p2.Y + perp.Y);
                Gl.glEnd();
            }
            Gl.glDisable(Gl.GL_BLEND);
            Gl.Enable(Gl.GL_DEPTH_TEST);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
        }

        // ============== A: 速度线粒子（屏幕周边向后飞的线段）==============
        private const int SpeedLineCount = 80;
        private readonly Vector2[] speedLines = new Vector2[SpeedLineCount];
        private readonly float[] speedLineLen = new float[SpeedLineCount];
        private bool speedLinesInited;

        private void InitSpeedLines(int vw, int vh)
        {
            var rng = new Random(7);
            for (int i = 0; i < SpeedLineCount; i++)
            {
                speedLines[i] = new Vector2(rng.Next(vw), rng.Next(vh));
                speedLineLen[i] = 10f + (float)rng.NextDouble() * 40f;
            }
            speedLinesInited = true;
        }

        // 速度线：高速时屏幕周边出现向后飞（朝屏幕中心相反方向）的短线
        private void DrawSpeedLines(in FlightState s, int vw, int vh, VisualFeedback feedback)
        {
            if (!speedLinesInited) InitSpeedLines(vw, vh);

            // 速度阈值：80 m/s 开始，220 m/s 满强度
            float intensity = Math.Clamp((s.Airspeed - 80f) / 140f, 0f, 1f);
            if (intensity < 0.05f) return;

            // 飞机速度方向在屏幕中的投影（用相机视图矩阵的逆）
            // 简化：用相对屏幕中心的方向
            Vector2 center = new Vector2(vw * 0.5f, vh * 0.5f);
            // 飞机在屏幕中心附近，所以速度线应该从中心向外辐射
            float dt = 1f / 60f;
            float speed = 200f + intensity * 600f;

            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.glOrtho(0, vw, 0, vh, -1, 1);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.Disable(Gl.GL_DEPTH_TEST);
            Gl.Disable(Gl.GL_TEXTURE_2D);
            Gl.Enable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.glLineWidth(1f);

            Gl.glBegin(Gl.GL_LINES);
            for (int i = 0; i < SpeedLineCount; i++)
            {
                Vector2 p = speedLines[i];
                Vector2 dir = (p - center);
                float len = dir.Length;
                if (len < 1f) { dir = Vector2.UnitX; len = 1f; }
                dir /= len;
                // 远离中心移动
                p += dir * speed * dt;
                // 出界则重置到中心附近
                if (p.X < -50 || p.X > vw + 50 || p.Y < -50 || p.Y > vh + 50)
                {
                    var rng = new Random(i + (int)(s.TimeMs % 65536.0));
                    // 重置在距中心 0.4-0.6 的环形带
                    double angle = rng.NextDouble() * Math.PI * 2.0;
                    float radius = Math.Min(vw, vh) * (0.4f + (float)rng.NextDouble() * 0.2f);
                    p = center + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * radius;
                }
                speedLines[i] = p;

                float lineLen = speedLineLen[i] * intensity;
                Vector2 tail = p - dir * lineLen;
                // 透明度由强度决定
                float alpha = intensity * 0.6f;
                Gl.glColor4f(0.8f, 0.9f, 1f, alpha);
                Gl.glVertex2f(tail.X, tail.Y);
                Gl.glColor4f(0.8f, 0.9f, 1f, 0f);
                Gl.glVertex2f(p.X, p.Y);
            }
            Gl.glEnd();
            Gl.glLineWidth(1f);

            Gl.Disable(Gl.GL_BLEND);
            Gl.Enable(Gl.GL_DEPTH_TEST);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
        }

        // ============== C: 径向暗角（加速度大时屏幕周边变暗，聚焦感）==============
        private void DrawVignette(int vw, int vh, VisualFeedback feedback)
        {
            // 用黑视/红视作为强度参考（已有），也可以叠加自己的暗角
            float intensity = Math.Clamp(feedback.ShakeAmplitude * 2f, 0f, 0.4f);
            // 高 G 时也叠加
            intensity += feedback.BlackoutIntensity * 0.3f;
            if (intensity < 0.01f) return;

            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.glOrtho(0, vw, 0, vh, -1, 1);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();

            Gl.Disable(Gl.GL_DEPTH_TEST);
            Gl.Enable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.Disable(Gl.GL_TEXTURE_2D);

            int bw = Math.Max(vw, vh) / 3;
            // 4 边渐变
            Gl.glBegin(Gl.GL_QUADS);
            float a = Math.Min(intensity, 0.8f);
            // 上
            Gl.glColor4f(0, 0, 0, a);
            Gl.glVertex2f(0, vh); Gl.glVertex2f(vw, vh);
            Gl.glColor4f(0, 0, 0, 0);
            Gl.glVertex2f(vw, vh - bw); Gl.glVertex2f(0, vh - bw);
            // 下
            Gl.glColor4f(0, 0, 0, a);
            Gl.glVertex2f(0, 0); Gl.glVertex2f(vw, 0);
            Gl.glColor4f(0, 0, 0, 0);
            Gl.glVertex2f(vw, bw); Gl.glVertex2f(0, bw);
            // 左
            Gl.glColor4f(0, 0, 0, a);
            Gl.glVertex2f(0, 0); Gl.glVertex2f(0, vh);
            Gl.glColor4f(0, 0, 0, 0);
            Gl.glVertex2f(bw, vh); Gl.glVertex2f(bw, 0);
            // 右
            Gl.glColor4f(0, 0, 0, a);
            Gl.glVertex2f(vw, 0); Gl.glVertex2f(vw, vh);
            Gl.glColor4f(0, 0, 0, 0);
            Gl.glVertex2f(vw - bw, vh); Gl.glVertex2f(vw - bw, 0);
            Gl.glEnd();

            Gl.Disable(Gl.GL_BLEND);
            Gl.Enable(Gl.GL_DEPTH_TEST);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
        }

        // ============== N: Mini-map（右下角小地图）==============
        private void DrawMiniMap(in FlightState s, int vw, int vh)
        {
            const int mapSize = 160;
            const int margin = 20;
            int mx = vw - mapSize - margin;
            int my = margin + 100;  // 避开右下角"体感反馈"面板

            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.glOrtho(0, vw, 0, vh, -1, 1);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.Disable(Gl.GL_DEPTH_TEST);
            Gl.Disable(Gl.GL_TEXTURE_2D);

            // 背景框
            Gl.glColor4f(0.1f, 0.15f, 0.2f, 0.7f);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glVertex2f(mx, my); Gl.glVertex2f(mx + mapSize, my);
            Gl.glVertex2f(mx + mapSize, my + mapSize); Gl.glVertex2f(mx, my + mapSize);
            Gl.glEnd();
            Gl.glDisable(Gl.GL_BLEND);

            // 边框
            Gl.glColor3f(0.6f, 0.8f, 1f);
            Gl.glBegin(Gl.GL_LINE_STRIP);
            Gl.glVertex2f(mx, my); Gl.glVertex2f(mx + mapSize, my);
            Gl.glVertex2f(mx + mapSize, my + mapSize); Gl.glVertex2f(mx, my + mapSize);
            Gl.glVertex2f(mx, my);
            Gl.glEnd();

            // 网格（4x4）
            Gl.glColor3f(0.3f, 0.4f, 0.5f);
            Gl.glBegin(Gl.GL_LINES);
            for (int i = 1; i < 4; i++)
            {
                float t = mapSize * i / 4f;
                Gl.glVertex2f(mx + t, my); Gl.glVertex2f(mx + t, my + mapSize);
                Gl.glVertex2f(mx, my + t); Gl.glVertex2f(mx + mapSize, my + t);
            }
            Gl.glEnd();

            // 轨迹（投影到 XZ 平面，缩放到地图）
            if (trail.Count > 1)
            {
                float centerX = 0, centerZ = 0;
                // 取最近点为参考
                Vector3 cur = trail[trail.Count - 1];
                centerX = cur.X; centerZ = cur.Z;
                float scale = mapSize / 2000f;  // 显示范围 ±1000m

                Gl.glBegin(Gl.GL_LINES);
                for (int i = 1; i < trail.Count; i++)
                {
                    float t = (float)i / trail.Count;
                    Gl.glColor3f(0.2f + 0.8f * t, 0.8f, 1f);
                    Vector3 a = trail[i - 1], b = trail[i];
                    Gl.glVertex2f(mx + mapSize / 2f + (a.X - centerX) * scale,
                                 my + mapSize / 2f + (a.Z - centerZ) * scale);
                    Gl.glVertex2f(mx + mapSize / 2f + (b.X - centerX) * scale,
                                 my + mapSize / 2f + (b.Z - centerZ) * scale);
                }
                Gl.glEnd();

                // 当前位置（飞机标记）
                Vector3 p = cur;
                float px = mx + mapSize / 2f + (p.X - centerX) * scale;
                float py = my + mapSize / 2f + (p.Z - centerZ) * scale;

                Gl.glColor3f(1f, 1f, 0f);
                Gl.glPointSize(6f);
                Gl.glBegin(Gl.GL_POINTS);
                Gl.glVertex2f(px, py);
                Gl.glEnd();

                // 朝向指示（机头方向）
                Quaternion q = new Quaternion(s.QuatX, s.QuatY, s.QuatZ, s.QuatW);
                Vector3 forward = q * Vector3.UnitZ;
                Gl.glColor3f(1f, 1f, 0f);
                Gl.glBegin(Gl.GL_LINES);
                Gl.glVertex2f(px, py);
                Gl.glVertex2f(px + forward.X * 15f, py + forward.Z * 15f);
                Gl.glEnd();
                Gl.glPointSize(1f);
            }

            Gl.Enable(Gl.GL_DEPTH_TEST);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
        }

        private void DrawGrid()
        {
            Gl.Disable(Gl.GL_LIGHTING);
            Gl.glLineWidth(1f);
            Gl.glBegin(Gl.GL_LINES);
            for (float i = -GridHalf; i <= GridHalf + 0.01f; i += GridStep)
            {
                Gl.glColor3f(0.35f, 0.35f, 0.4f);
                Gl.glVertex3f(i, 0f, -GridHalf);
                Gl.glVertex3f(i, 0f, GridHalf);
                Gl.glVertex3f(-GridHalf, 0f, i);
                Gl.glVertex3f(GridHalf, 0f, i);
            }
            Gl.glEnd();

            // 原点处一个亮十字，便于定位
            Gl.glBegin(Gl.GL_LINES);
            Gl.glColor3f(0.7f, 0.7f, 0.8f);
            Gl.glVertex3f(-20f, 0.1f, 0); Gl.glVertex3f(20f, 0.1f, 0);
            Gl.glVertex3f(0, 0.1f, -20f); Gl.glVertex3f(0, 0.1f, 20f);
            Gl.glEnd();
        }

        private void DrawWorldAxes()
        {
            Gl.glLineWidth(2f);
            Gl.glBegin(Gl.GL_LINES);
            Gl.glColor3f(1f, 0.3f, 0.3f); Gl.glVertex3f(0, 0, 0); Gl.glVertex3f(100, 0, 0);
            Gl.glColor3f(0.3f, 1f, 0.3f); Gl.glVertex3f(0, 0, 0); Gl.glVertex3f(0, 100, 0);
            Gl.glColor3f(0.3f, 0.5f, 1f); Gl.glVertex3f(0, 0, 0); Gl.glVertex3f(0, 0, 100);
            Gl.glEnd();
            Gl.glLineWidth(1f);
        }

        // 记录飞机位置到轨迹（距离过近不记，避免重复点）
        private void UpdateTrail(in FlightState s)
        {
            Vector3 p = new Vector3(s.PosX, s.PosY, s.PosZ);
            if (float.IsNaN(lastSamplePos.X) || (p - lastSamplePos).LengthSquared > 1f)
            {
                trail.Add(p);
                if (trail.Count > TrailMax) trail.RemoveAt(0);
                lastSamplePos = p;
            }
        }

        private void DrawTrail()
        {
            if (trail.Count < 2) return;
            Gl.glLineWidth(2f);
            Gl.glBegin(Gl.GL_LINES);
            for (int i = 1; i < trail.Count; i++)
            {
                float t = (float)i / trail.Count;  // 0..1，越新越亮
                Gl.glColor3f(0.2f + 0.8f * t, 0.6f + 0.4f * t, 1f);
                Gl.glVertex3f(trail[i - 1].X, trail[i - 1].Y, trail[i - 1].Z);
                Gl.glVertex3f(trail[i].X, trail[i].Y, trail[i].Z);
            }
            Gl.glEnd();
            Gl.glLineWidth(1f);
        }

        // 飞机在地面投影的阴影圆
        private void DrawShadow(in FlightState s)
        {
            const float r = 6f;
            const int segs = 24;
            Gl.glColor3f(0f, 0f, 0f);
            Gl.glBegin(Gl.GL_POLYGON);
            for (int i = 0; i < segs; i++)
            {
                float a = i * MathF.PI * 2 / segs;
                Gl.glVertex3f(s.PosX + MathF.Cos(a) * r, 0.2f, s.PosZ + MathF.Sin(a) * r);
            }
            Gl.glEnd();
        }

        // 高度参考线：飞机垂直下方到地面
        private void DrawAltitudeLine(in FlightState s)
        {
            Gl.glBegin(Gl.GL_LINES);
            Gl.glColor3f(0.5f, 0.5f, 0.5f);
            Gl.glVertex3f(s.PosX, 0.2f, s.PosZ);
            Gl.glVertex3f(s.PosX, s.PosY, s.PosZ);
            Gl.glEnd();
        }

        private void DrawVelocityVector(in FlightState s)
        {
            if (s.Airspeed < 1f) return;

            Vector3 p = new Vector3(s.PosX, s.PosY, s.PosZ);
            Vector3 v = new Vector3(s.VelX, s.VelY, s.VelZ);
            Vector3 tip = p + v * 0.5f;

            Gl.glLineWidth(2f);
            Gl.glBegin(Gl.GL_LINES);
            Gl.glColor3f(1f, 0.5f, 0f);
            Gl.glVertex3f(p.X, p.Y, p.Z);
            Gl.glVertex3f(tip.X, tip.Y, tip.Z);
            Gl.glEnd();
            Gl.glLineWidth(1f);
        }

        // 飞机模型：机身 + 主翼 + 平尾 + 垂尾
        // 局部坐标系：机头 +X，右翼 -Z（Unity 约定），上方 +Y
        private void DrawAircraft(in FlightState s)
        {
            Quaternion q = new Quaternion(s.QuatX, s.QuatY, s.QuatZ, s.QuatW);
            Matrix3 m = Matrix3.CreateFromQuaternion(q);

            Vector3 pos = new Vector3(s.PosX, s.PosY, s.PosZ);

            Gl.glPushMatrix();
            Gl.glTranslatef(pos.X, pos.Y, pos.Z);

            // OpenTK Matrix3 行主序；OpenGL glMultMatrixf 期望列主序，需转置
            float r0 = m.Row0.X, r1 = m.Row1.X, r2 = m.Row2.X;
            float r3 = m.Row0.Y, r4 = m.Row1.Y, r5 = m.Row2.Y;
            float r6 = m.Row0.Z, r7 = m.Row1.Z, r8 = m.Row2.Z;
            float[] matArr = new float[16]
            {
                r0, r1, r2, 0,
                r3, r4, r5, 0,
                r6, r7, r8, 0,
                0,  0,  0,  1
            };
            Gl.glMultMatrixf(ref matArr[0]);

            Gl.glLineWidth(2.5f);

            // 机身：长筒，沿 X 轴长，Y/Z 窄。画成两条菱形截面 + 4 条母线
            DrawFuselage();

            // 主翼：从机身中部向 -Z 和 +Z 延伸（左右各一片）
            // 注意：Unity 约定下 -Z 是右翼，+Z 是左翼；这里画对称就行
            DrawMainWing();

            // 水平尾翼：尾部小翼
            DrawHorizontalStabilizer();

            // 垂直尾翼：尾部上方一片
            DrawVerticalStabilizer();

            // 机身局部坐标轴（小，便于观察姿态）
            Gl.glBegin(Gl.GL_LINES);
            Gl.glColor3f(1f, 0f, 0f); Gl.glVertex3f(0, 0, 0); Gl.glVertex3f(5f, 0, 0);
            Gl.glColor3f(0f, 1f, 0f); Gl.glVertex3f(0, 0, 0); Gl.glVertex3f(0, 3f, 0);
            Gl.glColor3f(0f, 0.5f, 1f); Gl.glVertex3f(0, 0, 0); Gl.glVertex3f(0, 0, -3f);
            Gl.glEnd();

            Gl.glLineWidth(1f);
            Gl.glPopMatrix();
        }

        // 机身：6m 长（-3..+3 X），1.2m 宽，1.2m 高，画成线框长方体 + 机头锥
        private static void DrawFuselage()
        {
            // 机身线框
            Gl.glColor3f(0.9f, 0.9f, 0.95f);
            DrawWireBox(8f, 1.4f, 1.4f);

            // 机头：从 +X 端延伸出锥（4 条线汇聚到一点）
            Gl.glBegin(Gl.GL_LINES);
            Gl.glColor3f(1f, 1f, 0.2f);  // 机头黄色，最显眼
            Gl.glVertex3f(4f, 0.7f, 0.7f); Gl.glVertex3f(7f, 0, 0);
            Gl.glVertex3f(4f, 0.7f, -0.7f); Gl.glVertex3f(7f, 0, 0);
            Gl.glVertex3f(4f, -0.7f, 0.7f); Gl.glVertex3f(7f, 0, 0);
            Gl.glVertex3f(4f, -0.7f, -0.7f); Gl.glVertex3f(7f, 0, 0);
            Gl.glEnd();
        }

        // 主翼：从机身中部 (x=-1..1) 向左右延伸，翼展 14m（每边 7m），厚度 0.3m
        private static void DrawMainWing()
        {
            Gl.glColor3f(0.4f, 0.8f, 1f);  // 浅蓝色，醒目
            // 左翼（+Z 方向）
            DrawWingPlate(-0.5f, 0.5f, 0f, 7f, 0.3f);
            // 右翼（-Z 方向）
            DrawWingPlate(-0.5f, 0.5f, -7f, 0f, 0.3f);
        }

        // 一片机翼：x 范围 [x0, x1]，z 范围 [z0, z1]，厚度 ty
        private static void DrawWingPlate(float x0, float x1, float z0, float z1, float ty)
        {
            float hy = ty * 0.5f;
            Gl.glBegin(Gl.GL_LINE_STRIP);
            // 上表面四边
            Gl.glVertex3f(x0, hy, z0);
            Gl.glVertex3f(x1, hy, z0);
            Gl.glVertex3f(x1, hy, z1);
            Gl.glVertex3f(x0, hy, z1);
            Gl.glVertex3f(x0, hy, z0);
            Gl.glEnd();
            Gl.glBegin(Gl.GL_LINE_STRIP);
            // 下表面四边
            Gl.glVertex3f(x0, -hy, z0);
            Gl.glVertex3f(x1, -hy, z0);
            Gl.glVertex3f(x1, -hy, z1);
            Gl.glVertex3f(x0, -hy, z1);
            Gl.glVertex3f(x0, -hy, z0);
            Gl.glEnd();
            // 四条立柱
            Gl.glBegin(Gl.GL_LINES);
            Gl.glVertex3f(x0, hy, z0); Gl.glVertex3f(x0, -hy, z0);
            Gl.glVertex3f(x1, hy, z0); Gl.glVertex3f(x1, -hy, z0);
            Gl.glVertex3f(x1, hy, z1); Gl.glVertex3f(x1, -hy, z1);
            Gl.glVertex3f(x0, hy, z1); Gl.glVertex3f(x0, -hy, z1);
            Gl.glEnd();
        }

        // 水平尾翼：在机身尾部 (x=-3) 附近，翼展 5m
        private static void DrawHorizontalStabilizer()
        {
            Gl.glColor3f(0.7f, 0.7f, 0.75f);
            DrawWingPlate(-4f, -3f, 0f, 2.5f, 0.2f);
            DrawWingPlate(-4f, -3f, -2.5f, 0f, 0.2f);
        }

        // 垂直尾翼：在机身尾部上方，沿 XZ 平面立起一片
        private static void DrawVerticalStabilizer()
        {
            Gl.glColor3f(0.9f, 0.5f, 0.9f);
            const float hy = 0.1f;  // 厚度（Z 方向）
            Gl.glBegin(Gl.GL_LINE_STRIP);
            // 一侧
            Gl.glVertex3f(-3f, 0.7f, -hy);
            Gl.glVertex3f(-4f, 0.7f, -hy);
            Gl.glVertex3f(-4f, 3f, -hy);
            Gl.glVertex3f(-3f, 0.7f, -hy);
            Gl.glEnd();
            Gl.glBegin(Gl.GL_LINE_STRIP);
            Gl.glVertex3f(-3f, 0.7f, hy);
            Gl.glVertex3f(-4f, 0.7f, hy);
            Gl.glVertex3f(-4f, 3f, hy);
            Gl.glVertex3f(-3f, 0.7f, hy);
            Gl.glEnd();
            // 连接两侧
            Gl.glBegin(Gl.GL_LINES);
            Gl.glVertex3f(-3f, 0.7f, -hy); Gl.glVertex3f(-3f, 0.7f, hy);
            Gl.glVertex3f(-4f, 0.7f, -hy); Gl.glVertex3f(-4f, 0.7f, hy);
            Gl.glVertex3f(-4f, 3f, -hy); Gl.glVertex3f(-4f, 3f, hy);
            Gl.glEnd();
        }

        private static void DrawWireBox(float sx, float sy, float sz)
        {
            float hx = sx * 0.5f, hy = sy * 0.5f, hz = sz * 0.5f;
            Gl.glBegin(Gl.GL_LINES);
            // 底面
            Gl.glVertex3f(-hx, -hy, -hz); Gl.glVertex3f(+hx, -hy, -hz);
            Gl.glVertex3f(+hx, -hy, -hz);  Gl.glVertex3f(+hx, -hy, +hz);
            Gl.glVertex3f(+hx, -hy, +hz);  Gl.glVertex3f(-hx, -hy, +hz);
            Gl.glVertex3f(-hx, -hy, +hz);  Gl.glVertex3f(-hx, -hy, -hz);
            // 顶面
            Gl.glVertex3f(-hx, +hy, -hz); Gl.glVertex3f(+hx, +hy, -hz);
            Gl.glVertex3f(+hx, +hy, -hz);  Gl.glVertex3f(+hx, +hy, +hz);
            Gl.glVertex3f(+hx, +hy, +hz);  Gl.glVertex3f(-hx, +hy, +hz);
            Gl.glVertex3f(-hx, +hy, +hz);  Gl.glVertex3f(-hx, +hy, -hz);
            // 立柱
            Gl.glVertex3f(-hx, -hy, -hz); Gl.glVertex3f(-hx, +hy, -hz);
            Gl.glVertex3f(+hx, -hy, -hz); Gl.glVertex3f(+hx, +hy, -hz);
            Gl.glVertex3f(+hx, -hy, +hz); Gl.glVertex3f(+hx, +hy, +hz);
            Gl.glVertex3f(-hx, -hy, +hz); Gl.glVertex3f(-hx, +hy, +hz);
            Gl.glEnd();
        }
    }
}
