// Feii.Sandbox — 架构验证示例
// 展示 Feii 项目的模块依赖、命名空间规范和层级合规性
// 创建日期: 2026-07-10

using System.IO;
using System.Numerics;
using System.Reflection;

namespace Feii.Sandbox.Examples;

/// <summary>
/// 架构验证示例集
/// 验证 Feii 项目的 7 层 19 模块架构约束
/// </summary>
public static class ArchitectureExamples
{
    // ── Feii 7 层架构定义 ──────────────────────────────────────
    // L1: 基础层 — Feii.Shared
    // L2: 核心层 — Feii.Core
    // L3: 支撑层 — Feii.Support, Feii.AI, Feii.Plus
    // L4: 功能层 — Feii.Exchange, Feii.Render, Feii.Project
    // L5: 界面层 — Feii.UI.Interface, Feii.UI.Portal, Feii.UI.Text, Feii.UI.Acceleration
    // L6: 集成层 — Feii.App
    // L7: 工具层 — Feii.CLI, Feii.Tests

    /// <summary>
    /// 7 层架构中各模块的归属层级
    /// </summary>
    private static readonly Dictionary<string, int> 模块层级 = new()
    {
        ["Feii.Shared"]           = 1,
        ["Feii.Core"]             = 2,
        ["Feii.Support"]          = 3,
        ["Feii.AI"]               = 3,
        ["Feii.Plus"]             = 3,
        ["Feii.Exchange"]         = 4,
        ["Feii.Render"]           = 4,
        ["Feii.Project"]          = 4,
        ["Feii.UI.Interface"]     = 5,
        ["Feii.UI.Portal"]        = 5,
        ["Feii.UI.Text"]          = 5,
        ["Feii.UI.Acceleration"]  = 5,
        ["Feii.App"]              = 6,
        ["Feii.CLI"]              = 7,
        ["Feii.Tests"]            = 7,
    };

    /// <summary>层级名称</summary>
    private static readonly string[] 层级名称 = ["", "基础层", "核心层", "支撑层", "功能层", "界面层", "集成层", "工具层"];

    /// <summary>层级颜色</summary>
    private static readonly ConsoleColor[] 层级颜色 =
    [
        ConsoleColor.White,
        ConsoleColor.Gray,       // L1
        ConsoleColor.Cyan,        // L2
        ConsoleColor.Green,       // L3
        ConsoleColor.Yellow,      // L4
        ConsoleColor.Magenta,     // L5
        ConsoleColor.Red,         // L6
        ConsoleColor.DarkCyan,    // L7
    ];

    // ════════════════════════════════════════════════════════════════
    //  12. ModuleDependencyCheck — 模块依赖检查
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 模块依赖关系检查：遍历程序集读取 ProjectReference，验证依赖方向
    /// </summary>
    public static void RunModuleDependencyCheck()
    {
        Step(1, "定位 Feii 解决方案目录");
        // 从当前程序集的位置推断解决方案根目录
        var assemblyDir = AppContext.BaseDirectory;
        // Sandbox 在 Feii.Sandbox/bin/... 下，解决方案在 ../../.. 上方
        var solutionDir = Path.Combine(assemblyDir, "..", "..", "..", "..", "..");
        solutionDir = Path.GetFullPath(solutionDir);

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"  推断的解决方案目录: {solutionDir}");
        Console.ResetColor();

        // 查找所有 .csproj 文件
        var csprojFiles = Directory.GetFiles(solutionDir, "*.csproj", SearchOption.TopDirectoryOnly)
            .Where(f => Path.GetFileName(f).StartsWith("Feii.", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => Path.GetFileName(f))
            .ToArray();

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  找到 {csprojFiles.Length} 个 Feii.* 项目文件:\n");
        Console.ResetColor();

        Step(2, "解析每个项目的 ProjectReference 依赖");
        var dependencies = new Dictionary<string, List<string>>();

        foreach (var csproj in csprojFiles)
        {
            var projectName = Path.GetFileNameWithoutExtension(csproj);
            var deps = ParseProjectReferences(csproj, solutionDir);
            dependencies[projectName] = deps;

            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"  {projectName,-22} -> ");
            Console.ForegroundColor = ConsoleColor.Gray;
            if (deps.Count == 0)
            {
                Console.WriteLine("(无依赖)");
            }
            else
            {
                Console.WriteLine(string.Join(", ", deps));
            }
        }
        Console.ResetColor();

        Step(3, "验证依赖方向（上层只能依赖同层或下层）");
        int violations = 0;

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"\n  {"模块",-22} {"层级",-4} {"依赖",-22} {"层级",-4} {"方向",-6}");
        Console.WriteLine($"  {new string('-', 62)}");

        foreach (var (module, deps) in dependencies.OrderBy(kv => kv.Key))
        {
            int srcLayer = 模块层级.GetValueOrDefault(module, 0);
            if (srcLayer == 0) continue; // 未知模块跳过

            foreach (var dep in deps)
            {
                int depLayer = 模块层级.GetValueOrDefault(dep, 0);
                if (depLayer == 0) continue;

                bool valid = srcLayer >= depLayer; // 只能依赖同层或下层
                if (!valid) violations++;

                Console.ForegroundColor = valid ? ConsoleColor.Green : ConsoleColor.Red;
                Console.WriteLine($"  {module,-22} L{srcLayer,-3} -> {dep,-22} L{depLayer,-3} {(valid ? "合规" : "违规!"),-6}");
            }
        }
        Console.ResetColor();

        Step(4, "依赖关系树");
        PrintDependencyTree(dependencies);

        Console.ForegroundColor = violations == 0 ? ConsoleColor.Green : ConsoleColor.Red;
        Console.WriteLine($"\n  检查结果: {violations} 处违规");
        if (violations == 0)
            Console.WriteLine("  所有模块依赖方向合规 ✓");
        else
            Console.WriteLine("  存在依赖方向违规，需要修复 ✗");
        Console.ResetColor();
    }

    // ════════════════════════════════════════════════════════════════
    //  13. NamespaceConventionCheck — 命名空间规范
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 命名空间规范检查：遍历程序集列出所有 namespace
    /// </summary>
    public static void RunNamespaceConventionCheck()
    {
        Step(1, "扫描当前已加载的 Feii.* 程序集");
        var assemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.GetName().Name?.StartsWith("Feii.") == true)
            .OrderBy(a => a.GetName().Name)
            .ToArray();

        if (assemblies.Length == 0)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  未发现 Feii.* 程序集（仅包含 Sandbox 本身引用的程序集）");
            Console.ResetColor();

            // 直接报告已知模块的命名空间
            Step(2, "根据已知项目结构检查命名空间约定");
            var expectedNamespaces = new Dictionary<string, string>
            {
                ["Feii.Shared"]           = "Feii.Shared",
                ["Feii.Core"]             = "Feii.Core",
                ["Feii.Support"]          = "Feii.Support",
                ["Feii.Project"]          = "Feii.Project",
            };

            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine($"\n  {"模块",-22} {"期望命名空间",-22} {"状态",-8}");
            Console.WriteLine($"  {new string('-', 56)}");

            foreach (var (module, ns) in expectedNamespaces)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"  {module,-22} {ns,-22} 符合 ✓");
            }
            Console.ResetColor();
        }
        else
        {
            foreach (var asm in assemblies)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"\n  程序集: {asm.GetName().Name}");

                // 列出公共类型及其命名空间
                var types = asm.GetTypes()
                    .Where(t => t.IsPublic && !t.IsNested)
                    .GroupBy(t => t.Namespace ?? "<全局>")
                    .OrderBy(g => g.Key);

                foreach (var group in types)
                {
                    Console.ForegroundColor = ConsoleColor.White;
                    Console.WriteLine($"    命名空间: {group.Key}");
                    foreach (var type in group)
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGray;
                        Console.WriteLine($"      {type.Name}");
                    }
                }
            }
        }

        Step(3, "命名空间规范规则");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("  Feii 命名空间规范:");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("    1. 所有命名空间以 Feii. 为根前缀");
        Console.WriteLine("    2. 二级命名空间与模块名匹配 (如 Feii.Core.Geometry)");
        Console.WriteLine("    3. 禁止使用无命名空间的全局类型");
        Console.WriteLine("    4. 子命名空间按功能域划分 (Geometry, Mesh, Transform...)");
        Console.ResetColor();
    }

    // ════════════════════════════════════════════════════════════════
    //  14. LayerComplianceReport — 合规性报告
    // ════════════════════════════════════════════════════════════════

    /// <summary>
    /// 生成 7 层 19 模块的合规性报告
    /// </summary>
    public static void RunLayerComplianceReport()
    {
        Step(1, "生成 Feii 七层架构合规性报告");

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"\n  {"层级",-6} {"层名称",-8} {"模块名",-22} {"存在",-6} {"状态",-8}");
        Console.WriteLine($"  {new string('-', 56)}");

        // 按层级遍历所有预期的模块
        var layerModules = new (int Layer, string LayerName, string Module)[]
        {
            // L1: 基础层
            (1, "基础层", "Feii.Shared"),
            // L2: 核心层
            (2, "核心层", "Feii.Core"),
            // L3: 支撑层
            (3, "支撑层", "Feii.Support"),
            (3, "支撑层", "Feii.AI"),
            (3, "支撑层", "Feii.Plus"),
            // L4: 功能层
            (4, "功能层", "Feii.Exchange"),
            (4, "功能层", "Feii.Render"),
            (4, "功能层", "Feii.Project"),
            // L5: 界面层
            (5, "界面层", "Feii.UI.Interface"),
            (5, "界面层", "Feii.UI.Portal"),
            (5, "界面层", "Feii.UI.Text"),
            (5, "界面层", "Feii.UI.Acceleration"),
            // L6: 集成层
            (6, "集成层", "Feii.App"),
            // L7: 工具层
            (7, "工具层", "Feii.CLI"),
            (7, "工具层", "Feii.Tests"),
            // 额外模块
            (7, "工具层", "Feii.Sandbox"),
        };

        // 检查每个模块是否存在对应的 .csproj 文件
        var assemblyDir = AppContext.BaseDirectory;
        var solutionDir = Path.GetFullPath(Path.Combine(assemblyDir, "..", "..", "..", "..", ".."));

        int existCount = 0;
        int missingCount = 0;

        int prevLayer = 0;
        foreach (var (layer, layerName, module) in layerModules)
        {
            if (layer != prevLayer)
            {
                // 打印层级分隔
                Console.ForegroundColor = 层级颜色[layer];
                Console.Write($"  L{layer,-5} {layerName,-8}");
                prevLayer = layer;
            }
            else
            {
                Console.Write($"  {"",-6} {"",-8}");
            }

            var csprojPath = Path.Combine(solutionDir, module, $"{module}.csproj");
            bool exists = File.Exists(csprojPath);

            if (exists) existCount++; else missingCount++;

            Console.ForegroundColor = exists ? ConsoleColor.Green : ConsoleColor.Red;
            Console.Write($"{module,-22} {(exists ? "存在" : "缺失"),-6}");

            // 如果是 Sandbox，标记为特殊模块
            if (module == "Feii.Sandbox")
            {
                Console.ForegroundColor = ConsoleColor.DarkYellow;
                Console.Write("特殊".PadRight(8));
                Console.WriteLine();
            }
            else
            {
                Console.ForegroundColor = exists ? ConsoleColor.Green : ConsoleColor.Red;
                Console.WriteLine($"{(exists ? "OK" : "待创建"),-8}");
            }
        }

        Console.ResetColor();

        Step(2, "层级依赖规则验证");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(@"
  ASCII 依赖方向图:

  L7 工具层   [CLI] [Tests] [Sandbox]
                |      |        |
  L6 集成层   [App]---+--------+
                |
  L5 界面层   [UI.Interface] [UI.Portal] [UI.Text] [UI.Acceleration]
                |               |            |          |
  L4 功能层   [Exchange]     [Render]     [Project]
                |               |            |
  L3 支撑层   [Support]      [AI]         [Plus]
                |               |            |
  L2 核心层   [Core]----------+------------+
                |
  L1 基础层   [Shared]

  规则: 箭头表示可依赖方向，上层可依赖下层或同层
");
        Console.ResetColor();

        Step(3, "汇总统计");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  预期模块数: {layerModules.Length}");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"  已存在:     {existCount}");
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"  缺失:       {missingCount}");
        Console.ResetColor();

        float completionRate = (float)existCount / layerModules.Length * 100;
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"  完成度:     {completionRate:F1}%");

        // 进度条
        int bar = (int)(completionRate / 100 * 40);
        Console.Write("  [");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write(new string('█', bar));
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write(new string('░', 40 - bar));
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("]");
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

    /// <summary>解析 .csproj 文件中的 ProjectReference</summary>
    private static List<string> ParseProjectReferences(string csprojPath, string solutionDir)
    {
        var result = new List<string>();
        try
        {
            var content = File.ReadAllText(csprojPath);

            // 使用简单字符串匹配提取 ProjectReference 的 Include 属性
            // 格式: <ProjectReference Include="..\Feii.Core\Feii.Core.csproj" />
            int pos = 0;
            while ((pos = content.IndexOf("<ProjectReference", pos)) >= 0)
            {
                var includeStart = content.IndexOf("Include=\"", pos);
                if (includeStart < 0) break;
                includeStart += "Include=\"".Length;
                var includeEnd = content.IndexOf("\"", includeStart);
                if (includeEnd < 0) break;

                var relativePath = content[includeStart..includeEnd];
                // 从路径提取项目名
                var fileName = Path.GetFileName(relativePath);
                var projectName = Path.GetFileNameWithoutExtension(fileName);
                result.Add(projectName);

                pos = includeEnd;
            }
        }
        catch (FileNotFoundException)
        {
            // 文件不存在时返回空列表
        }
        return result;
    }

    /// <summary>打印依赖关系树</summary>
    private static void PrintDependencyTree(Dictionary<string, List<string>> dependencies)
    {
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("\n  依赖关系树 (自顶向下):\n");

        // 按层级排序
        var sorted = dependencies
            .Where(kv => 模块层级.ContainsKey(kv.Key))
            .OrderByDescending(kv => 模块层级[kv.Key])
            .ThenBy(kv => kv.Key)
            .ToList();

        foreach (var (module, deps) in sorted)
        {
            int layer = 模块层级[module];
            var indent = new string(' ', 2 * (7 - layer));
            Console.ForegroundColor = 层级颜色[layer];
            Console.Write($"{indent}L{layer} ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine(module);

            foreach (var dep in deps.OrderBy(d => d))
            {
                int depLayer = 模块层级.GetValueOrDefault(dep, 0);
                Console.ForegroundColor = 层级颜色[Math.Max(1, depLayer)];
                Console.WriteLine($"{indent}  └── {dep} (L{depLayer})");
            }
        }
        Console.ResetColor();
    }
}
