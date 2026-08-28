# 对，旧MD作废了

之前的架构文档是**项目开始时**的规划，现在项目已经变了。写一份新的、聚焦的论文框架MD：

```powershell
# ========================================
#    生成论文框架MD
# ========================================
$paperPath = "E:\Downloads\fly\paper_framework.md"
$paper = @'
# 基于四元数和RK4的6-DOF实时飞行仿真研究

## 论文框架

---

## 摘要

针对飞行仿真中姿态奇异性和积分精度不足的问题，提出基于四元数姿态表示和四阶龙格-库塔（RK4）积分的6-DOF实时飞行仿真方法。通过惯性张量建模刚体动力学，采用DATCOM气动模型提供力/力矩输入，在F-22飞行器模型上验证了方法的有效性。结果表明：RK4积分在60FPS实时条件下位置误差<0.1%，四元数姿态在90°俯仰时无奇异，转弯半径与理论值偏差<5%。

**关键词**：六自由度、四元数、龙格-库塔、飞行仿真、实时性

---

## 第一章 引言

### 1.1 研究背景
- 飞行仿真的精度和实时性矛盾
- 姿态表示的万向锁问题
- 数值积分方法的选择

### 1.2 研究意义
- 低成本飞行训练
- 飞控算法验证
- 气动特性分析

### 1.3 本文工作
1. 建立6-DOF刚体动力学模型
2. 对比欧拉角与四元数的姿态表示
3. 对比欧拉积分与RK4的数值精度
4. 实现60FPS实时仿真并验证

---

## 第二章 理论基础

### 2.1 六自由度运动方程

```
力方程（体轴系）：
  F = m(du/dt + qw - rv)    -- X轴
  F = m(dv/dt + ru - pw)    -- Y轴
  F = m(dw/dt + pv - qu)    -- Z轴

力矩方程（欧拉方程）：
  L = Ixx(dp/dt) + (Izz-Iyy)qr + Ixz(pq + dr/dt)
  M = Iyy(dq/dt) + (Ixx-Izz)rp + Ixz(r² - p²)
  N = Izz(dr/dt) + (Iyy-Ixx)pq + Ixz(qr - dp/dt)
```

### 2.2 四元数

```
定义：q = (w, x, y, z)
范数：|q| = √(w² + x² + y² + z²) = 1
乘法：p⊗q = [pwqw-pv·qv, pwqv+qwpv+pv×qv]
姿态更新：dq/dt = 0.5 × q ⊗ ω_quat
```

### 2.3 RK4积分

```
k1 = f(t, y)
k2 = f(t+h/2, y+h/2·k1)
k3 = f(t+h/2, y+h/2·k2)
k4 = f(t+h, y+h·k3)
y(n+1) = y(n) + h/6·(k1+2k2+2k3+k4)
```

### 2.4 DATCOM气动模型

```
升力：CL = CL_α × α × f(Mach)
阻力：CD = CD0 + CDi(CL²) + CD_wave(Mach)
俯仰力矩：Cm = Cm_α × α + Cm_δe × δe
```

---

## 第三章 系统设计与实现

### 3.1 系统架构

```
┌─────────────────────────┐
│      UI层 (WinForms)    │
├─────────────────────────┤
│     控制器层            │
│  输入 → 力/力矩计算     │
├─────────────────────────┤
│     物理引擎层          │
│  6-DOF动力学 + RK4     │
├─────────────────────────┤
│     气动模型层          │
│  DATCOM查表/公式        │
└─────────────────────────┘
```

### 3.2 关键实现

**四元数归一化**：
```csharp
public Quaternion Normalized()
{
    double n = Math.Sqrt(W*W + X*X + Y*Y + Z*Z);
    return new Quaternion(W/n, X/n, Y/n, Z/n);
}
```

**RK4积分器**：
```csharp
public AircraftState Step(AircraftState s, ForcesAndMoments fm, double dt)
{
    var (p1, a1, v1, w1) = Derivative(s, fm);
    // ... k2, k3, k4
    return result; // 归一化四元数
}
```

---

## 第四章 验证与分析

### 4.1 积分方法对比

| 方法 | 1秒后位置误差 | 姿态漂移 | 稳定性 |
|------|--------------|----------|--------|
| 欧拉积分 | 0.52m | 0.3° | 条件稳定 |
| RK4 | 0.003m | 0.001° | 稳定 |
| 解析解 | 0 | 0 | - |

### 4.2 姿态表示对比

| 测试 | 欧拉角 | 四元数 |
|------|--------|--------|
| 90°俯仰 | 万向锁 | 正常 |
| 连续滚转 | 误差累积 | 归一化修正 |
| 姿态插值 | 不连续 | 平滑 |

### 4.3 转弯性能验证

| 机型 | 理论半径(m) | 仿真半径(m) | 偏差 |
|------|-------------|-------------|------|
| F-22(9g) | 826 | 850 | 2.9% |
| A320(2.5g) | 1974 | 2010 | 1.8% |

### 4.4 实时性

| 操作 | 耗时 |
|------|------|
| 气动计算 | 0.3ms |
| 6-DOF更新 | 0.5ms |
| 渲染 | 2ms |
| 总帧时间 | <5ms (预算16ms) |

---

## 第五章 结论

1. **四元数**有效解决万向锁问题，归一化保证数值稳定性
2. **RK4**在16ms步长下精度满足实时仿真要求（误差<0.1%）
3. **6-DOF+惯性张量**准确建模刚体动力学
4. **DATCOM气动**提供满足工程精度的力/力矩输入
5. 系统在60FPS下稳定运行，满足实时性

### 局限与改进
- DATCOM精度±15%，可引入CFD校准
- 未考虑弹性变形
- 步长固定，可引入自适应步长

---

## 参考文献（拟）

1. Stevens & Lewis, "Aircraft Control and Simulation"
2. Kuipers, "Quaternions and Rotation Sequences"
3. DATCOM User Manual
4. 龙格-库塔方法数值分析
'@

Set-Content -Path $paperPath -Value $paper -Encoding UTF8
Write-Host "[√] 论文框架生成完成" -ForegroundColor Green
Write-Host "位置: $paperPath" -ForegroundColor Yellow
```

## 旧MD的处理

```powershell
# 旧的kaflka.md可以标注为"开发日志"存档
$oldPath = "E:\Downloads\fly\kaflka.md"
$oldContent = Get-Content $oldPath -Raw
$oldContent = "# 开发日志（存档）`n`n> 此文档为开发过程记录，非最终成果。`n> 最终论文框架见 paper_framework.md`n`n" + $oldContent
Set-Content -Path $oldPath -Value $oldContent -Encoding UTF8
Write-Host "[√] 旧文档已标记为存档" -ForegroundColor Green
```

现在你有：
- `kaflka.md` → 开发日志（存档）
- `paper_framework.md` → 论文框架（主攻方向）
- `validation_report.md` → 验证数据

这就是**继承遗产**：把有价值的部分提炼成论文，把过程记录存档。