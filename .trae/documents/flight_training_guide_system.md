# 飞行训练引导系统 (Flight Training Guide System)

## Context

**问题**：当前飞行模拟器信息架构对新手不友好：
- HUD 显示大量术语（Cl/Cd/Cy/Mach/AoA/β/力矩/舵偏），但没有任何解释这些数字代表什么、应该怎么操作
- 没有引导式训练流程，用户面对满屏数字不知道该做什么
- FBW 四种模式（DIRECT/RATE/ATTITUDE/AP）的内部机制不透明，用户不理解每种模式在做什么、为什么这样响应
- 缺少"目标→操作→反馈→下一目标"的训练循环

**目标**：构建一个分阶段训练引导系统，把"看不懂的遥测数据"翻译成"现在该做什么"的可执行指令，让新手能在 5 分钟内完成首次平飞训练。

## 设计方案：分阶段任务引导 + 智能提示系统

### 核心思路
不重写整个 HUD，而是新增一个 **TrainingSystem** 模块，作为 HUD 的"教练叠加层"：
- 屏幕中部显示当前任务目标（大字、带颜色）
- 屏幕底部显示"下一步该按什么键"
- 实时检测任务完成度，自动推进阶段
- 完成所有阶段后切换到"自由飞行"模式

### 训练阶段设计（7 阶段，由浅入深）

| 阶段 | 任务名 | 目标 | 提示 | 完成条件 |
|---|---|---|---|---|
| 0 | 启动检查 | 了解基本布局 | "观察屏幕：左上遥测、右上操作、顶部模式、底部控制条" | 5 秒后自动推进 |
| 1 | 油门控制 | 学会加速 | "按住 R 键加油门到 50%" | Throttle ≥ 0.45 |
| 2 | 起飞抬轮 | 学会拉杆 | "轻按 W 抬头，目标俯仰 +8°" | PitchDeg ≥ 6° 持续 1 秒 |
| 3 | 爬升控制 | 学会保持爬升率 | "保持俯仰 +5°~+10°，爬升到 200m" | Altitude ≥ 200m |
| 4 | 改平飞 | 学会改平 | "松开 W，飞机自动保持姿态（ATTITUDE 模式）" | PitchDeg ∈ [-2°, +5°] 持续 3 秒 |
| 5 | 滚转控制 | 学会转弯 | "轻按 D 右滚 30°" | RollDeg ∈ [25°, 35°] |
| 6 | 改平返回 | 学会改平滚转 | "松开 D，等副翼回中" | RollDeg ∈ [-5°, +5°] 持续 2 秒 |
| 7 | 完成 | 自由飞行 | "训练完成！按 M 切换模式探索更多" | 自由飞行 |

### 模块设计

#### 新文件：`AeroView/TrainingSystem.cs`
```csharp
public sealed class TrainingSystem
{
    public int CurrentStage { get; private set; } = 0;
    public string StageTitle { get; }      // "阶段 1/7：油门控制"
    public string Objective { get; }       // "按住 R 键加油门到 50%"
    public string Hint { get; }            // "当前油门：23%，目标 50%"
    public float Progress { get; }         // 0..1 完成度
    public bool IsCompleted { get; }       // 全部完成
    
    public void Update(in FlightState state, KeyboardController ctl, float dt);
    public void SkipStage();  // 按 T 键跳过当前阶段
    public void Reset();      // 重新开始训练
}
```

#### 修改：`AeroView/Hud.cs`
- 新增 `DrawTrainingOverlay(TrainingSystem trainer, ...)` 方法
- 在 `Draw()` 主流程末尾调用（最上层叠加）
- 显示位置：
  - 屏幕中部偏上：当前阶段名 + 目标（大字，绿色）
  - 屏幕中部偏下：实时提示（小字，黄色）
  - 进度条：屏幕顶部（替代/共存于 FBW 模式显示）

#### 修改：`AeroView/Program.cs`
- 新增 `TrainingSystem trainer` 字段
- `OnUpdateFrame`：调用 `trainer.Update(latest, controller, dt)`
- `OnRenderFrame`：在 `hud.Draw()` 之后调用 `hud.DrawTrainingOverlay(trainer, ...)`
- `OnKeyDown`：T 键 = 跳过阶段，Y 键 = 重置训练

#### 修改：`AeroView/KeyboardController.cs`
- 暴露 `CurFbwMode` 给 TrainingSystem（已有）
- 新增 `IsKeyPressed` 转发（用于检测 R/F 按住状态）

### 智能提示系统（核心价值）

不只是"显示目标"，而是**根据当前状态给出针对性反馈**：

| 状态 | 提示示例 |
|---|---|
| 油门低 | "油门 23%，继续按住 R 加油" |
| 油门接近目标 | "油门 47%，快到了，松开 R" |
| 俯仰过高 | "俯仰 +15° 太高，目标 +8°，松开 W" |
| 俯仰过低 | "俯仰 -3° 太低，轻按 W 抬头" |
| 失速接近 | "AoA 12° 接近失速，立即松开 W！" |
| 滚转过猛 | "滚转 60° 过大，松开 D" |
| 完成阶段 | "✓ 阶段完成，下一阶段：爬升控制" |

### AP 模式原理说明（回应用户疑问）

在阶段 7 完成后，自动切到 AP 模式并在 HUD 显示原理说明：

```
[AP 自动驾驶原理]
AP 模式做什么：
1. 高度保持：当前高度 vs 目标高度 → 计算目标俯仰角 → PID 控制升降舵
   例：低于目标 100m → 目标俯仰 +2° → 自动拉杆爬升
2. 航向保持：当前航向 vs 目标航向 → 计算目标滚转角 → PID 控制副翼
   例：偏左 10° → 目标滚转 +3° → 自动右滚
3. 协调转弯：检测侧滑角 β → 反向打方向舵消除侧滑

按 M 切换其他模式体验差异：
- DIRECT：你直接控制舵面（最原始，最难）
- RATE：你控制角速度（中等）
- ATTITUDE：你控制目标姿态（推荐新手）
- AP：自动驾驶接管（最简单）
```

## 实施步骤

### Step 1：创建 TrainingSystem 核心逻辑
**文件**：`AeroView/TrainingSystem.cs`（新建）
- 实现 7 阶段状态机
- 每阶段定义 `Objective` / `Hint` / `Progress` / `IsStageComplete`
- 阶段切换条件检测（基于 FlightState + 键盘状态）

### Step 2：扩展 HUD 绘制
**文件**：`AeroView/Hud.cs`
- 新增 `DrawTrainingOverlay(TrainingSystem trainer, int vw, int vh)` 方法
- 复用 `DrawTextColored` 已有方法
- 三层布局：目标（上）、进度（中）、提示（下）
- 阶段完成时显示绿色 "✓" 提示 2 秒

### Step 3：集成到主循环
**文件**：`AeroView/Program.cs`
- 新增 `trainer` 字段
- `OnUpdateFrame` 调用 `trainer.Update()`
- `OnRenderFrame` 调用 `hud.DrawTrainingOverlay()`
- `OnKeyDown` 处理 T（跳过）/ Y（重置训练）

### Step 4：键盘扩展
**文件**：`AeroView/KeyboardController.cs`
- 暴露 `tThrottle` / `tPitch` 等目标值（用于训练系统检测"用户在按什么"）
- 已有 `CurFbwMode`，无需改动

### Step 5：默认模式联动
- 训练阶段 0-2：默认 ATTITUDE 模式（已有）
- 阶段 7 完成后：**显示模式选择菜单**（用户选择 AP/ATTITUDE/RATE/DIRECT）
  - 屏幕中部显示菜单：
    ```
    ✓ 训练完成！请选择飞行模式：
    [1] AP 自动驾驶（推荐）- 自动保持高度+航向，观察自动驾驶原理
    [2] ATTITUDE 姿态保持 - 继续手动飞行巩固肌肉记忆
    [3] RATE 速率指令 - 中级难度
    [4] DIRECT 直接链 - 高级难度
    按数字键 1-4 选择
    ```
  - 选择后切到对应模式，并在屏幕显示该模式原理说明（持续 5 秒淡出）

### Step 6：模式原理说明卡片（回应用户"自动驾驶原理是什么"）

**新增方法**：`Hud.DrawModeExplanation(uint fbwMode, float alpha, int vw, int vh)`

每种模式显示一张"原理卡片"（半透明背景 + 文字），内容：

```
─── AP 自动驾驶原理 ───
1. 高度保持：当前高度 vs 目标高度 → 目标俯仰角 → PID 控升降舵
   低 100m → 目标俯仰 +2° → 自动拉杆爬升
2. 航向保持：当前航向 vs 目标航向 → 目标滚转角 → PID 控副翼
   偏左 10° → 目标滚转 +3° → 自动右滚
3. 协调转弯：检测侧滑角 β → 反向打方向舵消除侧滑
─────────────────────
```

触发时机：
- 训练完成选择模式后（显示 5 秒淡出）
- 按 H 键随时查看当前模式原理

## 实施步骤关键文件
- 新建：`e:\Downloads\fly\AeroView\TrainingSystem.cs`
- 修改：`e:\Downloads\fly\AeroView\Hud.cs`（新增 DrawTrainingOverlay + DrawModeExplanation）
- 修改：`e:\Downloads\fly\AeroView\Program.cs`（接入 trainer + 处理菜单选择按键 + H 键）
- 复用：`e:\Downloads\fly\AeroView\KeyboardController.cs`（CurFbwMode 等）

## 验证方案

1. **编译验证**：`dotnet build AeroView -c Release`，0 错误
2. **运行验证**：启动 AeroSim + AeroView
   - 首次启动应自动进入训练模式，显示 "阶段 0/7：启动检查"
   - 5 秒后自动进入 "阶段 1/7：油门控制"
   - 按住 R 键加油门，提示实时更新（"油门 23%，继续按住 R" → "油门 47%，快到了"）
   - 完成所有阶段后显示菜单：按 1-4 选择模式
   - 选择后显示该模式原理卡片 5 秒
3. **跳过验证**：按 T 键跳过当前阶段，按 Y 键重置训练
4. **原理查看**：任意时刻按 H 键查看当前模式原理
5. **不影响自由飞行**：训练完成后，用户可正常飞行，HUD 回到正常显示

## 不做的事
- 不重写 HUD 遥测显示（保留术语，给高级用户）
- 不引入 ImGui（保持纯 OpenGL 文本，依赖最小化）
- 不做语音/音效引导（仅视觉提示）
- 不做评分系统（只做完成/未完成判定，避免挫败感）
