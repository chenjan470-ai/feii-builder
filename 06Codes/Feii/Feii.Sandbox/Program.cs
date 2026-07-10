// Feii.Sandbox 可视化测试工作台
// Feii 三维软件开发的交互式控制台测试环境
// 创建日期: 2026-07-10

using Feii.Sandbox.Examples;
using Feii.Sandbox.Scripts;
using Feii.Shared.Config;
using Feii.Shared.Logging;

namespace Feii.Sandbox;

/// <summary>
/// Feii.Sandbox 主入口
/// 提供菜单式导航，展示所有可运行的几何/网格/变换/架构/精度示例
/// </summary>
public static class Program
{
    // 定义所有可运行的示例条目
    private static readonly (string 名称, Action 动作)[] 所有示例 =
    [
        // ── 几何基础 ──
        ("1.  Point3D  — 三维点运算（加减、距离、插值）", GeometryExamples.RunPoint3D),
        ("2.  Vector3D — 三维向量运算（点积、叉积、归一化）", GeometryExamples.RunVector3D),
        ("3.  Line     — 直线与最近点 / 距离计算", GeometryExamples.RunLine),
        ("4.  Plane    — 平面与点到平面距离", GeometryExamples.RunPlane),
        ("5.  BoundingBox — 包围盒（包含 / 相交 / 包围）", GeometryExamples.RunBoundingBox),
        ("6.  Transform   — 平移 / 旋转 / 缩放 / 组合变换", GeometryExamples.RunTransform),

        // ── 网格 ──
        ("7.  TriangleMesh   — 三角形网格（顶点 / 边 / 面 / 法线 / 面积）", MeshExamples.RunTriangleMesh),
        ("8.  MeshTopology   — 半边数据结构与邻接遍历", MeshExamples.RunMeshTopology),

        // ── 变换 ──
        ("9.  Matrix4x4      — 4x4 矩阵乘法 / 行列式 / 逆矩阵", TransformExamples.RunMatrix4x4),
        ("10. QuaternionRotation — 四元数旋转与欧拉角", TransformExamples.RunQuaternionRotation),
        ("11. CoordinateSystem   — 右手坐标系与坐标变换", TransformExamples.RunCoordinateSystem),

        // ── 架构验证 ──
        ("12. ModuleDependencyCheck   — 模块依赖关系树与方向验证", ArchitectureExamples.RunModuleDependencyCheck),
        ("13. NamespaceConventionCheck — 命名空间规范检查", ArchitectureExamples.RunNamespaceConventionCheck),
        ("14. LayerComplianceReport   — 7 层 19 模块合规性报告", ArchitectureExamples.RunLayerComplianceReport),

        // ── 精度系统 ──
        ("15. PrecisionLevels      — 精度等级与误差累积对比", PrecisionExamples.RunPrecisionLevels),
        ("16. ToleranceComparison  — 容差比较与几何体近似判断", PrecisionExamples.RunToleranceComparison),

        // ── 调试脚本（使用Feii.Core.Geometry类型）──
        ("D1. Debug_Point3dVector3d — Point3d/Vector3d基础运算调试", Debug_Point3dVector3d.Run),
        ("D2. Debug_MeshTopology     — Mesh拓扑结构与运算调试", Debug_MeshTopology.Run),

        // ── 批量运行 ──
        ("A.  运行全部示例", RunAll),
    ];

    /// <summary>
    /// 程序主入口
    /// </summary>
    public static void Main(string[] args)
    {
        // ★ [2026-07-10新增] 初始化配置系统和调试日志
        // 设置调试日志输出目录为用户指定的路径
        var debugLogDirectory = @"d:\000Feii-00\07工作记录\01调试日志";
        var configManager = ConfigInitializer.Initialize(debugLogDirectory);

        // 输出调试日志配置信息
        var actualDebugLogPath = Path.Combine(debugLogDirectory, "02调试日志.md");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"调试日志输出路径: {actualDebugLogPath}");
        Console.ResetColor();

        PrintBanner();

        while (true)
        {
            PrintMenu();
            Console.Write("请输入选项（数字/A/Q）: ");
            var input = Console.ReadLine()?.Trim().ToUpper();

            if (input is "Q" or "EXIT" or "QUIT")
            {
                PrintGoodbye();
                break;
            }

            if (input is "A")
            {
                RunAll();
                continue;
            }

            // 尝试解析为数字索引
            if (int.TryParse(input, out var index) && index >= 1 && index <= 所有示例.Length - 1)
            {
                RunExample(index - 1);
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("无效输入，请重新选择。");
                Console.ResetColor();
            }
        }
    }

    // ── 辅助方法 ──────────────────────────────────────────────

    /// <summary>打印欢迎横幅</summary>
    private static void PrintBanner()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(@"
 ╔══════════════════════════════════════════════════════════════╗
 ║                                                              ║
 ║   ██████╗ ██████╗ ███╗   ██╗ ██████╗ ██████╗ ███████╗      ║
 ║  ██╔════╝██╔═══██╗████╗  ██║██╔════╝ ██╔══██╗██╔════╝      ║
 ║  ██║     ██║   ██║██╔██╗ ██║██║  ███╗██████╔╝█████╗        ║
 ║  ██║     ██║   ██║██║╚██╗██║██║   ██║██╔══██╗██╔══╝        ║
 ║  ╚██████╗╚██████╔╝██║ ╚████║╚██████╔╝██║  ██║███████╗      ║
 ║   ╚═════╝ ╚═════╝ ╚═╝  ╚═══╝ ╚═════╝ ╚═╝  ╚═╝╚══════╝      ║
 ║                                                              ║
 ║   Feii 三维软件 · 可视化测试工作台 v1.0                      ║
 ║   .NET 10 | 控制台交互式示例集                               ║
 ║                                                              ║
 ╚══════════════════════════════════════════════════════════════╝
");
        Console.ResetColor();
    }

    /// <summary>打印菜单</summary>
    private static void PrintMenu()
    {
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("┌──────────────────────────────────────────────────────────┐");
        Console.WriteLine("│  可用示例列表                                            │");
        Console.WriteLine("├──────────────────────────────────────────────────────────┤");

        // 按分类分组打印
        var groups = new[] { "几何基础", "网格", "变换", "架构验证", "精度系统", "调试脚本" };
        int gi = 0;
        for (int i = 0; i < 所有示例.Length; i++)
        {
            // 根据索引切换分组标题
            if (i is 0 or 6 or 8 or 11 or 14 or 16)
            {
                Console.ForegroundColor = ConsoleColor.DarkCyan;
                Console.WriteLine($"│  ▸ {groups[gi++],-12}                                          │");
                Console.ForegroundColor = ConsoleColor.White;
            }

            var (name, _) = 所有示例[i];
            Console.WriteLine($"│  {name,-54} │");
        }

        Console.WriteLine("├──────────────────────────────────────────────────────────┤");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("│  A. 运行全部示例   Q. 退出                                 │");
        Console.ResetColor();
        Console.WriteLine("└──────────────────────────────────────────────────────────┘");
    }

    /// <summary>运行指定索引的示例</summary>
    private static void RunExample(int index)
    {
        var (name, action) = 所有示例[index];
        Console.WriteLine();
        PrintSeparator(name);

        try
        {
            action();
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[错误] 示例执行异常: {ex.Message}");
            Console.ResetColor();
        }

        PrintSeparator(null);
    }

    /// <summary>运行全部示例</summary>
    private static void RunAll()
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(">>> 开始运行全部示例 ...\n");
        Console.ResetColor();

        for (int i = 0; i < 所有示例.Length - 1; i++) // 排除最后一个"运行全部"
        {
            RunExample(i);
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(">>> 全部示例运行完毕。");
        Console.ResetColor();
    }

    /// <summary>打印分隔线</summary>
    private static void PrintSeparator(string? title)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        if (title is not null)
        {
            Console.WriteLine($"\n{'═',-60}");
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine($"  {title}");
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"{'═',-60}");
        }
        else
        {
            Console.WriteLine($"{'═',-60}\n");
        }
        Console.ResetColor();
    }

    /// <summary>打印告别语</summary>
    private static void PrintGoodbye()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n再见！Feii.Sandbox 已退出。\n");
        Console.ResetColor();
    }
}
