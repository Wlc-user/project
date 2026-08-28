using UnityEngine;
using Aero;

/// <summary>
/// 气动模型 MonoBehaviour 包装层。
/// 算法核心见 AeroCore.cs，本类只负责：
/// 1) 从 Rigidbody/Transform 采集状态
/// 2) 调用 AeroCore.Compute
/// 3) 把力施加回 Rigidbody
/// 4) 编辑器可视化（用 #if UNITY_EDITOR 隔离，车规构建可裁剪）
/// 不依赖 Input、不依赖 UnityEditor 命名空间。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class AerodynamicsModel : MonoBehaviour
{
    private Rigidbody rb;
    private Vector3 liftDirection = Vector3.up;

    [Header("气动参数（与 AeroParams 一一对应，启动时拷贝到结构体）")]
    public float airDensity = 1.225f;
    public float wingArea = 16.2f;
    public float Cd0 = 0.025f;
    public float inducedDragFactor = 0.05f;
    public float ClAlpha = 0.11f;
    public float ClMax = 1.4f;
    public float stallAngle = 15f;

    [Header("稳定性保护")]
    public float maxSpeed = 300f;
    public float lowSpeedDampThreshold = 5f;
    public float lowSpeedDamping = 0.5f;

    // 缓存的参数结构体，避免每帧构造
    private AeroParams cachedParams;

    // 最近一次计算结果，供外部（遥测/记录）读取，零 GC
    public AeroForces LastForces { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.drag = 0f;
        rb.angularDrag = 0f;
        rb.useGravity = true;
        RefreshParams();
    }

    private void OnValidate()
    {
        // Inspector 修改后刷新缓存
        RefreshParams();
    }

    private void RefreshParams()
    {
        cachedParams = new AeroParams
        {
            airDensity = this.airDensity,
            wingArea = this.wingArea,
            Cd0 = this.Cd0,
            inducedDragFactor = this.inducedDragFactor,
            ClAlpha = this.ClAlpha,
            ClMax = this.ClMax,
            stallAngle = this.stallAngle,
            maxSpeed = this.maxSpeed,
            lowSpeedDampThreshold = this.lowSpeedDampThreshold,
            lowSpeedDamping = this.lowSpeedDamping,
        };
    }

    private void FixedUpdate()
    {
        // Rigidbody 速度 NaN 防护：避免污染整个物理系统
        Vector3 vel = rb.velocity;
        if (float.IsNaN(vel.x) || float.IsNaN(vel.y) || float.IsNaN(vel.z))
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            return;
        }

        // 采集状态
        AeroState state = new AeroState
        {
            velocity = vel,
            forward = transform.forward,
            up = transform.up,
            right = transform.right,
        };

        // 算法核心
        AeroForces f = AeroCore.Compute(in cachedParams, in state);
        LastForces = f;

        if (f.valid)
        {
            rb.AddForce(f.total, ForceMode.Force);
            liftDirection = f.liftDirection;
        }

        // 低速阻尼
        Vector3 dampForce = AeroCore.LowSpeedDampingForce(in cachedParams, in vel);
        if (dampForce.sqrMagnitude > 0f)
            rb.AddForce(dampForce, ForceMode.Force);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!Application.isPlaying || rb == null) return;

        Vector3 v = rb.velocity;
        if (v.sqrMagnitude < 0.01f) return;
        Vector3 vDir = v.normalized;

        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, vDir * 10f);

        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, liftDirection * 10f);

        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, -vDir * 5f);
    }

    private void OnGUI()
    {
        // 仅编辑器开发期使用，发布/车规构建时此方法整体被裁剪
        if (!Application.isPlaying) return;
        GUILayout.Label($"[Aero] V={rb.velocity.magnitude:F1} aoa={LastForces.aoaDeg:F1}° " +
                        $"Cl={LastForces.cl:F2} Cd={LastForces.cd:F3} q={LastForces.q:F0}");
    }
#endif
}
