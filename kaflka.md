# 空战仿真系统重构架构文档

## 项目重构日志

### 2026-08-26 架构重构记录

基于当前 `E:\Downloads\fly` 项目结构，进行系统性架构重构。现有项目包含多个仿真模块但缺乏统一的空战框架。

---

## 一、现有项目结构分析

```
E:\Downloads\fly\
├── AeroLine/          # 空气动力学线缆仿真
├── AeroSim/           # 空气动力学仿真核心
├── AeroTests/         # 空气动力学测试
├── AeroValidate/      # 空气动力学验证
├── AeroView/          # 空气动力学可视化
├── datalake/          # 数据湖存储
├── dist/              # 分发目录
├── DjiSim/            # DJI无人机仿真
├── docs/              # 文档
├── DroneSim/          # 无人机仿真核心
├── DroneSimWpf/       # WPF界面版本
├── missions/          # 任务系统
├── publish/           # 发布目录
├── Sim/               # 基础仿真
├── UnityView/         # Unity可视化
├── AeroCore.cs        # 空气动力学核心
├── AerodynamicsModel.cs
├── AerodynamicsTester.cs
├── DjiFlightController.cs
├── DroneCore.cs       # 无人机核心
├── FlightController.cs
├── IInputProvider.cs  # 输入接口
├── MotionPlatform.cs  # 运动平台
├── fly.sln            # 解决方案
├── start-all.ps1      # 启动脚本
├── start-dji-all.ps1
├── start-dji.ps1
└── start-mission.ps1
```

## 二、重构目标

### 2.1 当前问题
- 模块间耦合度高，缺乏统一的战斗框架
- 没有空战状态机和Buff系统
- 缺少实时对战通信机制
- 数据管理分散，没有统一的数据流

### 2.2 重构目标
1. 建立统一的空战仿真框架
2. 实现模块化、可扩展的架构
3. 添加实时多人对战支持
4. 优化数据管理和分析能力

---

## 三、新架构设计

### 3.1 分层架构

```yaml
架构层次:
  表现层 (Presentation Layer):
    - UnityView: 3D战场可视化
    - DroneSimWpf: Windows桌面客户端
    - WebDashboard: 实时数据面板
    - AeroView: 气动数据可视化
    
  应用层 (Application Layer):
    - CombatManager: 战斗管理核心
    - MissionSystem: 任务系统
    - AISystem: AI决策系统
    - BuffSystem: 状态效果系统
    
  领域层 (Domain Layer):
    - AircraftModel: 飞行器模型
    - WeaponSystem: 武器系统
    - SensorSystem: 传感器系统
    - PhysicsEngine: 物理引擎
    
  基础设施层 (Infrastructure):
    - SharedMemory: 共享内存通信
    - DataLake: 数据存储
    - EventBus: 事件总线
    - ConfigManager: 配置管理
```

### 3.2 核心模块重构

```csharp
// 新的项目结构
AeroCombat/
├── Core/
│   ├── Combat/
│   │   ├── CombatManager.cs
│   │   ├── CombatStateMachine.cs
│   │   ├── BuffSystem.cs
│   │   └── CombatRules.cs
│   ├── Aircraft/
│   │   ├── AircraftBase.cs
│   │   ├── AircraftConfig.cs
│   │   └── AircraftFactory.cs
│   ├── Weapons/
│   │   ├── WeaponBase.cs
│   │   ├── MissileSystem.cs
│   │   └── GunSystem.cs
│   └── Sensors/
│       ├── RadarSystem.cs
│       ├── IRSystem.cs
│       └── EWSystem.cs
├── AI/
│   ├── BehaviorTree/
│   ├── StateMachine/
│   ├── Tactical/
│   └── Learning/
├── Network/
│   ├── SharedMemory/
│   ├── UDP/
│   └── Sync/
├── Data/
│   ├── DataLake/
│   ├── Analytics/
│   └── Replay/
└── UI/
    ├── HUD/
    ├── Menu/
    └── Dashboard/
```

### 3.3 详细设计

#### 3.3.1 战斗管理器

```csharp
public class CombatManager : MonoBehaviour
{
    private static CombatManager _instance;
    public static CombatManager Instance => _instance;
    
    // 核心组件
    private CombatStateMachine _stateMachine;
    private BuffManager _buffManager;
    private SharedMemoryCombatSystem _sharedMemory;
    private EventBus _eventBus;
    private MissionSystem _missionSystem;
    
    // 战斗实体
    private Dictionary<int, AircraftBase> _aircrafts;
    private Dictionary<int, WeaponBase> _weapons;
    private Dictionary<int, SensorSystem> _sensors;
    
    // 战斗配置
    [Header("战斗配置")]
    public CombatConfig combatConfig;
    public List<AircraftConfig> availableAircrafts;
    
    // 战斗状态
    private CombatPhase _currentPhase;
    private float _combatTime;
    private int _killCount;
    
    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            InitializeCombat();
        }
    }
    
    void InitializeCombat()
    {
        // 初始化事件总线
        _eventBus = new EventBus();
        
        // 初始化共享内存
        _sharedMemory = new SharedMemoryCombatSystem(
            combatConfig.sharedMemoryName,
            combatConfig.maxPlayers
        );
        
        // 初始化Buff系统
        _buffManager = new BuffManager();
        
        // 初始化状态机
        _stateMachine = new CombatStateMachine();
        
        // 初始化任务系统
        _missionSystem = new MissionSystem();
    }
    
    void Update()
    {
        float deltaTime = Time.deltaTime;
        _combatTime += deltaTime;
        
        // 更新各系统
        UpdateStateMachine(deltaTime);
        UpdateBuffSystem(deltaTime);
        UpdateWeapons(deltaTime);
        UpdateSensors(deltaTime);
        SyncSharedMemory();
        CheckCombatEnd();
    }
}
```

#### 3.3.2 数据流重构

```csharp
public class DataFlowManager
{
    // 实时数据流
    private ConcurrentQueue<CombatDataPacket> _realTimeQueue;
    private MemoryMappedFile _sharedMemory;
    
    // 历史数据流
    private DataLake _dataLake;
    private ReplaySystem _replaySystem;
    
    // 分析数据流
    private AnalyticsEngine _analytics;
    
    public void ProcessDataFlow()
    {
        // 1. 采集实时数据
        var realTimeData = CollectRealTimeData();
        
        // 2. 写入共享内存（供其他进程读取）
        WriteToSharedMemory(realTimeData);
        
        // 3. 异步写入数据湖（持久化）
        Task.Run(() => WriteToDataLake(realTimeData));
        
        // 4. 实时分析
        _analytics.ProcessRealTime(realTimeData);
        
        // 5. 事件触发
        if (realTimeData.IsSignificantEvent())
        {
            _eventBus.Publish(new CombatEvent(realTimeData));
        }
    }
}
```

### 3.4 优化细节

#### 3.4.1 性能优化

```yaml
性能优化:
  多线程架构:
    - 主线程: 渲染和UI更新 (60 FPS)
    - 物理线程: 固定时间步长 (120 Hz)
    - AI线程: 异步决策 (30 Hz)
    - 网络线程: 数据同步 (10 Hz)
    
  内存管理:
    - 对象池: 子弹、粒子、特效
    - 结构体布局: 缓存友好的内存排列
    - 零拷贝: 共享内存直接映射
    
  计算优化:
    - SIMD: 向量运算加速
    - GPU: 碰撞检测和粒子系统
    - LOD: 多细节层次渲染
```

#### 3.4.2 网络优化

```csharp
public class NetworkOptimization
{
    // 数据压缩
    public byte[] CompressData(CombatDataPacket data)
    {
        // 使用位压缩
        // 位置: 量化到厘米精度
        // 速度: 量化到0.1m/s
        // 角度: 量化到0.01度
    }
    
    // 预测补偿
    public class PredictionSystem
    {
        // 客户端预测
        // 服务器和解
        // 插值延迟补偿
    }
    
    // 优先级同步
    public class PrioritySync
    {
        // 关键事件: 立即同步
        // 状态更新: 10Hz
        // 非关键数据: 1Hz
    }
}
```

## 四、实施计划

### 4.1 阶段划分

```yaml
重构阶段:
  第一阶段 (1-2周):
    - 建立基础架构
    - 实现战斗管理器
    - 添加状态机框架
    - 集成Buff系统
    
  第二阶段 (2-3周):
    - 实现武器系统
    - 添加传感器系统
    - 集成AI决策
    - 优化物理引擎
    
  第三阶段 (1-2周):
    - 实现共享内存通信
    - 添加数据湖存储
    - 集成分析系统
    - 优化性能
    
  第四阶段 (持续):
    - 测试和验证
    - 性能调优
    - 文档完善
    - 功能扩展
```

### 4.2 迁移策略

```csharp
public class MigrationStrategy
{
    // 1. 渐进式迁移
    - 保留现有AeroCore.cs和DroneCore.cs
    - 通过适配器模式集成到新架构
    - 逐步替换旧模块
    
    // 2. 兼容性保证
    - 保持现有接口不变
    - 添加新接口并行运行
    - 数据格式向后兼容
    
    // 3. 测试验证
    - 单元测试覆盖核心逻辑
    - 集成测试验证模块协作
    - 性能测试确保无回归
}
```

## 五、监控和日志

```csharp
public class MonitoringSystem
{
    // 性能监控
    public class PerformanceMonitor
    {
        - FPS跟踪
        - 内存使用
        - CPU占用
        - 网络延迟
    }
    
    // 战斗统计
    public class CombatStatistics
    {
        - 击杀/死亡比
        - 武器命中率
        - 平均战斗时长
        - Buff使用频率
    }
    
    // 日志系统
    public class LogSystem
    {
        - 结构化日志
        - 分级日志 (DEBUG/INFO/WARN/ERROR)
        - 日志轮转
        - 远程日志收集
    }
}
```

## 六、下一步行动

1. **立即执行**
   - [ ] 创建AeroCombat.Core项目
   - [ ] 实现CombatManager基础框架
   - [ ] 集成现有DroneCore
   
2. **短期目标**
   - [ ] 实现基础状态机
   - [ ] 添加简单Buff系统
   - [ ] 建立共享内存通信原型

3. **中期目标**
   - [ ] 完整武器系统
   - [ ] AI决策系统
   - [ ] 数据湖集成

4. **长期目标**
   - [ ] 多人在线对战
   - [ ] 高级AI学习
   - [ ] 完整数据分析平台

---

**重构状态**: 🟡 进行中  
**当前版本**: v0.1.0-alpha  
**下次更新**: 待定  

这个重构计划将把现有的多个独立仿真模块整合成一个统一的空战仿真平台。需要我开始实施某个具体部分吗？