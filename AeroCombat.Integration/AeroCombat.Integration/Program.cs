using System;
using System.Threading;
using System.Collections.Generic;
using AeroCombat.Core.Combat;
using AeroCombat.Core.Aircraft;
using AeroCombat.Core.AI;

namespace AeroCombat.Integration
{
    class Program
    {
        static AircraftBase playerAircraft;
        static AircraftBase enemyAircraft;
        static CombatManager combatManager;
        static AIDecisionSystem enemyAI;
        static bool isRunning = true;
        static float playerSpeed = 0;
        static float playerHeading = 0;
        static float playerAltitude = 1000;
        
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.CursorVisible = false;
            
            InitializeGame();
            ShowMainMenu();
            
            while (isRunning)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true).Key;
                    HandleInput(key);
                }
                
                UpdateGame();
                RenderGame();
                Thread.Sleep(100); // 10 FPS
            }
            
            Console.Clear();
            Console.WriteLine("游戏结束！");
            combatManager.Shutdown();
        }
        
        static void InitializeGame()
        {
            Console.WriteLine("初始化战斗系统...");
            
            var config = new CombatConfig
            {
                SharedMemoryName = "InteractiveCombat",
                MaxPlayers = 4,
                UpdateRate = 30f,
                SyncRate = 10f,
                CombatAreaRadius = 20000f,
                CombatAreaHeight = 10000f,
                EnableDataLake = false,
                EnableReplay = false
            };
            
            combatManager = CombatManager.Instance;
            combatManager.Initialize(config);
            
            // 创建玩家飞机
            var factory = new AircraftFactory();
            playerAircraft = factory.CreateDefaultFighter();
            playerAircraft.Position = new AeroCombat.Core.Aircraft.Vector3(0, 1000, 0);
            combatManager.RegisterAircraft(playerAircraft);
            
            // 创建敌机
            enemyAircraft = factory.CreateDefaultFighter();
            enemyAircraft.Position = new AeroCombat.Core.Aircraft.Vector3(10000, 1000, 0);
            combatManager.RegisterAircraft(enemyAircraft);
            
            // 创建敌方AI
            enemyAI = new AIDecisionSystem(enemyAircraft, combatManager);
            
            combatManager.StartCombat();
        }
        
        static void ShowMainMenu()
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔════════════════════════════════════════╗");
            Console.WriteLine("║        空 战 仿 真 系 统              ║");
            Console.WriteLine("╠════════════════════════════════════════╣");
            Console.WriteLine("║  控制说明：                            ║");
            Console.WriteLine("║  W/S - 加速/减速                      ║");
            Console.WriteLine("║  A/D - 左转/右转                      ║");
            Console.WriteLine("║  Q/E - 爬升/下降                      ║");
            Console.WriteLine("║  SPACE - 发射武器                     ║");
            Console.WriteLine("║  TAB - 切换目标                       ║");
            Console.WriteLine("║  B - 使用Buff（速度提升）             ║");
            Console.WriteLine("║  ESC - 退出游戏                       ║");
            Console.WriteLine("╚════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine("\n按任意键开始游戏...");
            Console.ReadKey(true);
        }
        
        static void HandleInput(ConsoleKey key)
        {
            switch (key)
            {
                case ConsoleKey.W:
                    playerSpeed = Math.Min(playerSpeed + 50, playerAircraft.MaxSpeed);
                    break;
                    
                case ConsoleKey.S:
                    playerSpeed = Math.Max(playerSpeed - 50, 0);
                    break;
                    
                case ConsoleKey.A:
                    playerHeading -= 15;
                    break;
                    
                case ConsoleKey.D:
                    playerHeading += 15;
                    break;
                    
                case ConsoleKey.Q:
                    playerAltitude = Math.Min(playerAltitude + 100, 10000);
                    break;
                    
                case ConsoleKey.E:
                    playerAltitude = Math.Max(playerAltitude - 100, 100);
                    break;
                    
                case ConsoleKey.Spacebar:
                    FireWeapon();
                    break;
                    
                case ConsoleKey.B:
                    ApplySpeedBuff();
                    break;
                    
                case ConsoleKey.Escape:
                    isRunning = false;
                    break;
            }
        }
        
        static void FireWeapon()
        {
            var targetPos = enemyAircraft.Position;
            playerAircraft.FireWeapon(targetPos);
            
            // 计算伤害
            float distance = CalculateDistance(playerAircraft.Position, enemyAircraft.Position);
            if (distance < 5000) // 武器射程
            {
                float hitChance = 0.7f * (1 - distance / 5000);
                Random rand = new Random();
                if (rand.NextDouble() < hitChance)
                {
                    float damage = 20f * (1 - distance / 5000);
                    enemyAircraft.TakeDamage(damage);
                }
            }
        }
        
        static void ApplySpeedBuff()
        {
            var buff = new CombatBuff
            {
                Type = BuffType.SpeedBoost,
                Duration = 10f,
                Magnitude = 100f,
                StackingType = BuffStackingType.Refresh
            };
            
            combatManager.ApplyBuff(playerAircraft.AircraftId, buff);
        }
        
        static void UpdateGame()
        {
            // 更新玩家位置
            float headingRad = playerHeading * MathF.PI / 180f;
            float dx = MathF.Cos(headingRad) * playerSpeed * 0.1f;
            float dz = MathF.Sin(headingRad) * playerSpeed * 0.1f;
            
            var newPos = new AeroCombat.Core.Aircraft.Vector3(
                playerAircraft.Position.X + dx,
                playerAltitude,
                playerAircraft.Position.Z + dz
            );
            
            playerAircraft.Position = newPos;
            playerAircraft.CurrentSpeed = playerSpeed;
            
            // 更新敌方AI
            enemyAI.Update(0.1f);
            
            // 更新战斗系统
            combatManager.Update(0.1f);
            
            // 检查战斗结束
            if (!playerAircraft.IsAlive)
            {
                isRunning = false;
                Console.WriteLine("\n你被击落了！");
            }
            else if (!enemyAircraft.IsAlive)
            {
                isRunning = false;
                Console.WriteLine("\n你击落了敌机！");
            }
        }
        
        static void RenderGame()
        {
            Console.Clear();
            
            // 标题
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                    空 战 仿 真 系 统                   ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════╝");
            Console.ResetColor();
            
            // 战斗信息
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("┌────────────────────────────────────────────────────────┐");
            Console.WriteLine("│ 战斗状态                                               │");
            Console.WriteLine("├────────────────────────────────────────────────────────┤");
            Console.ResetColor();
            
            // 玩家信息
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"│ 玩家飞机 (F-22)                                       │");
            Console.WriteLine($"│   位置: ({playerAircraft.Position.X:F0}, {playerAircraft.Position.Y:F0}, {playerAircraft.Position.Z:F0})");
            Console.WriteLine($"│   速度: {playerSpeed:F0} km/h                           │");
            Console.WriteLine($"│   航向: {playerHeading:F0}°                              │");
            Console.WriteLine($"│   高度: {playerAltitude:F0} m                           │");
            Console.WriteLine($"│   血量: {playerAircraft.Health:F0}/{playerAircraft.MaxHealth:F0}                                      │");
            Console.WriteLine($"│   护盾: {playerAircraft.ShieldStrength:F0}/{playerAircraft.MaxShield:F0}                                      │");
            
            Console.WriteLine("├────────────────────────────────────────────────────────┤");
            
            // 敌机信息
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"│ 敌机 (F-22)                                           │");
            Console.WriteLine($"│   位置: ({enemyAircraft.Position.X:F0}, {enemyAircraft.Position.Y:F0}, {enemyAircraft.Position.Z:F0})");
            Console.WriteLine($"│   血量: {enemyAircraft.Health:F0}/{enemyAircraft.MaxHealth:F0}                                      │");
            Console.WriteLine($"│   护盾: {enemyAircraft.ShieldStrength:F0}/{enemyAircraft.MaxShield:F0}                                      │");
            
            Console.ResetColor();
            Console.WriteLine("├────────────────────────────────────────────────────────┤");
            
            // 距离信息
            float distance = CalculateDistance(playerAircraft.Position, enemyAircraft.Position);
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine($"│ 双方距离: {distance:F0} m                              │");
            Console.WriteLine("└────────────────────────────────────────────────────────┘");
            Console.ResetColor();
            
            // 雷达显示
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("┌────────────────────────────────────────────────────────┐");
            Console.WriteLine("│ 雷达显示                                               │");
            Console.WriteLine("├────────────────────────────────────────────────────────┤");
            
            // 简单的ASCII雷达
            RenderRadar();
            
            Console.WriteLine("└────────────────────────────────────────────────────────┘");
            Console.ResetColor();
            
            // 控制提示
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("W/S:速度 | A/D:转向 | Q/E:高度 | SPACE:射击 | B:Buff | ESC:退出");
            Console.ResetColor();
        }
        
        static void RenderRadar()
        {
            int radarSize = 30;
            int centerX = radarSize / 2;
            int centerY = radarSize / 2;
            
            // 计算相对位置
            float relX = enemyAircraft.Position.X - playerAircraft.Position.X;
            float relZ = enemyAircraft.Position.Z - playerAircraft.Position.Z;
            
            // 缩放
            float scale = radarSize / 20000f;
            int enemyX = centerX + (int)(relX * scale);
            int enemyY = centerY + (int)(relZ * scale);
            
            // 限制在雷达范围内
            enemyX = Math.Clamp(enemyX, 1, radarSize - 2);
            enemyY = Math.Clamp(enemyY, 1, radarSize - 2);
            
            for (int y = 0; y < radarSize; y++)
            {
                Console.Write("│ ");
                for (int x = 0; x < radarSize; x++)
                {
                    if (x == centerX && y == centerY)
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write("▲");
                        Console.ResetColor();
                    }
                    else if (x == enemyX && y == enemyY)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.Write("▼");
                        Console.ResetColor();
                    }
                    else if (x == centerX || y == centerY)
                    {
                        Console.Write("·");
                    }
                    else
                    {
                        Console.Write(" ");
                    }
                }
                Console.WriteLine(" │");
            }
        }
        
        static float CalculateDistance(AeroCombat.Core.Aircraft.Vector3 a, AeroCombat.Core.Aircraft.Vector3 b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            float dz = a.Z - b.Z;
            return MathF.Sqrt(dx * dx + dy * dy + dz * dz);
        }
    }
}

