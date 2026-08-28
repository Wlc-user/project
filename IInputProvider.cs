using UnityEngine;

namespace Aero
{
    /// <summary>
    /// 飞行控制输入数据（结构体，零 GC）。
    /// 车规部署时由 CAN/ROS/SOME-IP 总线填充。
    /// </summary>
    public struct FlightInput
    {
        public float pitch;      // -1 ~ 1
        public float roll;       // -1 ~ 1
        public float yaw;        // -1 ~ 1
        public float throttle;   // 0 ~ 1
        public bool brake;       // 紧急刹车
    }

    /// <summary>
    /// 输入提供者接口。
    /// Unity 编辑器/PC 端：用 UnityInputProvider（键盘/摇杆）。
    /// QNX/Embedded Linux：实现为 CanInputProvider / RosInputProvider，从总线读信号。
    /// </summary>
    public interface IInputProvider
    {
        /// <summary>每帧调用，把当前输入写入 out 参数。</summary>
        void Sample(out FlightInput input);
    }

    /// <summary>
    /// 默认 Unity 输入实现：WASD + QE + RF + Space。
    /// 仅在 Unity 运行时可用；车规部署时不编译此类型。
    /// </summary>
    public sealed class UnityInputProvider : IInputProvider
    {
        private readonly float deadzone;
        private readonly float throttleRate;

        public float Throttle { get; private set; } = 0.5f;

        public UnityInputProvider(float deadzone = 0.05f, float throttleRate = 0.8f, float initialThrottle = 0.5f)
        {
            this.deadzone = deadzone;
            this.throttleRate = throttleRate;
            this.Throttle = initialThrottle;
        }

        public void Sample(out FlightInput input)
        {
            input.pitch = ApplyDeadzone(Input.GetAxis("Vertical"));
            input.roll = ApplyDeadzone(Input.GetAxis("Horizontal"));
            input.yaw = ApplyDeadzone(Input.GetAxis("Yaw"));

            if (Input.GetKey(KeyCode.R))
                Throttle = Mathf.Min(Throttle + throttleRate * Time.deltaTime, 1f);
            if (Input.GetKey(KeyCode.F))
                Throttle = Mathf.Max(Throttle - throttleRate * Time.deltaTime, 0f);
            input.throttle = Throttle;

            input.brake = Input.GetKey(KeyCode.Space);
        }

        private float ApplyDeadzone(float raw)
        {
            if (Mathf.Abs(raw) < deadzone) return 0f;
            return Mathf.Sign(raw) * (Mathf.Abs(raw) - deadzone) / (1f - deadzone);
        }
    }
}
