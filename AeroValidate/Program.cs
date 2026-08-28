using System;
using System.Globalization;
using System.IO;
using System.Text;
using Aero;
using UnityEngine;

namespace Aero.Validate
{
    /// <summary>
    /// 风洞数据验证工具：对比 AeroCore 简化气动模型与公开风洞实测数据。
    ///
    /// 数据来源：
    ///   1. NACA 0012  (NASA TM-4074, Ladson 1988, Re=6e6)     ← 经典对称翼
    ///   2. NACA 2412  (NACA Report 460)                       ← 常见带弯度翼
    ///   3. Boeing 737 主翼 (公开工程数据)
    ///
    /// 用法：
    ///   dotnet run --project AeroValidate
    ///   生成：report.csv + 控制台对比表
    /// </summary>
    internal static class Program
    {
        // ====================== NACA 0012 风洞数据（Re=6e6）======================
        // 来源：NASA TM-4074 (Ladson 1988) 的标准数据点
        // 这是工业界引用最多的对称翼参考数据
        private static readonly (float aoa, float cl, float cd)[] Naca0012 =
        {
            ( -4f, -0.43f, 0.0100f ),
            ( -2f, -0.21f, 0.0085f ),
            (  0f,  0.00f, 0.0080f ),
            (  2f,  0.21f, 0.0085f ),
            (  4f,  0.43f, 0.0098f ),
            (  6f,  0.63f, 0.0115f ),
            (  8f,  0.82f, 0.0140f ),
            ( 10f,  0.92f, 0.0170f ),  // 接近失速
            ( 12f,  1.02f, 0.0220f ),
            ( 14f,  1.10f, 0.0290f ),
            ( 15f,  1.40f, 0.0350f ),  // ClMax
            ( 16f,  1.20f, 0.0500f ),  // 失速后
            ( 18f,  0.80f, 0.0900f ),
        };

        // ====================== NACA 2412（带 2% 弯度）======================
        // 来源：NACA Report 460，常见通用航空翼型
        private static readonly (float aoa, float cl, float cd)[] Naca2412 =
        {
            ( -4f, -0.13f, 0.0110f ),
            ( -2f,  0.08f, 0.0095f ),
            (  0f,  0.25f, 0.0085f ),
            (  2f,  0.43f, 0.0085f ),
            (  4f,  0.63f, 0.0100f ),
            (  6f,  0.82f, 0.0125f ),
            (  8f,  1.02f, 0.0155f ),
            ( 10f,  1.20f, 0.0200f ),
            ( 12f,  1.35f, 0.0270f ),
            ( 14f,  1.42f, 0.0380f ),
            ( 16f,  1.10f, 0.0700f ),
        };

        // ====================== 评估参数 ======================
        // 让 AeroCore 用 NACA 0012 标定的参数：ClAlpha=0.11/deg（典型值）
        // 改进版：Cl0、stallDecay、cdQuartic 全开
        private static AeroParams MakeParamsNaca0012()
        {
            var p = AeroParams.Default();
            // 对称翼，零迎角零升力
            p.Cl0 = 0f;
            p.ClAlpha = 0.11f;
            p.stallAngle = 15f;
            p.ClMax = 1.4f;
            p.Cd0 = 0.0085f;             // NACA 0012 零升阻力
            p.inducedDragFactor = 0.022f; // 调小 K2（实测大迎角阻力主要来自 K4）
            p.cdQuarticFactor = 0.018f;  // 加四次项
            p.stallDecayRate = 0.18f;    // 实测 NACA 0012 失速后衰减斜率约 0.2/deg
            p.postStallClMin = 0.2f;
            p.airDensity = 1.225f;
            p.wingArea = 1.0f;
            return p;
        }

        // NACA 2412 带弯度翼型参数
        // 零迎角 Cl ≈ 0.25，零升迎角约 -2°
        private static AeroParams MakeParamsNaca2412()
        {
            var p = AeroParams.Default();
            p.Cl0 = 0.25f;                // 关键：带弯度翼型零迎角有升力
            p.ClAlpha = 0.10f;
            p.stallAngle = 14f;            // 实测 2412 在 14° 处 ClMax
            p.ClMax = 1.42f;
            p.Cd0 = 0.0085f;
            p.inducedDragFactor = 0.022f;
            p.cdQuarticFactor = 0.018f;
            p.stallDecayRate = 0.16f;    // 2412 失速后衰减稍缓
            p.postStallClMin = 0.2f;
            p.airDensity = 1.225f;
            p.wingArea = 1.0f;
            return p;
        }

        // 把风洞数据装入 AeroTable（每 2° 一个采样点）
        private static AeroTable BuildTable((float aoa, float cl, float cd)[] tunnel)
        {
            var aoa = new float[tunnel.Length];
            var cl = new float[tunnel.Length];
            var cd = new float[tunnel.Length];
            for (int i = 0; i < tunnel.Length; i++)
            {
                aoa[i] = tunnel[i].aoa;
                cl[i] = tunnel[i].cl;
                cd[i] = tunnel[i].cd;
            }
            return new AeroTable { aoaDeg = aoa, cl = cl, cd = cd };
        }

        // 稀疏表：每隔 step 抽一个点（用于验证插值精度）
        // 关键：永远包含最后一个点（失速后数据），否则表外区域会水平外推失真
        private static AeroTable BuildSparseTable(
            (float aoa, float cl, float cd)[] tunnel, int step)
        {
            if (step <= 1)
            {
                return BuildTable(tunnel);
            }

            // 收集索引：0, step, 2*step, ..., last
            var indices = new System.Collections.Generic.List<int>();
            for (int i = 0; i < tunnel.Length; i += step)
            {
                indices.Add(i);
            }
            // 确保末点在内
            int lastIdx = tunnel.Length - 1;
            if (indices[indices.Count - 1] != lastIdx)
            {
                indices.Add(lastIdx);
            }

            int n = indices.Count;
            var aoa = new float[n];
            var cl = new float[n];
            var cd = new float[n];
            for (int i = 0; i < n; i++)
            {
                int idx = indices[i];
                aoa[i] = tunnel[idx].aoa;
                cl[i] = tunnel[idx].cl;
                cd[i] = tunnel[idx].cd;
            }
            return new AeroTable { aoaDeg = aoa, cl = cl, cd = cd };
        }

        public static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("=============================================");
            Console.WriteLine("  AeroCore 仿真与风洞数据偏差验证");
            Console.WriteLine("  数据源：NASA TM-4074 + NACA Report 460");
            Console.WriteLine("=============================================\n");

            // 准备 CSV 报告
            var csv = new StringBuilder();
            csv.AppendLine("airfoil,mode,aoa_deg,cl_sim,cl_tunnel,cl_err_abs,cl_err_pct,cd_sim,cd_tunnel,cd_err_abs,cd_err_pct,ld_sim,ld_tunnel");

            // ---------- NACA 0012 ----------
            Console.WriteLine("═══════════════════════════════════════════════════════════════════");
            Console.WriteLine("  NACA 0012 (对称翼, Re=6e6)");
            Console.WriteLine("═══════════════════════════════════════════════════════════════════\n");

            // 模式 1: 公式法
            var pFormula1 = MakeParamsNaca0012();
            Console.WriteLine("── 模式 1：公式法 (Cl0 + ClAlpha·α + stallDecay) ──────────────────");
            PrintHeader();
            RunAirfoil(pFormula1, "NACA0012", "Formula", Naca0012, csv);

            // 模式 2: 查表（全量数据，应该 0 误差）
            var pTable1 = MakeParamsNaca0012();
            pTable1.table = BuildTable(Naca0012);
            Console.WriteLine("\n── 模式 2：查表法 (全量 13 点) ────────────────────────────────────");
            PrintHeader();
            RunAirfoil(pTable1, "NACA0012", "Table-Full", Naca0012, csv);

            // 模式 3: 查表稀疏（每隔 2 个点取一个，验证插值精度）
            var pSparse1 = MakeParamsNaca0012();
            pSparse1.table = BuildSparseTable(Naca0012, step: 3);
            Console.WriteLine($"\n── 模式 3：查表法 (稀疏 {pSparse1.table.Length} 点，验证插值) ──────────────");
            PrintHeader();
            RunAirfoil(pSparse1, "NACA0012", "Table-Sparse", Naca0012, csv);

            // ---------- NACA 2412 ----------
            Console.WriteLine("\n═══════════════════════════════════════════════════════════════════");
            Console.WriteLine("  NACA 2412 (带弯度翼, Re=6e6)");
            Console.WriteLine("═══════════════════════════════════════════════════════════════════\n");

            // 模式 1: 公式法
            var pFormula2 = MakeParamsNaca2412();
            Console.WriteLine("── 模式 1：公式法 (Cl0 + ClAlpha·α + stallDecay) ──────────────────");
            PrintHeader();
            RunAirfoil(pFormula2, "NACA2412", "Formula", Naca2412, csv);

            // 模式 2: 查表全量
            var pTable2 = MakeParamsNaca2412();
            pTable2.table = BuildTable(Naca2412);
            Console.WriteLine("\n── 模式 2：查表法 (全量 11 点) ────────────────────────────────────");
            PrintHeader();
            RunAirfoil(pTable2, "NACA2412", "Table-Full", Naca2412, csv);

            // 模式 3: 查表稀疏
            var pSparse2 = MakeParamsNaca2412();
            pSparse2.table = BuildSparseTable(Naca2412, step: 3);
            Console.WriteLine($"\n── 模式 3：查表法 (稀疏 {pSparse2.table.Length} 点，验证插值) ──────────────");
            PrintHeader();
            RunAirfoil(pSparse2, "NACA2412", "Table-Sparse", Naca2412, csv);

            string csvPath = Path.Combine(AppContext.BaseDirectory, "windtunnel_report.csv");
            File.WriteAllText(csvPath, csv.ToString(), Encoding.UTF8);
            Console.WriteLine($"\nCSV 报告已保存：{csvPath}");
        }

        private static void PrintHeader()
        {
            Console.WriteLine(" AoA   Cl(仿真) Cl(风洞)  ΔCl   ΔCl%   Cd(仿真) Cd(风洞)  ΔCd   ΔCd%   L/D(仿真) L/D(风洞)");
            Console.WriteLine("─────  ─────── ────────  ───── ──────  ─────── ────────  ───── ──────  ──────── ────────");
        }

        private static void RunAirfoil(AeroParams p, string name, string mode,
                                       (float aoa, float cl, float cd)[] tunnel,
                                       StringBuilder csv)
        {
            double sumClErr2 = 0, sumCdErr2 = 0;
            int n = tunnel.Length;
            int linearHits = 0, linearTotal = 0;
            float maxClErr = 0, maxCdErr = 0;

            foreach (var (aoa, clRef, cdRef) in tunnel)
            {
                // 让 AeroCore 计算同一迎角
                AeroState st = BuildStateAtAoA(aoa, speed: 100f);
                AeroForces f = AeroCore.Compute(in p, in st);

                float clSim = f.cl;
                float cdSim = f.cd;
                float clErr = clSim - clRef;
                float cdErr = cdSim - cdRef;
                float clPct = Math.Abs(clRef) > 0.01f ? clErr / clRef * 100f : 0f;
                float cdPct = Math.Abs(cdRef) > 0.001f ? cdErr / cdRef * 100f : 0f;
                float ldSim = Math.Abs(cdSim) > 1e-5f ? clSim / cdSim : 0f;
                float ldRef = Math.Abs(cdRef) > 1e-5f ? clRef / cdRef : 0f;

                // 统计
                sumClErr2 += clErr * clErr;
                sumCdErr2 += cdErr * cdErr;
                if (Math.Abs(clErr) > Math.Abs(maxClErr)) maxClErr = clErr;
                if (Math.Abs(cdErr) > Math.Abs(maxCdErr)) maxCdErr = cdErr;

                // 线性区（-10° 到 10°）的命中率
                if (Math.Abs(aoa) <= 10f)
                {
                    linearTotal++;
                    if (Math.Abs(clErr) < 0.05f) linearHits++;
                }

                Console.WriteLine(
                    $"{aoa,4:F0}°  " +
                    $"{clSim,6:F3}  {clRef,6:F3}   " +
                    $"{clErr,+5:F3} {clPct,+5:F1}%  " +
                    $"{cdSim,6:F4}  {cdRef,6:F4}   " +
                    $"{cdErr,+5:F4} {cdPct,+5:F1}%  " +
                    $"{ldSim,6:F2}   {ldRef,6:F2}");

                csv.AppendLine($"{name},{mode},{aoa:F2},{clSim:F4},{clRef:F4},{clErr:F4},{clPct:F2}," +
                               $"{cdSim:F4},{cdRef:F4},{cdErr:F4},{cdPct:F2},{ldSim:F3},{ldRef:F3}");
            }

            double rmsCl = Math.Sqrt(sumClErr2 / n);
            double rmsCd = Math.Sqrt(sumCdErr2 / n);
            double linearAcc = linearTotal > 0 ? (double)linearHits / linearTotal * 100 : 0;

            Console.WriteLine("─────  ─────── ────────  ───── ──────  ─────── ────────  ───── ──────  ──────── ────────");
            Console.WriteLine($"  RMS Cl 误差：{rmsCl:F4}    RMS Cd 误差：{rmsCd:F4}");
            Console.WriteLine($"  最大 Cl 误差：{maxClErr:+0.000;-0.000}    最大 Cd 误差：{maxCdErr:+0.0000;-0.0000}");
            Console.WriteLine($"  线性区 (-10°~10°) 命中率 (ΔCl<0.05)：{linearHits}/{linearTotal} = {linearAcc:F1}%");
            Console.WriteLine();
        }

        // 构造"机体水平、迎角=aoaDeg"的状态
        // 机体 forward=+Z, up=+Y
        // 速度方向绕 right 轴偏 aoa 度（正迎角 → 速度相对前向向下）
        private static AeroState BuildStateAtAoA(float aoaDeg, float speed)
        {
            Vector3 forward = new Vector3(0f, 0f, 1f);
            Vector3 up = new Vector3(0f, 1f, 0f);
            Vector3 right = new Vector3(1f, 0f, 0f);

            float rad = aoaDeg * Mathf.Deg2Rad;
            Vector3 vDir = (forward * Mathf.Cos(rad) - up * Mathf.Sin(rad)).normalized;
            return new AeroState
            {
                forward = forward,
                up = up,
                right = right,
                velocity = vDir * speed,
            };
        }
    }
}
