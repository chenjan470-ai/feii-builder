// Feii.Sandbox.Scripts — 调试脚本：Mesh 拓扑与运算
// 使用 Feii.Core.Geometry.Mesh 相关类型进行调试验证
// 创建日期: 2026-07-10

using Feii.Core.Geometry;
using Feii.Core.Geometry.Meshes;

namespace Feii.Sandbox.Scripts;

/// <summary>
/// 调试脚本：Mesh 拓扑结构与基本运算
/// 验证 Feii.Core.Geometry.Meshes 类型的功能
/// </summary>
public static class Debug_MeshTopology
{
    /// <summary>
    /// 运行调试脚本
    /// </summary>
    public static void Run()
    {
        PrintHeader("Mesh 拓扑与运算调试");

        // ════════════════════════════════════════════════════════════════
        //  1. 创建基础三角网格
        // ════════════════════════════════════════════════════════════════

        Step(1, "创建三角锥（四面体）网格");

        var vertices = new Point3d[]
        {
            new(0, 0, 0),      // V0: 底面左下
            new(1, 0, 0),      // V1: 底面右下
            new(0.5, 0, 1),    // V2: 底面后中
            new(0.5, 1, 0.5),  // V3: 顶点
        };

        // 创建Mesh对象
        var mesh = new Mesh();
        mesh.Vertices.AddRange(vertices);

        // 添加三角形面
        mesh.Faces.AddFace(0, 1, 2);  // 底面
        mesh.Faces.AddFace(0, 1, 3);  // 前面
        mesh.Faces.AddFace(1, 2, 3);  // 右面
        mesh.Faces.AddFace(2, 0, 3);  // 左面

        Console.WriteLine($"  顶点数 = {mesh.Vertices.Count}");
        Console.WriteLine($"  面数   = {mesh.Faces.Count}");
        Console.WriteLine($"  边数   = {mesh.TopologyEdges.Count}");

        // ASCII 可视化
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(@"
  ASCII 四面体:
           V3(顶点)
           /|\
          / | \
         /  |  \
        V0--+--V1 (底面)
         \  |  /
          \ | /
           V2
");
        Console.ResetColor();

        // ════════════════════════════════════════════════════════════════
        //  2. 网格拓扑遍历
        // ════════════════════════════════════════════════════════════════

        Step(2, "遍历顶点");
        for (int vi = 0; vi < mesh.Vertices.Count; vi++)
        {
            var pt = mesh.Vertices[vi];
            Console.WriteLine($"  V{vi}: ({pt.X:F4}, {pt.Y:F4}, {pt.Z:F4})");
        }

        Step(3, "遍历面");
        for (int fi = 0; fi < mesh.Faces.Count; fi++)
        {
            var face = mesh.Faces[fi];
            Console.WriteLine($"  F{fi}: V{face[0]} - V{face[1]} - V{face[2]}");
        }

        Step(4, "欧拉公式验证");
        int V = mesh.Vertices.Count;
        int E = mesh.TopologyEdges.Count;
        int F = mesh.Faces.Count;
        int euler = V - E + F;

        Console.WriteLine($"  V - E + F = {V} - {E} + {F} = {euler}");
        Console.ForegroundColor = euler == 2 ? ConsoleColor.Green : ConsoleColor.Red;
        Console.WriteLine($"  封闭多面体欧拉数 = 2 -> {(euler == 2 ? "验证通过 ✓" : "验证失败 ✗")}");
        Console.ResetColor();

        // ════════════════════════════════════════════════════════════════
        //  3. 网格几何属性
        // ════════════════════════════════════════════════════════════════

        Step(5, "计算面法线");
        for (int fi = 0; fi < mesh.Faces.Count; fi++)
        {
            var face = mesh.Faces[fi];
            var p0 = mesh.Vertices[face[0]];
            var p1 = mesh.Vertices[face[1]];
            var p2 = mesh.Vertices[face[2]];

            // 手动计算法线：叉积
            var edge1 = p1 - p0;
            var edge2 = p2 - p0;
            var normal = Vector3d.CrossProduct(edge1, edge2).Normalized;

            // 计算面积
            double area = Vector3d.CrossProduct(edge1, edge2).Length / 2;

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"  F{fi}: ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"法线=({normal.X:F4}, {normal.Y:F4}, {normal.Z:F4})");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($" 面积={area:F6}");
            Console.ResetColor();
        }

        Step(6, "计算包围盒");
        var bbox = mesh.GetBoundingBox(false);
        Console.WriteLine($"  Min: ({bbox.Min.X:F4}, {bbox.Min.Y:F4}, {bbox.Min.Z:F4})");
        Console.WriteLine($"  Max: ({bbox.Max.X:F4}, {bbox.Max.Y:F4}, {bbox.Max.Z:F4})");
        Console.WriteLine($"  尺寸: ({bbox.Diagonal.X:F4}, {bbox.Diagonal.Y:F4}, {bbox.Diagonal.Z:F4})");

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
        Console.WriteLine("  Mesh调试脚本执行完毕");
        Console.WriteLine($"{'═',-60}\n");
        Console.ResetColor();
    }

    private static void Step(int n, string desc)
    {
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"\n  [步骤 {n}] {desc}");
        Console.ResetColor();
    }
}