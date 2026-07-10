using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Config;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 单项验证结果
    /// </summary>
    public sealed class ValidationItem
    {
        /// <summary>验证项名称</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>严重级别（复用 Breps.ValidationSeverity）</summary>
        public Breps.ValidationSeverity Severity { get; init; }

        /// <summary>问题描述</summary>
        public string Message { get; init; } = string.Empty;

        /// <summary>实际测量值</summary>
        public double MeasuredValue { get; init; }

        /// <summary>阈值</summary>
        public double Threshold { get; init; }

        /// <summary>关联的几何对象（可选）</summary>
        public GeometryBase? Geometry { get; init; }
    }

    /// <summary>
    /// 几何体验证器
    /// <para>对标 OCCT BRepCheck_Analyzer 和 RhinoCommon GeometryBase.IsValid</para>
    /// <para>验证几何体的有效性、精度和拓扑一致性</para>
    /// </summary>
    public static class GeometryValidator
    {
        /// <summary>
        /// 验证几何体的有效性
        /// </summary>
        /// <param name="geometry">待验证的几何体</param>
        /// <param name="precision">精度上下文，不可为 null</param>
        /// <returns>验证结果列表</returns>
        public static List<ValidationItem> Validate(GeometryBase geometry, IPrecisionContext precision)
        {
            ArgumentNullException.ThrowIfNull(precision);
            var results = new List<ValidationItem>();

            if (geometry == null)
            {
                results.Add(new ValidationItem
                {
                    Name = "NullGeometry",
                    Severity = Breps.ValidationSeverity.Error,
                    Message = "几何体为null"
                });
                return results;
            }

            // 通用验证
            ValidateCommon(geometry, precision, results);

            // 类型特定验证
            switch (geometry)
            {
                case Brep brep:
                    ValidateBrep(brep, precision, results);
                    break;
                case Curves.Curve curve:
                    ValidateCurve(curve, precision, results);
                    break;
                case Surface surface:
                    ValidateSurface(surface, precision, results);
                    break;
                case Meshes.Mesh mesh:
                    ValidateMesh(mesh, precision, results);
                    break;
            }

            return results;
        }

        /// <summary>
        /// 通用几何体验证
        /// </summary>
        private static void ValidateCommon(GeometryBase geometry, IPrecisionContext precision, List<ValidationItem> results)
        {
            // 有效性检查
            if (!geometry.IsValid)
            {
                results.Add(new ValidationItem
                {
                    Name = "IsValid",
                    Severity = Breps.ValidationSeverity.Error,
                    Message = "几何体自检无效",
                    Geometry = geometry
                });
            }

            // 包围盒检查
            var bbox = geometry.GetBoundingBox(true);
            if (!bbox.IsValid)
            {
                results.Add(new ValidationItem
                {
                    Name = "BoundingBox",
                    Severity = Breps.ValidationSeverity.Warning,
                    Message = "包围盒无效（可能包含NaN/Inf坐标）",
                    Geometry = geometry
                });
            }
            else
            {
                double diagonal = bbox.Diagonal.Length;
                if (diagonal > 1e10)
                {
                    results.Add(new ValidationItem
                    {
                        Name = "BoundingBoxSize",
                        Severity = Breps.ValidationSeverity.Warning,
                        Message = $"包围盒对角线长度 {diagonal:E3} 过大，可能影响精度",
                        MeasuredValue = diagonal,
                        Threshold = 1e10,
                        Geometry = geometry
                    });
                }
            }
        }

        /// <summary>
        /// BRep验证
        /// </summary>
        private static void ValidateBrep(Brep brep, IPrecisionContext precision, List<ValidationItem> results)
        {
            // 顶点容差检查
            foreach (var vertex in brep.Vertices)
            {
                if (vertex.Tolerance < 0)
                {
                    results.Add(new ValidationItem
                    {
                        Name = "VertexTolerance",
                        Severity = Breps.ValidationSeverity.Error,
                        Message = $"顶点 {vertex.VertexIndex} 容差为负值: {vertex.Tolerance}",
                        MeasuredValue = vertex.Tolerance,
                        Threshold = 0,
                        Geometry = brep
                    });
                }
                else if (vertex.Tolerance > precision.AbsoluteTolerance * 100)
                {
                    results.Add(new ValidationItem
                    {
                        Name = "VertexTolerance",
                        Severity = Breps.ValidationSeverity.Warning,
                        Message = $"顶点 {vertex.VertexIndex} 容差 {vertex.Tolerance:E3} 远大于文档公差 {precision.AbsoluteTolerance:E3}",
                        MeasuredValue = vertex.Tolerance,
                        Threshold = precision.AbsoluteTolerance * 100,
                        Geometry = brep
                    });
                }
            }

            // 边容差检查
            foreach (var edge in brep.Edges)
            {
                if (edge.Tolerance < 0)
                {
                    results.Add(new ValidationItem
                    {
                        Name = "EdgeTolerance",
                        Severity = Breps.ValidationSeverity.Error,
                        Message = $"边 {edge.EdgeIndex} 容差为负值: {edge.Tolerance}",
                        MeasuredValue = edge.Tolerance,
                        Threshold = 0,
                        Geometry = brep
                    });
                }
            }

            // 面容差检查
            foreach (var face in brep.Faces)
            {
                if (face.Tolerance < 0)
                {
                    results.Add(new ValidationItem
                    {
                        Name = "FaceTolerance",
                        Severity = Breps.ValidationSeverity.Error,
                        Message = $"面 {face.FaceIndex} 容差为负值: {face.Tolerance}",
                        MeasuredValue = face.Tolerance,
                        Threshold = 0,
                        Geometry = brep
                    });
                }
            }
        }

        /// <summary>
        /// 曲线验证
        /// </summary>
        private static void ValidateCurve(Curves.Curve curve, IPrecisionContext precision, List<ValidationItem> results)
        {
            // 域有效性
            var domain = curve.Domain;
            if (domain.Length < Precision.ZeroTolerance)
            {
                results.Add(new ValidationItem
                {
                    Name = "CurveDomain",
                    Severity = Breps.ValidationSeverity.Error,
                    Message = "曲线参数域长度为零",
                    MeasuredValue = domain.Length,
                    Threshold = Precision.ZeroTolerance,
                    Geometry = curve
                });
            }

            // 采样点NaN检查
            int sampleCount = Math.Min(10, Math.Max(2, (int)(curve.Domain.Length / precision.AbsoluteTolerance)));
            for (int i = 0; i <= sampleCount; i++)
            {
                double t = curve.Domain.T0 + (double)i / sampleCount * curve.Domain.Length;
                var pt = curve.PointAt(t);
                if (double.IsNaN(pt.X) || double.IsNaN(pt.Y) || double.IsNaN(pt.Z) ||
                    double.IsInfinity(pt.X) || double.IsInfinity(pt.Y) || double.IsInfinity(pt.Z))
                {
                    results.Add(new ValidationItem
                    {
                        Name = "CurvePointNaN",
                        Severity = Breps.ValidationSeverity.Error,
                        Message = $"曲线参数 t={t:E6} 处点坐标无效: ({pt.X}, {pt.Y}, {pt.Z})",
                        Geometry = curve
                    });
                    break;
                }
            }
        }

        /// <summary>
        /// 曲面验证
        /// </summary>
        private static void ValidateSurface(Surface surface, IPrecisionContext precision, List<ValidationItem> results)
        {
            // 采样点NaN检查
            for (int i = 0; i <= 5; i++)
            {
                for (int j = 0; j <= 5; j++)
                {
                    double u = surface.DomainU.T0 + (double)i / 5 * surface.DomainU.Length;
                    double v = surface.DomainV.T0 + (double)j / 5 * surface.DomainV.Length;
                    var pt = surface.PointAt(u, v);
                    if (double.IsNaN(pt.X) || double.IsNaN(pt.Y) || double.IsNaN(pt.Z))
                    {
                        results.Add(new ValidationItem
                        {
                            Name = "SurfacePointNaN",
                            Severity = Breps.ValidationSeverity.Error,
                            Message = $"曲面参数 (u={u:E4}, v={v:E4}) 处点坐标无效",
                            Geometry = surface
                        });
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// 网格验证
        /// </summary>
        private static void ValidateMesh(Meshes.Mesh mesh, IPrecisionContext precision, List<ValidationItem> results)
        {
            // 退化面片检查（面积接近零的面片）
            int degenerateCount = 0;
            var vertices = mesh.Vertices;
            foreach (var face in mesh.Faces)
            {
                if (face.VertexCount < 3) { degenerateCount++; continue; }
                var v0 = vertices[face[0]];
                var v1 = vertices[face[1]];
                var v2 = vertices[face[2]];
                var edge1 = v1 - v0;
                var edge2 = v2 - v0;
                var cross = Vector3d.CrossProduct(edge1, edge2);
                if (cross.Length < Precision.ZeroTolerance)
                    degenerateCount++;
            }
            if (degenerateCount > 0)
            {
                results.Add(new ValidationItem
                {
                    Name = "DegenerateFaces",
                    Severity = Breps.ValidationSeverity.Warning,
                    Message = $"网格包含 {degenerateCount} 个退化面",
                    MeasuredValue = degenerateCount,
                    Threshold = 0,
                    Geometry = mesh
                });
            }
        }
    }
}
