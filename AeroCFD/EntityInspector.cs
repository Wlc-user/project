using System;
using AeroCombat.Core.Entities;

namespace AeroCFD
{
    public static class EntityInspector
    {
        public static void InspectF22()
        {
            var f22 = F22Factory.Create();
            
            Console.WriteLine("════════ F-22 实体检查 ════════");
            Console.WriteLine();
            Console.WriteLine($"名称: {f22.Name}");
            Console.WriteLine($"角色: {f22.Role}");
            Console.WriteLine();
            
            Console.WriteLine("── 机体 ──");
            Console.WriteLine($"  长度: {f22.Fuselage.Length}m");
            Console.WriteLine($"  直径: {f22.Fuselage.Diameter}m");
            Console.WriteLine($"  长细比: {f22.Fuselage.FinenessRatio}");
            Console.WriteLine($"  蒙皮材料: {f22.Fuselage.SkinMaterial}");
            Console.WriteLine($"  蒙皮厚度: {f22.Fuselage.SkinThickness*1000:F1}mm");
            Console.WriteLine($"  机体质量估算: {f22.Fuselage.EstimateMass():F0}kg");
            Console.WriteLine();
            
            Console.WriteLine("── 机翼 ──");
            Console.WriteLine($"  面积: {f22.Wing.Area}m²");
            Console.WriteLine($"  翼展: {f22.Wing.Span}m");
            Console.WriteLine($"  展弦比: {f22.Wing.AspectRatio}");
            Console.WriteLine($"  后掠角: {f22.Wing.SweepAngle}°");
            Console.WriteLine($"  相对厚度: {f22.Wing.ThicknessRatio:P0}");
            Console.WriteLine($"  机翼质量估算: {f22.Wing.EstimateMass():F0}kg");
            Console.WriteLine();
            
            Console.WriteLine("── 发动机 ──");
            foreach (var eng in f22.Engines)
            {
                Console.WriteLine($"  {eng.Model}: 军推{eng.MaxThrustDry}kN, 加力{eng.MaxThrustWet}kN");
                Console.WriteLine($"  海平面推力(加力): {eng.CalculateThrust(0, 0, true):F0}kN");
                Console.WriteLine($"  10000m推力(加力): {eng.CalculateThrust(10000, 1.5, true):F0}kN");
            }
            Console.WriteLine();
            
            Console.WriteLine("── 武器 ──");
            Console.WriteLine($"  机炮: {f22.Gun.Model}, {f22.Gun.Caliber}mm, {f22.Gun.RateOfFire}发/分");
            Console.WriteLine($"  弹药: {f22.Gun.CurrentAmmo}/{f22.Gun.AmmoCapacity}");
            Console.WriteLine($"  弹丸动能: {f22.Gun.KineticEnergy/1000:F1}kJ");
            foreach (var m in f22.Missiles)
            {
                Console.WriteLine($"  导弹: {m.Model}, 射程{m.MaxRange/1000:F0}km, 速度{m.MaxSpeed}m/s");
            }
            Console.WriteLine();
            
            Console.WriteLine("── 雷达 ──");
            Console.WriteLine($"  {f22.Radar.Model}: {f22.Radar.Frequency}GHz, {f22.Radar.PeakPower}kW");
            Console.WriteLine($"  对1m²目标探测距离: {f22.Radar.CalculateDetectionRange(1)/1000:F0}km");
            Console.WriteLine($"  对F-22(0.0001m²): {f22.Radar.CalculateDetectionRange(0.0001)/1000:F0}km");
            Console.WriteLine($"  对客机(50m²): {f22.Radar.CalculateDetectionRange(50)/1000:F0}km");
            Console.WriteLine();
            
            Console.WriteLine("── 总体参数 ──");
            Console.WriteLine($"  空重: {f22.EmptyWeight}kg");
            Console.WriteLine($"  最大起飞重量: {f22.MaxTakeoffWeight}kg");
            Console.WriteLine($"  估算总质量: {f22.EstimateTotalMass():F0}kg");
            Console.WriteLine($"  燃油: {f22.FuelCapacity}kg");
            Console.WriteLine($"  推重比: {f22.Engines[0].MaxThrustWet*2*1000/(f22.EmptyWeight*9.81):F2}");
            Console.WriteLine($"  RCS: {f22.RCS}m²");
            Console.WriteLine($"  最大过载: {f22.MaxG}g");
        }
    }
}
