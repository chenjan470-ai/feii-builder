using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Feii.Core.Geometry.Breps;
using Feii.Shared.Config;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 精度报告
    /// <para>汇总几何体的精度状态，对标 OCCT BRepCheck_Result 和 Rhino Brep.IsValidWithLog</para>
    /// <para>提供文本和结构化两种输出格式</para>
    /// </summary>
    public sealed class PrecisionReport
    {
        /// <summary>报告标题</summary>
        public string Title { get; init; } = "精度报告";

        /// <summary>生成时间</summary>
        public DateTime GeneratedAt { get; init; } = DateTime.Now;

        /// <summary>文档公差</summary>
        public double DocumentTolerance { get; init; }

        /// <summary>角度公差</summary>
        public double AngleTolerance { get; init; }

        /// <summary>验证结果列表</summary>
        public List<ValidationItem> ValidationItems { get; init; } = new();

        /// <summary>容差分析结果列表</summary>
        public List<ToleranceAnalysisItem> ToleranceItems { get; init; } = new();

        /// <summary>错误数量</summary>
        public int ErrorCount => ValidationItems.Count(v => v.Severity == Breps.ValidationSeverity.Error);

        /// <summary>警告数量</summary>
        public int WarningCount => ValidationItems.Count(v => v.Severity == Breps.ValidationSeverity.Warning);

        /// <summary>是否通过验证（无错误）</summary>
        public bool IsPassed => ErrorCount == 0;

        /// <summary>超出公差的项目数</summary>
        public int OutOfToleranceCount => ToleranceItems.Count(t => !t.IsWithinTolerance);

        /// <summary>
        /// 为BRep生成完整的精度报告
        /// </summary>
        /// <param name="brep">待分析的BRep</param>
        /// <param name="precision">精度上下文</param>
        /// <returns>精度报告</returns>
        public static PrecisionReport Generate(Brep brep, IPrecisionContext precision)
        {
            ArgumentNullException.ThrowIfNull(precision);

            var report = new PrecisionReport
            {
                Title = $"BRep精度报告 - {brep?.GetHashCode():X8}",
                DocumentTolerance = precision.AbsoluteTolerance,
                AngleTolerance = precision.AngleTolerance,
                ValidationItems = brep != null ? GeometryValidator.Validate(brep, precision) : new List<ValidationItem>(),
                ToleranceItems = brep != null ? ToleranceAnalyzer.AnalyzeBrep(brep, precision) : new List<ToleranceAnalysisItem>()
            };

            return report;
        }

        /// <summary>
        /// 为任意几何体生成精度报告
        /// </summary>
        /// <param name="geometry">待分析的几何体</param>
        /// <param name="precision">精度上下文</param>
        /// <returns>精度报告</returns>
        public static PrecisionReport Generate(GeometryBase geometry, IPrecisionContext precision)
        {
            ArgumentNullException.ThrowIfNull(precision);

            if (geometry is Brep brep)
                return Generate(brep, precision);

            return new PrecisionReport
            {
                Title = $"精度报告 - {geometry?.GetType().Name ?? "null"}",
                DocumentTolerance = precision.AbsoluteTolerance,
                AngleTolerance = precision.AngleTolerance,
                ValidationItems = geometry != null ? GeometryValidator.Validate(geometry, precision) : new List<ValidationItem>()
            };
        }

        /// <summary>
        /// 生成文本格式的精度报告
        /// </summary>
        /// <returns>格式化的报告文本</returns>
        public string ToText()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"═══════════════════════════════════════");
            sb.AppendLine($"  {Title}");
            sb.AppendLine($"═══════════════════════════════════════");
            sb.AppendLine($"生成时间: {GeneratedAt:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"文档公差: {DocumentTolerance:E3} (绝对) / {AngleTolerance:E3} rad (角度)");
            sb.AppendLine();

            // 验证结果摘要
            sb.AppendLine($"── 验证结果 ──────────────────────────");
            sb.AppendLine($"状态: {(IsPassed ? "通过" : "未通过")} | 错误: {ErrorCount} | 警告: {WarningCount}");
            sb.AppendLine();

            if (ValidationItems.Count > 0)
            {
                foreach (var item in ValidationItems)
                {
                    string icon = item.Severity switch
                    {
                        Breps.ValidationSeverity.Error => "✗",
                        Breps.ValidationSeverity.Warning => "⚠",
                        _ => "✓"
                    };
                    sb.AppendLine($"  {icon} [{item.Severity}] {item.Name}: {item.Message}");
                }
                sb.AppendLine();
            }

            // 容差分析结果
            if (ToleranceItems.Count > 0)
            {
                sb.AppendLine($"── 容差分析 ──────────────────────────");
                sb.AppendLine($"超出公差项: {OutOfToleranceCount} / {ToleranceItems.Count}");
                sb.AppendLine();

                foreach (var item in ToleranceItems)
                {
                    string status = item.IsWithinTolerance ? "✓" : "✗";
                    sb.AppendLine($"  {status} {item.Name}: {item.MeasuredValue:E3} / {item.DocumentTolerance:E3} ({item.DeviationRatio:F2}×)");
                    if (!item.IsWithinTolerance)
                        sb.AppendLine($"    → {item.Message}");
                }
                sb.AppendLine();
            }

            sb.AppendLine($"═══════════════════════════════════════");
            return sb.ToString();
        }
    }
}
