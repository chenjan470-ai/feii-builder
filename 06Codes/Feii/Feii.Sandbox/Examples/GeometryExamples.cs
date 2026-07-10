// Feii.Sandbox — 几何基础示例
// 展示 Point3D / Vector3D / Line / Plane / BoundingBox / Transform 的基本运算
// 创建日期: 2026-07-10

using System.Numerics;

namespace Feii.Sandbox.Examples;

/// <summary>
/// 几何基础示例集
/// 使用 System.Numerics 中的内置类型进行几何运算演示
/// </summary>
public static class GeometryExamples
{
    // ════════════════════════════════════════════════════════════════
    //  1. Point3D — 三维点运算
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 三维点运算示例：加减、距离、插值
    /// </summary>
    public static void RunPoint3D()
    {
        Step(1, "创建三个三维点");
        // 在本示例中，我们直接使用 Vector3 作为点的表示
        var p1 = new Vector3(1.0f, 2.0f, 3.0f);
        var p2 = new Vector3(4.0f, 6.0f, 8.0f);
        var p3 = new Vector3(-2.0f, 0.0f, 5.0f);

        PrintPoint("P1", p1, ConsoleColor.Cyan);
        PrintPoint("P2", p2, ConsoleColor.Green);
        PrintPoint("P3", p3, ConsoleColor.Magenta);

        // ASCII 可视化 — XY 平面上的投影
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\n  ASCII 投影 (XY 平面):");
        Console.WriteLine("  Y");
        Console.WriteLine("  8 |");
        Console.WriteLine("  7 |");
        Console.WriteLine("  6 |           P2(4,6,8)");
        Console.WriteLine("  5 |  P3(-2,0,5)");
        Console.WriteLine("  4 |");
        Console.WriteLine("  3 |  P1(1,2,3)");
        Console.WriteLine("  2 |");
        Console.WriteLine("  1 |");
        Console.WriteLine("  0 +---+---+---+---+---+---+--> X");
        Console.WriteLine("   -2 -1  0  1  2  3  4\n");
        Console.ResetColor();

        Step(2, "点加法（P1 + 偏移向量）");
        var offset = new Vector3(2.0f, 1.0f, -1.0f);
        var p4 = p1 + offset;
        PrintPoint("P1 + (2,1,-1) =", p4, ConsoleColor.Yellow);

        Step(3, "点减法（P2 - P1 = 从 P1 到 P2 的向量）");
        var diff = p2 - p1;
        PrintVector("P2 - P1 =", diff, ConsoleColor.Yellow);

        Step(4, "两点间距离");
        float d12 = Vector3.Distance(p1, p2);
        float d13 = Vector3.Distance(p1, p3);
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  |P1, P2| = {d12:F6}");
        Console.WriteLine($"  |P1, P3| = {d13:F6}");
        Console.ResetColor();

        Step(5, "线性插值 (Lerp)");
        for (int i = 0; i <= 10; i++)
        {
            float t = i / 10.0f;
            var lerp = Vector3.Lerp(p1, p2, t);
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.Write($"  t={t:F1} -> ({lerp.X:F2}, {lerp.Y:F2}, {lerp.Z:F2})");
            // 用进度条可视化
            int bar = (int)(t * 30);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write(" |" + new string('█', bar) + new string('░', 30 - bar) + "|\n");
        }
        Console.ResetColor();
    }

    // ════════════════════════════════════════════════════════════════
    //  2. Vector3D — 三维向量运算
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 三维向量运算示例：点积、叉积、归一化、长度
    /// </summary>
    public static void RunVector3D()
    {
        Step(1, "创建两个向量");
        var a = new Vector3(3.0f, 0.0f, 0.0f); // X 轴方向
        var b = new Vector3(0.0f, 4.0f, 0.0f); // Y 轴方向
        var c = new Vector3(1.0f, 1.0f, 0.0f); // 45 度方向

        PrintVector("A", a, ConsoleColor.Red);
        PrintVector("B", b, ConsoleColor.Green);
        PrintVector("C", c, ConsoleColor.Yellow);

        // ASCII 向量可视化
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\n  ASCII 向量图 (XY 平面):");
        Console.WriteLine("  Y");
        Console.WriteLine("  4 |       B(0,4,0)");
        Console.WriteLine("    |      /");
        Console.WriteLine("  3 |     /");
        Console.WriteLine("    |    / C(1,1,0)");
        Console.WriteLine("  2 |   /  /");
        Console.WriteLine("    |  /  /");
        Console.WriteLine("  1 | /  /");
        Console.WriteLine("    |/  /");
        Console.WriteLine("  0 +--O-----+---> X");
        Console.WriteLine("    0  1  2  3  4\n");
        Console.ResetColor();

        Step(2, "向量长度（模）");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  |A| = {a.Length():F6}");
        Console.WriteLine($"  |B| = {b.Length():F6}");
        Console.WriteLine($"  |C| = {c.Length():F6}");
        Console.ResetColor();

        Step(3, "点积 (Dot Product)");
        float dotAB = Vector3.Dot(a, b);
        float dotAC = Vector3.Dot(a, c);
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  A . B = {dotAB:F6}  (正交 -> 0)");
        Console.WriteLine($"  A . C = {dotAC:F6}");
        // 计算夹角
        float cosAngle = dotAC / (a.Length() * c.Length());
        float angleDeg = MathF.Acos(cosAngle) * 180.0f / MathF.PI;
        Console.WriteLine($"  A 与 C 的夹角 = {angleDeg:F2} 度");
        Console.ResetColor();

        Step(4, "叉积 (Cross Product)");
        var crossAB = Vector3.Cross(a, b);
        var crossBA = Vector3.Cross(b, a);
        PrintVector("A x B =", crossAB, ConsoleColor.Cyan);
        PrintVector("B x A =", crossBA, ConsoleColor.Magenta);
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("  (注意方向相反)");
        Console.ResetColor();

        Step(5, "归一化 (Normalize)");
        var nA = Vector3.Normalize(a);
        var nC = Vector3.Normalize(c);
        PrintVector("normalize(A) =", nA, ConsoleColor.Cyan);
        PrintVector("normalize(C) =", nC, ConsoleColor.Cyan);
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  |normalize(A)| = {nA.Length():F6}");
        Console.WriteLine($"  |normalize(C)| = {nC.Length():F6}");
        Console.ResetColor();

        Step(6, "向量反射");
        // 定义法线 N 和入射向量 I
        var n = Vector3.Normalize(new Vector3(0, 1, 0)); // Y 轴方向法线
        var incident = Vector3.Normalize(new Vector3(1, -1, 0)); // 45 度入射
        var reflected = Vector3.Reflect(incident, n);
        PrintVector("入射 I =", incident, ConsoleColor.Yellow);
        PrintVector("法线 N =", n, ConsoleColor.White);
        PrintVector("反射 R =", reflected, ConsoleColor.Cyan);

        // ASCII 反射可视化
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\n  ASCII 反射示意图:");
        Console.WriteLine("       N(法线)");
        Console.WriteLine("        |");
        Console.WriteLine("   I ↘  |  / ↗ R");
        Console.WriteLine("        | /");
        Console.WriteLine("  ------+------ 表面");
        Console.WriteLine("        |/");
        Console.ResetColor();
    }

    // ════════════════════════════════════════════════════════════════
    //  3. Line — 直线与最近点
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 直线示例：最近点、距离计算
    /// </summary>
    public static void RunLine()
    {
        Step(1, "定义直线（起点 + 方向）");
        var origin = new Vector3(0, 0, 0);
        var direction = Vector3.Normalize(new Vector3(1, 1, 0));
        PrintPoint("直线起点 O =", origin, ConsoleColor.Cyan);
        PrintVector("直线方向 D =", direction, ConsoleColor.Green);

        Step(2, "计算点到直线的最近点");
        var testPoint = new Vector3(2, 0, 3);
        PrintPoint("测试点 P =", testPoint, ConsoleColor.Yellow);

        // 最近点公式: t = dot(P-O, D) / dot(D, D) = dot(P, D)（D 已归一化）
        float t = Vector3.Dot(testPoint - origin, direction);
        var closest = origin + t * direction;
        PrintPoint("最近点 C =", closest, ConsoleColor.Magenta);
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  参数 t = {t:F6}");
        Console.ResetColor();

        Step(3, "计算点与直线的距离");
        float dist = Vector3.Distance(testPoint, closest);
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  点 P 到直线的距离 = {dist:F6}");
        Console.ResetColor();

        // ASCII 可视化
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\n  ASCII 距离示意图 (XZ 投影):");
        Console.WriteLine("  Z");
        Console.WriteLine("  3 |  P(2,0,3)");
        Console.WriteLine("    |  |\\");
        Console.WriteLine("  2 |  | \\");
        Console.WriteLine("    |  |  \\");
        Console.WriteLine("  1 |  |   \\");
        Console.WriteLine("    |  | C(1,0,1)");
        Console.WriteLine("  0 O--+----+---> X");
        Console.WriteLine("    0  1   2\n");
        Console.ResetColor();
    }

    // ════════════════════════════════════════════════════════════════
    //  4. Plane — 平面与点到平面距离
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 平面示例：点到平面距离
    /// </summary>
    public static void RunPlane()
    {
        Step(1, "定义平面（原点 + 法线）");
        var planeOrigin = new Vector3(0, 0, 0);
        var planeNormal = Vector3.Normalize(new Vector3(0, 1, 0)); // 水平面（XZ 平面）
        PrintPoint("平面原点 O =", planeOrigin, ConsoleColor.Cyan);
        PrintVector("平面法线 N =", planeNormal, ConsoleColor.Green);

        // 平面方程: N . (P - O) = 0 => y = 0

        Step(2, "测试不同点到平面的距离");
        var points = new (string name, Vector3 pt)[]
        {
            ("A", new Vector3(3, 5, 2)),   // 平面上方
            ("B", new Vector3(-1, -3, 4)), // 平面下方
            ("C", new Vector3(2, 0, -1)),  // 平面上
            ("D", new Vector3(0, 10, 0)),  // 正上方
        };

        foreach (var (name, pt) in points)
        {
            // 点到平面距离 = N . (P - O) = N . P（O 为原点）
            float signedDist = Vector3.Dot(planeNormal, pt - planeOrigin);
            PrintPoint(name, pt, ConsoleColor.Yellow);
            Console.ForegroundColor = signedDist >= 0 ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"    签名距离 = {signedDist:+F6}  {(signedDist >= 0 ? "(上方)" : "(下方)")}  绝对距离 = {MathF.Abs(signedDist):F6}");
            Console.ResetColor();
        }

        Step(3, "判断点在平面的哪一侧");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("  点在平面法线方向一侧: 距离 > 0");
        Console.WriteLine("  点在平面法线反方向一侧: 距离 < 0");
        Console.WriteLine("  点在平面上: 距离 = 0");
        Console.ResetColor();

        // ASCII 可视化
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\n  ASCII 平面示意图:");
        Console.WriteLine("          D(0,10,0)");
        Console.WriteLine("          |");
        Console.WriteLine("     A(3,5,2) |");
        Console.WriteLine("           |  |");
        Console.WriteLine("  ══════════╪══╪════════ 平面 (N↑)");
        Console.WriteLine("  ══════════O══╪════════ C(2,0,-1)");
        Console.WriteLine("               |");
        Console.WriteLine("          B(-1,-3,4)");
        Console.ResetColor();
    }

    // ════════════════════════════════════════════════════════════════
    //  5. BoundingBox — 包围盒
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 包围盒示例：包含、相交、包围检查
    /// </summary>
    public static void RunBoundingBox()
    {
        Step(1, "创建两个包围盒");
        // BBox 用 (Min, Max) 表示
        var boxA = (Min: new Vector3(0, 0, 0), Max: new Vector3(4, 4, 4));
        var boxB = (Min: new Vector3(3, 3, 3), Max: new Vector3(7, 7, 7));
        var boxC = (Min: new Vector3(1, 1, 1), Max: new Vector3(3, 3, 3));
        var boxD = (Min: new Vector3(10, 10, 10), Max: new Vector3(12, 12, 12));

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  BoxA: ({boxA.Min.X},{boxA.Min.Y},{boxA.Min.Z}) ~ ({boxA.Max.X},{boxA.Max.Y},{boxA.Max.Z})");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"  BoxB: ({boxB.Min.X},{boxB.Min.Y},{boxB.Min.Z}) ~ ({boxB.Max.X},{boxB.Max.Y},{boxB.Max.Z})");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"  BoxC: ({boxC.Min.X},{boxC.Min.Y},{boxC.Min.Z}) ~ ({boxC.Max.X},{boxC.Max.Y},{boxC.Max.Z})");
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine($"  BoxD: ({boxD.Min.X},{boxD.Min.Y},{boxD.Min.Z}) ~ ({boxD.Max.X},{boxD.Max.Y},{boxD.Max.Z})");
        Console.ResetColor();

        // ASCII 可视化 (XZ 投影)
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\n  ASCII 包围盒投影 (XZ 平面):");
        Console.WriteLine("  Z");
        Console.WriteLine("  12|         [D]");
        Console.WriteLine("   8|       [B]    ");
        Console.WriteLine("   4|  [A] [B]     ");
        Console.WriteLine("    |  [C][B]       ");
        Console.WriteLine("   0+--+--+--+--+--+--+--+--+---> X");
        Console.WriteLine("    0  2  4  6  8  10 12\n");
        Console.ResetColor();

        Step(2, "包含检查 (BoxA 是否包含 BoxC)");
        bool aContainsC = Contains(boxA, boxC);
        bool aContainsB = Contains(boxA, boxB);
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  BoxA 包含 BoxC? {ResultStr(aContainsC)}");
        Console.WriteLine($"  BoxA 包含 BoxB? {ResultStr(aContainsB)}");
        Console.ResetColor();

        Step(3, "相交检查");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  BoxA 与 BoxB 相交? {ResultStr(Intersects(boxA, boxB))}");
        Console.WriteLine($"  BoxA 与 BoxD 相交? {ResultStr(Intersects(boxA, boxD))}");
        Console.WriteLine($"  BoxB 与 BoxC 相交? {ResultStr(Intersects(boxB, boxC))}");
        Console.ResetColor();

        Step(4, "包围盒尺寸和中心");
        PrintBoxInfo("BoxA", boxA, ConsoleColor.Cyan);
        PrintBoxInfo("BoxB", boxB, ConsoleColor.Green);
    }

    // ════════════════════════════════════════════════════════════════
    //  6. Transform — 变换
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 变换示例：平移、旋转、缩放、组合变换
    /// </summary>
    public static void RunTransform()
    {
        Step(1, "创建测试点");
        var point = new Vector3(1, 0, 0);
        PrintPoint("原始点 P =", point, ConsoleColor.White);

        Step(2, "平移变换");
        var translation = Matrix4x4.CreateTranslation(2, 3, 0);
        var translated = Vector3.Transform(point, translation);
        PrintPoint("平移 (2,3,0) 后 =", translated, ConsoleColor.Cyan);

        Step(3, "旋转变换 — 绕 Z 轴旋转 90 度");
        var rotation = Matrix4x4.CreateRotationZ(MathF.PI / 2);
        var rotated = Vector3.Transform(point, rotation);
        PrintPoint("旋转 90° Z 后 =", rotated, ConsoleColor.Green);
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("  (1,0,0) -> (0,1,0) — 符合右手定则");
        Console.ResetColor();

        Step(4, "缩放变换");
        var scale = Matrix4x4.CreateScale(2, 0.5f, 3);
        var scaled = Vector3.Transform(point, scale);
        PrintPoint("缩放 (2,0.5,3) 后 =", scaled, ConsoleColor.Yellow);

        Step(5, "组合变换 — 先缩放，再旋转，再平移");
        var combined = scale * rotation * translation;
        var result = Vector3.Transform(point, combined);
        PrintPoint("组合变换结果 =", result, ConsoleColor.Magenta);

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\n  ASCII 变换轨迹:");
        Console.WriteLine("  Y");
        Console.WriteLine("  3 |            *(2,3,0)  平移后");
        Console.WriteLine("  2 |           /");
        Console.WriteLine("  1 | (0,1,0)  /  旋转后");
        Console.WriteLine("    |  *     /");
        Console.WriteLine("  0 O--*----+---> X");
        Console.WriteLine("    0  1    2     原始点(1,0,0)");
        Console.ResetColor();

        Step(6, "变换矩阵详情");
        PrintMatrix("平移矩阵", translation);
        PrintMatrix("旋转矩阵 (90° Z)", rotation);
        PrintMatrix("缩放矩阵 (2,0.5,3)", scale);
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
        Console.WriteLine($"  {label,-16} ({p.X:F6}, {p.Y:F6}, {p.Z:F6})");
        Console.ResetColor();
    }

    /// <summary>打印三维向量</summary>
    private static void PrintVector(string label, Vector3 v, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine($"  {label,-16} ({v.X:F6}, {v.Y:F6}, {v.Z:F6})");
        Console.ResetColor();
    }

    /// <summary>打印 4x4 矩阵</summary>
    private static void PrintMatrix(string label, Matrix4x4 m)
    {
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine($"\n  {label}:");
        Console.WriteLine($"    | {m.M11,9:F4} {m.M12,9:F4} {m.M13,9:F4} {m.M14,9:F4} |");
        Console.WriteLine($"    | {m.M21,9:F4} {m.M22,9:F4} {m.M23,9:F4} {m.M24,9:F4} |");
        Console.WriteLine($"    | {m.M31,9:F4} {m.M32,9:F4} {m.M33,9:F4} {m.M34,9:F4} |");
        Console.WriteLine($"    | {m.M41,9:F4} {m.M42,9:F4} {m.M43,9:F4} {m.M44,9:F4} |");
        Console.ResetColor();
    }

    /// <summary>包围盒包含检查</summary>
    private static bool Contains((Vector3 Min, Vector3 Max) outer, (Vector3 Min, Vector3 Max) inner)
    {
        return outer.Min.X <= inner.Min.X && outer.Min.Y <= inner.Min.Y && outer.Min.Z <= inner.Min.Z
            && outer.Max.X >= inner.Max.X && outer.Max.Y >= inner.Max.Y && outer.Max.Z >= inner.Max.Z;
    }

    /// <summary>包围盒相交检查（AABB）</summary>
    private static bool Intersects((Vector3 Min, Vector3 Max) a, (Vector3 Min, Vector3 Max) b)
    {
        return a.Min.X <= b.Max.X && a.Max.X >= b.Min.X
            && a.Min.Y <= b.Max.Y && a.Max.Y >= b.Min.Y
            && a.Min.Z <= b.Max.Z && a.Max.Z >= b.Min.Z;
    }

    /// <summary>打印包围盒信息</summary>
    private static void PrintBoxInfo(string name, (Vector3 Min, Vector3 Max) box, ConsoleColor color)
    {
        var size = box.Max - box.Min;
        var center = (box.Min + box.Max) / 2;
        Console.ForegroundColor = color;
        Console.WriteLine($"  {name}: 尺寸=({size.X:F2},{size.Y:F2},{size.Z:F2})  中心=({center.X:F2},{center.Y:F2},{center.Z:F2})");
        Console.ResetColor();
    }

    /// <summary>格式化布尔结果</summary>
    private static string ResultStr(bool b) => b ? "是 ✓" : "否 ✗";
}
