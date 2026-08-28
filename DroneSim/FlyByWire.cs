using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aero.DroneSim
{
    /// <summary>
    /// Fly-by-Wire Flight Control System
    /// Simulates the complete digital flight control architecture
    /// </summary>
    
    // ============================================
    // 1. 飞控计算机通道（余度管理）
    // ============================================
    public enum FccChannel
    {
        Primary,      // 主通道
        Secondary,    // 备份通道
        Tertiary,     // 第三通道（仅关键系统）
        Monitor       // 监控通道（不输出，只监控）
    }
    
    public enum FccStatus
    {
        Active,       // 活动
        Standby,      // 热备份
        Failed,       // 故障
        Monitoring,   // 监控中
        Offline       // 离线
    }
    
    /// <summary>
    /// 单个飞控计算机通道
    /// </summary>
    public class FccChannelUnit
    {
        public FccChannel ChannelId { get; }
        public FccStatus Status { get; set; } = FccStatus.Standby;
        public float Health { get; set; } = 1f;
        public float SelfTestCoverage { get; set; } = 0.95f;  // 自检覆盖率
        public int ErrorCount { get; set; } = 0;
        
        private System.Random rng;
        
        public FccChannelUnit(FccChannel channel, int seed)
        {
            ChannelId = channel;
            rng = new System.Random(seed);
        }
        
        /// <summary>
        /// 自检（Power-On Self Test）
        /// </summary>
        public bool RunSelfTest()
        {
            // 模拟自检
            float testResult = (float)rng.NextDouble();
            bool passed = testResult < SelfTestCoverage * Health;
            
            if (!passed)
                ErrorCount++;
            
            return passed;
        }
        
        /// <summary>
        /// 模拟瞬时故障
        /// </summary>
        public bool CheckTransientFault()
        {
            // 随机故障概率
            float faultProb = 0.001f * (1f - Health);
            return rng.NextDouble() < faultProb;
        }
    }
    
    /// <summary>
    /// 电传飞控计算机（完整余度管理）
    /// </summary>
    public class FlyByWireComputer
    {
        // 余度配置
        public FccChannelUnit Primary { get; private set; }
        public FccChannelUnit Secondary { get; private set; }
        public FccChannelUnit Monitor { get; private set; }
        
        // 投票结果
        public FccChannel ActiveChannel { get; private set; } = FccChannel.Primary;
        public int VotingFaults { get; private set; } = 0;
        
        // 信号有效性
        private Dictionary<string, bool> signalValidity = new();
        
        public FlyByWireComputer()
        {
            Primary = new FccChannelUnit(FccChannel.Primary, 100);
            Secondary = new FccChannelUnit(FccChannel.Secondary, 200);
            Monitor = new FccChannelUnit(FccChannel.Monitor, 300);
            
            Primary.Status = FccStatus.Active;
            Secondary.Status = FccStatus.Standby;
            Monitor.Status = FccStatus.Monitoring;
        }
        
        /// <summary>
        /// 上电自检
        /// </summary>
        public bool PowerOnSelfTest()
        {
            bool primaryOk = Primary.RunSelfTest();
            bool secondaryOk = Secondary.RunSelfTest();
            bool monitorOk = Monitor.RunSelfTest();
            
            if (primaryOk && monitorOk)
            {
                Primary.Status = FccStatus.Active;
                Secondary.Status = FccStatus.Standby;
                Monitor.Status = FccStatus.Monitoring;
                ActiveChannel = FccChannel.Primary;
                return true;
            }
            else if (secondaryOk && monitorOk)
            {
                Primary.Status = FccStatus.Failed;
                Secondary.Status = FccStatus.Active;
                Monitor.Status = FccStatus.Monitoring;
                ActiveChannel = FccChannel.Secondary;
                return true;
            }
            else
            {
                return false;  // 无可用通道
            }
        }
        
        /// <summary>
        /// 三余度表决（Triplex Voting）
        /// </summary>
        public float TripleVote(float signal1, float signal2, float signal3, string signalName)
        {
            // 计算中值
            float[] values = { signal1, signal2, signal3 };
            Array.Sort(values);
            float median = values[1];
            
            // 检查偏差
            float deviation1 = Mathf.Abs(signal1 - median);
            float deviation2 = Mathf.Abs(signal2 - median);
            float deviation3 = Mathf.Abs(signal3 - median);
            
            float threshold = 0.5f;  // 允许偏差
            bool valid1 = deviation1 < threshold;
            bool valid2 = deviation2 < threshold;
            bool valid3 = deviation3 < threshold;
            
            signalValidity[signalName] = valid1 && valid2 && valid3;
            
            if (!signalValidity[signalName])
                VotingFaults++;
            
            return median;
        }
        
        /// <summary>
        /// 故障切换
        /// </summary>
        public bool SwitchChannel(FccChannel newChannel)
        {
            if (newChannel == FccChannel.Primary && Primary.Status != FccStatus.Failed)
            {
                Primary.Status = FccStatus.Active;
                Secondary.Status = FccStatus.Standby;
                ActiveChannel = FccChannel.Primary;
                return true;
            }
            else if (newChannel == FccChannel.Secondary && Secondary.Status != FccStatus.Failed)
            {
                Secondary.Status = FccStatus.Active;
                Primary.Status = FccStatus.Standby;
                ActiveChannel = FccChannel.Secondary;
                return true;
            }
            return false;
        }
        
        /// <summary>
        /// 检查并处理故障
        /// </summary>
        public void CheckFaults()
        {
            if (Primary.Status == FccStatus.Active && Primary.CheckTransientFault())
            {
                Primary.Status = FccStatus.Failed;
                SwitchChannel(FccChannel.Secondary);
                Console.WriteLine("[FBW] Primary FCC failed! Switching to Secondary.");
            }
            else if (Secondary.Status == FccStatus.Active && Secondary.CheckTransientFault())
            {
                Secondary.Status = FccStatus.Failed;
                Console.WriteLine("[FBW] Secondary FCC failed! No backup available.");
            }
        }
        
        public string GetStatus()
        {
            return $"Primary={Primary.Status}, Secondary={Secondary.Status}, Monitor={Monitor.Status}, Active={ActiveChannel}";
        }
    }
    
    /// <summary>
    /// 电传飞控作动器（电动/电液）
    /// </summary>
    public class ElectroActuator
    {
        public string ActuatorName { get; }
        public float MaxRate { get; }       // deg/s
        public float MaxForce { get; }      // N
        public float ResponseTime { get; }  // s
        
        private float currentPosition = 0f;
        private float targetPosition = 0f;
        
        public ElectroActuator(string name, float maxRate = 60f, float maxForce = 500f, float responseTime = 0.01f)
        {
            ActuatorName = name;
            MaxRate = maxRate;
            MaxForce = maxForce;
            ResponseTime = responseTime;
        }
        
        public void SetCommand(float positionCmd, float dt)
        {
            targetPosition = Mathf.Clamp(positionCmd, -30f, 30f);  // ±30度行程
            
            // 速率限制
            float maxDelta = MaxRate * dt;
            float delta = targetPosition - currentPosition;
            delta = Mathf.Clamp(delta, -maxDelta, maxDelta);
            currentPosition += delta;
        }
        
        public float GetPosition() => currentPosition;
    }
    
    /// <summary>
    /// 电传飞控完整系统
    /// </summary>
    public class FlyByWireSystem
    {
        public FlyByWireComputer Computer { get; private set; }
        public Dictionary<string, ElectroActuator> Actuators { get; private set; }
        
        // 控制律
        private PidController pitchRatePid;
        private PidController rollRatePid;
        private PidController yawRatePid;
        
        public FlyByWireSystem()
        {
            Computer = new FlyByWireComputer();
            
            Actuators = new Dictionary<string, ElectroActuator>
            {
                ["elevator_left"] = new ElectroActuator("Elevator Left"),
                ["elevator_right"] = new ElectroActuator("Elevator Right"),
                ["aileron_left"] = new ElectroActuator("Aileron Left"),
                ["aileron_right"] = new ElectroActuator("Aileron Right"),
                ["rudder"] = new ElectroActuator("Rudder", maxRate: 40f)
            };
            
            pitchRatePid = new PidController(0.5f, 0.01f, 0.05f);
            rollRatePid = new PidController(0.5f, 0.01f, 0.05f);
            yawRatePid = new PidController(0.3f, 0.005f, 0.03f);
        }
        
        /// <summary>
        /// 上电自检
        /// </summary>
        public bool Initialize()
        {
            Console.WriteLine("[FBW] Power-On Self Test...");
            bool result = Computer.PowerOnSelfTest();
            Console.WriteLine($"[FBW] Self test result: {(result ? "PASSED" : "FAILED")}");
            return result;
        }
        
        /// <summary>
        /// 完整控制律计算
        /// </summary>
        public Dictionary<string, float> ComputeControlLaws(Vector3 angularRate, Vector3 stickInput, float dt)
        {
            // 检查故障
            Computer.CheckFaults();
            
            // 控制律计算（角速率反馈）
            float pitchCmd = pitchRatePid.Update(stickInput.x - angularRate.x, dt);
            float rollCmd = rollRatePid.Update(stickInput.z - angularRate.z, dt);
            float yawCmd = yawRatePid.Update(stickInput.y - angularRate.y, dt);
            
            // 三余度表决
            float votedPitch = Computer.TripleVote(pitchCmd, pitchCmd * 1.01f, pitchCmd * 0.99f, "pitch");
            float votedRoll = Computer.TripleVote(rollCmd, rollCmd * 1.01f, rollCmd * 0.99f, "roll");
            float votedYaw = Computer.TripleVote(yawCmd, yawCmd * 1.01f, yawCmd * 0.99f, "yaw");
            
            // 分配作动器
            var commands = new Dictionary<string, float>
            {
                ["elevator_left"] = votedPitch,
                ["elevator_right"] = votedPitch,
                ["aileron_left"] = votedRoll,
                ["aileron_right"] = -votedRoll,
                ["rudder"] = votedYaw
            };
            
            // 更新作动器
            foreach (var cmd in commands)
            {
                if (Actuators.ContainsKey(cmd.Key))
                    Actuators[cmd.Key].SetCommand(cmd.Value, dt);
            }
            
            return commands;
        }
        
        public void PrintStatus()
        {
            Console.WriteLine($"[FBW] {Computer.GetStatus()}");
            Console.WriteLine("[FBW] Actuator positions:");
            foreach (var actuator in Actuators)
            {
                Console.WriteLine($"  {actuator.Key}: {actuator.Value.GetPosition():F2}°");
            }
        }
    }
}