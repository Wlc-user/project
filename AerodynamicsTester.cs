#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 气动模型数学验证脚本（编辑器模式，无需 Play 即可运行）。
/// 通过菜单"Aero/Test Aerodynamics Math"在 Console 打印
/// 多个迎角下的 Cl / Cd / L/D 数据，用于快速验证气动模型是否合理。
/// </summary>
public static class AerodynamicsTester
{
    private const string MENU_PATH = "Aero/Test Aerodynamics Math";

    [MenuItem(MENU_PATH, priority = 1)]
    public static void RunAeroMathTest()
    {
        // 取场景中第一个挂载 AerodynamicsModel 的对象作为参数源
        AerodynamicsModel model = Object.FindObjectOfType<AerodynamicsModel>();
        if (model == null)
        {
            // 场景里没有挂载时，临时构造一个用于读默认值
            GameObject tmp = new GameObject("__AeroTester_tmp__");
            model = tmp.AddComponent<AerodynamicsModel>();
            Object.DestroyImmediate(tmp);
            Debug.LogWarning("[AeroTester] 场景中没有 AerodynamicsModel，使用代码默认值测试");
        }

        Debug.Log("========== 气动模型数学验证 ==========");
        Debug.Log($"参数: airDensity={model.airDensity}, wingArea={model.wingArea}, " +
                  $"ClAlpha={model.ClAlpha}(1/deg), ClMax={model.ClMax}, " +
                  $"Cd0={model.Cd0}, K={model.inducedDragFactor}, stall={model.stallAngle}°");

        const float testSpeed = 100f;        // 100 m/s 测试速度
        float q = 0.5f * model.airDensity * testSpeed * testSpeed;

        Debug.Log($"测试速度 V={testSpeed} m/s，动压 q={q:F2} Pa");
        Debug.Log($"迎角(°)\tCl\tCd\tL/D\t升力(N)\t阻力(N)");

        // 从 -20° 到 +30° 扫描，每 5° 取一个点，覆盖失速前后
        for (float aoa = -20f; aoa <= 30f; aoa += 5f)
        {
            float cl = ComputeCl(model, aoa);
            float cd = model.Cd0 + model.inducedDragFactor * cl * cl;
            float lift = q * model.wingArea * cl;
            float drag = q * model.wingArea * cd;
            float ld = Mathf.Abs(cd) > 1e-6f ? cl / cd : 0f;
            Debug.Log($"{aoa,5:F1}\t{cl,6:F3}\t{cd,6:F3}\t{ld,5:F2}\t{lift,8:F0}\t{drag,8:F0}");
        }

        // 边界检查：失速点应出现 Cl 峰值
        float clAtStall = ComputeCl(model, model.stallAngle);
        float clBeyondStall = ComputeCl(model, model.stallAngle + 5f);
        Debug.Log($"失速前(α={model.stallAngle}°): Cl={clAtStall:F3}");
        Debug.Log($"失速后(α={model.stallAngle + 5f}°): Cl={clBeyondStall:F3}");
        if (Mathf.Abs(clBeyondStall) > Mathf.Abs(clAtStall))
        {
            Debug.LogError("[AeroTester] 失速后升力反而增加！检查 stallAngle 与失速衰减逻辑");
        }
        else
        {
            Debug.Log("[AeroTester] 失速行为正确：升力在失速后下降 ✓");
        }

        // 极速动压合理性
        float vMax = model.maxSpeed;
        float qMax = 0.5f * model.airDensity * vMax * vMax;
        float liftMax = qMax * model.wingArea * model.ClMax;
        Debug.Log($"极速 V={vMax} m/s 下动压 q={qMax:F0} Pa，最大升力 ≈ {liftMax:F0} N " +
                  $"(质量约 10t 时需 ~100000N 维持 1g)");
        if (liftMax < 100000f)
        {
            Debug.LogWarning("[AeroTester] 极速最大升力可能不足以支撑 10t 飞机做 1g 机动");
        }
        Debug.Log("========== 验证结束 ==========");
    }

    // 复制 AerodynamicsModel 内部的 Cl 计算逻辑
    private static float ComputeCl(AerodynamicsModel m, float aoaDeg)
    {
        float cl;
        if (Mathf.Abs(aoaDeg) <= m.stallAngle)
        {
            cl = m.ClAlpha * aoaDeg;
        }
        else
        {
            float beyond = Mathf.Abs(aoaDeg) - m.stallAngle;
            float linearCl = m.ClAlpha * m.stallAngle;
            cl = Mathf.Sign(aoaDeg) * Mathf.Max(0f, linearCl - 0.02f * beyond);
        }
        return Mathf.Clamp(cl, -m.ClMax, m.ClMax);
    }
}
#endif
