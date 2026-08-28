using UnityEngine;

/// <summary>
/// HUD：把飞行状态显示到屏幕，便于观察算法核心的输出。
/// 与 FlightStateReceiver 挂同一 GameObject。
/// </summary>
public class FlightHUD : MonoBehaviour
{
    public FlightStateReceiver receiver;
    public bool showInGame = true;

    void OnGUI()
    {
        if (!showInGame || receiver == null || !receiver.IsValid()) return;

        FlightState s = receiver.GetLatestState();
        GUILayout.BeginArea(new Rect(10, 10, 320, 220));
        GUILayout.BeginVertical("box");

        GUILayout.Label($"<b>军规仿真 - 算法核心输出</b>");
        GUILayout.Label($"时间：{s.TimeMs / 1000:F2} s");
        GUILayout.Label($"空速：{s.Airspeed:F1} m/s ({s.Airspeed * 3.6f:F0} km/h)");
        GUILayout.Label($"高度：{s.PosY:F1} m");
        GUILayout.Label($"位置：({s.PosX:F0}, {s.PosY:F0}, {s.PosZ:F0})");
        GUILayout.Label($"迎角 α：{s.AoADeg:F2}°");
        GUILayout.Label($"升力系数 Cl：{s.Cl:F3}");
        GUILayout.Label($"阻力系数 Cd：{s.Cd:F3}");
        GUILayout.Label($"L/D 比：{(Mathf.Abs(s.Cd) > 1e-6f ? s.Cl / s.Cd : 0f):F2}");
        GUILayout.Label($"油门：{s.Throttle * 100f:F0}%");
        GUILayout.Label($"序号：{s.Sequence}");

        GUILayout.EndVertical();
        GUILayout.EndArea();
    }
}
