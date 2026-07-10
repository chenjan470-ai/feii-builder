// Feii.Sandbox — 网格示例
// 展示三角形网格和半边数据结构的基本概念
// 创建日期: 2026-07-10

using System.Numerics;

namespace Feii.Sandbox.Examples;

/// <summary>
/// 网格示例集
/// 展示三角形网格的创建、遍历、拓扑结构
/// </summary>
public static class MeshExamples
{
    // ════════════════════════════════════════════════════════════════
    //  7. TriangleMesh — 三角形网格
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 三角形网格示例：顶点列表、边列表、三角形列表、面法线和表面积
    /// </summary>
    public static void RunTriangleMesh()
    {
        Step(1, "定义一个三角锥（四面体）的顶点");
        var vertices = new Vector3[]
        {
            new(0, 0, 0),      // V0: 底面左下
            new(1, 0, 0),      // V1: 底面右下
            new(0.5f, 0, 1),   // V2: 底面后中
            new(0.5f, 1, 0.5f), // V3: 顶点
        };

        for (int i = 0; i < vertices.Length; i++)
        {
            PrintVertex($"V{i}", vertices[i], i switch
            {
                0 => ConsoleColor.Cyan,
                1 => ConsoleColor.Green,
                2 => ConsoleColor.Yellow,
                _ => ConsoleColor.Magenta
            });
        }

        // ASCII 可视化 — 三维投影
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(@"
  ASCII 四面体示意图:
           V3(0.5,1,0.5)
           /|\
          / | \
         /  |  \
        /   |   \
       /    |    \
      V0----+----V1
       \    |    /
        \   |   /
         \  |  /
          \ | /
           V2
");
        Console.ResetColor();

        Step(2, "定义三角形（面）");
        var triangles = new (int A, int B, int C)[]
        {
            (0, 1, 2), // 底面
            (0, 1, 3), // 前面
            (1, 2, 3), // 右面
            (2, 0, 3), // 左面
        };

        for (int i = 0; i < triangles.Length; i++)
        {
            var t = triangles[i];
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine($"  面 F{i}: V{t.A} - V{t.B} - V{t.C}");
        }
        Console.ResetColor();

        Step(3, "提取边列表（去重）");
        var edges = ExtractEdges(triangles);
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  共 {edges.Count} 条唯一边:");
        for (int i = 0; i < edges.Count; i++)
        {
            Console.WriteLine($"    E{i}: V{edges[i].A} -- V{edges[i].B}");
        }
        Console.ResetColor();

        // 验证欧拉公式: V - E + F = 2（封闭多面体）
        int eulerCharacteristic = vertices.Length - edges.Count + triangles.Length;
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"\n  欧拉公式验证: V({vertices.Length}) - E({edges.Count}) + F({triangles.Length}) = {eulerCharacteristic}");
        Console.WriteLine($"  封闭多面体欧拉数应为 2 -> {(eulerCharacteristic == 2 ? "正确 ✓" : "错误 ✗")}");
        Console.ResetColor();

        Step(4, "计算每个面的法线和面积");
        float totalArea = 0;
        for (int i = 0; i < triangles.Length; i++)
        {
            var t = triangles[i];
            var vA = vertices[t.A];
            var vB = vertices[t.B];
            var vC = vertices[t.C];

            // 两条边
            var edge1 = vB - vA;
            var edge2 = vC - vA;

            // 法线 = edge1 x edge2
            var normal = Vector3.Normalize(Vector3.Cross(edge1, edge2));

            // 面积 = 0.5 * |edge1 x edge2|
            float area = Vector3.Cross(edge1, edge2).Length() / 2;
            totalArea += area;

            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"  F{i}: 法线=({normal.X:F4}, {normal.Y:F4}, {normal.Z:F4})");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  面积={area:F6}");
        }

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"\n  总表面积 = {totalArea:F6}");
        Console.ResetColor();

        Step(5, "体积计算（四面体体积公式）");
        // V = |det([v1-v0, v2-v0, v3-v0])| / 6
        var a = vertices[1] - vertices[0];
        var b = vertices[2] - vertices[0];
        var c = vertices[3] - vertices[0];
        float volume = MathF.Abs(
            a.X * (b.Y * c.Z - b.Z * c.Y) -
            a.Y * (b.X * c.Z - b.Z * c.X) +
            a.Z * (b.X * c.Y - b.Y * c.X)) / 6;
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  四面体体积 = {volume:F6}");
        Console.ResetColor();
    }

    // ════════════════════════════════════════════════════════════════
    //  8. MeshTopology — 半边数据结构
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 半边数据结构示例：邻接关系遍历
    /// </summary>
    public static void RunMeshTopology()
    {
        Step(1, "创建简单网格（两个相邻三角形）");
        var vertices = new Vector3[]
        {
            new(0, 0, 0),   // V0
            new(2, 0, 0),   // V1
            new(1, 2, 0),   // V2
            new(3, 2, 0),   // V3
        };

        var triangles = new (int A, int B, int C)[]
        {
            (0, 1, 2), // 三角形 T0
            (1, 3, 2), // 三角形 T1
        };

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(@"
  ASCII 网格拓扑:
        V2--------V3
       / \  T1    /|
      /   \      / |
     / T0  \   /  |
    /_______\ /   |
   V0-------V1    |
                (共享边 V1-V2)
");
        Console.ResetColor();

        Step(2, "构建半边数据结构");
        // 半边结构: 每条半边记录: 起点, 终点, 所属面, 对偶半边, 下一条半边
        var halfEdges = new List<HalfEdge>();

        // 为每个三角形创建 3 条半边
        int heIndex = 0;
        foreach (var tri in triangles)
        {
            int face = heIndex / 3;
            int he0 = heIndex++;
            int he1 = heIndex++;
            int he2 = heIndex++;

            halfEdges.Add(new HalfEdge(tri.A, tri.B, face)); // V0->V1, T0
            halfEdges.Add(new HalfEdge(tri.B, tri.C, face)); // V1->V2, T0
            halfEdges.Add(new HalfEdge(tri.C, tri.A, face)); // V2->V0, T0
        }

        // 设置半边循环（下一个指针）
        for (int f = 0; f < 2; f++)
        {
            int baseIdx = f * 3;
            halfEdges[baseIdx].Next = baseIdx + 1;
            halfEdges[baseIdx + 1].Next = baseIdx + 2;
            halfEdges[baseIdx + 2].Next = baseIdx;
        }

        // 设置对偶半边（T0 的 HE1: V1->V2 与 T1 的 HE2: V2->V1 互为对偶）
        halfEdges[1].Twin = 5; // T0: V1->V2
        halfEdges[5].Twin = 1; // T1: V2->V1

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  共创建 {halfEdges.Count} 条半边:\n");
        Console.ResetColor();

        // 打印半边详情
        PrintHalfEdgeTable(halfEdges);

        Step(3, "遍历半边对偶关系");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  共享边（内部边）:");
        for (int i = 0; i < halfEdges.Count; i++)
        {
            if (halfEdges[i].Twin >= 0)
            {
                var he = halfEdges[i];
                var twin = halfEdges[he.Twin];
                Console.Write($"    HE{i}: V{he.From}->V{he.To} (面T{he.Face})");
                Console.ForegroundColor = ConsoleColor.Magenta;
                Console.WriteLine($" <-> HE{he.Twin}: V{twin.From}->V{twin.To} (面T{twin.Face})");
                Console.ForegroundColor = ConsoleColor.Cyan;
            }
        }
        Console.ResetColor();

        Step(4, "遍历顶点的邻接面");
        for (int v = 0; v < vertices.Length; v++)
        {
            var adjacentFaces = halfEdges
                .Where(he => he.From == v)
                .Select(he => he.Face)
                .Distinct()
                .Order()
                .ToArray();

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write($"  V{v} 的邻接面: ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine(string.Join(", ", adjacentFaces.Select(f => $"T{f}")));
            Console.ResetColor();
        }

        Step(5, "计算边界边");
        var boundaryEdges = halfEdges
            .Where(he => he.Twin < 0)
            .ToArray();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"  边界边 (无对偶的半边): {boundaryEdges.Length} 条");
        foreach (var he in boundaryEdges)
        {
            Console.WriteLine($"    V{he.From} -> V{he.To} (面T{he.Face})");
        }
        Console.ResetColor();

        // ASCII 边界可视化
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(@"
  边界示意 (★ = 边界):
       V2----★--V3
      / \       |
     /   \      |
    /     \     |
   /  T0   \ T1 |
  /         \  |
 V0----★----V1  |
    (边界边)     ★ (边界边)
");
        Console.ResetColor();
    }

    // ════════════════════════════════════════════════════════════════
    //  辅助类型和方法
    // ════════════════════════════════════════════════════════════════

    /// <summary>半边数据结构节点</summary>
    private sealed record HalfEdge
    {
        public int From { get; }
        public int To { get; }
        public int Face { get; }
        public int Twin { get; set; } = -1;
        public int Next { get; set; } = -1;

        public HalfEdge(int from, int to, int face)
        {
            From = from;
            To = to;
            Face = face;
        }
    }

    /// <summary>打印步骤标题</summary>
    private static void Step(int n, string desc)
    {
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"\n  [步骤 {n}] {desc}");
        Console.ResetColor();
    }

    /// <summary>打印顶点</summary>
    private static void PrintVertex(string name, Vector3 v, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine($"  {name}: ({v.X:F2}, {v.Y:F2}, {v.Z:F2})");
        Console.ResetColor();
    }

    /// <summary>从三角形列表提取唯一边</summary>
    private static List<(int A, int B)> ExtractEdges((int A, int B, int C)[] triangles)
    {
        var edgeSet = new HashSet<(int, int)>();
        foreach (var t in triangles)
        {
            // 每条边用有序对存储（确保去重）
            var edges = new[] { (Min(t.A, t.B), Max(t.A, t.B)), (Min(t.B, t.C), Max(t.B, t.C)), (Min(t.C, t.A), Max(t.C, t.A)) };
            foreach (var e in edges)
            {
                edgeSet.Add(e);
            }
        }
        return edgeSet.OrderBy(e => e).ToList();
    }

    private static int Min(int a, int b) => a < b ? a : b;
    private static int Max(int a, int b) => a > b ? a : b;

    /// <summary>打印半边表格</summary>
    private static void PrintHalfEdgeTable(List<HalfEdge> edges)
    {
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  {"索引",-4} {"起点",-4} {"终点",-4} {"面",-4} {"对偶",-4} {"下一个",-4}");
        Console.WriteLine($"  {new string('-', 26)}");
        for (int i = 0; i < edges.Count; i++)
        {
            var he = edges[i];
            Console.ForegroundColor = i switch
            {
                1 or 5 => ConsoleColor.Magenta, // 对偶边高亮
                _ => ConsoleColor.DarkGray
            };
            Console.WriteLine($"  HE{i,-2} V{he.From,-3} V{he.To,-3} T{he.Face,-3} {(he.Twin < 0 ? "-" : $"HE{he.Twin}"),-4} {(he.Next < 0 ? "-" : $"HE{he.Next}"),-4}");
        }
        Console.ResetColor();
    }
}
