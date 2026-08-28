using System;
using System.Collections.Generic;

namespace AeroPhysicsLab
{
    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            
            while (true)
            {
                Console.Clear();
                Console.WriteLine("╔══════════════════════════════════════════════════════╗");
                Console.WriteLine("║           空 战 物 理 分 析 实 验 室                 ║");
                Console.WriteLine("╚══════════════════════════════════════════════════════╝");
                Console.WriteLine();
                Console.WriteLine("  [1] 马赫锥与音爆分析");
                Console.WriteLine("  [2] 转弯过载与黑视/红视");
                Console.WriteLine("  [3] 导弹追击几何（比例导引）");
                Console.WriteLine("  [4] 能量机动理论（能量-高度-速度）");
                Console.WriteLine("  [5] 雷达多普勒效应");
                Console.WriteLine("  [6] 尾流涡旋与湍流");
                Console.WriteLine("  [7] 热信号与红外探测");
                Console.WriteLine("  [8] 结构颤振分析");
                Console.WriteLine("  [9] 综合空战态势分析");
                Console.WriteLine("  [Q] 退出");
                Console.WriteLine();
                Console.Write("选择: ");
                
                var key = Console.ReadKey();
                Console.WriteLine();
                
                switch (key.KeyChar.ToString().ToUpper())
                {
                    case "1": MachConeAnalysis(); break;
                    case "2": TurnLoadAnalysis(); break;
                    case "3": MissilePursuitAnalysis(); break;
                    case "4": EnergyManeuverAnalysis(); break;
                    case "5": RadarDopplerAnalysis(); break;
                    case "6": WakeTurbulenceAnalysis(); break;
                    case "7": InfraredAnalysis(); break;
                    case "8": FlutterAnalysis(); break;
                    case "9": CombatSituationAnalysis(); break;
                    case "Q": return;
                }
                
                Console.WriteLine("\n按任意键返回...");
                Console.ReadKey();
            }
        }
        
        // ============ 1. 马赫锥分析 ============
        static void MachConeAnalysis()
        {
            Console.Clear();
            Console.WriteLine("════════ 马赫锥与音爆分析 ════════");
            Console.WriteLine();
            
            const double SOUND_SPEED = 340.0;  // m/s
            
            Console.WriteLine("飞机速度对马赫锥的影响：");
            Console.WriteLine();
            Console.WriteLine($"{"速度(m/s)",-12} {"速度(km/h)",-12} {"马赫数",-8} {"马赫角",-10} {"音爆强度"}");
            Console.WriteLine(new string('─', 60));
            
            foreach (double speed in new[] { 200, 340, 500, 680, 850, 1020, 1700 })
            {
                double mach = speed / SOUND_SPEED;
                
                if (mach < 1)
                {
                    Console.WriteLine($"{speed,-12:F0} {speed*3.6,-12:F0} {mach,-8:F2} {"亚音速",-10} {"无音爆"}");
                }
                else
                {
                    double machAngle = Math.Asin(1.0 / mach) * 180 / Math.PI;
                    double boomIntensity = (mach - 1) * 100;
                    Console.WriteLine($"{speed,-12:F0} {speed*3.6,-12:F0} {mach,-8:F2} {machAngle,-10:F1}° {boomIntensity:F0} dB");
                }
            }
            
            Console.WriteLine();
            Console.WriteLine("马赫锥半角公式: α = arcsin(1/M)");
            Console.WriteLine();
            
            // 可视化马赫锥
            Console.WriteLine("马赫锥可视化（M=2.0）：");
            DrawMachCone();
        }
        
        static void DrawMachCone()
        {
            int width = 60;
            int height = 15;
            double mach = 2.0;
            double halfAngle = Math.Asin(1.0 / mach);  // 30度
            
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    double dx = x - 5;  // 机头位置
                    double dy = y - height/2;
                    
                    if (dx < 0)
                    {
                        Console.Write(" ");
                    }
                    else
                    {
                        double angle = Math.Atan2(Math.Abs(dy), dx);
                        if (angle < halfAngle)
                        {
                            Console.Write("▒");  // 锥内
                        }
                        else if (Math.Abs(angle - halfAngle) < 0.05)
                        {
                            Console.Write("▓");  // 锥边界
                        }
                        else
                        {
                            Console.Write(" ");
                        }
                    }
                }
                Console.WriteLine();
            }
            Console.WriteLine("  ← 机头          锥内=静音区  锥外=音爆区");
        }
        
        // ============ 2. 转弯过载分析 ============
        static void TurnLoadAnalysis()
        {
            Console.Clear();
            Console.WriteLine("════════ 转弯过载与生理效应 ════════");
            Console.WriteLine();
            
            Console.WriteLine("转弯半径与过载关系：");
            Console.WriteLine();
            Console.WriteLine($"{"速度(km/h)",-12} {"转弯率(°/s)",-12} {"半径(m)",-10} {"过载(g)",-8} {"生理效应"}");
            Console.WriteLine(new string('─', 70));
            
            foreach (double speedKmh in new[] { 600, 800, 1000, 1500, 2000 })
            {
                double speed = speedKmh / 3.6;
                
                foreach (double turnRate in new[] { 5, 10, 20, 30 })
                {
                    double turnRateRad = turnRate * Math.PI / 180;
                    double radius = speed / turnRateRad;
                    double g = speed * turnRateRad / 9.81;
                    
                    string effect = g switch
                    {
                        < 3 => "正常",
                        < 5 => "轻微压迫",
                        < 7 => "明显过载",
                        < 9 => "接近极限",
                        _ => "黑视/红视！"
                    };
                    
                    if (radius < 5000)
                        Console.WriteLine($"{speedKmh,-12:F0} {turnRate,-12:F0} {radius,-10:F0} {g,-8:F1} {effect}");
                }
            }
            
            Console.WriteLine();
            Console.WriteLine("过载公式: g = v × ω / 9.81");
            Console.WriteLine("转弯半径: R = v / ω");
            Console.WriteLine();
            Console.WriteLine("飞行员承受极限：");
            Console.WriteLine("  +9g 持续: 黑视（血液流向下半身）");
            Console.WriteLine("  -3g 持续: 红视（血液涌向头部）");
            Console.WriteLine("  +12g 瞬时: 意识丧失(G-LOC)");
        }
        
        // ============ 3. 导弹追击几何 ============
        static void MissilePursuitAnalysis()
        {
            Console.Clear();
            Console.WriteLine("════════ 导弹追击几何（比例导引） ════════");
            Console.WriteLine();
            
            Console.WriteLine("场景：导弹追击目标");
            Console.WriteLine();
            
            // 模拟追击
            double missileX = 0, missileZ = 0;
            double missileSpeed = 850;  // m/s
            double targetX = 5000, targetZ = 3000;
            double targetHeading = 45;  // 度
            double targetSpeed = 300;
            
            double dt = 0.1;
            double time = 0;
            double lastDist = double.MaxValue;
            
            Console.WriteLine($"{"时间(s)",-8} {"导弹位置",-20} {"目标位置",-20} {"距离(m)",-10} {"相对速度"}");
            Console.WriteLine(new string('─', 80));
            
            while (time < 20 && missileSpeed > 0)
            {
                // 目标移动
                double targetHeadingRad = targetHeading * Math.PI / 180;
                targetX += Math.Cos(targetHeadingRad) * targetSpeed * dt;
                targetZ += Math.Sin(targetHeadingRad) * targetSpeed * dt;
                
                // 导弹追踪（纯追踪法）
                double dx = targetX - missileX;
                double dz = targetZ - missileZ;
                double dist = Math.Sqrt(dx*dx + dz*dz);
                
                if (dist < 50)
                {
                    Console.WriteLine($"\n🎯 命中！用时 {time:F1} 秒");
                    break;
                }
                
                // 相对速度
                double relSpeed = missileSpeed - targetSpeed * Math.Cos(
                    Math.Atan2(dz, dx) - targetHeadingRad);
                
                if (time % 2 < dt)
                {
                    Console.WriteLine($"{time,-8:F1} ({missileX:F0},{missileZ:F0})    ({targetX:F0},{targetZ:F0})    {dist,-10:F0} {relSpeed:F0} m/s");
                }
                
                // 导弹移动
                missileX += dx / dist * missileSpeed * dt;
                missileZ += dz / dist * missileSpeed * dt;
                
                // 检查脱靶
                if (dist > lastDist && dist > 10000)
                {
                    Console.WriteLine($"\n❌ 脱靶！目标逃脱");
                    break;
                }
                
                lastDist = dist;
                time += dt;
            }
            
            Console.WriteLine();
            Console.WriteLine("追击方法对比：");
            Console.WriteLine("  纯追踪: 始终指向目标（尾追）");
            Console.WriteLine("  比例导引: 视线角速度×比例系数（迎头拦截）");
            Console.WriteLine("  前置追踪: 指向预测相遇点");
        }
        
        // ============ 4. 能量机动理论 ============
        static void EnergyManeuverAnalysis()
        {
            Console.Clear();
            Console.WriteLine("════════ 能量机动理论（EM理论） ════════");
            Console.WriteLine();
            
            Console.WriteLine("总能量 = 动能 + 势能");
            Console.WriteLine("E = ½mv² + mgh");
            Console.WriteLine();
            
            const double g = 9.81;
            
            Console.WriteLine("不同高度和速度的能量状态：");
            Console.WriteLine();
            Console.WriteLine($"{"高度(m)",-10} {"速度(km/h)",-12} {"动能(kJ/kg)",-12} {"势能(kJ/kg)",-12} {"总能(kJ/kg)",-12} {"比能(m)"}");
            Console.WriteLine(new string('─', 75));
            
            foreach (double altitude in new[] { 1000, 3000, 5000, 8000, 10000 })
            {
                foreach (double speedKmh in new[] { 500, 800, 1000, 1500, 2000 })
                {
                    double v = speedKmh / 3.6;
                    double ke = 0.5 * v * v / 1000;  // kJ/kg
                    double pe = g * altitude / 1000;  // kJ/kg
                    double total = ke + pe;
                    double specificEnergy = total / g;  // 比能（等效高度）
                    
                    Console.WriteLine($"{altitude,-10:F0} {speedKmh,-12:F0} {ke,-12:F1} {pe,-12:F1} {total,-12:F1} {specificEnergy:F0}");
                }
                Console.WriteLine();
            }
            
            Console.WriteLine("能量机动原则：");
            Console.WriteLine("  • 高空高速 = 高能量优势");
            Console.WriteLine("  • 俯冲加速 = 势能→动能");
            Console.WriteLine("  • 爬升减速 = 动能→势能");
            Console.WriteLine("  • 能量优势 → 战术优势");
        }
        
        // ============ 5. 雷达多普勒效应 ============
        static void RadarDopplerAnalysis()
        {
            Console.Clear();
            Console.WriteLine("════════ 雷达多普勒效应 ════════");
            Console.WriteLine();
            
            const double c = 3e8;  // 光速
            const double radarFreq = 10e9;  // 10 GHz X波段
            
            Console.WriteLine("目标相对速度对多普勒频移的影响：");
            Console.WriteLine();
            Console.WriteLine($"{"相对速度(m/s)",-16} {"多普勒频移(kHz)",-18} {"可检测性"}");
            Console.WriteLine(new string('─', 50));
            
            foreach (double relSpeed in new[] { 10, 50, 100, 200, 300, 500, 670, 850, 1000 })
            {
                double doppler = 2 * relSpeed * radarFreq / c / 1000;  // kHz
                
                string detectability = doppler switch
                {
                    < 1 => "难以检测",
                    < 10 => "可检测",
                    < 50 => "清晰检测",
                    _ => "非常清晰"
                };
                
                Console.WriteLine($"{relSpeed,-16:F0} {doppler,-18:F2} {detectability}");
            }
            
            Console.WriteLine();
            Console.WriteLine("多普勒公式: fd = 2×v×f/c");
            Console.WriteLine();
            Console.WriteLine("战术应用：");
            Console.WriteLine("  • 迎面接近: 正频移（检测明显）");
            Console.WriteLine("  • 同向飞行: 频移减小（可能丢失）");
            Console.WriteLine("  • 横切飞行: 零频移（多普勒盲区）");
            Console.WriteLine("  • 下视雷达: 滤除地面杂波");
        }
        
        // ============ 6. 尾流涡旋 ============
        static void WakeTurbulenceAnalysis()
        {
            Console.Clear();
            Console.WriteLine("════════ 尾流涡旋与湍流 ════════");
            Console.WriteLine();
            
            Console.WriteLine("飞机尾流特性：");
            Console.WriteLine();
            Console.WriteLine($"{"飞机类型",-12} {"翼展(m)",-10} {"重量(kg)",-10} {"涡旋强度(m²/s)",-15} {"持续距离(km)"}");
            Console.WriteLine(new string('─', 65));
            
            var aircrafts = new (string name, double span, double weight)[]
            {
                ("F-22", 13.6, 38000),
                ("F-35", 10.7, 31800),
                ("Su-57", 14.1, 35000),
                ("客机", 60, 250000),
                ("运输机", 68, 400000)
            };
            
            foreach (var ac in aircrafts)
            {
                // 涡旋强度 ≈ 重量 / (密度 × 速度 × 翼展)
                double circulation = ac.weight / (1.225 * 250 * ac.span);
                double persistence = ac.weight / 10000;  // 粗略估算
                
                Console.WriteLine($"{ac.name,-12} {ac.span,-10:F1} {ac.weight,-10:F0} {circulation,-15:F1} {persistence:F0}");
            }
            
            Console.WriteLine();
            Console.WriteLine("尾流危险：");
            Console.WriteLine("  • 大型机尾流可持续数分钟");
            Console.WriteLine("  • 小型机遭遇尾流可能失控");
            Console.WriteLine("  • 编队飞行需保持安全距离");
            Console.WriteLine("  • 降落时特别注意前机尾流");
        }
        
        // ============ 7. 红外探测 ============
        static void InfraredAnalysis()
        {
            Console.Clear();
            Console.WriteLine("════════ 热信号与红外探测 ════════");
            Console.WriteLine();
            
            Console.WriteLine("飞机热源分析：");
            Console.WriteLine();
            Console.WriteLine($"{"热源",-20} {"温度(°C)",-12} {"红外特征",-15} {"可探测距离(km)"}");
            Console.WriteLine(new string('─', 65));
            
            var heatSources = new (string source, double temp, string signature, double range)[]
            {
                ("发动机尾喷口", 1500, "极强", 50),
                ("发动机尾焰", 800, "强", 30),
                ("蒙皮摩擦热", 100, "中等", 10),
                ("座舱", 25, "弱", 5),
                ("机翼前缘", 150, "中等", 8)
            };
            
            foreach (var hs in heatSources)
            {
                Console.WriteLine($"{hs.source,-20} {hs.temp,-12:F0} {hs.signature,-15} {hs.range}");
            }
            
            Console.WriteLine();
            Console.WriteLine("红外隐身措施：");
            Console.WriteLine("  • 发动机喷口遮挡");
            Console.WriteLine("  • 尾焰冷却");
            Console.WriteLine("  • 蒙皮涂层");
            Console.WriteLine("  • 高空飞行（减少摩擦热）");
        }
        
        // ============ 8. 结构颤振 ============
        static void FlutterAnalysis()
        {
            Console.Clear();
            Console.WriteLine("════════ 结构颤振分析 ════════");
            Console.WriteLine();
            
            Console.WriteLine("飞行速度对结构振动的影响：");
            Console.WriteLine();
            Console.WriteLine($"{"速度(km/h)",-12} {"动压(Pa)",-12} {"振动幅值(mm)",-14} {"颤振裕度",-10} {"状态"}");
            Console.WriteLine(new string('─', 65));
            
            const double flutterSpeed = 1500;  // 颤振临界速度 km/h
            
            foreach (double speedKmh in new[] { 500, 800, 1000, 1200, 1400, 1500, 1600, 1800 })
            {
                double v = speedKmh / 3.6;
                double q = 0.5 * 1.225 * v * v;  // 动压
                double amplitude = Math.Pow(v / 340, 3) * 0.1;  // 振动幅值
                double margin = 1 - speedKmh / flutterSpeed;
                
                string status = margin switch
                {
                    > 0.3 => "安全",
                    > 0.1 => "注意",
                    > 0 => "危险",
                    _ => "颤振！"
                };
                
                Console.WriteLine($"{speedKmh,-12:F0} {q,-12:F0} {amplitude,-14:F3} {margin,-10:F2} {status}");
            }
            
            Console.WriteLine();
            Console.WriteLine("颤振原理：");
            Console.WriteLine("  气动力 ↔ 结构振动 耦合");
            Console.WriteLine("  速度增加 → 振动加剧 → 发散");
            Console.WriteLine("  临界速度取决于结构刚度和质量分布");
        }
        
        // ============ 9. 综合空战态势 ============
        static void CombatSituationAnalysis()
        {
            Console.Clear();
            Console.WriteLine("════════ 综合空战态势分析 ════════");
            Console.WriteLine();
            
            // 模拟一个空战场景
            Console.WriteLine("场景：F-22 vs F-35，初始距离 20km");
            Console.WriteLine();
            
            // 态势参数
            double f22Alt = 10000, f35Alt = 8000;
            double f22Speed = 670, f35Speed = 600;  // m/s
            double distance = 20000;
            double f22Energy = f22Alt + f22Speed*f22Speed/(2*9.81);
            double f35Energy = f35Alt + f35Speed*f35Speed/(2*9.81);
            
            Console.WriteLine("初始态势：");
            Console.WriteLine($"  F-22: 高度{f22Alt}m, 速度{f22Speed}m/s, 能量{f22Energy:F0}m");
            Console.WriteLine($"  F-35: 高度{f35Alt}m, 速度{f35Speed}m/s, 能量{f35Energy:F0}m");
            Console.WriteLine($"  能量优势: {(f22Energy-f35Energy):F0}m → F-22");
            Console.WriteLine();
            
            // 雷达探测
            Console.WriteLine("雷达探测分析：");
            double f22RCS = 0.0001;  // 隐身
            double f35RCS = 0.001;   // 隐身但稍大
            double radarPower = 1000000;
            double detectionRange22 = Math.Pow(radarPower * f22RCS, 0.25) / 100;
            double detectionRange35 = Math.Pow(radarPower * f35RCS, 0.25) / 100;
            
            Console.WriteLine($"  F-22 RCS: {f22RCS} m² → 被探测距离: {detectionRange22:F0}km");
            Console.WriteLine($"  F-35 RCS: {f35RCS} m² → 被探测距离: {detectionRange35:F0}km");
            Console.WriteLine();
            
            // 武器分析
            Console.WriteLine("武器交战分析：");
            double aim120Range = 100000;  // AIM-120 100km
            double aim9xRange = 20000;    // AIM-9X 20km
            double gunRange = 2000;
            
            Console.WriteLine($"  中距弹(AIM-120): {aim120Range/1000:F0}km - 超视距交战");
            Console.WriteLine($"  格斗弹(AIM-9X): {aim9xRange/1000:F0}km - 近距格斗");
            Console.WriteLine($"  机炮: {gunRange/1000:F0}km - 缠斗");
            Console.WriteLine();
            
            // 战术建议
            Console.WriteLine("战术建议：");
            Console.WriteLine("  1. 利用能量优势，保持高空高速");
            Console.WriteLine("  2. 隐身优势，先敌发现先敌攻击");
            Console.WriteLine("  3. 中距弹优先，避免进入格斗");
            Console.WriteLine("  4. 若进入格斗，利用转弯率优势");
        }
    }
}
