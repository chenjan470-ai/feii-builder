using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Config;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 容差分析结果
    /// </summary>
    public sealed class ToleranceAnalysisItem
    {
        /// <summary>分析项名称</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>实际测量值</summary>
        public double MeasuredValue { get; init; }

        /// <summary>文档公差阈值</summary>
        public double DocumentTolerance { get; init; }

        /// <summary>是否在公差范围内</summary>
        public bool IsWithinTolerance => MeasuredValue <= DocumentTolerance;

        /// <summary>偏差倍数（MeasuredValue / DocumentTolerance）</summary>
        public double DeviationRatio => DocumentTolerance > 0 ? MeasuredValue / DocumentTolerance : double.MaxValue;

        /// <summary>问题描述</summary>
        public string Message { get; init; } = string.Empty;
    }

    /// <summary>
    /// 容差分析器
    /// <para>对标 OCCT BRepCheck_Analyzer 和 Rhino Brep.IsValidWithLog</para>
    /// <para>分析几何体与文档公差的一致性，输出偏差报告</para>
    /// </summary>
    public static class ToleranceAnalyzer
    {
        /// <summary>
        /// 分析BRep的容差一致性
        /// <para>检查顶点/边/面容差是否与文档公差一致</para>
        /// </summary>
        /// <param name="brep">待分析的BRep</param>
        /// <param name="precision">精度上下文</param>
        /// <returns>容差分析结果列表</returns>
        public static List<ToleranceAnalysisItem> AnalyzeBrep(Brep brep, IPrecisionContext precision)
        {
            ArgumentNullException.ThrowIfNull(precision);
            var results = new List<ToleranceAnalysisItem>();

            if (brep == null) return results;

            double docTol = precision.AbsoluteTolerance;

            // 顶点容差分析
            double maxVertexTol = 0;
            double sumVertexTol = 0;
            int vertexCount = 0;
            foreach (var vertex in brep.Vertices)
            {
                if (vertex.Tolerance > maxVertexTol)
                    maxVertexTol = vertex.Tolerance;
                sumVertexTol += vertex.Tolerance;
                vertexCount++;
            }

            if (vertexCount > 0)
            {
                double avgVertexTol = sumVertexTol / vertexCount;
                results.Add(new ToleranceAnalysisItem
                {
                    Name = "顶点最大容差",
                    MeasuredValue = maxVertexTol,
                    DocumentTolerance = docTol,
                    Message = maxVertexTol > docTol
                        ? $"最大顶点容差 {maxVertexTol:E3} 超出文档公差 {docTol:E3}，偏差 {maxVertexTol / docTol:F1}×"
                        : "所有顶点容差在文档公差范围内"
                });

                results.Add(new ToleranceAnalysisItem
                {
                    Name = "顶点平均容差",
                    MeasuredValue = avgVertexTol,
                    DocumentTolerance = docTol,
                    Message = avgVertexTol > docTol
                        ? $"平均顶点容差 {avgVertexTol:E3} 超出文档公差"
                        : "平均顶点容差在文档公差范围内"
                });
            }

            // 边容差分析
            double maxEdgeTol = 0;
            int edgeCount = 0;
            foreach (var edge in brep.Edges)
            {
                if (edge.Tolerance > maxEdgeTol)
                    maxEdgeTol = edge.Tolerance;
                edgeCount++;
            }

            if (edgeCount > 0)
            {
                results.Add(new ToleranceAnalysisItem
                {
                    Name = "边最大容差",
                    MeasuredValue = maxEdgeTol,
                    DocumentTolerance = docTol,
                    Message = maxEdgeTol > docTol
                        ? $"最大边容差 {maxEdgeTol:E3} 超出文档公差 {docTol:E3}，偏差 {maxEdgeTol / docTol:F1}×"
                        : "所有边容差在文档公差范围内"
                });
            }

            // 面容差分析
            double maxFaceTol = 0;
            int faceCount = 0;
            foreach (var face in brep.Faces)
            {
                if (face.Tolerance > maxFaceTol)
                    maxFaceTol = face.Tolerance;
                faceCount++;
            }

            if (faceCount > 0)
            {
                results.Add(new ToleranceAnalysisItem
                {
                    Name = "面最大容差",
                    MeasuredValue = maxFaceTol,
                    DocumentTolerance = docTol,
                    Message = maxFaceTol > docTol
                        ? $"最大面容差 {maxFaceTol:E3} 超出文档公差 {docTol:E3}，偏差 {maxFaceTol / docTol:F1}×"
                        : "所有面容差在文档公差范围内"
                });
            }

            // 拓扑实体容差递增检查（对标 OCCT BRepCheck：顶点容差 ≤ 边容差 ≤ 面容差）
            foreach (var edge in brep.Edges)
            {
                if (edge.StartVertex >= 0 && edge.StartVertex < brep.Vertices.Count)
                {
                    var startVertex = brep.Vertices[edge.StartVertex];
                    if (edge.Tolerance < startVertex.Tolerance - docTol)
                    {
                        results.Add(new ToleranceAnalysisItem
                        {
                            Name = "容差递增违反",
                            MeasuredValue = startVertex.Tolerance - edge.Tolerance,
                            DocumentTolerance = docTol,
                            Message = $"边 {edge.EdgeIndex} 容差 {edge.Tolerance:E3} 小于起始顶点容差 {startVertex.Tolerance:E3}，违反容差递增规则"
                        });
                    }
                }
            }

            return results;
        }

        /// <summary>
        /// 分析曲线与目标曲线的偏差
        /// </summary>
        /// <param name="curve">待分析曲线</param>
        /// <param name="target">目标曲线</param>
        /// <param name="precision">精度上下文</param>
        /// <returns>容差分析结果</returns>
        public static List<ToleranceAnalysisItem> AnalyzeCurveDeviation(Curves.Curve curve, Curves.Curve target, IPrecisionContext precision)
        {
            ArgumentNullException.ThrowIfNull(precision);
            var results = new List<ToleranceAnalysisItem>();

            if (curve == null || target == null) return results;

            double maxDeviation = 0;
            int sampleCount = 100;

            for (int i = 0; i <= sampleCount; i++)
            {
                double t = curve.Domain.T0 + (double)i / sampleCount * curve.Domain.Length;
                var pt = curve.PointAt(t);
                // 找到目标曲线上最近点（简化：参数对应）
                double tTarget = target.Domain.T0 + (double)i / sampleCount * target.Domain.Length;
                var ptTarget = target.PointAt(tTarget);
                double dist = (pt - ptTarget).Length;
                if (dist > maxDeviation)
                    maxDeviation = dist;
            }

            results.Add(new ToleranceAnalysisItem
            {
                Name = "曲线最大偏差",
                MeasuredValue = maxDeviation,
                DocumentTolerance = precision.AbsoluteTolerance,
                Message = maxDeviation > precision.AbsoluteTolerance
                    ? $"最大偏差 {maxDeviation:E3} 超出文档公差 {precision.AbsoluteTolerance:E3}"
                    : "曲线偏差在文档公差范围内"
            });

            return results;
        }
    }
}
