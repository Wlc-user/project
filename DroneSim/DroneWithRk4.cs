using System;
using UnityEngine;

namespace Aero.DroneSim
{
    /// <summary>
    /// 无人机模型 - 使用RK4求解器
    /// 对比欧拉法 vs RK4的精度差异
    /// </summary>
    public class DroneWithRk4
    {
        // 物理参数
        public float Mass = 0.895f;
        public float MotorMaxThrust = 4.5f;
        public float Gravity = 9.81f;
        
        // 状态
        public float Altitude = 0f;
        public float Velocity = 0f;
        
        /// <summary>
        /// 状态导数：dy/dt = f(t, y)
        /// y = [altitude, velocity]
        /// </summary>
        private float[] Derivative(float t, float[] state, float throttle)
        {
            float altitude = state[0];
            float velocity = state[1];
            
            // 推力
            float thrust = throttle * MotorMaxThrust * 4f;
            
            // 重力
            float gravityForce = Mass * Gravity;
            
            // 空气阻力
            float drag = 0.3f * velocity * Mathf.Abs(velocity);
            
            // 合力
            float netForce = thrust - gravityForce - drag;
            float acceleration = netForce / Mass;
            
            // 返回 [dAltitude/dt, dVelocity/dt] = [velocity, acceleration]
            return new float[] { velocity, acceleration };
        }
        
        /// <summary>
        /// 欧拉法更新（旧方法）
        /// </summary>
        public void UpdateEuler(float throttle, float dt)
        {
            float[] state = new float[] { Altitude, Velocity };
            float[] deriv = Derivative(0f, state, throttle);
            
            Altitude += dt * deriv[0];
            Velocity += dt * deriv[1];
            
            ClampGround();
        }
        
        /// <summary>
        /// RK4更新（新方法）
        /// </summary>
        public void UpdateRk4(float throttle, float dt)
        {
            float[] state = new float[] { Altitude, Velocity };
            int n = 2;
            
            float[] k1 = Derivative(0f, state, throttle);
            
            float[] temp = new float[n];
            for (int i = 0; i < n; i++) temp[i] = state[i] + 0.5f * dt * k1[i];
            float[] k2 = Derivative(0.5f * dt, temp, throttle);
            
            for (int i = 0; i < n; i++) temp[i] = state[i] + 0.5f * dt * k2[i];
            float[] k3 = Derivative(0.5f * dt, temp, throttle);
            
            for (int i = 0; i < n; i++) temp[i] = state[i] + dt * k3[i];
            float[] k4 = Derivative(dt, temp, throttle);
            
            Altitude += dt / 6f * (k1[0] + 2f * k2[0] + 2f * k3[0] + k4[0]);
            Velocity += dt / 6f * (k1[1] + 2f * k2[1] + 2f * k3[1] + k4[1]);
            
            ClampGround();
        }
        
        private void ClampGround()
        {
            if (Altitude < 0f)
            {
                Altitude = 0f;
                if (Velocity < 0f) Velocity = 0f;
            }
        }
        
        /// <summary>
        /// 对比欧拉法和RK4的仿真结果
        /// </summary>
        public void CompareMethods()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("  Drone Simulation: Euler vs RK4");
            Console.WriteLine("  Scenario: 65% throttle for 3s, then 49% hover for 7s");
            Console.WriteLine("==============================================================");
            Console.WriteLine();
            
            // 解析解（悬停时速度趋于平衡）
            float hoverThrottle = 0.489f;
            float hoverThrust = hoverThrottle * MotorMaxThrust * 4f;
            float weight = Mass * Gravity;
            float netForce = hoverThrust - weight;
            // 终端速度：drag = netForce → v = sqrt(netForce / 0.3)
            float terminalVelocity = Mathf.Sqrt(Mathf.Max(netForce, 0f) / 0.3f);
            
            Console.WriteLine("Theoretical terminal velocity at hover: " + terminalVelocity.ToString("F2") + " m/s");
            Console.WriteLine();
            
            // 欧拉法 dt=0.01
            var eulerDrone = new DroneWithRk4();
            var rk4Drone = new DroneWithRk4();
            
            float dt = 0.01f;
            Console.WriteLine("Time    Euler_Alt   Euler_Vel   RK4_Alt     RK4_Vel");
            Console.WriteLine("----    ---------   ---------   --------    --------");
            
            for (float t = 0f; t < 10f; t += dt)
            {
                float throttle = t < 3f ? 0.65f : 0.489f;
                
                eulerDrone.UpdateEuler(throttle, dt);
                rk4Drone.UpdateRk4(throttle, dt);
                
                if ((int)(t / dt) % 100 == 0)
                {
                    Console.WriteLine(
                        t.ToString("F1").PadLeft(4) + "    " +
                        eulerDrone.Altitude.ToString("F1").PadLeft(7) + "   " +
                        eulerDrone.Velocity.ToString("F1").PadLeft(7) + "   " +
                        rk4Drone.Altitude.ToString("F1").PadLeft(6) + "    " +
                        rk4Drone.Velocity.ToString("F1").PadLeft(6));
                }
            }
            
            Console.WriteLine();
            Console.WriteLine("Final Euler: Alt=" + eulerDrone.Altitude.ToString("F1") + "m, Vel=" + eulerDrone.Velocity.ToString("F1") + "m/s");
            Console.WriteLine("Final RK4:   Alt=" + rk4Drone.Altitude.ToString("F1") + "m, Vel=" + rk4Drone.Velocity.ToString("F1") + "m/s");
            
            float diff = Mathf.Abs(eulerDrone.Altitude - rk4Drone.Altitude);
            Console.WriteLine();
            Console.WriteLine("Difference in altitude: " + diff.ToString("F1") + "m (" + (diff / rk4Drone.Altitude * 100).ToString("F1") + "% error from Euler)");
            Console.WriteLine();
        }
    }
}