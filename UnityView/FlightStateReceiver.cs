using System;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// 团结引擎工业版 3D 可视端：从共享内存读 FlightState，把本 GameObject 的
/// transform 同步成算法核心算出的姿态。
/// 设计原则：可视端不参与物理，纯展示。物理由 AeroSim 进程独立完成。
///
/// 部署：把此脚本挂在场景里的 "Fighter" GameObject 上，给它一个 MeshFilter/Renderer。
/// 启动时确保 AeroSim.exe 已在运行（共享内存由它创建）。
/// </summary>
public class FlightStateReceiver : MonoBehaviour
{
    [Tooltip("共享内存大小（字节），需与 AeroSim 端 SimChannel.StateMapSize 一致")]
    public int stateMapSize = 4096;

    private MemoryMappedFile stateMmf;
    private MemoryMappedViewAccessor stateAccessor;

    private FlightState latestState;
    private bool valid;

    void Start()
    {
        try
        {
            stateMmf = MemoryMappedFile.OpenExisting(SimChannel.StateMapName);
            stateAccessor = stateMmf.CreateViewAccessor();
            Debug.Log("[FlightStateReceiver] 已连接共享内存 " + SimChannel.StateMapName);
        }
        catch (Exception e)
        {
            Debug.LogError($"[FlightStateReceiver] 无法打开共享内存，请先启动 AeroSim.exe：{e.Message}");
            enabled = false;
        }
    }

    void Update()
    {
        if (!enabled || stateAccessor == null) return;

        // 无锁读：读序号；若为偶数则数据完整，再次读序号确认未变（双缓冲无锁）
        for (int tries = 0; tries < 4; tries++)
        {
            stateAccessor.Read<FlightState>(0, out FlightState s);
            uint seq1 = s.Sequence;
            if ((seq1 & 1) != 0) { continue; }   // 写入中，重试

            stateAccessor.Read<FlightState>(0, out FlightState s2);
            if (s2.Sequence == seq1)
            {
                latestState = s2;
                valid = true;
                break;
            }
        }

        if (!valid) return;

        // 同步到 GameObject transform
        transform.position = new Vector3(latestState.PosX, latestState.PosY, latestState.PosZ);
        transform.rotation = new Quaternion(
            latestState.QuatX, latestState.QuatY, latestState.QuatZ, latestState.QuatW);
    }

    void OnDestroy()
    {
        stateAccessor?.Dispose();
        stateMmf?.Dispose();
    }

    // 给 HUD 脚本调用
    public FlightState GetLatestState() => latestState;
    public bool IsValid() => valid;
}

/// <summary>
/// 共享内存协议常量，与 AeroSim 端 SimChannel 完全一致。
/// 复制此静态类到团结工程；C# 端用 Layout.Sequential/Pack=1 保证内存布局一致。
/// </summary>
public static class SimChannel
{
    public const string StateMapName = "Aero.FlightState";
    public const string InputMapName = "Aero.ControlInput";
    public const int StateMapSize = 4096;
    public const int InputMapSize = 4096;
}

/// <summary>
/// 共享内存飞行状态结构，与 AeroSim 端完全一致。
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct FlightState
{
    public uint Sequence;
    public double TimeMs;
    public float PosX, PosY, PosZ;
    public float QuatX, QuatY, QuatZ, QuatW;
    public float VelX, VelY, VelZ;
    public float AngVelX, AngVelY, AngVelZ;
    public float AoADeg;
    public float Cl;
    public float Cd;
    public float Throttle;
    public float Airspeed;
    public uint Reserved;
}
