# 修复错误 + OPC协议文档

先修错误：

```powershell
# ========================================
#    查看AeroCFD编译错误
# ========================================
Set-Location "E:\Downloads\fly\AeroCFD"
dotnet build 2>&1 | Select-String "error CS" | Select-Object -First 5
```

把错误贴给我。同时创建OPC协议文档：

```powershell
# ========================================
#    创建仿真数据通信协议规范
# ========================================
Write-Host "创建协议规范..." -ForegroundColor Yellow

$protocolPath = "E:\Downloads\fly\protocol_spec.md"
$protocol = @'
# 飞行仿真数据通信协议规范

## 版本：v1.0

---

## 一、协议概述

本协议定义飞行仿真系统各模块间的数据交换格式，参考OPC DA/A&E/HDA设计思想。

## 二、数据包格式

### 2.1 实时状态数据包（CombatDataPacket）

```
偏移  类型    名称          说明
0     int32   PlayerId      玩家ID（1-16）
4     float   PositionX     位置X（m）
8     float   PositionY     位置Y/高度（m）
12    float   PositionZ     位置Z（m）
16    float   VelocityX     速度X（m/s）
20    float   VelocityY     速度Y（m/s）
24    float   VelocityZ     速度Z（m/s）
28    float   Roll          滚转角（rad）
32    float   Pitch         俯仰角（rad）
36    float   Yaw           偏航角（rad）
40    float   Health        血量（0-100）
44    int32   StateId       状态机状态
48    int32   BuffMask      Buff位掩码
52    int64   Timestamp     时间戳（ns）
─────────────────────────────
总计：60字节
```

### 2.2 数据点定义（相当于OPC Tag）

| Tag名称 | 数据类型 | 单位 | 范围 | 读写 |
|---------|----------|------|------|------|
| PlayerId | int32 | - | 1-16 | R |
| PositionX | float | m | ±10000 | R/W |
| VelocityX | float | m/s | ±700 | R |
| Health | float | - | 0-100 | R |
| StateId | int32 | enum | 0-27 | R/W |
| BuffMask | int32 | bitmask | 0-1023 | R/W |

## 三、通信机制

### 3.1 共享内存（实时数据）

```
共享内存映射：
  偏移0: 玩家数量（int32）
  偏移4: 玩家1数据（60字节）
  偏移64: 玩家2数据（60字节）
  ...
  总大小: 4 + 16×60 = 964字节
```

### 3.2 事件总线（相当于OPC A&E）

| 事件类型 | 触发条件 | 数据 |
|----------|----------|------|
| AircraftSpawned | 飞行器生成 | ID/类型/位置 |
| AircraftDestroyed | 击毁 | ID/击杀者 |
| WeaponFired | 开火 | 射手/武器/目标 |
| BuffApplied | Buff生效 | 目标/类型/时长 |

### 3.3 数据湖（相当于OPC HDA）

```
存储格式：JSON
按日期/类别组织
支持查询/回放/分析
```

## 四、接入规范

### 4.1 客户端接入流程

```
1. 注册玩家 → 分配ID
2. 映射共享内存 → 获得读写权限
3. 订阅事件 → 接收实时通知
4. 写入数据 → 更新自身状态
5. 读取数据 → 获取其他玩家状态
```

### 4.2 第三方系统接入

```
OPC UA适配器：
  本协议 → OPC UA网关 → 工业软件

示例映射：
  PositionX → ns=1;s=PositionX
  Health    → ns=1;s=Health
  StateId   → ns=1;s=StateId
```

## 五、时间同步

| 时钟源 | 精度 | 用途 |
|--------|------|------|
| CPU TSC | <1ns | 内部计时 |
| 共享时钟 | 1ms | 多进程同步 |
| NTP | 1-10ms | 分布式同步 |

## 六、安全

```
- 共享内存：本机进程访问
- 网络传输：加密（可选）
- 数据校验：CRC32
- 版本控制：协议版本号
```

---

**参考标准**：
- OPC UA Part 1-14
- IEEE 1516（HLA）
- DDS（数据分发服务）
'@

Set-Content -Path $protocolPath -Value $protocol -Encoding UTF8
Write-Host "[√] 协议规范创建完成" -ForegroundColor Green
```

## OPC解释

**OPC不是One Person Company**，是：

```
OPC = Open Platform Communications
     = 开放平台通信

历史：
  1996年：OLE for Process Control（微软OLE技术）
  2008年：改名Open Platform Communications
  2015年：OPC UA成为IEC 62541标准
  
用途：
  工业设备（PLC/传感器/SCADA）之间的数据交换标准
  
你要对标的是：
  OPC DA - 实时数据访问（你的共享内存）
  OPC A&E - 告警和事件（你的事件总线）
  OPC HDA - 历史数据访问（你的数据湖）
```

**你的项目无意中实现了一个迷你OPC系统。** 这就是商业化的技术基础。

先告诉我AeroCFD的编译错误，我帮你修。