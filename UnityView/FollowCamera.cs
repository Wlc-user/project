using UnityEngine;

/// <summary>
/// 相机跟随飞机：每帧把相机定位到飞机后上方，并看向机头前方。
/// 挂载：拖到 Main Camera 上，把 FlightStateReceiver 拖到 target 字段。
/// </summary>
public class FollowCamera : MonoBehaviour
{
    [Header("目标")]
    [Tooltip("挂载 FlightStateReceiver 的飞机 GameObject")]
    public FlightStateReceiver target;

    [Header("跟随参数")]
    [Tooltip("相机在机身后方的距离（米）")]
    public float backDistance = 20f;
    [Tooltip("相机在机身上方的高度（米）")]
    public float upDistance = 8f;
    [Tooltip("位置跟随平滑度（0=瞬间跟随，越大越平滑）")]
    public float positionSmoothing = 0.1f;
    [Tooltip("朝向跟随平滑度")]
    public float rotationSmoothing = 0.15f;

    private Vector3 desiredPos;
    private Quaternion desiredRot;

    void LateUpdate()
    {
        if (target == null || !target.IsValid()) return;

        Transform t = target.transform;
        Vector3 forward = t.forward;
        Vector3 up = t.up;

        // 相机位置：机尾后上方
        desiredPos = t.position - forward * backDistance + up * upDistance;

        // 相机朝向：看向机头前方略下方
        Vector3 lookAt = t.position + forward * 30f - up * 5f;
        desiredRot = Quaternion.LookRotation(lookAt - desiredPos, Vector3.up);

        // 平滑插值
        float posT = 1f - Mathf.Clamp01(positionSmoothing);
        float rotT = 1f - Mathf.Clamp01(rotationSmoothing);
        transform.position = Vector3.Lerp(transform.position, desiredPos, posT);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, rotT);
    }

    // 在 Scene 视图里画出相机目标线，便于调试
    void OnDrawGizmos()
    {
        if (target == null) return;
        Transform t = target.transform;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(t.position, t.position + t.forward * 30f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(desiredPos, 0.5f);
    }
}
