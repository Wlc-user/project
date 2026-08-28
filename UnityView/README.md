# 团结引擎工业版可视端 — 5 分钟搭建指南

## 架构

```
+-------------------+        共享内存         +-----------------------+
| AeroSim.exe       |  ----> Aero.FlightState | 团结引擎 Play Mode     |
| (算法核心 1kHz)   |        (Windows MMF)    | (60Hz 渲染)            |
+-------------------+                        +-----------------------+
        ^
        | UDP 5010
+-------------------+
| AeroLine.exe      |
| (键盘控制 50Hz)   |
+-------------------+
```

## 一、启动算法核心（先跑这个）

```powershell
# 1. 启动算法核心
e:\Downloads\fly\publish\AeroSim\AeroSim.exe

# 2. 启动键盘控制端
e:\Downloads\fly\publish\AeroLine\AeroLine.exe 127.0.0.1 5010
```

确认 AeroSim 控制台输出 `[UdpInputReceiver] 监听 UDP 端口 5010` 后再打开团结引擎。

## 二、团结引擎工程搭建

### 1. 复制脚本到工程

把 `e:\Downloads\fly\UnityView\` 下的 3 个 `.cs` 文件复制到团结工程的 `Assets/Scripts/` 目录：

- `FlightStateReceiver.cs` — 读共享内存，把 transform 同步成飞机姿态
- `FollowCamera.cs` — 相机跟随飞机
- `FlightHUD.cs` — 屏幕显示空速、迎角、Cl/Cd 等

### 2. 创建飞机 GameObject

1. 新建空 GameObject，命名 `Fighter`
2. 加组件：MeshFilter + MeshRenderer（用 Cube/Capsule 当机身，或拖入飞机模型）
3. 加组件：`FlightStateReceiver`
4. 飞机尺寸建议：x=10, y=2, z=10（机身长 10 米）

### 3. 配置相机

1. 选中 `Main Camera`
2. 加组件：`FollowCamera`
3. 把 `Fighter` GameObject 拖到 `FollowCamera.target` 字段
4. 跟随参数建议：
   - Back Distance: 20
   - Up Distance: 8
   - Position Smoothing: 0.1
   - Rotation Smoothing: 0.15

### 4. 加 HUD

1. 选中 `Fighter`
2. 加组件：`FlightHUD`
3. 把 `Fighter` 自身拖到 `FlightHUD.receiver` 字段

## 三、运行

按 Play。如果一切正常：

- Console 输出 `[FlightStateReceiver] 已连接共享内存 Aero.FlightState`
- 飞机会按 AeroSim 算出的位置和姿态实时移动
- 屏幕左上角 HUD 显示空速、迎角、Cl/Cd、油门等遥测

按 `W/S/A/D/Q/E/R/F/Space/Backspace` 在 AeroLine 窗口控制飞机。

## 四、调参

如果飞机飞出场景看不见：

- 缩小 `FollowCamera.BackDistance` 到 10
- 把 `Fighter` 初始位置在 Inspector 里改到 (0, 50, 0)
- 检查相机 `Clipping Planes` 的 Far 至少 5000

如果飞机抖动严重：

- 增大 `FollowCamera.PositionSmoothing` 到 0.2~0.3
- 在 AeroSim 端的 `AeroParams` 调阻尼

## 五、车规部署

### 替换 AeroLine 为真实 CAN 总线

1. 实现 `IInputProvider` 接口（在 `IInputProvider.cs`）
2. 在 `Sample(out FlightInput input)` 里从 CAN 总线读 `pitch/roll/yaw/throttle/brake`
3. 写一个 `CanInputProvider : MonoBehaviour, IInputProvider`
4. 用同样的 `ControlInput` 结构体打包成字节流，通过 UDP 或直接共享内存发给 AeroSim

### 替换 AeroSim 为 QNX 上的 .NET 运行时

1. 把 `AeroCore.cs` + `Sim\FlightState.cs` 复制到 QNX 工程
2. 替换 `MemoryMappedFile` 为 POSIX `shm_open` / `mmap`
3. 替换 `UdpClient` 为 `socket()` + `recvfrom()`
4. 算法核心代码（`AeroCore.Compute`）完全不变

## 六、故障排查

| 问题 | 排查 |
|---|---|
| Console 报 "无法打开共享内存" | 1) 确认 AeroSim.exe 已启动 2) 用 `tasklist /fi "imagename eq AeroSim.exe"` 查进程 |
| 飞机不动 | 确认 AeroLine.exe 已启动并能发 UDP；用 `netstat -an /findstr 5010` 看端口 |
| 飞机乱跳 | AeroSim 控制台是否大量"超时"？关掉其他高 CPU 进程 |
| HUD 不显示 | 把 `Fighter` 拖到 `FlightHUD.receiver` 字段 |
| 相机不跟 | 把 `Fighter` 拖到 `FollowCamera.target` 字段 |
| 报 `Yaw` 轴未定义 | Unity 项目里 Edit → Project Settings → Input Manager 加 `Yaw` 轴 |
