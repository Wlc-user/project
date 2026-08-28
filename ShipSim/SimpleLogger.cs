using System;
using System.IO;

namespace ShipSim
{
    /// <summary>
    /// 简单日志系统：屏幕显示+文件备份
    /// </summary>
    public class SimpleLogger
    {
        private string _logFile;
        private string _logDir = "logs";
        
        public SimpleLogger(string logName)
        {
            Directory.CreateDirectory(_logDir);
            _logFile = Path.Combine(_logDir, $"{logName}_{DateTime.Now:yyyyMMdd_HHmmss}.log");
        }
        
        /// <summary>
        /// 记录日志（屏幕+文件）
        /// </summary>
        public void Log(string message)
        {
            string line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
            Console.WriteLine(line);
            File.AppendAllText(_logFile, line + "\n");
        }
        
        /// <summary>
        /// 记录推演结果
        /// </summary>
        public void LogBattle(string blue, string red, int blueWins, int redWins, int iterations)
        {
            double blueRate = blueWins * 100.0 / iterations;
            Log($"BATTLE | {blue} vs {red} | 蓝胜{blueWins} 红胜{redWins} | 蓝胜率{blueRate:F1}%");
        }
        
        /// <summary>
        /// 记录状态转换
        /// </summary>
        public void LogState(int frame, string fromState, string toState, double probability)
        {
            Log($"STATE | 帧{frame} | {fromState}→{toState} | P={probability:F3}");
        }
        
        /// <summary>
        /// 记录雷达观测
        /// </summary>
        public void LogRadar(int frame, double range, double doppler, double rcs, double snr)
        {
            Log($"RADAR | 帧{frame} | 距离{range/1000:F1}km 多普勒{doppler:F0}Hz RCS={rcs:F1} SNR={snr:F1}dB");
        }
        
        /// <summary>
        /// 记录学习过程
        /// </summary>
        public void LogLearning(int iteration, double logLikelihood)
        {
            Log($"LEARN | 迭代{iteration} | 对数似然{logLikelihood:F4}");
        }
        
        /// <summary>
        /// 记录错误
        /// </summary>
        public void LogError(string context, Exception ex)
        {
            Log($"ERROR | {context} | {ex.Message}");
        }
        
        /// <summary>
        /// 获取日志文件路径
        /// </summary>
        public string GetLogFilePath() => _logFile;
    }
}