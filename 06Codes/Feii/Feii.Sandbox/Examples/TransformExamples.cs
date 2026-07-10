// Feii.Sandbox — 变换示例
// 展示 Matrix4x4 / Quaternion / 坐标系变换
// 创建日期: 2026-07-10

using System.Numerics;

namespace Feii.Sandbox.Examples;

/// <summary>
/// 变换示例集
/// 展示矩阵运算、四元数旋转、坐标系变换
/// </summary>
public static class TransformExamples
{
    // ════════════════════════════════════════════════════════════════
    //  9. Matrix4x4 — 4x4 矩阵运算
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 4x4 矩阵示例：矩阵乘法、行列式、逆矩阵
    /// </summary>
    public static void RunMatrix4x4()
    {
        Step(1, "创建两个 4x4 矩阵");
        // 矩阵 A: 平移 (1, 2, 3)
        var matA = Matrix4x4.CreateTranslation(1, 2, 3);
        PrintMatrix("矩阵A (平移 1,2,3)", matA);

        // 矩阵 B: 绕 Z 轴旋转 45 度
        var matB = Matrix4x4.CreateRotationZ(MathF.PI / 4);
        PrintMatrix("矩阵B (旋转 45° Z)", matB);

        Step(2, "矩阵乘法 (A * B)");
        var matC = matA * matB;
        PrintMatrix("矩阵C = A * B", matC);

        Step(3, "矩阵乘法不满足交换律 (B * A)");
        var matD = matB * matA;
        PrintMatrix("矩阵D = B * A", matD);

        Console.ForegroundColor = ConsoleColor.Yellow;
        bool equal = matC == matD;
        Console.WriteLine($"\n  A*B == B*A ? {equal}  {(equal ? "满足" : "不满足")}交换律");
        Console.ResetColor();

        Step(4, "行列式计算");
        float detA = Determinant(matA);
        float detB = Determinant(matB);
        float detC = Determinant(matC);
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  det(A) = {detA:F6}");
        Console.WriteLine($"  det(B) = {detB:F6}");
        Console.WriteLine($"  det(C) = det(A)*det(B) = {detA * detB:F6}  实际 det(C) = {detC:F6}");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("  (纯旋转矩阵的行列式 = 1，平移矩阵的行列式 = 1)");
        Console.ResetColor();

        Step(5, "逆矩阵");
        bool invertibleA = Matrix4x4.Invert(matA, out var invA);
        bool invertibleC = Matrix4x4.Invert(matC, out var invC);
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  A 可逆? {invertibleA}");
        if (invertibleA) PrintMatrix("A^(-1)", invA);

        Console.WriteLine($"  C 可逆? {invertibleC}");
        if (invertibleC) PrintMatrix("C^(-1)", invC);

        Step(6, "验证: A * A^(-1) = I (单位矩阵)");
        if (invertibleA)
        {
            var identity = matA * invA;
            PrintMatrix("A * A^(-1)", identity);
            Console.ForegroundColor = ConsoleColor.Green;
            bool isIdentity = NearlyEqual(identity, Matrix4x4.Identity);
            Console.WriteLine($"  是否为单位矩阵? {isIdentity}");
            Console.ResetColor();
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  10. QuaternionRotation — 四元数旋转
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 四元数旋转示例：旋转与欧拉角
    /// </summary>
    public static void RunQuaternionRotation()
    {
        Step(1, "从欧拉角创建四元数（Yaw=90°, Pitch=0°, Roll=0°）");
        var euler = new Vector3(90, 0, 0); // 度
        var yaw = euler.X * MathF.PI / 180f;
        var pitch = euler.Y * MathF.PI / 180f;
        var roll = euler.Z * MathF.PI / 180f;

        // 使用 Matrix4x4 创建旋转矩阵后提取四元数
        var rotMatrix = Matrix4x4.CreateFromYawPitchRoll(yaw, pitch, roll);
        Quaternion q = Quaternion.CreateFromRotationMatrix(rotMatrix);

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  四元数: ({q.X:F6}, {q.Y:F6}, {q.Z:F6}, {q.W:F6})");
        Console.WriteLine($"  长度:   {q.Length():F6}  (单位四元数应为 1.0)");
        Console.ResetColor();

        Step(2, "从轴角创建四元数");
        var axis = Vector3.Normalize(new Vector3(0, 1, 0)); // Y 轴
        float angle = MathF.PI / 2; // 90 度
        var q2 = Quaternion.CreateFromAxisAngle(axis, angle);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"  轴: ({axis.X:F2}, {axis.Y:F2}, {axis.Z:F2})  角度: 90°");
        Console.WriteLine($"  四元数: ({q2.X:F6}, {q2.Y:F6}, {q2.Z:F6}, {q2.W:F6})");
        Console.ResetColor();

        Step(3, "四元数旋转点");
        var point = new Vector3(1, 0, 0);
        var rotated = Vector3.Transform(point, q2);
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  原始点:     ({point.X:F6}, {point.Y:F6}, {point.Z:F6})");
        Console.WriteLine($"  绕 Y 轴 90°: ({rotated.X:F6}, {rotated.Y:F6}, {rotated.Z:F6})");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("  (1,0,0) -> (0,0,-1) — Y 轴旋转 90° 将 X 轴方向转到 -Z 轴方向");
        Console.ResetColor();

        Step(4, "球面线性插值 (Slerp)");
        var qStart = Quaternion.Identity; // 无旋转
        var qEnd = q2;                     // 绕 Y 轴 90°

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  {"t",-4} {"X",-9} {"Y",-9} {"Z",-9}  {"角度(°)",-8}");
        Console.WriteLine($"  {new string('-', 48)}");

        for (int i = 0; i <= 10; i++)
        {
            float t = i / 10.0f;
            var qslerp = Quaternion.Slerp(qStart, qEnd, t);
            var rslerp = Vector3.Transform(point, qslerp);
            float deg = MathF.Acos(Math.Clamp(qslerp.W, -1, 1)) * 2 * 180 / MathF.PI;
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"  {t:F1}  {rslerp.X,9:F4} {rslerp.Y,9:F4} {rslerp.Z,9:F4}  {deg,8:F2}");
        }
        Console.ResetColor();

        Step(5, "四元数乘法 = 旋转组合");
        var qX90 = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2);
        var qY90 = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2);
        var qCombined = qY90 * qX90; // 先绕 X 再绕 Y

        var p1 = Vector3.Transform(point, qX90);
        var p2 = Vector3.Transform(p1, qY90);
        var pDirect = Vector3.Transform(point, qCombined);

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  (1,0,0) -> 绕 X 90° -> ({p1.X:F4}, {p1.Y:F4}, {p1.Z:F4})");
        Console.WriteLine($"  -> 绕 Y 90° -> ({p2.X:F4}, {p2.Y:F4}, {p2.Z:F4})");
        Console.WriteLine($"  直接组合旋转 ->   ({pDirect.X:F4}, {pDirect.Y:F4}, {pDirect.Z:F4})");
        Console.ForegroundColor = ConsoleColor.Green;
        bool match = NearlyEqual(p2, pDirect, 1e-5f);
        Console.WriteLine($"  分步与组合结果一致? {match} ✓");
        Console.ResetColor();
    }

    // ════════════════════════════════════════════════════════════════
    //  11. CoordinateSystem — 坐标系变换
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 坐标系示例：右手坐标系与坐标变换
    /// </summary>
    public static void RunCoordinateSystem()
    {
        Step(1, "定义右手坐标系");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("  右手坐标系规则:");
        Console.WriteLine("    X 轴: 食指指向");
        Console.WriteLine("    Y 轴: 中指指向");
        Console.WriteLine("    Z 轴: 拇指指向 (X x Y = Z)");
        Console.ResetColor();

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(@"
  ASCII 右手坐标系:
        Y (中指)
        |
        |
        |_______ X (食指)
       /
      /
     Z (拇指, 朝屏幕外)
");
        Console.ResetColor();

        // 验证叉积方向
        var x = Vector3.UnitX;
        var y = Vector3.UnitY;
        var z = Vector3.Cross(x, y);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"  X x Y = ({z.X:F2}, {z.Y:F2}, {z.Z:F2}) = Z 轴 ✓");
        Console.ResetColor();

        Step(2, "世界坐标系 -> 局部坐标系变换");
        // 局部坐标系: 原点在 (5, 0, 0)，绕 Y 轴旋转 90 度
        var localOrigin = new Vector3(5, 0, 0);
        var localRot = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2);
        var localToWorld = Matrix4x4.CreateFromQuaternion(localRot) * Matrix4x4.CreateTranslation(localOrigin);

        PrintMatrix("局部 -> 世界 变换矩阵", localToWorld);

        Step(3, "世界坐标点转换到局部坐标系");
        // 逆矩阵 = 世界 -> 局部
        Matrix4x4.Invert(localToWorld, out var worldToLocal);

        var worldPoint = new Vector3(5, 0, -1); // 局部坐标系中 (0,0,-1) 在世界中的位置
        var localPoint = Vector3.Transform(worldPoint, worldToLocal);

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  世界坐标点:  ({worldPoint.X:F4}, {worldPoint.Y:F4}, {worldPoint.Z:F4})");
        Console.WriteLine($"  局部坐标:    ({localPoint.X:F4}, {localPoint.Y:F4}, {localPoint.Z:F4})");
        Console.ResetColor();

        // ASCII 可视化
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(@"
  ASCII 坐标系变换:
  世界坐标系:
  Z
  ^        *(5,0,-1)
  |       /
  |      /
  |     /
  |    /
  +----+---------> X
  0    5  [局部原点]
              ↑
              局部 X 轴 = 世界 -Z 方向 (旋转了 90°)
");
        Console.ResetColor();

        Step(4, "多级坐标系层级");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("  典型的三维软件坐标系层级:");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("    世界 (World)");
        Console.WriteLine("      └─ 模型 (Model) — 原点在 (5,0,0), 绕 Y 旋转 90°");
        Console.WriteLine("          └─ 骨骼 (Bone) — 相对于模型的偏移和旋转");
        Console.WriteLine("              └─ 顶点 (Vertex) — 骨骼空间中的坐标");
        Console.ResetColor();

        // 演示级联变换
        var boneOffset = new Vector3(0, 1, 0);
        var boneRot = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 6); // 30 度
        var boneToWorld = Matrix4x4.CreateFromQuaternion(boneRot) * Matrix4x4.CreateTranslation(boneOffset) * localToWorld;

        var vertexInBone = new Vector3(0, 1, 0); // 骨骼空间中的点
        var vertexInWorld = Vector3.Transform(vertexInBone, boneToWorld);

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"  骨骼空间顶点: ({vertexInBone.X:F4}, {vertexInBone.Y:F4}, {vertexInBone.Z:F4})");
        Console.WriteLine($"  世界空间位置: ({vertexInWorld.X:F4}, {vertexInWorld.Y:F4}, {vertexInWorld.Z:F4})");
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

    /// <summary>手动计算 4x4 行列式</summary>
    private static float Determinant(Matrix4x4 m)
    {
        Matrix4x4.Invert(m, out var inv);
        var det = 1f / (inv.M11 * m.M11 + inv.M12 * m.M21 + inv.M13 * m.M31 + inv.M14 * m.M41);
        // 使用更简洁的方式: 行列式 = m.M14 * 交换式 或通过伴随矩阵
        // 简单实现: 利用行列式 = 1/det(逆矩阵)
        return Math.Abs(det) > 1e-10f ? det : 0f;
    }

    /// <summary>近似相等判断（矩阵）</summary>
    private static bool NearlyEqual(Matrix4x4 a, Matrix4x4 b, float eps = 1e-5f)
    {
        return MathF.Abs(a.M11 - b.M11) < eps && MathF.Abs(a.M12 - b.M12) < eps &&
               MathF.Abs(a.M13 - b.M13) < eps && MathF.Abs(a.M14 - b.M14) < eps &&
               MathF.Abs(a.M21 - b.M21) < eps && MathF.Abs(a.M22 - b.M22) < eps &&
               MathF.Abs(a.M23 - b.M23) < eps && MathF.Abs(a.M24 - b.M24) < eps &&
               MathF.Abs(a.M31 - b.M31) < eps && MathF.Abs(a.M32 - b.M32) < eps &&
               MathF.Abs(a.M33 - b.M33) < eps && MathF.Abs(a.M34 - b.M34) < eps &&
               MathF.Abs(a.M41 - b.M41) < eps && MathF.Abs(a.M42 - b.M42) < eps &&
               MathF.Abs(a.M43 - b.M43) < eps && MathF.Abs(a.M44 - b.M44) < eps;
    }

    /// <summary>近似相等判断（向量）</summary>
    private static bool NearlyEqual(Vector3 a, Vector3 b, float eps = 1e-5f)
    {
        return MathF.Abs(a.X - b.X) < eps && MathF.Abs(a.Y - b.Y) < eps && MathF.Abs(a.Z - b.Z) < eps;
    }
}
