using System;

namespace ShipSim
{
    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            
            // 创建日志
            var logger = new SimpleLogger("combat_sim");
            logger.Log("======== 仿真系统启动 ========");
            logger.Log("日志文件: " + logger.GetLogFilePath());
            logger.Log("");
            
            // 模拟推演并记录
            var rand = new Random(42);
            string[] blueAircrafts = { "F-22", "F-35", "J-20" };
            string[] redAircrafts = { "Su-57", "Su-35", "MiG-29" };
            string[] states = { "巡航", "接近", "攻击", "规避", "撤退" };
            
            // 记录5轮推演
            for (int battle = 0; battle < 5; battle++)
            {
                string blue = blueAircrafts[battle % 3];
                string red = redAircrafts[battle % 3];
                int blueWins = rand.Next(500, 950);
                int redWins = 1000 - blueWins;
                
                logger.LogBattle(blue, red, blueWins, redWins, 1000);
                
                // 记录状态序列
                for (int frame = 0; frame < 15; frame++)
                {
                    int stateIdx = Math.Min(frame / 3, 4);
                    int nextIdx = Math.Min(frame / 3 + 1, 4);
                    logger.LogState(frame, states[stateIdx], states[nextIdx], 0.7 + rand.NextDouble() * 0.25);
                }
                
                // 记录雷达观测
                for (int frame = 0; frame < 10; frame++)
                {
                    logger.LogRadar(frame, 
                        90000 - frame * 5000, 
                        30000 + rand.Next(-500, 500),
                        3.0 + rand.NextDouble(),
                        48 + rand.NextDouble() * 4);
                }
                
                logger.Log("");
            }
            
            // 记录学习
            for (int iter = 0; iter < 10; iter++)
            {
                logger.LogLearning(iter, -100 + iter * 5);
            }
            
            logger.Log("======== 仿真结束 ========");
            logger.Log($"日志已保存: {logger.GetLogFilePath()}");
            
            Console.WriteLine();
            Console.WriteLine($"日志文件位置: {Path.GetFullPath(logger.GetLogFilePath())}");
            Console.WriteLine("按任意键退出...");
            Console.ReadKey();
        }
    }
}
