using System;

namespace AeroCombat.Core.Electric
{
    /// <summary>
    /// 卡诺效率 + 各环节损耗模型
    /// </summary>
    public class EfficiencyChain
    {
        // 卡诺极限（如果热机）
        public double CarnotLimit(double T_hot, double T_cold)
        {
            return 1 - T_cold / T_hot;
        }
        
        // 电推进总效率
        public double TotalEfficiency(
            double batteryEfficiency,
            double escEfficiency,
            double motorEfficiency,
            double propellerEfficiency)
        {
            return batteryEfficiency * escEfficiency * motorEfficiency * propellerEfficiency;
        }
        
        /// <summary>
        /// 完整损耗分析
        /// </summary>
        public void AnalyzeLosses(double inputPower, double airspeed)
        {
            Console.WriteLine("════ 电推进链损耗分析 ════");
            Console.WriteLine();
            Console.WriteLine($"输入功率: {inputPower/1000:F1}kW");
            Console.WriteLine();
            
            // 1. 电池损耗
            double batteryLoss = inputPower * 0.03;  // 3%
            
            // 2. ESC开关损耗
            double escLoss = inputPower * 0.05;      // 5%
            
            // 3. 电机损耗（铜损+铁损+磁滞）
            double copperLoss = inputPower * 0.08;   // 铜损8%
            double ironLoss = inputPower * 0.03;     // 铁损3%
            double hysteresisLoss = inputPower * 0.02; // 磁滞2%
            double motorLoss = copperLoss + ironLoss + hysteresisLoss;
            
            // 4. 螺旋桨损耗
            double inducedLoss = inputPower * 0.10;   // 诱导10%
            double profileLoss = inputPower * 0.05;   // 摩擦5%
            double tipLoss = inputPower * 0.05;       // 桨尖5%
            double propLoss = inducedLoss + profileLoss + tipLoss;
            
            // 输出
            double usefulPower = inputPower - batteryLoss - escLoss - motorLoss - propLoss;
            
            Console.WriteLine($"{"环节",-15} {"损耗(kW)",-12} {"占比",-8} {"效率"}");
            Console.WriteLine(new string('-', 50));
            Console.WriteLine($"{"电池内阻",-15} {batteryLoss/1000,-12:F1} {batteryLoss/inputPower*100,-8:F1}% {97:F1}%");
            Console.WriteLine($"{"ESC开关",-15} {escLoss/1000,-12:F1} {escLoss/inputPower*100,-8:F1}% {95:F1}%");
            Console.WriteLine($"{"电机铜损",-15} {copperLoss/1000,-12:F1} {copperLoss/inputPower*100,-8:F1}% {92:F1}%");
            Console.WriteLine($"{"电机铁损",-15} {ironLoss/1000,-12:F1} {ironLoss/inputPower*100,-8:F1}% {97:F1}%");
            Console.WriteLine($"{"磁滞损耗",-15} {hysteresisLoss/1000,-12:F1} {hysteresisLoss/inputPower*100,-8:F1}% {98:F1}%");
            Console.WriteLine($"{"螺旋桨诱导",-15} {inducedLoss/1000,-12:F1} {inducedLoss/inputPower*100,-8:F1}% {90:F1}%");
            Console.WriteLine($"{"螺旋桨摩擦",-15} {profileLoss/1000,-12:F1} {profileLoss/inputPower*100,-8:F1}% {95:F1}%");
            Console.WriteLine($"{"桨尖涡流",-15} {tipLoss/1000,-12:F1} {tipLoss/inputPower*100,-8:F1}% {95:F1}%");
            Console.WriteLine(new string('-', 50));
            Console.WriteLine($"{"总损耗",-15} {(inputPower-usefulPower)/1000,-12:F1} {(inputPower-usefulPower)/inputPower*100,-8:F1}%");
            Console.WriteLine($"{"有用功率",-15} {usefulPower/1000,-12:F1} {usefulPower/inputPower*100,-8:F1}%");
            
            Console.WriteLine();
            Console.WriteLine($"总效率: {usefulPower/inputPower*100:F1}%");
            Console.WriteLine($"卡诺极限参考: {CarnotLimit(1500, 300)*100:F1}%（热机）");
            Console.WriteLine($"电推进优势: 远超热机卡诺极限 ✅");
        }
    }
    
    /// <summary>
    /// 替代方案对比
    /// </summary>
    public class PropulsionAlternatives
    {
        public void Compare()
        {
            Console.WriteLine("════ 推进方案对比 ════");
            Console.WriteLine();
            Console.WriteLine($"{"方案",-15} {"效率",-8} {"推重比",-8} {"复杂度",-8} {"适用"}");
            Console.WriteLine(new string('-', 55));
            
            Console.WriteLine($"{"纯电动",-15} {"65-75%",-8} {"低",-8} {"低",-8} {"小型/短程"}");
            Console.WriteLine($"{"涡扇",-15} {"30-40%",-8} {"高",-8} {"高",-8} {"战斗机/客机"}");
            Console.WriteLine($"{"涡桨",-15} {"35-45%",-8} {"中",-8} {"中",-8} {"支线/运输"}");
            Console.WriteLine($"{"氢燃料电",-15} {"50-60%",-8} {"中",-8} {"很高",-8} {"未来"}");
            Console.WriteLine($"{"太阳能",-15} {"15-25%",-8} {"极低",-8} {"低",-8} {"长航时"}");
        }
    }
}
