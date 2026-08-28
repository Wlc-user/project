using System.Runtime.InteropServices;

namespace Aero.Sim
{
    /// <summary>
    /// 共享内存协议：算法核心 → 可视端 的飞行状态。
    /// 显式 Layout + Pack=1，确保 PC 端 .NET 与团结引擎 C# 读取一致。
    /// 总大小 96 字节（含阶段 2 侧滑/控制面/力矩），便于原子双缓冲。
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct FlightState
    {
        // 写入序号：每次写入递增；读取端通过比较序号变化判定有新数据
        // 同时序号为偶数表示写入完成、奇数表示写入中（双缓冲无锁）
        public uint Sequence;

        // 时间戳（毫秒，算法进程启动起算）
        public double TimeMs;

        // 位置（世界系，米）
        public float PosX, PosY, PosZ;

        // 姿态四元数（避免欧拉角的万向锁）
        public float QuatX, QuatY, QuatZ, QuatW;

        // 速度（世界系，m/s）
        public float VelX, VelY, VelZ;

        // 角速度（机体系，rad/s）
        public float AngVelX, AngVelY, AngVelZ;

        // 气动诊断量
        public float AoADeg;
        public float BetaDeg;            // 侧滑角（度，带符号）
        public float Cl;
        public float Cd;
        public float Cy;                 // 侧力系数
        public float Throttle;
        public float Airspeed;
        public float Mach;               // 马赫数
        public float Altitude;          // 海拔 m
        public float AirDensity;         // 空气密度 kg/m³
        public float GroundEffect;      // 地面效应系数（1.0=无，>1 升力放大）

        // 控制面偏度（弧度）
        public float ElevatorRad;
        public float AileronRad;
        public float RudderRad;

        // 机体系气动力矩（N·m，x=pitch, y=yaw, z=roll）
        public float MomentPitch;
        public float MomentYaw;
        public float MomentRoll;

        // —— 运动平台（Motion Platform）输出 ——
        // 位移（机体系，米）：surge(前)/sway(侧)/heave(垂直)
        public float MotionSurge;
        public float MotionSway;
        public float MotionHeave;
        // 角度（弧度，机体系）：pitch/yaw/roll
        public float MotionPitch;
        public float MotionYaw;
        public float MotionRoll;
        // 机体系加速度（m/s²，已扣除重力，供平台二次使用）
        public float BodyAccelX;
        public float BodyAccelY;
        public float BodyAccelZ;

        // 预留
        public uint Reserved;
    }

    /// <summary>
    /// 共享内存协议：可视端 / 产线模拟 → 算法核心 的控制输入。
    /// 32 字节。
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ControlInput
    {
        public uint Sequence;       // 同 FlightState.Sequence
        public float Pitch;         // -1 ~ 1
        public float Roll;          // -1 ~ 1
        public float Yaw;           // -1 ~ 1
        public float Throttle;      // 0 ~ 1
        public uint Brake;          // 0 / 1
        public uint Reset;          // 1 = 复位飞机到初始状态
        public uint Reserved;
    }

    /// <summary>
    /// 共享内存文件名，PC 端固定常量。
    /// </summary>
    public static class SimChannel
    {
        public const string StateMapName = "Aero.FlightState";    // FlightState 单条双缓冲
        public const string InputMapName = "Aero.ControlInput";   // ControlInput 单条双缓冲

        public const int StateMapSize = 4096;   // 远大于 sizeof(FlightState)，留余量
        public const int InputMapSize = 4096;
    }
}
