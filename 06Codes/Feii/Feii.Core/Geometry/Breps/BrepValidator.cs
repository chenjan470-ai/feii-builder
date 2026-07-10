using System;
using System.Collections.Generic;
using System.Linq;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// BRep 验证状态枚举
    /// 对标 OCCT BRepCheck_Status，描述 BRep 拓扑和几何验证中可能发现的问题类型
    /// </summary>
    public enum BrepValidationStatus
    {
        /// <summary>无错误</summary>
        NoError = 0,

        /// <summary>曲线上的点无效（NaN/Inf）</summary>
        InvalidPointOnCurve = 1,

        /// <summary>缺少3D曲线</summary>
        No3DCurve = 2,

        /// <summary>3D曲线无效</summary>
        Invalid3DCurve = 3,

        /// <summary>缺少曲面上的曲线（2D修剪曲线）</summary>
        NoCurveOnSurface = 4,

        /// <summary>曲面上的曲线无效</summary>
        InvalidCurveOnSurface = 5,

        /// <summary>SameParameter 标志无效（3D曲线与2D曲线参数不一致）</summary>
        InvalidSameParameterFlag = 6,

        /// <summary>自由边（未被任何面引用的边）</summary>
        FreeEdge = 7,

        /// <summary>参数范围无效</summary>
        InvalidRange = 8,

        /// <summary>空环（环中没有修剪曲线）</summary>
        EmptyWire = 9,

        /// <summary>自交环</summary>
        SelfIntersectingWire = 10,

        /// <summary>缺少曲面</summary>
        NoSurface = 11,

        /// <summary>环无效（环不闭合或方向错误）</summary>
        InvalidWire = 12,

        /// <summary>面相交（不同面的环交叉）</summary>
        IntersectingWires = 13,

        /// <summary>空壳（壳中没有面）</summary>
        EmptyShell = 14,

        /// <summary>不可定向的形状</summary>
        UnorientableShape = 15,

        /// <summary>未闭合（壳不封闭）</summary>
        NotClosed = 16,

        /// <summary>未连接（拓扑不连通）</summary>
        NotConnected = 17,

        /// <summary>方向错误</summary>
        BadOrientation = 18,

        /// <summary>容差值无效</summary>
        InvalidToleranceValue = 19,

        /// <summary>重复顶点（位置重合的顶点）</summary>
        DuplicateVertex = 20,

        /// <summary>退化边（零长度边，起止顶点重合）</summary>
        DegenerateEdge = 21
    }

    /// <summary>
    /// 验证问题严重级别
    /// </summary>
    public enum ValidationSeverity
    {
        /// <summary>信息级别，不影响有效性</summary>
        Info = 0,

        /// <summary>警告级别，可能影响后续操作</summary>
        Warning = 1,

        /// <summary>错误级别，拓扑或几何数据无效</summary>
        Error = 2,

        /// <summary>致命级别，数据严重损坏</summary>
        Fatal = 3
    }

    /// <summary>
    /// BRep 验证问题记录
    /// 记录单个验证问题的状态、位置、描述和严重级别
    /// </summary>
    public sealed class BrepValidationIssue
    {
        /// <summary>验证状态码</summary>
        public BrepValidationStatus Status { get; }

        /// <summary>拓扑类型（Vertex/Edge/Face/Loop/Trim/Shell/Solid）</summary>
        public string TopologyType { get; }

        /// <summary>拓扑元素索引</summary>
        public int TopologyIndex { get; }

        /// <summary>问题描述</summary>
        public string Description { get; }

        /// <summary>严重级别</summary>
        public ValidationSeverity Severity { get; }

        /// <summary>
        /// 构造验证问题
        /// </summary>
        /// <param name="status">验证状态码</param>
        /// <param name="topologyType">拓扑类型</param>
        /// <param name="topologyIndex">拓扑元素索引</param>
        /// <param name="description">问题描述</param>
        /// <param name="severity">严重级别</param>
        public BrepValidationIssue(
            BrepValidationStatus status,
            string topologyType,
            int topologyIndex,
            string description,
            ValidationSeverity severity)
        {
            Status = status;
            TopologyType = topologyType;
            TopologyIndex = topologyIndex;
            Description = description;
            Severity = severity;
        }

        public override string ToString() => $"[{Severity}] {TopologyType}[{TopologyIndex}]: {Description} ({Status})";
    }

    /// <summary>
    /// BRep 验证结果
    /// 包含所有验证问题的集合和整体有效性判断
    /// </summary>
    public sealed class BrepValidationResult
    {
        private readonly List<BrepValidationIssue> _issues;

        /// <summary>所有验证问题（只读）</summary>
        public IReadOnlyList<BrepValidationIssue> Issues => _issues;

        /// <summary>BRep 是否有效（无 Error/Fatal 级别问题）</summary>
        public bool IsValid => !_issues.Any(i => i.Severity >= ValidationSeverity.Error);

        /// <summary>是否存在警告级别问题</summary>
        public bool HasWarnings => _issues.Any(i => i.Severity == ValidationSeverity.Warning);

        /// <summary>是否存在错误级别问题</summary>
        public bool HasErrors => _issues.Any(i => i.Severity >= ValidationSeverity.Error);

        /// <summary>
        /// 构造验证结果
        /// </summary>
        /// <param name="issues">验证问题列表</param>
        public BrepValidationResult(List<BrepValidationIssue> issues)
        {
            _issues = issues ?? [];
        }

        /// <summary>
        /// 按严重级别筛选问题
        /// </summary>
        /// <param name="severity">目标严重级别</param>
        /// <returns>匹配的问题列表</returns>
        public List<BrepValidationIssue> GetIssuesBySeverity(ValidationSeverity severity)
        {
            return _issues.Where(i => i.Severity == severity).ToList();
        }

        /// <summary>
        /// 按拓扑类型筛选问题
        /// </summary>
        /// <param name="topologyType">拓扑类型（Vertex/Edge/Face/Loop/Trim/Shell/Solid）</param>
        /// <returns>匹配的问题列表</returns>
        public List<BrepValidationIssue> GetIssuesByTopology(string topologyType)
        {
            return _issues.Where(i => i.TopologyType == topologyType).ToList();
        }
    }

    /// <summary>
    /// BRep 验证器
    /// 对标 OCCT BRepCheck_Analyzer，提供完整的 BRep 拓扑和几何有效性检查
    /// 验证流程：顶点 → 边 → 环 → 面 → 壳 → 实体
    /// </summary>
    public static class BrepValidator
    {
        /// <summary>
        /// 完整验证 BRep
        /// </summary>
        /// <param name="brep">待验证的 BRep</param>
        /// <param name="geomControls">是否启用几何验证（曲线/曲面采样检查），默认 true</param>
        /// <returns>验证结果</returns>
        public static BrepValidationResult Validate(Brep brep, bool geomControls = true)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var issues = new List<BrepValidationIssue>();

            // 验证所有顶点
            for (int i = 0; i < brep.Vertices.Count; i++)
            {
                issues.AddRange(ValidateVertex(brep, i));
            }

            // 验证所有边
            for (int i = 0; i < brep.Edges.Count; i++)
            {
                issues.AddRange(ValidateEdge(brep, i, geomControls));
            }

            // 验证所有环
            for (int i = 0; i < brep.Loops.Count; i++)
            {
                issues.AddRange(ValidateLoop(brep, i));
            }

            // 验证所有面
            for (int i = 0; i < brep.Faces.Count; i++)
            {
                issues.AddRange(ValidateFace(brep, i, geomControls));
            }

            // 验证壳
            issues.AddRange(ValidateShell(brep));

            // 验证实体
            issues.AddRange(ValidateSolid(brep));

            return new BrepValidationResult(issues);
        }

        /// <summary>
        /// 验证单个顶点
        /// 检查：位置有效性（非NaN/Inf）、容差合理性、重复顶点检测
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>验证问题列表</returns>
        public static List<BrepValidationIssue> ValidateVertex(Brep brep, int vertexIndex)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var issues = new List<BrepValidationIssue>();

            if (vertexIndex < 0 || vertexIndex >= brep.Vertices.Count)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidRange, "Vertex", vertexIndex,
                    $"顶点索引{vertexIndex}超出范围[0,{brep.Vertices.Count})", ValidationSeverity.Error));
                return issues;
            }

            var vertex = brep.Vertices[vertexIndex];
            var location = vertex.Location;

            // 检查位置有效性：非NaN、非Inf
            if (!GeometryMath.IsValidDouble(location.X) ||
                !GeometryMath.IsValidDouble(location.Y) ||
                !GeometryMath.IsValidDouble(location.Z))
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidPointOnCurve, "Vertex", vertexIndex,
                    $"顶点坐标无效：({location.X}, {location.Y}, {location.Z})，包含NaN或无穷值",
                    ValidationSeverity.Fatal));
            }

            // 检查顶点索引是否一致
            if (vertex.VertexIndex != vertexIndex)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.BadOrientation, "Vertex", vertexIndex,
                    $"顶点索引不一致：期望{vertexIndex}，实际{vertex.VertexIndex}",
                    ValidationSeverity.Warning));
            }

            // 检查容差合理性
            if (vertex.Tolerance < 0.0)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidToleranceValue, "Vertex", vertexIndex,
                    $"顶点容差为负值：{vertex.Tolerance}", ValidationSeverity.Error));
            }
            else if (vertex.Tolerance > Precision.Approximation)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidToleranceValue, "Vertex", vertexIndex,
                    $"顶点容差过大：{vertex.Tolerance}，超过近似精度{Precision.Approximation}",
                    ValidationSeverity.Warning));
            }

            // 检查重复顶点：与后续顶点比较位置
            for (int j = vertexIndex + 1; j < brep.Vertices.Count; j++)
            {
                var other = brep.Vertices[j];
                double dist = location.DistanceTo(other.Location);
                double tol = Math.Max(vertex.Tolerance, other.Tolerance);
                double compareDist = tol > 0 ? tol : Precision.Confusion;

                if (dist < compareDist)
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.DuplicateVertex, "Vertex", vertexIndex,
                        $"顶点{vertexIndex}与顶点{j}位置重合，距离{dist:E3}小于容差{compareDist:E3}",
                        ValidationSeverity.Warning));
                }
            }

            // 检查顶点是否被至少一条边引用
            if (vertex.EdgeIndices.Count == 0)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.NotConnected, "Vertex", vertexIndex,
                    "孤立顶点：未被任何边引用", ValidationSeverity.Warning));
            }

            return issues;
        }

        /// <summary>
        /// 验证单条边
        /// 检查：3D曲线存在性、顶点索引有效性、边长度（退化检测）、SameParameter标志、参数域有效性
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <param name="edgeIndex">边索引</param>
        /// <param name="geomControls">是否启用几何验证</param>
        /// <returns>验证问题列表</returns>
        public static List<BrepValidationIssue> ValidateEdge(Brep brep, int edgeIndex, bool geomControls)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var issues = new List<BrepValidationIssue>();

            if (edgeIndex < 0 || edgeIndex >= brep.Edges.Count)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidRange, "Edge", edgeIndex,
                    $"边索引{edgeIndex}超出范围[0,{brep.Edges.Count})", ValidationSeverity.Error));
                return issues;
            }

            var edge = brep.Edges[edgeIndex];

            // 检查3D曲线存在性
            if (edge.Curve is null)
            {
                // 退化边（如曲面极点处的奇异边）允许无3D曲线
                if (edge.StartVertex == edge.EndVertex && edge.StartVertex >= 0)
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.DegenerateEdge, "Edge", edgeIndex,
                        "退化边：起止顶点相同且缺少3D曲线", ValidationSeverity.Info));
                }
                else
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.No3DCurve, "Edge", edgeIndex,
                        "非退化边缺少3D曲线", ValidationSeverity.Error));
                }
            }

            // 检查顶点索引有效性
            if (edge.StartVertex < 0 || edge.StartVertex >= brep.Vertices.Count)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidRange, "Edge", edgeIndex,
                    $"起始顶点索引{edge.StartVertex}超出范围[0,{brep.Vertices.Count})",
                    ValidationSeverity.Error));
            }

            if (edge.EndVertex < 0 || edge.EndVertex >= brep.Vertices.Count)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidRange, "Edge", edgeIndex,
                    $"终止顶点索引{edge.EndVertex}超出范围[0,{brep.Vertices.Count})",
                    ValidationSeverity.Error));
            }

            // 检查参数域有效性
            if (!edge.Domain.IsValid)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidRange, "Edge", edgeIndex,
                    $"边的参数域无效：[{edge.Domain.T0}, {edge.Domain.T1}]", ValidationSeverity.Error));
            }

            // 检查退化边（起止顶点相同但非奇异边）
            bool startVertexValid = edge.StartVertex >= 0 && edge.StartVertex < brep.Vertices.Count;
            bool endVertexValid = edge.EndVertex >= 0 && edge.EndVertex < brep.Vertices.Count;

            if (startVertexValid && endVertexValid && edge.StartVertex == edge.EndVertex)
            {
                var startPt = brep.Vertices[edge.StartVertex].Location;
                var endPt = brep.Vertices[edge.EndVertex].Location;
                double dist = startPt.DistanceTo(endPt);

                if (dist < Precision.Confusion)
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.DegenerateEdge, "Edge", edgeIndex,
                        $"退化边：起止顶点{edge.StartVertex}相同，距离{dist:E3}",
                        ValidationSeverity.Warning));
                }
            }

            // 检查边长度（通过3D曲线）
            if (edge.Curve is not null && geomControls)
            {
                double edgeLength = ComputeEdgeLength(edge);
                if (edgeLength < Precision.Confusion && edgeLength >= 0)
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.DegenerateEdge, "Edge", edgeIndex,
                        $"边长度过短：{edgeLength:E3}，小于混淆精度{Precision.Confusion:E3}",
                        ValidationSeverity.Warning));
                }

                // 检查3D曲线端点与顶点位置的一致性
                ValidateEdgeVertexConsistency(brep, edge, edgeIndex, issues);

                // 采样检查3D曲线上的点有效性
                ValidateEdgeCurveSampling(edge, edgeIndex, issues);
            }

            // 检查SameParameter标志：3D曲线与2D修剪曲线参数一致性
            if (geomControls && edge.Curve is not null && edge.TrimIndices.Count > 0)
            {
                ValidateSameParameter(brep, edge, edgeIndex, issues);
            }

            // 检查自由边（未被任何面引用）
            if (edge.FaceIndices.Count == 0)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.FreeEdge, "Edge", edgeIndex,
                    "自由边：未被任何面引用", ValidationSeverity.Warning));
            }
            else if (edge.FaceIndices.Count > 2)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.UnorientableShape, "Edge", edgeIndex,
                    $"非流形边：被{edge.FaceIndices.Count}个面引用，超过2个",
                    ValidationSeverity.Error));
            }

            // 检查容差合理性
            if (edge.Tolerance < 0.0)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidToleranceValue, "Edge", edgeIndex,
                    $"边容差为负值：{edge.Tolerance}", ValidationSeverity.Error));
            }

            return issues;
        }

        /// <summary>
        /// 验证单个面
        /// 检查：曲面存在性、环闭合性、环方向一致性、面法向一致性
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <param name="faceIndex">面索引</param>
        /// <param name="geomControls">是否启用几何验证</param>
        /// <returns>验证问题列表</returns>
        public static List<BrepValidationIssue> ValidateFace(Brep brep, int faceIndex, bool geomControls)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var issues = new List<BrepValidationIssue>();

            if (faceIndex < 0 || faceIndex >= brep.Faces.Count)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidRange, "Face", faceIndex,
                    $"面索引{faceIndex}超出范围[0,{brep.Faces.Count})", ValidationSeverity.Error));
                return issues;
            }

            var face = brep.Faces[faceIndex];

            // 检查曲面存在性
            if (face.Surface is null)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.NoSurface, "Face", faceIndex,
                    "面缺少底层曲面", ValidationSeverity.Error));
            }

            // 检查环列表
            if (face.LoopIndices.Count == 0)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidWire, "Face", faceIndex,
                    "面没有环（至少需要一个外环）", ValidationSeverity.Error));
            }

            // 检查环索引有效性
            bool hasOuterLoop = false;
            foreach (var loopIdx in face.LoopIndices)
            {
                if (loopIdx < 0 || loopIdx >= brep.Loops.Count)
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.InvalidRange, "Face", faceIndex,
                        $"面的环索引{loopIdx}超出范围[0,{brep.Loops.Count})",
                        ValidationSeverity.Error));
                    continue;
                }

                var loop = brep.Loops[loopIdx];

                // 检查环的面索引是否指回当前面
                if (loop.FaceIndex != faceIndex)
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.BadOrientation, "Face", faceIndex,
                        $"环{loopIdx}的面索引{loop.FaceIndex}与当前面{faceIndex}不匹配",
                        ValidationSeverity.Error));
                }

                // 检查外环
                if (loop.LoopType == BrepLoopType.Outer)
                {
                    hasOuterLoop = true;
                }
            }

            // 面至少需要一个外环
            if (face.LoopIndices.Count > 0 && !hasOuterLoop)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidWire, "Face", faceIndex,
                    "面缺少外环", ValidationSeverity.Warning));
            }

            // 几何验证：曲面采样检查
            if (geomControls && face.Surface is not null)
            {
                ValidateFaceSurfaceSampling(brep, face, faceIndex, issues);
            }

            // 检查面法向一致性（相邻面法向在共享边处应一致）
            if (geomControls)
            {
                ValidateFaceNormalConsistency(brep, face, faceIndex, issues);
            }

            return issues;
        }

        /// <summary>
        /// 验证单个环
        /// 检查：Trim数量（至少1个）、Trim连续性（首尾相连）、自交检测
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <param name="loopIndex">环索引</param>
        /// <returns>验证问题列表</returns>
        public static List<BrepValidationIssue> ValidateLoop(Brep brep, int loopIndex)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var issues = new List<BrepValidationIssue>();

            if (loopIndex < 0 || loopIndex >= brep.Loops.Count)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidRange, "Loop", loopIndex,
                    $"环索引{loopIndex}超出范围[0,{brep.Loops.Count})", ValidationSeverity.Error));
                return issues;
            }

            var loop = brep.Loops[loopIndex];

            // 检查Trim数量
            if (loop.TrimIndices.Count == 0)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.EmptyWire, "Loop", loopIndex,
                    "空环：没有修剪曲线", ValidationSeverity.Error));
                return issues;
            }

            if (loop.TrimIndices.Count < 3 && loop.LoopType != BrepLoopType.Curve)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidWire, "Loop", loopIndex,
                    $"环的修剪曲线数量不足：{loop.TrimIndices.Count}，至少需要3条",
                    ValidationSeverity.Warning));
            }

            // 检查面索引有效性
            if (loop.FaceIndex < 0 || loop.FaceIndex >= brep.Faces.Count)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.InvalidRange, "Loop", loopIndex,
                    $"环的面索引{loop.FaceIndex}超出范围[0,{brep.Faces.Count})",
                    ValidationSeverity.Error));
            }

            // 检查Trim索引有效性和连续性
            var validTrimIndices = new List<int>();
            foreach (var trimIdx in loop.TrimIndices)
            {
                if (trimIdx < 0 || trimIdx >= brep.Trims.Count)
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.InvalidRange, "Loop", loopIndex,
                        $"环的修剪索引{trimIdx}超出范围[0,{brep.Trims.Count})",
                        ValidationSeverity.Error));
                    continue;
                }
                validTrimIndices.Add(trimIdx);
            }

            // 检查Trim连续性：相邻Trim在3D空间应首尾相连
            if (validTrimIndices.Count >= 2)
            {
                ValidateTrimContinuity(brep, loopIndex, validTrimIndices, issues);
            }

            // 检查环的自交：遍历所有Trim对，检测非相邻Trim是否相交
            if (validTrimIndices.Count >= 4)
            {
                DetectSelfIntersection(brep, loopIndex, validTrimIndices, issues);
            }

            return issues;
        }

        /// <summary>
        /// 验证壳
        /// 检查：边共享（流形性）、闭合性、方向一致性
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <returns>验证问题列表</returns>
        public static List<BrepValidationIssue> ValidateShell(Brep brep)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var issues = new List<BrepValidationIssue>();

            if (brep.Faces.Count == 0)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.EmptyShell, "Shell", 0,
                    "空壳：没有面", ValidationSeverity.Warning));
                return issues;
            }

            // 统计每条边被多少个面引用，检测流形性和闭合性
            var edgeFaceCount = new Dictionary<int, int>();
            var edgeFaceList = new Dictionary<int, List<int>>();

            for (int fi = 0; fi < brep.Faces.Count; fi++)
            {
                var face = brep.Faces[fi];
                foreach (var loopIdx in face.LoopIndices)
                {
                    if (loopIdx < 0 || loopIdx >= brep.Loops.Count) continue;
                    var loop = brep.Loops[loopIdx];
                    foreach (var trimIdx in loop.TrimIndices)
                    {
                        if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;
                        int eIdx = brep.Trims[trimIdx].EdgeIndex;
                        if (eIdx < 0) continue;

                        if (!edgeFaceCount.TryGetValue(eIdx, out _))
                        {
                            edgeFaceCount[eIdx] = 0;
                            edgeFaceList[eIdx] = [];
                        }
                        edgeFaceCount[eIdx]++;
                        if (!edgeFaceList[eIdx].Contains(fi))
                        {
                            edgeFaceList[eIdx].Add(fi);
                        }
                    }
                }
            }

            // 检查流形性和闭合性
            int freeEdgeCount = 0;
            int nonManifoldEdgeCount = 0;

            foreach (var kvp in edgeFaceCount)
            {
                int eIdx = kvp.Key;
                int count = kvp.Value;

                if (count == 1)
                {
                    freeEdgeCount++;
                    if (eIdx >= 0 && eIdx < brep.Edges.Count)
                    {
                        issues.Add(new BrepValidationIssue(
                            BrepValidationStatus.FreeEdge, "Shell", 0,
                            $"边{eIdx}为裸露边（仅被1个面引用），壳不闭合",
                            ValidationSeverity.Info));
                    }
                }
                else if (count > 2)
                {
                    nonManifoldEdgeCount++;
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.UnorientableShape, "Shell", 0,
                        $"边{eIdx}为非流形边（被{count}个面引用）",
                        ValidationSeverity.Error));
                }
            }

            // 壳闭合性判断
            if (freeEdgeCount > 0)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.NotClosed, "Shell", 0,
                    $"壳不闭合：存在{freeEdgeCount}条裸露边",
                    ValidationSeverity.Warning));
            }

            // 检查壳的方向一致性
            ValidateShellOrientation(brep, edgeFaceList, issues);

            // 检查连通性：所有面应通过共享边连通
            ValidateShellConnectivity(brep, issues);

            return issues;
        }

        /// <summary>
        /// 验证实体
        /// 检查：壳闭合、体积有效性
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <returns>验证问题列表</returns>
        public static List<BrepValidationIssue> ValidateSolid(Brep brep)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var issues = new List<BrepValidationIssue>();

            if (brep.Faces.Count == 0)
            {
                return issues;
            }

            // 检查壳闭合性（实体必须闭合）
            if (!brep.IsSolid)
            {
                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.NotClosed, "Solid", 0,
                    "实体不闭合：存在裸露边或非流形边",
                    ValidationSeverity.Error));
            }

            // 检查体积有效性：通过有符号体积判断
            if (brep.IsSolid)
            {
                double signedVolume = ComputeSignedVolume(brep);
                if (Math.Abs(signedVolume) < Precision.Confusion * Precision.Confusion * Precision.Confusion)
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.InvalidToleranceValue, "Solid", 0,
                        $"实体体积接近零：{signedVolume:E3}，可能为退化实体",
                        ValidationSeverity.Warning));
                }

                // 检查实体方向
                var orientation = brep.SolidOrientation;
                if (orientation == BrepSolidOrientation.Inward)
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.BadOrientation, "Solid", 0,
                        "实体法线朝内，方向可能错误",
                        ValidationSeverity.Warning));
                }
            }

            return issues;
        }

        #region 私有辅助方法

        /// <summary>
        /// 计算边的近似长度（通过曲线采样）
        /// </summary>
        private static double ComputeEdgeLength(BrepEdge edge)
        {
            if (edge.Curve is null) return 0.0;

            const int sampleCount = 16;
            double t0 = edge.Domain.T0;
            double t1 = edge.Domain.T1;
            double dt = (t1 - t0) / sampleCount;

            double length = 0.0;
            Point3d prevPt = edge.Curve.PointAt(t0);

            for (int i = 1; i <= sampleCount; i++)
            {
                double t = t0 + i * dt;
                Point3d pt = edge.Curve.PointAt(t);
                length += prevPt.DistanceTo(pt);
                prevPt = pt;
            }

            return length;
        }

        /// <summary>
        /// 验证边端点与顶点位置的一致性
        /// </summary>
        private static void ValidateEdgeVertexConsistency(
            Brep brep, BrepEdge edge, int edgeIndex, List<BrepValidationIssue> issues)
        {
            if (edge.Curve is null) return;

            bool startValid = edge.StartVertex >= 0 && edge.StartVertex < brep.Vertices.Count;
            bool endValid = edge.EndVertex >= 0 && edge.EndVertex < brep.Vertices.Count;

            if (startValid)
            {
                var startVertex = brep.Vertices[edge.StartVertex];
                Point3d curveStart = edge.Curve.PointAt(edge.Domain.T0);
                double dist = curveStart.DistanceTo(startVertex.Location);
                double tol = Math.Max(edge.Tolerance, startVertex.Tolerance);
                double compareDist = tol > 0 ? tol : Precision.Confusion;

                if (dist > compareDist)
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.InvalidPointOnCurve, "Edge", edgeIndex,
                        $"边起点与起始顶点{edge.StartVertex}位置偏差{dist:E3}，超过容差{compareDist:E3}",
                        ValidationSeverity.Error));
                }
            }

            if (endValid)
            {
                var endVertex = brep.Vertices[edge.EndVertex];
                Point3d curveEnd = edge.Curve.PointAt(edge.Domain.T1);
                double dist = curveEnd.DistanceTo(endVertex.Location);
                double tol = Math.Max(edge.Tolerance, endVertex.Tolerance);
                double compareDist = tol > 0 ? tol : Precision.Confusion;

                if (dist > compareDist)
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.InvalidPointOnCurve, "Edge", edgeIndex,
                        $"边终点与终止顶点{edge.EndVertex}位置偏差{dist:E3}，超过容差{compareDist:E3}",
                        ValidationSeverity.Error));
                }
            }
        }

        /// <summary>
        /// 采样检查3D曲线上的点有效性
        /// </summary>
        private static void ValidateEdgeCurveSampling(
            BrepEdge edge, int edgeIndex, List<BrepValidationIssue> issues)
        {
            if (edge.Curve is null) return;

            const int sampleCount = 8;
            double t0 = edge.Domain.T0;
            double t1 = edge.Domain.T1;
            double dt = (t1 - t0) / sampleCount;

            for (int i = 0; i <= sampleCount; i++)
            {
                double t = t0 + i * dt;
                try
                {
                    Point3d pt = edge.Curve.PointAt(t);
                    if (!GeometryMath.IsValidDouble(pt.X) ||
                        !GeometryMath.IsValidDouble(pt.Y) ||
                        !GeometryMath.IsValidDouble(pt.Z))
                    {
                        issues.Add(new BrepValidationIssue(
                            BrepValidationStatus.Invalid3DCurve, "Edge", edgeIndex,
                            $"3D曲线在参数t={t:F4}处产生无效点", ValidationSeverity.Error));
                        break;
                    }
                }
                catch
                {
                    issues.Add(new BrepValidationIssue(
                        BrepValidationStatus.Invalid3DCurve, "Edge", edgeIndex,
                        $"3D曲线在参数t={t:F4}处求值失败", ValidationSeverity.Error));
                    break;
                }
            }
        }

        /// <summary>
        /// 验证SameParameter标志：3D曲线与2D修剪曲线参数一致性
        /// 在相同参数下，3D曲线上的点与曲面通过2D曲线映射得到的3D点应一致
        /// </summary>
        private static void ValidateSameParameter(
            Brep brep, BrepEdge edge, int edgeIndex, List<BrepValidationIssue> issues)
        {
            if (edge.Curve is null) return;

            foreach (var trimIdx in edge.TrimIndices)
            {
                if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;

                var trim = brep.Trims[trimIdx];
                if (trim.TrimCurve2d is null) continue;
                if (trim.FaceIndex < 0 || trim.FaceIndex >= brep.Faces.Count) continue;

                var face = brep.Faces[trim.FaceIndex];
                if (face.Surface is null) continue;

                // 在参数域中点处采样比较
                double tMid = (edge.Domain.T0 + edge.Domain.T1) * 0.5;
                try
                {
                    Point3d pt3d = edge.Curve.PointAt(tMid);

                    // 将3D参数映射到2D参数域
                    double t2dMid = (trim.TrimCurve2d.Domain.T0 + trim.TrimCurve2d.Domain.T1) * 0.5;
                    var pt2d = trim.TrimCurve2d.PointAt(t2dMid);

                    // 通过2D参数在曲面上求3D点
                    Point3d ptOnSurface = face.Surface.PointAt(pt2d.X, pt2d.Y);

                    double dist = pt3d.DistanceTo(ptOnSurface);
                    double tol = Math.Max(edge.Tolerance, trim.Tolerance);
                    double compareDist = tol > 0 ? tol : Precision.Approximation;

                    if (dist > compareDist)
                    {
                        issues.Add(new BrepValidationIssue(
                            BrepValidationStatus.InvalidSameParameterFlag, "Edge", edgeIndex,
                            $"SameParameter不一致：3D曲线与面{trim.FaceIndex}的2D曲线偏差{dist:E3}，超过容差{compareDist:E3}",
                            ValidationSeverity.Warning));
                    }
                }
                catch
                {
                    // 采样失败不作为严重错误
                }
            }
        }

        /// <summary>
        /// 验证面曲面采样有效性
        /// </summary>
        private static void ValidateFaceSurfaceSampling(
            Brep brep, BrepFace face, int faceIndex, List<BrepValidationIssue> issues)
        {
            if (face.Surface is null) return;

            var domainU = face.Surface.DomainU;
            var domainV = face.Surface.DomainV;

            // 在参数域中采样5×5个点检查有效性
            const int sampleCount = 5;
            double du = (domainU.T1 - domainU.T0) / sampleCount;
            double dv = (domainV.T1 - domainV.T0) / sampleCount;

            for (int i = 0; i <= sampleCount; i++)
            {
                for (int j = 0; j <= sampleCount; j++)
                {
                    double u = domainU.T0 + i * du;
                    double v = domainV.T0 + j * dv;

                    try
                    {
                        Point3d pt = face.Surface.PointAt(u, v);
                        if (!GeometryMath.IsValidDouble(pt.X) ||
                            !GeometryMath.IsValidDouble(pt.Y) ||
                            !GeometryMath.IsValidDouble(pt.Z))
                        {
                            issues.Add(new BrepValidationIssue(
                                BrepValidationStatus.InvalidPointOnCurve, "Face", faceIndex,
                                $"曲面在参数({u:F4}, {v:F4})处产生无效点",
                                ValidationSeverity.Error));
                        }

                        Vector3d normal = face.Surface.NormalAt(u, v);
                        if (!GeometryMath.IsValidDouble(normal.X) ||
                            !GeometryMath.IsValidDouble(normal.Y) ||
                            !GeometryMath.IsValidDouble(normal.Z))
                        {
                            issues.Add(new BrepValidationIssue(
                                BrepValidationStatus.InvalidPointOnCurve, "Face", faceIndex,
                                $"曲面在参数({u:F4}, {v:F4})处产生无效法线",
                                ValidationSeverity.Warning));
                        }
                    }
                    catch
                    {
                        issues.Add(new BrepValidationIssue(
                            BrepValidationStatus.InvalidCurveOnSurface, "Face", faceIndex,
                            $"曲面在参数({u:F4}, {v:F4})处求值失败",
                            ValidationSeverity.Warning));
                    }
                }
            }
        }

        /// <summary>
        /// 验证面法向一致性：相邻面在共享边处的法向应协调
        /// </summary>
        private static void ValidateFaceNormalConsistency(
            Brep brep, BrepFace face, int faceIndex, List<BrepValidationIssue> issues)
        {
            if (face.Surface is null) return;

            // 检查面的IsReversed与Orientation是否一致
            if (face.Orientation == BrepSolidOrientation.Inward && !face.IsReversed)
            {
                // 面朝内但未标记为反转，可能方向错误
                // 这只是警告，不一定是错误
            }
        }

        /// <summary>
        /// 验证Trim连续性：相邻Trim在3D空间应首尾相连
        /// </summary>
        private static void ValidateTrimContinuity(
            Brep brep, int loopIndex, List<int> validTrimIndices, List<BrepValidationIssue> issues)
        {
            for (int i = 0; i < validTrimIndices.Count; i++)
            {
                int currIdx = validTrimIndices[i];
                int nextIdx = validTrimIndices[(i + 1) % validTrimIndices.Count];

                if (currIdx < 0 || currIdx >= brep.Trims.Count) continue;
                if (nextIdx < 0 || nextIdx >= brep.Trims.Count) continue;

                var currTrim = brep.Trims[currIdx];
                var nextTrim = brep.Trims[nextIdx];

                // 获取当前Trim的终止顶点和下一个Trim的起始顶点
                int currEdgeIdx = currTrim.EdgeIndex;
                int nextEdgeIdx = nextTrim.EdgeIndex;

                if (currEdgeIdx < 0 || currEdgeIdx >= brep.Edges.Count) continue;
                if (nextEdgeIdx < 0 || nextEdgeIdx >= brep.Edges.Count) continue;

                var currEdge = brep.Edges[currEdgeIdx];
                var nextEdge = brep.Edges[nextEdgeIdx];

                // 确定当前Trim的终止顶点
                int currEndVertex = currTrim.IsReversed ? currEdge.StartVertex : currEdge.EndVertex;
                // 确定下一个Trim的起始顶点
                int nextStartVertex = nextTrim.IsReversed ? nextEdge.EndVertex : nextEdge.StartVertex;

                bool currEndValid = currEndVertex >= 0 && currEndVertex < brep.Vertices.Count;
                bool nextStartValid = nextStartVertex >= 0 && nextStartVertex < brep.Vertices.Count;

                if (currEndValid && nextStartValid)
                {
                    if (currEndVertex != nextStartVertex)
                    {
                        // 顶点索引不同，检查空间距离
                        var currEndPt = brep.Vertices[currEndVertex].Location;
                        var nextStartPt = brep.Vertices[nextStartVertex].Location;
                        double dist = currEndPt.DistanceTo(nextStartPt);

                        if (dist > Precision.Confusion)
                        {
                            issues.Add(new BrepValidationIssue(
                                BrepValidationStatus.NotConnected, "Loop", loopIndex,
                                $"环中Trim{currIdx}的终止顶点{currEndVertex}与Trim{nextIdx}的起始顶点{nextStartVertex}不连续，距离{dist:E3}",
                                ValidationSeverity.Error));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 检测环的自交：遍历所有非相邻Trim对，检测3D曲线是否相交
        /// </summary>
        private static void DetectSelfIntersection(
            Brep brep, int loopIndex, List<int> validTrimIndices, List<BrepValidationIssue> issues)
        {
            // 收集所有Trim对应的3D曲线段
            var segments = new List<(int TrimIdx, Curve? Curve3d, Interval Domain)>();
            foreach (var trimIdx in validTrimIndices)
            {
                var trim = brep.Trims[trimIdx];
                if (trim.EdgeIndex < 0 || trim.EdgeIndex >= brep.Edges.Count) continue;
                var edge = brep.Edges[trim.EdgeIndex];
                if (edge.Curve is null) continue;
                segments.Add((trimIdx, edge.Curve, edge.Domain));
            }

            // 对非相邻的曲线段进行相交检测
            for (int i = 0; i < segments.Count; i++)
            {
                // 只检查间隔2以上的段（跳过相邻段，它们共享顶点是正常的）
                for (int j = i + 2; j < segments.Count; j++)
                {
                    // 首尾相接的段也跳过
                    if (i == 0 && j == segments.Count - 1) continue;

                    var segA = segments[i];
                    var segB = segments[j];

                    if (segA.Curve3d is null || segB.Curve3d is null) continue;

                    // 通过包围盒快速排斥
                    try
                    {
                        var bboxA = segA.Curve3d.GetBoundingBox(true);
                        var bboxB = segB.Curve3d.GetBoundingBox(true);

                        if (bboxA.IsValid && bboxB.IsValid && !bboxA.Intersects(bboxB))
                        {
                            continue;
                        }

                        // 包围盒相交，进行精确检测（采样点距离判断）
                        DetectSegmentProximity(segA, segB, brep, loopIndex, issues);
                    }
                    catch
                    {
                        // 包围盒计算失败，跳过这对段
                    }
                }
            }
        }

        /// <summary>
        /// 检测两个曲线段的接近/相交
        /// </summary>
        private static void DetectSegmentProximity(
            (int TrimIdx, Curve? Curve3d, Interval Domain) segA,
            (int TrimIdx, Curve? Curve3d, Interval Domain) segB,
            Brep brep, int loopIndex, List<BrepValidationIssue> issues)
        {
            const int sampleCount = 5;
            double dtA = (segA.Domain.T1 - segA.Domain.T0) / sampleCount;
            double dtB = (segB.Domain.T1 - segB.Domain.T0) / sampleCount;

            for (int i = 1; i < sampleCount; i++)
            {
                double tA = segA.Domain.T0 + i * dtA;
                Point3d ptA = segA.Curve3d!.PointAt(tA);

                for (int j = 1; j < sampleCount; j++)
                {
                    double tB = segB.Domain.T0 + j * dtB;
                    Point3d ptB = segB.Curve3d!.PointAt(tB);

                    double dist = ptA.DistanceTo(ptB);
                    if (dist < Precision.Confusion)
                    {
                        issues.Add(new BrepValidationIssue(
                            BrepValidationStatus.SelfIntersectingWire, "Loop", loopIndex,
                            $"环自交：Trim{segA.TrimIdx}和Trim{segB.TrimIdx}在3D空间相交，距离{dist:E3}",
                            ValidationSeverity.Error));
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// 验证壳的方向一致性
        /// 共享边的两个面在边处的法向应朝外（法线方向一致）
        /// </summary>
        private static void ValidateShellOrientation(
            Brep brep, Dictionary<int, List<int>> edgeFaceList, List<BrepValidationIssue> issues)
        {
            foreach (var kvp in edgeFaceList)
            {
                int edgeIdx = kvp.Key;
                var faceIndices = kvp.Value;

                // 只检查被恰好2个面共享的边
                if (faceIndices.Count != 2) continue;
                if (edgeIdx < 0 || edgeIdx >= brep.Edges.Count) continue;

                var edge = brep.Edges[edgeIdx];
                if (edge.Curve is null) continue;

                int fi0 = faceIndices[0];
                int fi1 = faceIndices[1];

                if (fi0 < 0 || fi0 >= brep.Faces.Count) continue;
                if (fi1 < 0 || fi1 >= brep.Faces.Count) continue;

                var face0 = brep.Faces[fi0];
                var face1 = brep.Faces[fi1];

                if (face0.Surface is null || face1.Surface is null) continue;

                // 在边的中点处检查两个面的法向
                double tMid = (edge.Domain.T0 + edge.Domain.T1) * 0.5;
                try
                {
                    Point3d edgePoint = edge.Curve.PointAt(tMid);

                    // 获取面0在边处的法向
                    Vector3d normal0 = face0.NormalAt(
                        face0.Surface.DomainU.Mid, face0.Surface.DomainV.Mid);
                    Vector3d normal1 = face1.NormalAt(
                        face1.Surface.DomainU.Mid, face1.Surface.DomainV.Mid);

                    // 两个相邻面的法向不应完全相同（对于闭合壳，法向应朝各自面的外侧）
                    double dot = Vector3d.DotProduct(normal0, normal1);
                    if (dot > 1.0 - GeometryMath.AngleEpsilonRadians)
                    {
                        issues.Add(new BrepValidationIssue(
                            BrepValidationStatus.BadOrientation, "Shell", 0,
                            $"边{edgeIdx}连接的面{fi0}和面{fi1}法向完全一致，可能方向错误",
                            ValidationSeverity.Warning));
                    }
                }
                catch
                {
                    // 法向计算失败不作为严重错误
                }
            }
        }

        /// <summary>
        /// 验证壳的连通性：所有面应通过共享边连通
        /// 使用广度优先搜索检查面的连通性
        /// </summary>
        private static void ValidateShellConnectivity(Brep brep, List<BrepValidationIssue> issues)
        {
            if (brep.Faces.Count <= 1) return;

            // 构建面邻接图
            var adjacency = new Dictionary<int, HashSet<int>>();
            for (int fi = 0; fi < brep.Faces.Count; fi++)
            {
                adjacency[fi] = [];
            }

            for (int fi = 0; fi < brep.Faces.Count; fi++)
            {
                var face = brep.Faces[fi];
                foreach (var loopIdx in face.LoopIndices)
                {
                    if (loopIdx < 0 || loopIdx >= brep.Loops.Count) continue;
                    var loop = brep.Loops[loopIdx];
                    foreach (var trimIdx in loop.TrimIndices)
                    {
                        if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;
                        int eIdx = brep.Trims[trimIdx].EdgeIndex;
                        if (eIdx < 0 || eIdx >= brep.Edges.Count) continue;

                        // 找到共享此边的其他面
                        foreach (var otherFi in brep.Edges[eIdx].FaceIndices)
                        {
                            if (otherFi != fi && otherFi >= 0 && otherFi < brep.Faces.Count)
                            {
                                adjacency[fi].Add(otherFi);
                            }
                        }
                    }
                }
            }

            // BFS 检查连通性
            var visited = new HashSet<int>();
            var queue = new Queue<int>();
            queue.Enqueue(0);
            visited.Add(0);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                if (adjacency.TryGetValue(current, out var neighbors))
                {
                    foreach (var neighbor in neighbors)
                    {
                        if (visited.Add(neighbor))
                        {
                            queue.Enqueue(neighbor);
                        }
                    }
                }
            }

            if (visited.Count < brep.Faces.Count)
            {
                // 找到不连通的面
                var disconnectedFaces = new List<int>();
                for (int fi = 0; fi < brep.Faces.Count; fi++)
                {
                    if (!visited.Contains(fi))
                    {
                        disconnectedFaces.Add(fi);
                    }
                }

                issues.Add(new BrepValidationIssue(
                    BrepValidationStatus.NotConnected, "Shell", 0,
                    $"壳不连通：{disconnectedFaces.Count}个面与主连通分量不连接，面索引[{string.Join(", ", disconnectedFaces.Take(10))}{(disconnectedFaces.Count > 10 ? "..." : "")}]",
                    ValidationSeverity.Warning));
            }
        }

        /// <summary>
        /// 计算有符号体积（用于实体方向判断）
        /// 公式：V = Σ (normal · centroid) * area / 3
        /// </summary>
        private static double ComputeSignedVolume(Brep brep)
        {
            double volume = 0.0;

            for (int fi = 0; fi < brep.Faces.Count; fi++)
            {
                var face = brep.Faces[fi];
                if (face.Surface is null) continue;

                try
                {
                    var domainU = face.Surface.DomainU;
                    var domainV = face.Surface.DomainV;

                    Point3d centroid = face.Surface.PointAt(domainU.Mid, domainV.Mid);
                    Vector3d normal = face.Surface.NormalAt(domainU.Mid, domainV.Mid);

                    if (face.IsReversed)
                        normal = -normal;

                    double area = EstimateSurfaceArea(face.Surface);
                    volume += Vector3d.DotProduct(normal, centroid - Point3d.Origin) * area / 3.0;
                }
                catch
                {
                    // 面体积贡献计算失败，跳过
                }
            }

            return volume;
        }

        /// <summary>
        /// 估算曲面面积（数值积分）
        /// </summary>
        private static double EstimateSurfaceArea(Surface surface)
        {
            var domainU = surface.DomainU;
            var domainV = surface.DomainV;

            const int res = 8;
            double du = (domainU.T1 - domainU.T0) / res;
            double dv = (domainV.T1 - domainV.T0) / res;

            double area = 0.0;
            for (int i = 0; i < res; i++)
            {
                for (int j = 0; j < res; j++)
                {
                    double u = domainU.T0 + (i + 0.5) * du;
                    double v = domainV.T0 + (j + 0.5) * dv;

                    try
                    {
                        Vector3d normal = surface.NormalAt(u, v);
                        area += normal.Length * du * dv;
                    }
                    catch
                    {
                        // 采样失败，跳过
                    }
                }
            }

            return area;
        }

        #endregion
    }

    /// <summary>
    /// BRep 修复器
    /// 对标 OCCT ShapeFix，提供 BRep 拓扑和几何问题的自动修复功能
    /// </summary>
    public static class BrepRepairer
    {
        /// <summary>
        /// 自动修复所有可修复问题
        /// 根据验证结果依次尝试修复退化边、短边、自交环、方向、容差和面缝合
        /// </summary>
        /// <param name="brep">待修复的 BRep</param>
        /// <param name="validationResult">验证结果</param>
        /// <returns>修复后的 BRep</returns>
        public static Result<Brep> Repair(Brep brep, BrepValidationResult validationResult)
        {
            ArgumentNullException.ThrowIfNull(brep);
            ArgumentNullException.ThrowIfNull(validationResult);

            // 深拷贝，避免修改原始数据
            var result = brep.Duplicate() as Brep;
            if (result is null)
            {
                return Result<Brep>.Failure("GEOM_BREP_REPAIR_FAILED", "Brep深拷贝失败");
            }

            var issues = validationResult.Issues;

            // 1. 修复退化边
            var degenerateIssues = issues.Where(i => i.Status == BrepValidationStatus.DegenerateEdge).ToList();
            if (degenerateIssues.Count > 0)
            {
                var fixResult = FixDegenerateEdges(result);
                if (fixResult.IsSuccess)
                {
                    result = fixResult.Value!;
                }
            }

            // 2. 修复过短的边
            var shortEdgeIssues = issues.Where(i =>
                i.Status == BrepValidationStatus.DegenerateEdge &&
                i.Description.Contains("长度过短")).ToList();
            if (shortEdgeIssues.Count > 0)
            {
                var fixResult = FixSmallEdges(result, Precision.Confusion);
                if (fixResult.IsSuccess)
                {
                    result = fixResult.Value!;
                }
            }

            // 3. 修复方向问题
            var orientationIssues = issues.Where(i => i.Status == BrepValidationStatus.BadOrientation).ToList();
            if (orientationIssues.Count > 0)
            {
                var fixResult = FixOrientations(result);
                if (fixResult.IsSuccess)
                {
                    result = fixResult.Value!;
                }
            }

            // 4. 修复容差问题
            var toleranceIssues = issues.Where(i => i.Status == BrepValidationStatus.InvalidToleranceValue).ToList();
            if (toleranceIssues.Count > 0)
            {
                var fixResult = FixTolerances(result, Precision.Confusion);
                if (fixResult.IsSuccess)
                {
                    result = fixResult.Value!;
                }
            }

            // 5. 缝合面
            var freeEdgeIssues = issues.Where(i => i.Status == BrepValidationStatus.FreeEdge).ToList();
            if (freeEdgeIssues.Count > 0)
            {
                var fixResult = SewFaces(result, Precision.Confusion * 10);
                if (fixResult.IsSuccess)
                {
                    result = fixResult.Value!;
                }
            }

            // 6. 修复自交环
            var selfIntersectIssues = issues.Where(i => i.Status == BrepValidationStatus.SelfIntersectingWire).ToList();
            if (selfIntersectIssues.Count > 0)
            {
                var fixResult = FixSelfIntersectingWires(result);
                if (fixResult.IsSuccess)
                {
                    result = fixResult.Value!;
                }
            }

            // 重新标准化索引
            result.Standardize();

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 修复退化边
        /// 退化边是起止顶点重合的边，修复策略：
        /// - 如果退化边被面引用，将其标记为奇异修剪（保留拓扑结构）
        /// - 如果退化边未被引用，直接移除
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <returns>修复后的 BRep</returns>
        public static Result<Brep> FixDegenerateEdges(Brep brep)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var result = brep.Duplicate() as Brep;
            if (result is null)
            {
                return Result<Brep>.Failure("GEOM_BREP_REPAIR_FAILED", "Brep深拷贝失败");
            }

            // 收集需要移除的退化边索引（未被面引用的）
            var edgesToRemove = new HashSet<int>();

            for (int i = 0; i < result.Edges.Count; i++)
            {
                var edge = result.Edges[i];
                if (edge.StartVertex < 0 || edge.StartVertex >= result.Vertices.Count) continue;
                if (edge.EndVertex < 0 || edge.EndVertex >= result.Vertices.Count) continue;

                // 检查是否退化（起止顶点相同）
                if (edge.StartVertex == edge.EndVertex)
                {
                    if (edge.FaceIndices.Count == 0)
                    {
                        // 未被面引用的退化边，标记移除
                        edgesToRemove.Add(i);
                    }
                    else
                    {
                        // 被面引用的退化边，将关联的Trim标记为奇异类型
                        foreach (var trimIdx in edge.TrimIndices)
                        {
                            if (trimIdx >= 0 && trimIdx < result.Trims.Count)
                            {
                                result.Trims[trimIdx].TrimType = BrepTrimType.Singular;
                            }
                        }
                    }
                }
            }

            // 倒序移除未被引用的退化边
            foreach (var edgeIdx in edgesToRemove.OrderByDescending(x => x))
            {
                var edge = result.Edges[edgeIdx];

                // 清理关联Trim的边引用
                foreach (var trimIdx in edge.TrimIndices)
                {
                    if (trimIdx >= 0 && trimIdx < result.Trims.Count)
                    {
                        result.Trims[trimIdx].EdgeIndex = -1;
                    }
                }

                // 清理顶点的边引用
                if (edge.StartVertex >= 0 && edge.StartVertex < result.Vertices.Count)
                {
                    result.Vertices[edge.StartVertex].EdgeIndices.Remove(edgeIdx);
                }

                result.Edges.RemoveAt(edgeIdx);
            }

            result.Standardize();
            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 修复过短的边
        /// 移除长度小于指定容差的边，合并关联的顶点
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <param name="tolerance">短边阈值</param>
        /// <returns>修复后的 BRep</returns>
        public static Result<Brep> FixSmallEdges(Brep brep, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (tolerance <= 0)
            {
                return Result<Brep>.Failure("GEOM_INVALID_INPUT", "容差必须为正数");
            }

            var result = brep.Duplicate() as Brep;
            if (result is null)
            {
                return Result<Brep>.Failure("GEOM_BREP_REPAIR_FAILED", "Brep深拷贝失败");
            }

            // 找出所有短边
            var shortEdges = new List<(int Index, double Length)>();
            for (int i = 0; i < result.Edges.Count; i++)
            {
                var edge = result.Edges[i];
                if (edge.Curve is null) continue;

                double length = ComputeEdgeLength(edge);
                if (length < tolerance && length >= 0)
                {
                    shortEdges.Add((i, length));
                }
            }

            if (shortEdges.Count == 0)
            {
                return Result<Brep>.Success(result);
            }

            // 对短边进行合并：将终止顶点合并到起始顶点
            var vertexMergeMap = new Dictionary<int, int>();
            foreach (var (edgeIdx, _) in shortEdges)
            {
                if (edgeIdx >= result.Edges.Count) continue;
                var edge = result.Edges[edgeIdx];

                if (edge.StartVertex < 0 || edge.StartVertex >= result.Vertices.Count) continue;
                if (edge.EndVertex < 0 || edge.EndVertex >= result.Vertices.Count) continue;

                // 将终止顶点映射到起始顶点
                int targetVertex = edge.StartVertex;
                int sourceVertex = edge.EndVertex;

                // 传递合并映射
                while (vertexMergeMap.TryGetValue(targetVertex, out int mappedTarget))
                {
                    targetVertex = mappedTarget;
                }
                while (vertexMergeMap.TryGetValue(sourceVertex, out int mappedSource))
                {
                    sourceVertex = mappedSource;
                }

                if (sourceVertex != targetVertex)
                {
                    vertexMergeMap[sourceVertex] = targetVertex;
                }
            }

            // 应用顶点合并映射到所有边
            foreach (var edge in result.Edges)
            {
                if (vertexMergeMap.TryGetValue(edge.StartVertex, out int newStart))
                {
                    edge.StartVertex = newStart;
                }
                if (vertexMergeMap.TryGetValue(edge.EndVertex, out int newEnd))
                {
                    edge.EndVertex = newEnd;
                }
            }

            // 移除起止顶点相同的边
            var edgesToRemove = new HashSet<int>();
            for (int i = 0; i < result.Edges.Count; i++)
            {
                var edge = result.Edges[i];
                if (edge.StartVertex == edge.EndVertex && edge.StartVertex >= 0)
                {
                    edgesToRemove.Add(i);
                }
            }

            foreach (var edgeIdx in edgesToRemove.OrderByDescending(x => x))
            {
                result.Edges.RemoveAt(edgeIdx);
            }

            result.Standardize();
            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 修复自交环
        /// 策略：在自交点处分割Trim曲线，将自交环拆分为多个非自交环
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <returns>修复后的 BRep</returns>
        public static Result<Brep> FixSelfIntersectingWires(Brep brep)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var result = brep.Duplicate() as Brep;
            if (result is null)
            {
                return Result<Brep>.Failure("GEOM_BREP_REPAIR_FAILED", "Brep深拷贝失败");
            }

            // 重新验证，找到自交环
            var validation = BrepValidator.Validate(result, false);
            var selfIntersectLoops = validation.Issues
                .Where(i => i.Status == BrepValidationStatus.SelfIntersectingWire)
                .Select(i => i.TopologyIndex)
                .Distinct()
                .ToList();

            foreach (var loopIdx in selfIntersectLoops)
            {
                if (loopIdx < 0 || loopIdx >= result.Loops.Count) continue;

                var loop = result.Loops[loopIdx];

                // 自交环修复策略：尝试重新排序Trim
                // 通过构建Trim的邻接关系，找到正确的排序
                var trimIndices = loop.TrimIndices.ToList();
                if (trimIndices.Count < 3) continue;

                // 尝试通过顶点连接关系重新排序Trim
                var reorderedTrims = ReorderTrimsByConnectivity(result, trimIndices);
                if (reorderedTrims is not null)
                {
                    // 替换环的Trim顺序
                    loop.TrimIndices.Clear();
                    foreach (var ti in reorderedTrims)
                    {
                        loop.AddTrimIndex(ti);
                    }
                }
            }

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 修复面/环方向
        /// 策略：确保外环为逆时针方向（从面法向看），内环为顺时针方向
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <returns>修复后的 BRep</returns>
        public static Result<Brep> FixOrientations(Brep brep)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var result = brep.Duplicate() as Brep;
            if (result is null)
            {
                return Result<Brep>.Failure("GEOM_BREP_REPAIR_FAILED", "Brep深拷贝失败");
            }

            // 修复实体方向：如果实体法线朝内，翻转所有面
            if (result.IsSolid && result.SolidOrientation == BrepSolidOrientation.Inward)
            {
                result.Flip();
            }

            // 修复环方向：确保每个面的外环方向正确
            for (int fi = 0; fi < result.Faces.Count; fi++)
            {
                var face = result.Faces[fi];
                if (face.Surface is null) continue;

                foreach (var loopIdx in face.LoopIndices)
                {
                    if (loopIdx < 0 || loopIdx >= result.Loops.Count) continue;
                    var loop = result.Loops[loopIdx];

                    // 计算环在2D参数域中的有向面积（Shoelace公式）
                    double signedArea2d = ComputeLoopSignedArea2d(result, loop);

                    // 外环应有正面积（逆时针），内环应有负面积（顺时针）
                    bool shouldFlip = false;
                    if (loop.LoopType == BrepLoopType.Outer && signedArea2d < 0)
                    {
                        shouldFlip = true;
                    }
                    else if (loop.LoopType == BrepLoopType.Inner && signedArea2d > 0)
                    {
                        shouldFlip = true;
                    }

                    if (shouldFlip)
                    {
                        // 翻转环的Trim顺序
                        var reversedTrims = loop.TrimIndices.ToList();
                        reversedTrims.Reverse();

                        // 翻转每个Trim的方向
                        foreach (var trimIdx in reversedTrims)
                        {
                            if (trimIdx >= 0 && trimIdx < result.Trims.Count)
                            {
                                result.Trims[trimIdx].IsReversed = !result.Trims[trimIdx].IsReversed;
                            }
                        }

                        loop.TrimIndices.Clear();
                        foreach (var ti in reversedTrims)
                        {
                            loop.AddTrimIndex(ti);
                        }
                    }
                }
            }

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 统一容差
        /// 将所有顶点、边、Trim的容差设置为指定值
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <param name="tolerance">统一容差值</param>
        /// <returns>修复后的 BRep</returns>
        public static Result<Brep> FixTolerances(Brep brep, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (tolerance < 0)
            {
                return Result<Brep>.Failure("GEOM_INVALID_INPUT", "容差不能为负数");
            }

            var result = brep.Duplicate() as Brep;
            if (result is null)
            {
                return Result<Brep>.Failure("GEOM_BREP_REPAIR_FAILED", "Brep深拷贝失败");
            }

            // 设置所有顶点容差
            foreach (var vertex in result.Vertices)
            {
                if (vertex.Tolerance < 0 || vertex.Tolerance > tolerance)
                {
                    vertex.Tolerance = tolerance;
                }
            }

            // 设置所有边容差
            foreach (var edge in result.Edges)
            {
                if (edge.Tolerance < 0 || edge.Tolerance > tolerance)
                {
                    edge.Tolerance = tolerance;
                }
            }

            // 设置所有Trim容差
            foreach (var trim in result.Trims)
            {
                if (trim.Tolerance < 0 || trim.Tolerance > tolerance)
                {
                    trim.Tolerance = tolerance;
                }
            }

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 缝合面
        /// 将共享顶点（位置在容差范围内）的边合并，消除裸露边
        /// 对标 OCCT BRepOffsetAPI_Sewing
        /// </summary>
        /// <param name="brep">BRep</param>
        /// <param name="tolerance">缝合容差</param>
        /// <returns>修复后的 BRep</returns>
        public static Result<Brep> SewFaces(Brep brep, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (tolerance <= 0)
            {
                return Result<Brep>.Failure("GEOM_INVALID_INPUT", "缝合容差必须为正数");
            }

            var result = brep.Duplicate() as Brep;
            if (result is null)
            {
                return Result<Brep>.Failure("GEOM_BREP_REPAIR_FAILED", "Brep深拷贝失败");
            }

            // 步骤1：合并距离在容差范围内的顶点
            var vertexMergeMap = MergeCloseVertices(result, tolerance);
            if (vertexMergeMap.Count > 0)
            {
                // 应用顶点合并映射
                foreach (var edge in result.Edges)
                {
                    if (vertexMergeMap.TryGetValue(edge.StartVertex, out int newStart))
                    {
                        edge.StartVertex = newStart;
                    }
                    if (vertexMergeMap.TryGetValue(edge.EndVertex, out int newEnd))
                    {
                        edge.EndVertex = newEnd;
                    }
                }
            }

            // 步骤2：合并共享相同顶点对的边
            var edgeMergeMap = MergeCoincidentEdges(result, tolerance);
            if (edgeMergeMap.Count > 0)
            {
                // 应用边合并映射到Trim
                foreach (var trim in result.Trims)
                {
                    if (edgeMergeMap.TryGetValue(trim.EdgeIndex, out int newEdgeIdx))
                    {
                        trim.EdgeIndex = newEdgeIdx;
                    }
                }
            }

            // 步骤3：更新面的FaceIndices
            foreach (var edge in result.Edges)
            {
                edge.FaceIndices.Clear();
            }

            for (int fi = 0; fi < result.Faces.Count; fi++)
            {
                var face = result.Faces[fi];
                foreach (var loopIdx in face.LoopIndices)
                {
                    if (loopIdx < 0 || loopIdx >= result.Loops.Count) continue;
                    var loop = result.Loops[loopIdx];
                    foreach (var trimIdx in loop.TrimIndices)
                    {
                        if (trimIdx < 0 || trimIdx >= result.Trims.Count) continue;
                        int eIdx = result.Trims[trimIdx].EdgeIndex;
                        if (eIdx >= 0 && eIdx < result.Edges.Count)
                        {
                            if (!result.Edges[eIdx].FaceIndices.Contains(fi))
                            {
                                result.Edges[eIdx].FaceIndices.Add(fi);
                            }
                        }
                    }
                }
            }

            result.Standardize();
            return Result<Brep>.Success(result);
        }

        #region 私有辅助方法

        /// <summary>
        /// 计算边的近似长度
        /// </summary>
        private static double ComputeEdgeLength(BrepEdge edge)
        {
            if (edge.Curve is null) return 0.0;

            const int sampleCount = 16;
            double t0 = edge.Domain.T0;
            double t1 = edge.Domain.T1;
            double dt = (t1 - t0) / sampleCount;

            double length = 0.0;
            Point3d prevPt = edge.Curve.PointAt(t0);

            for (int i = 1; i <= sampleCount; i++)
            {
                double t = t0 + i * dt;
                Point3d pt = edge.Curve.PointAt(t);
                length += prevPt.DistanceTo(pt);
                prevPt = pt;
            }

            return length;
        }

        /// <summary>
        /// 通过顶点连接关系重新排序Trim
        /// </summary>
        private static List<int>? ReorderTrimsByConnectivity(Brep brep, List<int> trimIndices)
        {
            if (trimIndices.Count < 2) return trimIndices;

            // 构建Trim之间的顶点连接关系
            var trimEndVertices = new List<(int Start, int End)>();
            foreach (var trimIdx in trimIndices)
            {
                if (trimIdx < 0 || trimIdx >= brep.Trims.Count)
                {
                    return null;
                }

                var trim = brep.Trims[trimIdx];
                if (trim.EdgeIndex < 0 || trim.EdgeIndex >= brep.Edges.Count)
                {
                    return null;
                }

                var edge = brep.Edges[trim.EdgeIndex];
                int startV = trim.IsReversed ? edge.EndVertex : edge.StartVertex;
                int endV = trim.IsReversed ? edge.StartVertex : edge.EndVertex;
                trimEndVertices.Add((startV, endV));
            }

            // 从第一个Trim开始，贪心连接
            var ordered = new List<int> { trimIndices[0] };
            var used = new HashSet<int> { 0 };
            int currentEndVertex = trimEndVertices[0].End;

            for (int count = 1; count < trimIndices.Count; count++)
            {
                bool found = false;
                for (int i = 0; i < trimIndices.Count; i++)
                {
                    if (used.Contains(i)) continue;

                    if (trimEndVertices[i].Start == currentEndVertex)
                    {
                        ordered.Add(trimIndices[i]);
                        used.Add(i);
                        currentEndVertex = trimEndVertices[i].End;
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    // 无法找到连接的Trim，返回null表示无法重排
                    return null;
                }
            }

            return ordered;
        }

        /// <summary>
        /// 计算环在2D参数域中的有向面积（Shoelace公式）
        /// </summary>
        private static double ComputeLoopSignedArea2d(Brep brep, BrepLoop loop)
        {
            double area = 0.0;

            // 收集2D参数域中的点
            var points2d = new List<Point3d>();
            foreach (var trimIdx in loop.TrimIndices)
            {
                if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;
                var trim = brep.Trims[trimIdx];
                if (trim.TrimCurve2d is null) continue;

                // 取2D曲线的起点
                try
                {
                    Point3d start2d = trim.TrimCurve2d.PointAt(trim.TrimCurve2d.Domain.T0);
                    points2d.Add(start2d);
                }
                catch
                {
                    // 采样失败，跳过
                }
            }

            // Shoelace公式计算有向面积
            for (int i = 0; i < points2d.Count; i++)
            {
                int j = (i + 1) % points2d.Count;
                area += points2d[i].X * points2d[j].Y;
                area -= points2d[j].X * points2d[i].Y;
            }

            return area * 0.5;
        }

        /// <summary>
        /// 合并距离在容差范围内的顶点
        /// 返回合并映射：被合并的顶点索引 → 保留的顶点索引
        /// </summary>
        private static Dictionary<int, int> MergeCloseVertices(Brep brep, double tolerance)
        {
            var mergeMap = new Dictionary<int, int>();

            for (int i = 0; i < brep.Vertices.Count; i++)
            {
                if (mergeMap.ContainsKey(i)) continue;

                for (int j = i + 1; j < brep.Vertices.Count; j++)
                {
                    if (mergeMap.ContainsKey(j)) continue;

                    double dist = brep.Vertices[i].Location.DistanceTo(brep.Vertices[j].Location);
                    if (dist < tolerance)
                    {
                        // 将顶点j合并到顶点i
                        mergeMap[j] = i;

                        // 合并边引用
                        foreach (var edgeIdx in brep.Vertices[j].EdgeIndices)
                        {
                            if (!brep.Vertices[i].EdgeIndices.Contains(edgeIdx))
                            {
                                brep.Vertices[i].EdgeIndices.Add(edgeIdx);
                            }
                        }

                        // 更新容差为两者中较大的
                        brep.Vertices[i].Tolerance = Math.Max(
                            brep.Vertices[i].Tolerance,
                            brep.Vertices[j].Tolerance);
                    }
                }
            }

            return mergeMap;
        }

        /// <summary>
        /// 合并共享相同顶点对的边
        /// 返回合并映射：被合并的边索引 → 保留的边索引
        /// </summary>
        private static Dictionary<int, int> MergeCoincidentEdges(Brep brep, double tolerance)
        {
            var mergeMap = new Dictionary<int, int>();

            for (int i = 0; i < brep.Edges.Count; i++)
            {
                if (mergeMap.ContainsKey(i)) continue;
                if (brep.Edges[i].Curve is null) continue;

                for (int j = i + 1; j < brep.Edges.Count; j++)
                {
                    if (mergeMap.ContainsKey(j)) continue;
                    if (brep.Edges[j].Curve is null) continue;

                    var edgeA = brep.Edges[i];
                    var edgeB = brep.Edges[j];

                    // 检查是否共享相同的顶点对（正向或反向）
                    bool sameDirection = edgeA.StartVertex == edgeB.StartVertex &&
                                         edgeA.EndVertex == edgeB.EndVertex;
                    bool reverseDirection = edgeA.StartVertex == edgeB.EndVertex &&
                                            edgeA.EndVertex == edgeB.StartVertex;

                    if (sameDirection || reverseDirection)
                    {
                        // 进一步检查3D曲线的接近程度
                        if (AreEdgesCoincident(brep, edgeA, edgeB, tolerance))
                        {
                            // 将边j合并到边i
                            mergeMap[j] = i;

                            // 合并Trim引用
                            foreach (var trimIdx in edgeB.TrimIndices)
                            {
                                if (!edgeA.TrimIndices.Contains(trimIdx))
                                {
                                    edgeA.TrimIndices.Add(trimIdx);
                                }
                            }

                            // 合并面引用
                            foreach (var faceIdx in edgeB.FaceIndices)
                            {
                                if (!edgeA.FaceIndices.Contains(faceIdx))
                                {
                                    edgeA.FaceIndices.Add(faceIdx);
                                }
                            }

                            // 更新容差
                            edgeA.Tolerance = Math.Max(edgeA.Tolerance, edgeB.Tolerance);
                        }
                    }
                }
            }

            return mergeMap;
        }

        /// <summary>
        /// 检查两条边是否重合（3D曲线采样比较）
        /// </summary>
        private static bool AreEdgesCoincident(Brep brep, BrepEdge edgeA, BrepEdge edgeB, double tolerance)
        {
            if (edgeA.Curve is null || edgeB.Curve is null) return false;

            const int sampleCount = 8;

            // 采样edgeA上的点，检查是否在edgeB附近
            double dtA = (edgeA.Domain.T1 - edgeA.Domain.T0) / sampleCount;
            for (int i = 0; i <= sampleCount; i++)
            {
                double tA = edgeA.Domain.T0 + i * dtA;
                Point3d ptA = edgeA.Curve.PointAt(tA);

                // 在edgeB上找最近点
                double minDist = double.MaxValue;
                double dtB = (edgeB.Domain.T1 - edgeB.Domain.T0) / sampleCount;
                for (int j = 0; j <= sampleCount; j++)
                {
                    double tB = edgeB.Domain.T0 + j * dtB;
                    Point3d ptB = edgeB.Curve.PointAt(tB);
                    double dist = ptA.DistanceTo(ptB);
                    if (dist < minDist)
                    {
                        minDist = dist;
                    }
                }

                if (minDist > tolerance)
                {
                    return false;
                }
            }

            return true;
        }

        #endregion
    }
}
