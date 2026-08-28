using UnityEngine;
using Aero;

/// <summary>
/// 飞机主控脚本：读取玩家输入，施加推力与控制力矩。
/// 输入通过 IInputProvider 注入，便于车规部署时替换为 CAN/ROS 数据源。
/// 气动力由 AerodynamicsModel 自己在 FixedUpdate 中施加，本脚本只负责"驾驶"。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(AerodynamicsModel))]
public class FlightController : MonoBehaviour
{
    [Header("控制面效率")]
    public float pitchEfficiency = 10f;
    public float rollEfficiency = 8f;
    public float yawEfficiency = 5f;

    [Header("引擎")]
    public float maxThrust = 20000f;

    [Header("稳定性保护")]
    public float maxAngularSpeed = 3f;
    [Range(0f, 1f)]
    public float angularDamping = 0.02f;

    [Header("输入源")]
    [Tooltip("留空则默认使用 UnityInputProvider（键盘/摇杆）。车规部署时注入 CanInputProvider 等")]
    public MonoBehaviour inputProviderBehaviour;

    private IInputProvider inputProvider;
    private Rigidbody rb;
    private FlightInput currentInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // 物理稳定性
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
    }

    void Start()
    {
        // 解析输入提供者：若 Inspector 指定了实现 IInputProvider 的 MonoBehaviour，则用它
        if (inputProviderBehaviour is IInputProvider p)
        {
            inputProvider = p;
        }
        else if (inputProviderBehaviour != null)
        {
            Debug.LogError($"[FlightController] {inputProviderBehaviour.GetType().Name} 未实现 IInputProvider");
        }

        // 默认走 Unity 输入（车规构建可在此处条件编译切换为总线提供者）
        if (inputProvider == null)
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            inputProvider = new UnityInputProvider();
#else
            // 车规平台：此处应在更早阶段由 DI/总线初始化注入
            Debug.LogError("[FlightController] 车规平台未配置 IInputProvider，飞机将无法控制");
#endif
        }
    }

    void Update()
    {
        if (inputProvider == null) return;
        inputProvider.Sample(out currentInput);
    }

    void FixedUpdate()
    {
        // NaN 防护
        Vector3 angVel = rb.angularVelocity;
        if (float.IsNaN(angVel.x) || float.IsNaN(angVel.y) || float.IsNaN(angVel.z))
        {
            rb.angularVelocity = Vector3.zero;
            return;
        }

        // 推力（沿机头方向）。紧急刹车时油门强制为 0
        float throttle = currentInput.brake ? 0f : currentInput.throttle;
        Vector3 thrustForce = transform.forward * (maxThrust * throttle);
        rb.AddForce(thrustForce, ForceMode.Force);

        // 控制力矩（沿机体三轴）
        Vector3 torque =
            transform.right   * (currentInput.pitch * pitchEfficiency) +
            transform.up      * (currentInput.yaw   * yawEfficiency) +
            transform.forward * (-currentInput.roll * rollEfficiency);
        rb.AddTorque(torque, ForceMode.Force);

        // 角速度上限
        if (angVel.sqrMagnitude > maxAngularSpeed * maxAngularSpeed)
        {
            rb.angularVelocity = angVel.normalized * maxAngularSpeed;
        }

        // 输入为零时施加角速度阻尼
        if (currentInput.pitch == 0f && currentInput.yaw == 0f && currentInput.roll == 0f)
        {
            rb.angularVelocity *= (1f - angularDamping);
        }
    }
}
