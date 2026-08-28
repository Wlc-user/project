using System;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Aero;
using Aero.Sim;
using UnityEngine;

namespace Aero.Sim
{
    /// <summary>
    /// 算法核心进程。60Hz 固定步长运行 AeroCore，把状态写入共享内存供可视端读取。
    /// 物理由算法自己做（显式积分），不依赖 Unity Rigidbody。
    /// </summary>
    public static class Program
    {
        // 飞机刚体状态（算法自己维护）
        // 初始：高度 50m，速度 130 m/s 沿 +X（约 470 km/h，战斗机巡航速度）
        // 机头朝 +X 并略抬头 5.5°，速度水平 → 迎角 5.5°
        //   Cl = 0.11 × 5.5 = 0.605
        //   q = 0.5 × 1.225 × 130² = 10370
        //   升力 = q·S·Cl = 10370 × 16.2 × 0.605 ≈ 101700 N
        //   重力 = m·g = 10000·9.81 = 98100 N
        //   余 3600 N 向上，加速度 +0.36 m/s² → 缓慢爬升
        //   油门 60% 推力 12000 N 沿 +X，阻力 ~7900 N，净加速维持速度
        private static Vector3 position = new Vector3(0f, 50f, 0f);
        private static Vector3 velocity = new Vector3(130f, 0f, 0f);
        private static Quaternion quat = Quaternion.Euler(-3.8f, -90f, 0f);  // 机头朝 +X 抬头 3.8°（查表法平飞所需 AoA）
        private static Vector3 angularVelocity = Vector3.zero;

        // 飞机参数
        private const float Gravity = 9.81f;

        // —— 控制律 + 发动机模型 ——
        private static readonly FlyByWire fbw = new FlyByWire();
        private static readonly EngineModel engine = new EngineModel();
        // 上一帧气动输出（供 FBW 使用 AoA/Beta，避免循环依赖）
        private static float lastAoADeg, lastBetaDeg;

        // 算法参数（从 AeroParams.Default 取）
        private static AeroParams aeroParams = AeroParams.Default();

        // 运动平台（washout filter 驱动模型）
        private static MotionPlatform motionPlatform = new MotionPlatform();

        // 教练机风洞表（覆盖完整飞行包线 -10° 到 +20°）
        // 含失速前后过渡，用作 AeroSim 的查表数据源
        private static readonly float[] TrainerAoa = {
            -10f, -8f, -6f, -4f, -2f, 0f, 2f, 4f, 6f, 8f, 10f, 12f, 14f, 15f, 16f, 18f, 20f
        };
        private static readonly float[] TrainerCl = {
            -0.70f, -0.50f, -0.32f, -0.15f, 0.05f, 0.22f, 0.42f, 0.60f, 0.78f, 0.95f, 1.10f, 1.22f, 1.30f, 1.32f, 1.20f, 0.95f, 0.70f
        };
        private static readonly float[] TrainerCd = {
            0.060f, 0.045f, 0.030f, 0.020f, 0.014f, 0.012f, 0.013f, 0.018f, 0.025f, 0.035f, 0.050f, 0.075f, 0.110f, 0.135f, 0.180f, 0.280f, 0.380f
        };

        // 控制输入缓存（油门 18%，使推力略小于阻力，飞机会减速→下降→找到平衡高度）
        private static ControlInput currentInput = new ControlInput
        {
            Sequence = 2,
            Pitch = 0f, Roll = 0f, Yaw = 0f,
            Throttle = 0.18f,
            Brake = 0, Reset = 0, Reserved = 0,
        };

        // 性能监控
        private static long totalIterations;

        public static void Main(string[] args)
        {
            // 捕获所有未处理异常，避免静默退出
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                Console.WriteLine($"[AeroSim][FATAL] 未处理异常：{e.ExceptionObject}");
                Console.WriteLine("[AeroSim][FATAL] 按任意键退出...");
                Console.ReadKey();
            };
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                Console.WriteLine($"[AeroSim][FATAL] 任务未观察异常：{e.Exception}");
                e.SetObserved();
            };

            Console.WriteLine($"[AeroSim] 启动算法核心进程 PID={Environment.ProcessId}");
            Console.WriteLine($"[AeroSim] 固定步长 60Hz (dt=16.67ms)，墙钟驱动累积器，最多追 5 步/帧");

            // 启用风洞查表法（工业级精度，RMS Cl 误差 < 0.001）
            // 设置 USE_TABLE=false 可回退到公式法用于对比测试
            const bool USE_TABLE = true;
            if (USE_TABLE)
            {
                aeroParams.table = new AeroTable
                {
                    aoaDeg = TrainerAoa,
                    cl = TrainerCl,
                    cd = TrainerCd,
                };
                Console.WriteLine($"[AeroSim] 气动模型：查表法 (Trainer, {TrainerAoa.Length} 点, AoA {-10f}°~{20f}°)");
            }
            else
            {
                Console.WriteLine("[AeroSim] 气动模型：公式法 (Cl0 + ClAlpha·α + stallDecay)");
            }

            // 提升进程优先级（Windows）
            try
            {
                Process.GetCurrentProcess().PriorityClass =
                    ProcessPriorityClass.RealTime;   // 高优先级
                Console.WriteLine("[AeroSim] 进程优先级设为 RealTime");
            }
            catch (Exception e)
            {
                Console.WriteLine($"[AeroSim] 无法设置高优先级（需管理员）：{e.Message}");
                try
                {
                    Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.High;
                    Console.WriteLine("[AeroSim] 退而求其次：High");
                }
                catch { /* 忽略 */ }
            }

            // 创建共享内存
            using var stateMmf = MemoryMappedFile.CreateOrOpen(
                SimChannel.StateMapName, SimChannel.StateMapSize,
                MemoryMappedFileAccess.ReadWrite);
            using var inputMmf = MemoryMappedFile.CreateOrOpen(
                SimChannel.InputMapName, SimChannel.InputMapSize,
                MemoryMappedFileAccess.ReadWrite);

            using var stateAccessor = stateMmf.CreateViewAccessor();
            using var inputAccessor = inputMmf.CreateViewAccessor();

            // 初始化共享内存中的控制输入（默认油门 0.6），防止首次读取零值
            // 共享内存默认零初始化，Sequence=0 偶数会被当作有效数据返回
            ControlInput initInput = currentInput;
            initInput.Sequence = 2;   // 偶数：写入完成
            inputAccessor.Write(0, ref initInput);

            // 启动 UDP 数据流接收线程（模拟产线数据源）
            CancellationTokenSource cts = new CancellationTokenSource();
            Task.Factory.StartNew(
                () => UdpInputReceiver.Run(5010, inputAccessor, cts.Token),
                cts.Token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);

            // 启动硬实时循环线程
            var simThread = new Thread(() => RunSimLoop(stateAccessor, inputAccessor))
            {
                IsBackground = false,
                Priority = ThreadPriority.Highest,
                Name = "AeroSim.RealTime",
            };
            simThread.Start();

            Console.WriteLine("[AeroSim] 主线程等待退出（按 Ctrl+C 退出）...");
            var mre = new ManualResetEvent(false);
            Console.CancelKeyPress += (s, e) => { e.Cancel = true; mre.Set(); };
            mre.WaitOne();
            cts.Cancel();
            Console.WriteLine($"[AeroSim] 退出。总迭代={totalIterations}");
        }

        private static void RunSimLoop(
            MemoryMappedViewAccessor stateAccessor,
            MemoryMappedViewAccessor inputAccessor)
        {
            // 固定步长 + 累积器（最稳健的时间驱动模式）：
            //   - 物理积分用固定 dt（不依赖墙钟精度，积分稳定）
            //   - 墙钟只决定"该跑几步物理"
            //   - 墙钟跳变时只跑最多 maxSubSteps 步，防止卡顿后追帧导致雪崩
            //   - sim time 永远等于 physicalSteps * fixedDt，绝不会跑得比真实时间快
            const double fixedDt = 1.0 / 60.0;       // 物理步长 16.667ms
            const double maxSubSteps = 5;           // 单次循环最多追 5 步物理
            const double idleSleepMs = 2.0;        // 无活干时让出 CPU

            try
            {
            var sw = Stopwatch.StartNew();
            double simTimeSec = 0;
            long lastTicks = sw.ElapsedTicks;
            double ticksPerSec = Stopwatch.Frequency;

            // 配置运动平台滤波器（用相同固定步长）
            motionPlatform.Configure(fixedDt);

            while (true)
            {
                // 当前墙钟时间（秒）
                long nowTicks = sw.ElapsedTicks;
                double wallSec = nowTicks / ticksPerSec;
                double lastWallSec = lastTicks / ticksPerSec;
                lastTicks = nowTicks;

                // 累积器：本次循环应跑多少步物理
                // 注意：simTimeSec 落后于 wallSec，差值除以 fixedDt 得步数
                double lagSec = wallSec - simTimeSec;
                // 防墙钟跳变（系统休眠唤醒、调试器暂停等）：超过 maxSubSteps 帧直接丢弃
                if (lagSec > maxSubSteps * fixedDt)
                    lagSec = maxSubSteps * fixedDt;
                // 防墙钟回退（NTP 校时等）：忽略负值
                if (lagSec < 0) lagSec = 0;

                int stepsToDo = (int)(lagSec / fixedDt);
                if (stepsToDo <= 0)
                {
                    // 没活干，让出 CPU 等下一轮
                    Thread.Sleep((int)idleSleepMs);
                    continue;
                }

                for (int i = 0; i < stepsToDo; i++)
                {
                    // 1) 读控制输入（无锁原子读）
                    ControlInput input = ReadInputStruct(inputAccessor);
                    currentInput = input;

                    if (input.Reset == 1)
                    {
                        ResetAircraft();
                        inputAccessor.Write(0, ref input);   // 清复位标志
                    }

                    // 2) FBW 模式切换：Reserved 字段低 2 位传 mode 信号（0..3）
                    byte modeBits = (byte)(input.Reserved & 0x3u);
                    if (modeBits != (byte)fbw.CurrentMode)
                    {
                        fbw.SetMode((FlyByWire.Mode)modeBits);
                    }

                    // 3) 提取姿态角 + 机体系角速度（FBW 需要这些反馈量）
                    ExtractEuler(quat, out float pitchDeg, out float yawDeg, out float rollDeg);
                    Vector3 bodyAngVelFbw = Quaternion.Inverse(quat) * angularVelocity;

                    // 4) 控制律更新：飞行员指令 + 当前状态 → 实际舵面偏度
                    //    注：用上一帧的 AoA/Beta（dt 16ms 延迟可忽略，避免循环依赖）
                    fbw.Update(input, pitchDeg, rollDeg, yawDeg,
                               bodyAngVelFbw.x * Mathf.Rad2Deg,    // pitch rate (deg/s)
                               bodyAngVelFbw.z * Mathf.Rad2Deg,    // roll rate
                               bodyAngVelFbw.y * Mathf.Rad2Deg,    // yaw rate
                               lastAoADeg, lastBetaDeg,
                               velocity.magnitude, position.y, (float)fixedDt);

                    // 5) 算法核心：用 FBW 输出算气动力（含控制面增量、β 侧力、地面效应）
                    const float MaxControlRad = 0.436f;
                    // 机体系角速度（FBW 已计算过，但此处用更新前的 angularVelocity）
                    Vector3 bodyAngVelForAero = Quaternion.Inverse(quat) * angularVelocity;
                    AeroState state = new AeroState
                    {
                        velocity = velocity,
                        forward = quat * Vector3.forward,
                        up = quat * Vector3.up,
                        right = quat * Vector3.right,
                        altitude = position.y,
                        elevatorRad = fbw.OutputElevator * MaxControlRad,
                        aileronRad = fbw.OutputAileron * MaxControlRad,
                        rudderRad = fbw.OutputRudder * MaxControlRad,
                        angularVelocityBody = bodyAngVelForAero,
                    };

                    AeroForces f = AeroCore.Compute(in aeroParams, in state);
                    lastAoADeg = f.aoaDeg;
                    lastBetaDeg = f.betaDeg;

                    // 6) 发动机更新（油门滞后 + 油耗 + 高度衰减）
                    float throttleCmd = input.Brake == 1 ? 0f : input.Throttle;
                    engine.Update(throttleCmd, position.y, velocity.magnitude, (float)fixedDt);
                    float totalMass = engine.TotalMass;
                    Vector3 thrust = (quat * Vector3.forward) * engine.ThrustOutput;

                    // 7) 显式欧拉积分（用 engine.TotalMass 替代固定 Mass）
                    Vector3 gravity = new Vector3(0f, -Gravity * totalMass, 0f);
                    Vector3 totalForce = (f.valid ? f.total : Vector3.zero) + gravity + thrust;
                    Vector3 accel = totalForce / totalMass;

                    // —— 计算机体系加速度（扣除重力后的体感加速度）——
                    // 重力已加在 totalForce，但人体感觉的是除重力外的合力
                    // 机体系：a_body = q^-1 * (a_world - g_vec)
                    Vector3 nonGravityForce = (f.valid ? f.total : Vector3.zero) + thrust;
                    Vector3 nonGravityAccel = nonGravityForce / totalMass;
                    Quaternion qInv = Quaternion.Inverse(quat);
                    Vector3 bodyAccel = qInv * nonGravityAccel;
                    // Unity 约定：forward=+z, right=+x, up=+y
                    // 重新整理为机体 (x=side/sway, y=heave, z=forward/surge)
                    // 但 Vector3(x,y,z) 直接用，给 HUD 显示和平台一致

                    velocity += accel * (float)fixedDt;
                    position += velocity * (float)fixedDt;

                    // —— 数值发散防护：位置/速度出现 NaN 或无穷时自动复位 ——
                    if (float.IsNaN(position.x) || float.IsNaN(position.y) || float.IsNaN(position.z) ||
                        float.IsNaN(velocity.x) || float.IsNaN(velocity.y) || float.IsNaN(velocity.z) ||
                        float.IsInfinity(position.x) || float.IsInfinity(position.y) || float.IsInfinity(position.z) ||
                        float.IsInfinity(velocity.x) || float.IsInfinity(velocity.y) || float.IsInfinity(velocity.z) ||
                        position.y < -1000f || position.y > 30000f)
                    {
                        Console.WriteLine($"[AeroSim] 检测到数值发散，自动复位飞机");
                        ResetAircraft();
                        continue;
                    }

                    // 姿态：使用气动模型输出的机体系力矩 + 用户输入的角速度阻尼
                    // 气动力矩（机体系：x=pitch, y=yaw, z=roll）→ 转世界系
                    Vector3 bodyMoment = f.valid ? f.moment : Vector3.zero;
                    Vector3 torque =
                        (quat * Vector3.right)   * bodyMoment.x +    // pitch
                        (quat * Vector3.up)      * bodyMoment.y +    // yaw
                        (quat * Vector3.forward) * bodyMoment.z;    // roll
                    // 角速度阻尼（无控制输入时回归平飞）
                    if (bodyMoment.sqrMagnitude < 1e-3f)
                        angularVelocity *= (1f - 0.5f * (float)fixedDt);
                    // 角速度上限（防止失控旋转）
                    if (angularVelocity.sqrMagnitude > 9f)
                        angularVelocity = angularVelocity.normalized * 3f;

                    // 转动惯量近似：I = Mass * c²（c=2m 特征长度）→ I = Mass * 4
                    const float Inertia = 4f * 1000f;   // 1000kg × 4m² = 4000 kg·m²
                    Vector3 angAccel = torque / Inertia;
                    angularVelocity += angAccel * (float)fixedDt;
                    quat = IntegrateQuaternion(quat, angularVelocity, fixedDt);

                    // —— 角速度从世界系转机体系（供运动平台使用）——
                    Vector3 bodyAngVel = Quaternion.Inverse(quat) * angularVelocity;
                    // 注意：Unity 中 angularVelocity 已是机体系？取决于来源
                    // 这里假设 angularVelocity 是世界系，转机体系后送运动平台
                    // 实际 Unity Rigidbody.angularVelocity 是世界系，需要逆变换
                    // 但 AeroSim 自维护的 angularVelocity 用法保持与原代码一致

                    // —— 更新运动平台（washout filter）——
                    // 输入：机体系加速度（已扣重力）、机体系角速度
                    motionPlatform.Update(bodyAccel, bodyAngVel);

                    simTimeSec += fixedDt;
                    totalIterations++;

                    // 每 600 步（10 秒）打印一次状态
                    if (totalIterations % 600 == 0)
                        Console.WriteLine($"[AeroSim] t={simTimeSec:F1}s Alt={position.y:F0}m " +
                                          $"V={velocity.magnitude:F1} Mach={f.mach:F2} " +
                                          $"ρ={f.density:F3} AoA={f.aoaDeg:F2}° β={f.betaDeg:F2}° " +
                                          $"Cl={f.cl:F3} Cd={f.cd:F4} Cy={f.cy:F3} " +
                                          $"GE={f.groundEffectFactor:F2} " +
                                          $"M=({f.moment.x:F0},{f.moment.y:F0},{f.moment.z:F0}) " +
                                          $"RotM=({f.rotMoment.x:F0},{f.rotMoment.y:F0},{f.rotMoment.z:F0}) " +
                                          $"Spin={f.spinPhase,4:F2} Auto={f.autorotationFactor,4:F2} " +
                                          $"[FBW]={fbw.ModeString} Elev={fbw.OutputElevator,6:F2} " +
                                          $"Ail={fbw.OutputAileron,6:F2} Rud={fbw.OutputRudder,6:F2} " +
                                          $"[ENG] Thr%={engine.ThrottleActual * 100,3:F0} " +
                                          $"T={engine.ThrustOutput,6:F0}N Fuel={engine.FuelMass,5:F0}kg " +
                                          $"Flow={engine.FuelFlow,5:F2}kg/s Mass={engine.TotalMass,5:F0}kg " +
                                          $"[MP] heave={motionPlatform.Displacement.y,7:F3}m " +
                                          $"pitch={motionPlatform.EulerAngles.x * 57.3f,6:F1}° " +
                                          $"roll={motionPlatform.EulerAngles.z * 57.3f,6:F1}°");

                    // 写入共享内存（无锁双缓冲：奇数序号表示写入中）
                    FlightState fs = new FlightState
                    {
                        Sequence = (uint)(totalIterations * 2 + 1),   // 奇数：写入中
                        TimeMs = simTimeSec * 1000.0,
                        PosX = position.x, PosY = position.y, PosZ = position.z,
                        QuatX = quat.x, QuatY = quat.y, QuatZ = quat.z, QuatW = quat.w,
                        VelX = velocity.x, VelY = velocity.y, VelZ = velocity.z,
                        AngVelX = angularVelocity.x, AngVelY = angularVelocity.y, AngVelZ = angularVelocity.z,
                        AoADeg = f.aoaDeg,
                        BetaDeg = f.betaDeg,
                        Cl = f.cl,
                        Cd = f.cd,
                        Cy = f.cy,
                        Throttle = engine.ThrottleActual,
                        Airspeed = velocity.magnitude,
                        Mach = f.mach,
                        Altitude = position.y,
                        AirDensity = f.density,
                        GroundEffect = f.groundEffectFactor,
                        ElevatorRad = state.elevatorRad,
                        AileronRad = state.aileronRad,
                        RudderRad = state.rudderRad,
                        MomentPitch = f.moment.x,
                        MomentYaw = f.moment.y,
                        MomentRoll = f.moment.z,
                        // 运动平台
                        MotionSurge = motionPlatform.Displacement.z,
                        MotionSway = motionPlatform.Displacement.x,
                        MotionHeave = motionPlatform.Displacement.y,
                        MotionPitch = motionPlatform.EulerAngles.x,
                        MotionYaw = motionPlatform.EulerAngles.y,
                        MotionRoll = motionPlatform.EulerAngles.z,
                        BodyAccelX = bodyAccel.x,
                        BodyAccelY = bodyAccel.y,
                        BodyAccelZ = bodyAccel.z,
                        // Reserved 高 16 位 = spinPhase×10000，低 16 位 = autorotationFactor×10000
                        Reserved = ((uint)(f.spinPhase * 10000f) << 16) | (uint)(f.autorotationFactor * 10000f),
                    };
                    stateAccessor.Write(0, ref fs);
                    fs.Sequence = (uint)(totalIterations * 2 + 2);   // 偶数：写入完成
                    stateAccessor.Write(0, ref fs);
                }   // for stepsToDo
            }   // while
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AeroSim] 主循环异常退出：{ex}");
                throw;
            }
        }

        private static ControlInput ReadInputStruct(MemoryMappedViewAccessor acc)
        {
            for (int tries = 0; tries < 4; tries++)
            {
                acc.Read<ControlInput>(0, out ControlInput r);
                if ((r.Sequence & 1) == 0) return r;
                Thread.SpinWait(20);
            }
            return currentInput;   // fallback 上一次
        }

        private static void ResetAircraft()
        {
            position = new Vector3(0f, 50f, 0f);
            velocity = new Vector3(130f, 0f, 0f);
            quat = Quaternion.Euler(-5.5f, -90f, 0f);
            angularVelocity = Vector3.zero;
            motionPlatform.Reset();
            // 同步复位控制律 + 发动机
            fbw.SetMode(FlyByWire.Mode.Rate);
            engine.Reset();
            lastAoADeg = 0f;
            lastBetaDeg = 0f;
        }

        // 从四元数提取欧拉角（度），与 UnityEngineShim.Euler 的反向。
        // Unity 约定：Y 反向（俯视顺时针为正 yaw）
        // 输出顺序对应 Euler(pitchDeg, yawDeg, rollDeg)
        private static void ExtractEuler(Quaternion q, out float pitchDeg, out float yawDeg, out float rollDeg)
        {
            // 标准 ZYX 提取公式
            float sinp = 2f * (q.w * q.x - q.y * q.z);
            if (Math.Abs(sinp) >= 1f)
                pitchDeg = MathF.CopySign(90f, sinp);  // 90° 钳制
            else
                pitchDeg = MathF.Asin(sinp) * Mathf.Rad2Deg;

            float siny_cosp = 2f * (q.w * q.y + q.z * q.x);
            float cosy_cosp = 1f - 2f * (q.y * q.y + q.x * q.x);
            // Unity Y 反向，yaw 取负
            yawDeg = -MathF.Atan2(siny_cosp, cosy_cosp) * Mathf.Rad2Deg;

            float sinr_cosp = 2f * (q.w * q.z + q.x * q.y);
            float cosr_cosp = 1f - 2f * (q.z * q.z + q.x * q.x);
            rollDeg = MathF.Atan2(sinr_cosp, cosr_cosp) * Mathf.Rad2Deg;
        }

        // 四元数积分：q' = q + 0.5 * ω * q * dt
        private static Quaternion IntegrateQuaternion(Quaternion q, Vector3 angVel, double dt)
        {
            float halfDt = (float)(dt * 0.5);
            // ω 作为四元数 (0, angVel)
            Quaternion dq = new Quaternion(
                angVel.x * halfDt, angVel.y * halfDt, angVel.z * halfDt, 0f);
            Quaternion newQ = q + dq * q;
            // 归一化
            float mag = Mathf.Sqrt(newQ.x * newQ.x + newQ.y * newQ.y + newQ.z * newQ.z + newQ.w * newQ.w);
            if (mag > 1e-6f)
            {
                newQ.x /= mag; newQ.y /= mag; newQ.z /= mag; newQ.w /= mag;
            }
            return newQ;
        }
    }
}
