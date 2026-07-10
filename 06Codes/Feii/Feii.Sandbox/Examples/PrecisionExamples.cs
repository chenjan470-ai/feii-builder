// Feii.Sandbox — 精度系统示例
// 展示不同浮点精度等级和容差比较
// 创建日期: 2026-07-10

using System.Numerics;

namespace Feii.Sandbox.Examples;

/// <summary>
/// 精度系统示例集
/// 展示浮点精度等级、误差累积、容差比较
/// </summary>
public static class PrecisionExamples
{
    // ════════════════════════════════════════════════════════════════
    //  15. PrecisionLevels — 精度等级与误差累积
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 精度等级示例：Single/Double/自定义容差，浮点误差累积对比
    /// </summary>
    public static void RunPrecisionLevels()
    {
        Step(1, "Single (float, 32 位) vs Double (double, 64 位) 基本精度对比");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  float  (Single):  有效位数约 7 位,  范围 ±1.5e-45 ~ ±3.4e38");
        Console.WriteLine($"  double (Double):  有效位数约 15 位, 范围 ±5.0e-324 ~ ±1.7e308");
        Console.ResetColor();

        // 展示精度差异
        float fValue = 1.0f / 3.0f;
        double dValue = 1.0 / 3.0;

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n  1/3 (float):  {fValue,18:F15}");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"  1/3 (double): {dValue,18:F15}");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"  差异:         {Math.Abs((double)fValue - dValue),18:E6}");
        Console.ResetColor();

        Step(2, "误差累积实验 — 反复加 0.1 共 1000 次");
        const int iterations = 1000;

        // float 版本
        float fSum = 0;
        for (int i = 0; i < iterations; i++) fSum += 0.1f;

        // double 版本
        double dSum = 0;
        for (int i = 0; i < iterations; i++) dSum += 0.1;

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  float  累加结果:  {fSum,20:F10}");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"  double 累加结果:  {dSum,20:F10}");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  精确值应为:       {100.0,20:F10}");

        float fError = MathF.Abs(fSum - 100.0f);
        double dError = Math.Abs(dSum - 100.0);
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"\n  float  绝对误差:  {fError,20:E6}");
        Console.WriteLine($"  double 绝对误差:  {dError,20:E6}");
        Console.ResetColor();

        // 误差可视化
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\n  误差放大可视化:");
        float maxErr = Math.Max(fError, (float)dError);
        int fBar = (int)(fError / maxErr * 50);
        int dBar = (int)(dError / maxErr * 50);
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write($"  float  |{new string('█', Math.Max(1, fBar))}");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  误差: {fError:E4}");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write($"  double |{new string('█', Math.Max(1, dBar))}");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  误差: {dError:E6}");
        Console.ResetColor();

        Step(3, "自定义容差等级定义");
        var tolerances = new (string 名称, double 容差)[]
        {
            ("低精度 (Loose)",   1e-3),
            ("标准精度 (Standard)", 1e-6),
            ("高精度 (Tight)",  1e-9),
            ("极高精度 (Exact)", 1e-12),
        };

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"\n  {"容差等级",-20} {"容差值",-16} {"适用场景"}");
        Console.WriteLine($"  {new string('-', 60)}");
        Console.ResetColor();

        foreach (var (名称, 容差) in tolerances)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"  {名称,-20} {容差,-16:E3}");
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"  适合{(容差 >= 1e-6 ? "一般" : "高精度")}几何运算");
            Console.ResetColor();
        }

        Step(4, "不同容差下的比较结果");
        double value1 = 0.1 + 0.2;  // float/double 运算后
        double value2 = 0.3;        // 精确值
        double actualDiff = Math.Abs(value1 - value2);

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"\n  0.1 + 0.2 = {value1,18:F16}");
        Console.WriteLine($"  0.3      = {value2,18:F16}");
        Console.WriteLine($"  实际差异 = {actualDiff,18:E6}\n");
        Console.ResetColor();

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  {"容差等级",-20} {"容差",-16} {"比较结果",-10}");
        Console.WriteLine($"  {new string('-', 50)}");
        Console.ResetColor();

        foreach (var (名称, 容差) in tolerances)
        {
            bool equal = actualDiff <= 容差;
            Console.ForegroundColor = equal ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"  {名称,-20} {容差,-16:E3} {(equal ? "相等" : "不相等"),-10}");
            Console.ResetColor();
        }

        Step(5, "数值稳定性 — Kahan 求和算法 vs 朴素求和");
        const int n = 10000;
        float naiveSum = 0;
        float kahanSum = 0;
        float compensation = 0;

        for (int i = 0; i < n; i++)
        {
            float x = 0.0001f;
            // 朴素求和
            naiveSum += x;
            // Kahan 求和
            float y = x - compensation;
            float t = kahanSum + y;
            compensation = (t - kahanSum) - y;
            kahanSum = t;
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  朴素求和:     {naiveSum,18:F10}  误差: {MathF.Abs(naiveSum - 1.0f):E6}");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"  Kahan 求和:   {kahanSum,18:F10}  误差: {MathF.Abs(kahanSum - 1.0f):E6}");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  精确值:       {1.0f,18:F10}");
        Console.ResetColor();
    }

    // ════════════════════════════════════════════════════════════════
    //  16. ToleranceComparison — 容差比较
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 容差比较示例：用不同容差比较"几乎相等"的几何体
    /// </summary>
    public static void RunToleranceComparison()
    {
        Step(1, "创建两个\"几乎相等\"的点");
        var p1 = new Vector3(1.000000f, 2.000000f, 3.000000f);
        var p2 = new Vector3(1.000001f, 2.000001f, 3.000001f);
        var p3 = new Vector3(1.100000f, 2.000000f, 3.000000f); // 明显不同

        PrintPoint("P1 (原始)", p1, ConsoleColor.Cyan);
        PrintPoint("P2 (微偏)", p2, ConsoleColor.Green);
        PrintPoint("P3 (大偏)", p3, ConsoleColor.Yellow);

        Step(2, "绝对距离比较");
        float dist12 = Vector3.Distance(p1, p2);
        float dist13 = Vector3.Distance(p1, p3);
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  |P1 - P2| = {dist12:E6}  (微小差异)");
        Console.WriteLine($"  |P1 - P3| = {dist13:E6}  (明显差异)");
        Console.ResetColor();

        Step(3, "不同容差下的比较结果");
        var tols = new (string 名称, float 容差)[]
        {
            ("宽松 (1e-3)", 1e-3f),
            ("标准 (1e-6)", 1e-6f),
            ("严格 (1e-9)", 1e-9f),
        };

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  {"容差",-16} {"P1≈P2?",-8} {"P1≈P3?",-8}");
        Console.WriteLine($"  {new string('-', 36)}");
        Console.ResetColor();

        foreach (var (名称, 容差) in tols)
        {
            bool eq12 = dist12 <= 容差;
            bool eq13 = dist13 <= 容差;
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"  {名称,-16} ");
            Console.ForegroundColor = eq12 ? ConsoleColor.Green : ConsoleColor.Red;
            Console.Write($"{(eq12 ? "是" : "否"),-8} ");
            Console.ForegroundColor = eq13 ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"{(eq13 ? "是" : "否"),-8}");
        }
        Console.ResetColor();

        Step(4, "两个\"几乎相等\"的向量 — 角度容差比较");
        var v1 = Vector3.Normalize(new Vector3(1, 0, 0));
        // 微小旋转 v1 得到 v2
        var v2 = Vector3.Normalize(new Vector3(0.999999f, 0.001f, 0));
        var v3 = new Vector3(0, 1, 0); // 完全不同方向

        float dot12 = Vector3.Dot(v1, v2);
        float dot13 = Vector3.Dot(v1, v3);
        float angle12 = MathF.Acos(Math.Clamp(dot12, -1, 1)) * 180 / MathF.PI;
        float angle13 = MathF.Acos(Math.Clamp(dot13, -1, 1)) * 180 / MathF.PI;

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  V1 与 V2 夹角: {angle12:E4} 度");
        Console.WriteLine($"  V1 与 V3 夹角: {angle13:F4} 度");
        Console.ResetColor();

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  {"角度容差",-16} {"V1≈V2?",-8} {"V1≈V3?",-8}");
        Console.WriteLine($"  {new string('-', 36)}");
        Console.ResetColor();

        var angleTols = new (string 名称, float 度)[]
        {
            ("宽松 (1°)", 1.0f),
            ("标准 (0.01°)", 0.01f),
            ("严格 (1e-4°)", 1e-4f),
        };

        foreach (var (名称, 度) in angleTols)
        {
            bool eq12 = angle12 <= 度;
            bool eq13 = angle13 <= 度;
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"  {名称,-16} ");
            Console.ForegroundColor = eq12 ? ConsoleColor.Green : ConsoleColor.Red;
            Console.Write($"{(eq12 ? "是" : "否"),-8} ");
            Console.ForegroundColor = eq13 ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"{(eq13 ? "是" : "否"),-8}");
        }
        Console.ResetColor();

        Step(5, "相对容差 vs 绝对容差");
        // 对于大坐标值，绝对容差不够用
        var big1 = new Vector3(1000000, 2000000, 3000000);
        var big2 = new Vector3(1000000.1f, 2000000.2f, 3000000.3f);

        float absDiff = Vector3.Distance(big1, big2);
        float relDiff = absDiff / big1.Length();

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  大坐标点 P1: ({big1.X:F1}, {big1.Y:F1}, {big1.Z:F1})");
        Console.WriteLine($"  大坐标点 P2: ({big2.X:F1}, {big2.Y:F1}, {big2.Z:F1})");
        Console.WriteLine($"  绝对差异: {absDiff:F6}");
        Console.WriteLine($"  相对差异: {relDiff:E6}");
        Console.ResetColor();

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  {"比较方式",-16} {"容差值",-16} {"P1≈P2?",-8}");
        Console.WriteLine($"  {new string('-', 44)}");
        Console.ResetColor();

        // 绝对容差 1e-3
        {
            bool eq = absDiff <= 1e-3f;
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"  {"绝对 1e-3",-16} {1e-3f,-16:E3} ");
            Console.ForegroundColor = eq ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"{(eq ? "是" : "否"),-8}");
        }
        // 绝对容差 1.0
        {
            bool eq = absDiff <= 1.0f;
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"  {"绝对 1.0",-16} {1.0f,-16:E3} ");
            Console.ForegroundColor = eq ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"{(eq ? "是" : "否"),-8}");
        }
        // 相对容差 1e-6
        {
            bool eq = relDiff <= 1e-6;
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write($"  {"相对 1e-6",-16} {1e-6,-16:E3} ");
            Console.ForegroundColor = eq ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"{(eq ? "是" : "否"),-8}");
        }
        // 相对容差 1e-4
        {
            bool eq = relDiff <= 1e-4;
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write($"  {"相对 1e-4",-16} {1e-4,-16:E3} ");
            Console.ForegroundColor = eq ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"{(eq ? "是" : "否"),-8}");
        }

        Console.ResetColor();
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine("\n  结论: 对于大坐标值，应使用相对容差而非绝对容差");
        Console.ResetColor();
    }

    // ════════════════════════════════════════════════════════════════
    //  辅助方法
    // ════════════════════════════════════════════════════════════════

    /// <summary>打印步骤标题</summary>
    private static void Step(int n, string desc)
    {
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"\n  [步骤 {n}] {desc}");
        Console.ResetColor();
    }

    /// <summary>打印三维点</summary>
    private static void PrintPoint(string label, Vector3 p, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine($"  {label,-14} ({p.X:F6}, {p.Y:F6}, {p.Z:F6})");
        Console.ResetColor();
    }
}
