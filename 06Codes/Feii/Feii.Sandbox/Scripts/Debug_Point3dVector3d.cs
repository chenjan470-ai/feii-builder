// Feii.Sandbox.Scripts — 调试脚本：Point3d/Vector3d 基础运算
// 使用 Feii.Core.Geometry 类型进行实际代码调试验证
// 创建日期: 2026-07-10

using Feii.Core.Geometry;

namespace Feii.Sandbox.Scripts;

/// <summary>
/// 调试脚本：Point3d 和 Vector3d 基础运算
/// 验证 Feii.Core.Geometry 类型的基本功能
/// </summary>
public static class Debug_Point3dVector3d
{
    /// <summary>
    /// 运行调试脚本
    /// </summary>
    public static void Run()
    {
        PrintHeader("Point3d / Vector3d 基础运算调试");

        // ════════════════════════════════════════════════════════════════
        //  1. Point3d 基础操作
        // ════════════════════════════════════════════════════════════════

        Step(1, "Point3d 创建与基本属性");
        var p1 = new Point3d(1.0, 2.0, 3.0);
        var p2 = new Point3d(4.0, 6.0, 8.0);
        var origin = Point3d.Origin;

        PrintPoint("P1", p1);
        PrintPoint("P2", p2);
        PrintPoint("Origin", origin);
        Console.WriteLine($"  P1.IsValid = {p1.IsValid}");
        Console.WriteLine($"  P1.MinimumCoordinate = {p1.MinimumCoordinate}");
        Console.WriteLine($"  P1.MaximumCoordinate = {p1.MaximumCoordinate}");

        Step(2, "Point3d 运算：加减、距离");
        var sum = p1 + p2;
        var diff = p2 - p1;  // 返回 Vector3d
        var offset = p1 + new Vector3d(2.0, 1.0, -1.0);

        PrintPoint("P1 + P2", sum);
        PrintVector("P2 - P1 (向量)", diff);
        PrintPoint("P1 + (2,1,-1)", offset);

        double dist = p1.DistanceTo(p2);
        double distSq = p1.DistanceToSquared(p2);
        Console.WriteLine($"  Distance(P1, P2) = {dist:F6}");
        Console.WriteLine($"  DistanceSquared = {distSq:F6}");

        Step(3, "Point3d 线性插值");
        Console.WriteLine("  Lerp(P1 -> P2):");
        for (int i = 0; i <= 10; i++)
        {
            double t = i / 10.0;
            var lerpPt = new Point3d();
            lerpPt.Interpolate(p1, p2, t);
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.Write($"    t={t:F1} -> ({lerpPt.X:F2}, {lerpPt.Y:F2}, {lerpPt.Z:F2})");
            int bar = (int)(t * 30);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write(" |" + new string('█', bar) + new string('░', 30 - bar) + "|\n");
        }
        Console.ResetColor();

        Step(4, "Point3d 重心计算");
        var points = new Point3d[] { p1, p2, origin, new Point3d(2, 3, 4) };
        var barycenter = Point3d.BaryCenter(points);
        PrintPoint("重心 (4点)", barycenter);

        // 带权重心
        var weights = new double[] { 1.0, 2.0, 0.5, 1.5 };
        var weightedCenter = Point3d.BaryCenter(points, weights);
        PrintPoint("带权重心", weightedCenter);

        // ════════════════════════════════════════════════════════════════
        //  2. Vector3d 基础操作
        // ════════════════════════════════════════════════════════════════

        Step(5, "Vector3d 创建与基本属性");
        var v1 = new Vector3d(3.0, 0.0, 0.0);  // X轴方向
        var v2 = new Vector3d(0.0, 4.0, 0.0);  // Y轴方向
        var v3 = new Vector3d(1.0, 1.0, 0.0);  // 45度方向

        PrintVector("V1 (X轴)", v1);
        PrintVector("V2 (Y轴)", v2);
        PrintVector("V3 (45°)", v3);

        Console.WriteLine($"  V1.Length = {v1.Length:F6}");
        Console.WriteLine($"  V2.Length = {v2.Length:F6}");
        Console.WriteLine($"  V3.SquareLength = {v3.SquareLength:F6}");
        Console.WriteLine($"  V1.IsUnitVector = {v1.IsUnitVector}");
        Console.WriteLine($"  V1.IsZero = {v1.IsZero}");

        Step(6, "Vector3d 点积与叉积");
        double dotV1V2 = Vector3d.DotProduct(v1, v2);
        double dotV1V3 = Vector3d.DotProduct(v1, v3);
        var crossV1V2 = Vector3d.CrossProduct(v1, v2);

        Console.WriteLine($"  V1 · V2 = {dotV1V2:F6}  (正交向量 -> 0)");
        Console.WriteLine($"  V1 · V3 = {dotV1V3:F6}");

        // 计算夹角
        double angleRad = Vector3d.AngleBetween(v1, v3);
        double angleDeg = angleRad * 180.0 / Math.PI;
        Console.WriteLine($"  V1 与 V3 夹角 = {angleDeg:F2}° ({angleRad:F6} rad)");

        PrintVector("V1 × V2 (Z轴)", crossV1V2);

        Step(7, "Vector3d 归一化");
        var nV1 = v1.Normalized;
        var nV3 = v3.Normalized;

        PrintVector("normalize(V1)", nV1);
        PrintVector("normalize(V3)", nV3);
        Console.WriteLine($"  |normalize(V1)| = {nV1.Length:F6}");
        Console.WriteLine($"  |normalize(V3)| = {nV3.Length:F6}");

        // 原地单位化
        var v3Copy = new Vector3d(5.0, 5.0, 0.0);
        bool unitized = v3Copy.Unitize();
        PrintVector("V3Copy.Unitize()", v3Copy);
        Console.WriteLine($"  Unitize成功 = {unitized}");

        Step(8, "Vector3d 反射");
        var normal = new Vector3d(0, 1, 0).Normalized;  // Y轴法线
        var incident = new Vector3d(1, -1, 0).Normalized;  // 45度入射
        var reflected = Vector3d.Reflect(incident, normal);

        PrintVector("入射 I", incident);
        PrintVector("法线 N", normal);
        PrintVector("反射 R", reflected);

        // ASCII 反射示意图
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(@"
  反射示意:
       N(法线)
        |
   I ↘  |  / ↗ R
        | /
  ------+------ 表面");
        Console.ResetColor();

        Step(9, "Vector3d 平行与垂直判断");
        var parallel = new Vector3d(2.0, 0.0, 0.0);
        var perpendicular = new Vector3d(0.0, 5.0, 0.0);

        int parallelResult = v1.IsParallelTo(parallel);
        bool perpResult = v1.IsPerpendicularTo(perpendicular);

        Console.WriteLine($"  V1 与 (2,0,0) 平行 = {parallelResult}  (1=同向, -1=反向, 0=不平行)");
        Console.WriteLine($"  V1 与 (0,5,0) 垂直 = {perpResult}");

        // ════════════════════════════════════════════════════════════════
        //  3. SIMD 批量运算验证
        // ════════════════════════════════════════════════════════════════

        Step(10, "Vector3d SIMD 批量运算");
        var vecArray = new Vector3d[]
        {
            new(1, 2, 3),
            new(4, 5, 6),
            new(7, 8, 9),
            new(10, 11, 12),
        };

        var scaleArray = new Vector3d[vecArray.Length];
        Vector3d.ScaleBatch(vecArray, 2.0, scaleArray);

        Console.WriteLine("  批量缩放 (×2):");
        for (int i = 0; i < vecArray.Length; i++)
        {
            Console.Write($"    [{i}] ");
            PrintVectorInline(vecArray[i]);
            Console.Write(" -> ");
            PrintVectorInline(scaleArray[i]);
            Console.WriteLine();
        }

        var normArray = new Vector3d[vecArray.Length];
        Vector3d.NormalizeBatch(vecArray, normArray);

        Console.WriteLine("  批量归一化:");
        for (int i = 0; i < vecArray.Length; i++)
        {
            Console.Write($"    [{i}] ");
            PrintVectorInline(vecArray[i]);
            Console.Write(" -> ");
            PrintVectorInline(normArray[i]);
            Console.WriteLine($"  |len|={normArray[i].Length:F6}");
        }

        PrintFooter();
    }

    // ════════════════════════════════════════════════════════════════
    //  辅助方法
    // ════════════════════════════════════════════════════════════════

    private static void PrintHeader(string title)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n{'═',-60}");
        Console.WriteLine($"  {title}");
        Console.WriteLine($"{'═',-60}\n");
        Console.ResetColor();
    }

    private static void PrintFooter()
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"\n{'═',-60}");
        Console.WriteLine("  调试脚本执行完毕");
        Console.WriteLine($"{'═',-60}\n");
        Console.ResetColor();
    }

    private static void Step(int n, string desc)
    {
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"\n  [步骤 {n}] {desc}");
        Console.ResetColor();
    }

    private static void PrintPoint(string label, Point3d p)
    {
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  {label,-20} ({p.X:F6}, {p.Y:F6}, {p.Z:F6})");
        Console.ResetColor();
    }

    private static void PrintVector(string label, Vector3d v)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  {label,-20} ({v.X:F6}, {v.Y:F6}, {v.Z:F6})");
        Console.ResetColor();
    }

    private static void PrintVectorInline(Vector3d v)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write($"({v.X:F2}, {v.Y:F2}, {v.Z:F2})");
        Console.ResetColor();
    }
}