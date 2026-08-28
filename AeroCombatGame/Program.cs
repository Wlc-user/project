using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AeroCombat.Core.Flight;
using AeroCombat.Core.Electric;

namespace AeroCombatGame
{
    /// <summary>
    /// 真实电动无人机仿真
    /// 参考：大疆M600级别 / 小型电动固定翼
    /// </summary>
    public class DroneGameForm : Form
    {
        private System.Windows.Forms.Timer timer;
        private SixDOFAircraft aircraft;
        private AircraftState state;
        private PWMElectricSystem pwm;
        
        private bool wKey, sKey, aKey, dKey, upKey, downKey;
        private double stickInput = 0.5;  // 摇杆50%
        private float elevatorInput = 0;
        private float aileronInput = 0;
        private float zoom = 1.0f;
        
        // 无人机真实参数
        private const double MASS = 15.0;           // kg（大疆M600级）
        private const double WING_AREA = 0.5;       // m²
        private const double WING_SPAN = 1.5;       // m
        private const double PROPELLER_DIAMETER = 0.4;  // m
        
        public DroneGameForm()
        {
            this.Text = "电动无人机仿真 - PWM电控";
            this.Size = new Size(1200, 800);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            
            this.KeyDown += (s, e) => SetKey(e.KeyCode, true);
            this.KeyUp += (s, e) => SetKey(e.KeyCode, false);
            this.Paint += OnPaint;
            this.MouseWheel += (s, e) => zoom = Math.Clamp(zoom + (e.Delta>0?0.05f:-0.05f), 0.2f, 5f);
            
            // 初始状态：地面起飞
            state = AircraftState.CreateInitial(0, 0, 0, 0, 0, 0, 0, 0, 0, MASS);
            var inertia = new InertiaTensor { Ixx=2, Iyy=3, Izz=4, Ixz=0 };
            aircraft = new SixDOFAircraft(state, inertia);
            
            // 电控系统（无人机参数）
            pwm = new PWMElectricSystem();
            pwm.Initialize();
            pwm.Motor.Kv = 500;           // 无人机电机KV值高
            pwm.Motor.MaxRPM = 15000;     // 无人机转速高
            pwm.Motor.RotorInertia = 0.0005;  // 小电机惯性小
            pwm.Prop.Diameter = PROPELLER_DIAMETER;
            pwm.Prop.Pitch = 0.15;
            
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 16;
            timer.Tick += (s, e) => UpdateGame();
            timer.Start();
        }
        
        private void SetKey(Keys key, bool pressed)
        {
            switch (key)
            {
                case Keys.W: wKey = pressed; break;
                case Keys.S: sKey = pressed; break;
                case Keys.A: aKey = pressed; break;
                case Keys.D: dKey = pressed; break;
                case Keys.Up: upKey = pressed; break;
                case Keys.Down: downKey = pressed; break;
                case Keys.Escape: if (pressed) Close(); break;
            }
        }
        
        private void UpdateGame()
        {
            float dt = 0.016f;
            
            // PWM摇杆
            if (wKey) stickInput = Math.Min(stickInput + 0.2*dt, 1.0);
            if (sKey) stickInput = Math.Max(stickInput - 0.2*dt, 0.0);
            
            // 姿态控制（舵面）
            if (upKey) elevatorInput = Math.Min(elevatorInput + 10f*dt, 20);
            if (downKey) elevatorInput = Math.Max(elevatorInput - 10f*dt, -20);
            if (aKey) aileronInput = Math.Max(aileronInput - 15f*dt, -25);
            if (dKey) aileronInput = Math.Min(aileronInput + 15f*dt, 25);
            
            // 电控链
            double altitude = -state.Position.Y;
            double rho = GetAirDensity(altitude);
            pwm.Update(stickInput, dt, rho);
            
            // 推力
            double thrust = pwm.TotalThrust;
            
            // 重力
            double weight = MASS * 9.81;
            
            // 简化气动（小无人机）
            var (roll, pitch, yaw) = state.Attitude.ToEuler();
            double speed = state.Velocity.Length();
            double Q = 0.5 * rho * speed * speed;
            double lift = Q * WING_AREA * 1.0 * (1 + pitch * 0.05);
            double drag = Q * WING_AREA * 0.1;
            
            // 净力
            var force = new AeroCombat.Core.Flight.Vector3(
                thrust - drag,
                0,
                weight - lift  // NED：向下为正，所以重力-升力
            );
            
            // 力矩（小舵面）
            var moment = new AeroCombat.Core.Flight.Vector3(
                aileronInput * 5,
                elevatorInput * 8,
                0
            );
            
            aircraft.Update(new ForcesAndMoments { Force=force, Moment=moment }, dt);
            state = aircraft.State;
            
            // 地面碰撞
            if (-state.Position.Y < 0)
            {
                state.Position = new AeroCombat.Core.Flight.Vector3(state.Position.X, 0, state.Position.Z);
                state.Velocity = new AeroCombat.Core.Flight.Vector3(state.Velocity.X, 0, state.Velocity.Z);
                aircraft = new SixDOFAircraft(state, new InertiaTensor { Ixx=2, Iyy=3, Izz=4, Ixz=0 });
            }
            
            this.Invalidate();
        }
        
        private double GetAirDensity(double h)
        {
            return 1.225 * Math.Exp(-h / 8500);
        }
        
        private void OnPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(135, 200, 235));  // 天空蓝
            
            // 地面（y=0以上是天空，以下显示地面）
            int groundY = (int)(ClientSize.Height * 0.7);
            using (Brush ground = new SolidBrush(Color.FromArgb(80, 140, 60)))
                g.FillRectangle(ground, 0, groundY, ClientSize.Width, ClientSize.Height - groundY);
            
            // 高度标尺
            double altitude = -state.Position.Y;
            int altPixels = (int)(altitude * 0.5 * zoom);
            groundY = Math.Clamp(groundY + altPixels, 50, ClientSize.Height - 50);
            
            using (Brush ground2 = new SolidBrush(Color.FromArgb(80, 140, 60)))
                g.FillRectangle(ground2, 0, groundY, ClientSize.Width, ClientSize.Height - groundY);
            
            // 无人机
            var (roll, pitch, yaw) = state.Attitude.ToEuler();
            int cx = 200;  // 左侧显示
            int cy = groundY - 50;
            
            PointF[] shape = { new(cx, cy-15), new(cx-20, cy+5), new(cx, cy), new(cx+20, cy+5) };
            float rad = (float)roll;  // 滚转显示
            for (int i = 0; i < shape.Length; i++)
            {
                float dx = shape[i].X - cx, dy = shape[i].Y - cy;
                shape[i] = new PointF(cx + dx*MathF.Cos(rad) - dy*MathF.Sin(rad), cy + dx*MathF.Sin(rad) + dy*MathF.Cos(rad));
            }
            using (Brush b = new SolidBrush(Color.FromArgb(40, 40, 40))) 
                g.FillPolygon(b, shape);
            
            // 螺旋桨
            using (Pen p = new Pen(Color.FromArgb(100, 100, 100), 2))
            {
                g.DrawLine(p, cx-20, cy-15, cx+20, cy-15);  // 前桨
                g.DrawLine(p, cx-20, cy+5, cx+20, cy+5);    // 后桨
            }
            
            // HUD
            double speed = state.Velocity.Length();
            string hud = 
                $"══ 电动无人机仿真 ══\n" +
                $"高度: {altitude:F1}m\n" +
                $"速度: {speed*3.6:F1}km/h | 垂直: {state.Velocity.Z*3.6:F1}km/h\n" +
                $"姿态: 滚转{roll*180/Math.PI:F0}° 俯仰{pitch*180/Math.PI:F0}°\n" +
                $"── PWM电控 ──\n" +
                $"摇杆: {stickInput:P0} → PWM: {pwm.ESC.InputPWM:F0}μs\n" +
                $"{pwm.Motor.GetStatus()}\n" +
                $"{pwm.BMS.GetStatus()}\n" +
                $"{pwm.Prop.GetStatus()}\n" +
                $"推力: {pwm.TotalThrust:F1}N | 重力: {MASS*9.81:F1}N\n" +
                $"── 控制 ──\n" +
                $"W:推杆↑ S:拉杆↓ ↑/↓:俯仰 A/D:滚转";
            
            using (Font f = new Font("Consolas", 9))
            using (Brush b = new SolidBrush(Color.DarkGreen))
                g.DrawString(hud, f, b, 10, 10);
            
            // 高度表
            using (Pen p = new Pen(Color.DarkBlue, 2))
            {
                int gaugeX = ClientSize.Width - 50;
                g.DrawLine(p, gaugeX, 50, gaugeX, ClientSize.Height - 50);
                for (double h = 0; h <= 500; h += 50)
                {
                    int gy = (int)(groundY - h * 0.5 * zoom);
                    if (gy > 50 && gy < ClientSize.Height - 50)
                    {
                        g.DrawLine(p, gaugeX - 10, gy, gaugeX, gy);
                        using (Font f = new Font("Consolas", 7))
                        using (Brush b = new SolidBrush(Color.DarkBlue))
                            g.DrawString($"{h:F0}m", f, b, gaugeX - 40, gy - 6);
                    }
                }
            }
        }
    }
    
    public static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new DroneGameForm());
        }
    }
}
