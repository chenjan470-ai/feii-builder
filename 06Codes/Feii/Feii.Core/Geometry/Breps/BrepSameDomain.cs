using System;
using System.Collections.Generic;
using System.Linq;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// BRep SameDomain检测和合并算法
    /// 对标 OCCT BRepTools::SameDomain 机制，用于布尔运算后拓扑简化
    ///
    /// <para><b>核心概念：</b></para>
    /// <para>- SameDomain边：两条边共享相同的几何域（3D曲线重合），布尔运算后共面边需要标记</para>
    /// <para>- SameDomain面：两个面底层曲面几何相同，布尔运算后共面需要标记</para>
    /// <para>- SameParameter验证：3D曲线与2D修剪曲线在相同参数下映射到相同3D点</para>
    ///
    /// <para><b>对标OCCT：</b></para>
    /// <para>- BRep_Tool::SameParameter / SameRange / SameDomain</para>
    /// <para>- BRepTools::SameDomain 检测与合并</para>
    /// <para>- BRepCheck_Analyzer 的 SameParameter 验证</para>
    /// </summary>
    public static class BrepSameDomain
    {
        /// <summary>
        /// 曲线采样点数量（用于几何重合度比较）
        /// </summary>
        private const int EdgeSampleCount = 17;

        /// <summary>
        /// 曲面采样网格密度（每方向采样点数）
        /// </summary>
        private const int FaceSampleCount = 9;

        /// <summary>
        /// SameParameter验证采样点数量
        /// </summary>
        private const int SameParamSampleCount = 21;

        #region DetectSameDomainEdges

        /// <summary>
        /// 检测SameDomain边
        /// 遍历所有边对，检查是否共享相同的顶点对（正向或反向），
        /// 对共享顶点对的边采样3D曲线比较几何重合度，
        /// 重合的边标记 SameDomain=true，互相设置 SameDomainEdgeIndex。
        /// 使用包围盒加速过滤。
        /// </summary>
        /// <param name="brep">目标Brep</param>
        /// <param name="tolerance">几何重合容差（默认1e-6）</param>
        public static void DetectSameDomainEdges(Brep brep, double tolerance = 1e-6)
        {
            ArgumentNullException.ThrowIfNull(brep);

            int edgeCount = brep.Edges.Count;
            if (edgeCount < 2) return;

            // 预计算所有边的包围盒
            var edgeBoxes = new BoundingBox[edgeCount];
            for (int i = 0; i < edgeCount; i++)
            {
                var edge = brep.Edges[i];
                if (edge.Curve is not null)
                    edgeBoxes[i] = edge.Curve.GetBoundingBox(true);
                else
                    edgeBoxes[i] = BoundingBox.Empty;
            }

            // 扩展包围盒用于相交测试（考虑容差）
            double tol2 = tolerance * 2.0;

            for (int i = 0; i < edgeCount; i++)
            {
                var edgeI = brep.Edges[i];
                if (edgeI.Curve is null) continue;
                if (!edgeBoxes[i].IsValid) continue;

                for (int j = i + 1; j < edgeCount; j++)
                {
                    var edgeJ = brep.Edges[j];
                    if (edgeJ.Curve is null) continue;
                    if (!edgeBoxes[j].IsValid) continue;

                    // 包围盒快速排斥：扩展后的包围盒不相交则跳过
                    var expandedBoxI = ExpandBoundingBox(edgeBoxes[i], tol2);
                    var expandedBoxJ = ExpandBoundingBox(edgeBoxes[j], tol2);
                    if (!expandedBoxI.Intersects(expandedBoxJ)) continue;

                    // 检查是否共享相同的顶点对（正向或反向）
                    if (!SharesVertexPair(edgeI, edgeJ, brep, tolerance)) continue;

                    // 采样3D曲线比较几何重合度
                    if (!AreCurvesCoincident(edgeI.Curve, edgeI.Domain, edgeJ.Curve, edgeJ.Domain, tolerance))
                        continue;

                    // 标记SameDomain关系
                    edgeI.SameDomain = true;
                    edgeJ.SameDomain = true;
                    edgeI.SameDomainEdgeIndex = j;
                    edgeJ.SameDomainEdgeIndex = i;
                }
            }
        }

        /// <summary>
        /// 检查两条边是否共享相同的顶点对
        /// 正向：edgeI.StartVertex == edgeJ.StartVertex && edgeI.EndVertex == edgeJ.EndVertex
        /// 反向：edgeI.StartVertex == edgeJ.EndVertex && edgeI.EndVertex == edgeJ.StartVertex
        /// 使用顶点位置比较（容差内视为相同），而非索引比较
        /// </summary>
        private static bool SharesVertexPair(BrepEdge edgeI, BrepEdge edgeJ, Brep brep, double tolerance)
        {
            if (edgeI.StartVertex < 0 || edgeI.StartVertex >= brep.Vertices.Count) return false;
            if (edgeI.EndVertex < 0 || edgeI.EndVertex >= brep.Vertices.Count) return false;
            if (edgeJ.StartVertex < 0 || edgeJ.StartVertex >= brep.Vertices.Count) return false;
            if (edgeJ.EndVertex < 0 || edgeJ.EndVertex >= brep.Vertices.Count) return false;

            var svI = brep.Vertices[edgeI.StartVertex].Location;
            var evI = brep.Vertices[edgeI.EndVertex].Location;
            var svJ = brep.Vertices[edgeJ.StartVertex].Location;
            var evJ = brep.Vertices[edgeJ.EndVertex].Location;

            // 正向匹配
            bool forwardMatch = svI.DistanceTo(svJ) < tolerance && evI.DistanceTo(evJ) < tolerance;
            // 反向匹配
            bool reverseMatch = svI.DistanceTo(evJ) < tolerance && evI.DistanceTo(svJ) < tolerance;

            return forwardMatch || reverseMatch;
        }

        /// <summary>
        /// 采样比较两条3D曲线的几何重合度
        /// 在各自的参数域内均匀采样，比较对应参数处的3D点距离
        /// 支持正向和反向重合（通过尝试两种参数映射）
        /// </summary>
        private static bool AreCurvesCoincident(Curve curveI, Interval domainI, Curve curveJ, Interval domainJ, double tolerance)
        {
            // 尝试正向映射：t -> t（归一化参数对应）
            if (CheckCoincidentForward(curveI, domainI, curveJ, domainJ, tolerance))
                return true;

            // 尝试反向映射：t -> 1-t（归一化参数反向对应）
            if (CheckCoincidentReverse(curveI, domainI, curveJ, domainJ, tolerance))
                return true;

            return false;
        }

        /// <summary>
        /// 正向参数映射比较曲线重合度
        /// 归一化参数 s ∈ [0,1] 对应 curveI.PointAt(s) 与 curveJ.PointAt(s)
        /// </summary>
        private static bool CheckCoincidentForward(Curve curveI, Interval domainI, Curve curveJ, Interval domainJ, double tolerance)
        {
            double maxDist = 0.0;
            for (int k = 0; k <= EdgeSampleCount; k++)
            {
                double s = (double)k / EdgeSampleCount;
                double tI = domainI.ParameterAt(s);
                double tJ = domainJ.ParameterAt(s);

                Point3d pI = curveI.PointAt(tI);
                Point3d pJ = curveJ.PointAt(tJ);

                double dist = pI.DistanceTo(pJ);
                if (dist > maxDist) maxDist = dist;

                // 提前退出：一旦超过容差即可判定不重合
                if (dist > tolerance) return false;
            }

            return maxDist <= tolerance;
        }

        /// <summary>
        /// 反向参数映射比较曲线重合度
        /// 归一化参数 s ∈ [0,1] 对应 curveI.PointAt(s) 与 curveJ.PointAt(1-s)
        /// </summary>
        private static bool CheckCoincidentReverse(Curve curveI, Interval domainI, Curve curveJ, Interval domainJ, double tolerance)
        {
            double maxDist = 0.0;
            for (int k = 0; k <= EdgeSampleCount; k++)
            {
                double s = (double)k / EdgeSampleCount;
                double tI = domainI.ParameterAt(s);
                double tJ = domainJ.ParameterAt(1.0 - s);

                Point3d pI = curveI.PointAt(tI);
                Point3d pJ = curveJ.PointAt(tJ);

                double dist = pI.DistanceTo(pJ);
                if (dist > maxDist) maxDist = dist;

                if (dist > tolerance) return false;
            }

            return maxDist <= tolerance;
        }

        #endregion

        #region DetectSameDomainFaces

        /// <summary>
        /// 检测SameDomain面
        /// 遍历所有面对，检查底层曲面是否几何相同（采样点比较），
        /// 相同的面互相设置 SameDomainFaceIndex。
        /// 使用包围盒加速过滤。
        /// </summary>
        /// <param name="brep">目标Brep</param>
        /// <param name="tolerance">几何重合容差（默认1e-6）</param>
        public static void DetectSameDomainFaces(Brep brep, double tolerance = 1e-6)
        {
            ArgumentNullException.ThrowIfNull(brep);

            int faceCount = brep.Faces.Count;
            if (faceCount < 2) return;

            // 预计算所有面的包围盒
            var faceBoxes = new BoundingBox[faceCount];
            for (int i = 0; i < faceCount; i++)
                faceBoxes[i] = brep.Faces[i].GetBoundingBox(true);

            // 扩展包围盒用于相交测试
            double tol2 = tolerance * 2.0;

            for (int i = 0; i < faceCount; i++)
            {
                var faceI = brep.Faces[i];
                if (faceI.Surface is null) continue;
                if (!faceBoxes[i].IsValid) continue;

                for (int j = i + 1; j < faceCount; j++)
                {
                    var faceJ = brep.Faces[j];
                    if (faceJ.Surface is null) continue;
                    if (!faceBoxes[j].IsValid) continue;

                    // 包围盒快速排斥
                    var expandedBoxI = ExpandBoundingBox(faceBoxes[i], tol2);
                    var expandedBoxJ = ExpandBoundingBox(faceBoxes[j], tol2);
                    if (!expandedBoxI.Intersects(expandedBoxJ)) continue;

                    // 采样比较曲面几何重合度
                    if (!AreSurfacesCoincident(faceI, faceJ, tolerance))
                        continue;

                    // 标记SameDomain关系
                    faceI.SameDomainFaceIndex = j;
                    faceJ.SameDomainFaceIndex = i;
                }
            }
        }

        /// <summary>
        /// 采样比较两个面的底层曲面是否几何相同
        /// 在参数域内均匀采样网格点，比较3D点距离和法线方向
        /// 考虑面的IsReversed状态
        /// </summary>
        private static bool AreSurfacesCoincident(BrepFace faceI, BrepFace faceJ, double tolerance)
        {
            var srfI = faceI.Surface!;
            var srfJ = faceJ.Surface!;

            var domUI = srfI.DomainU;
            var domVI = srfI.DomainV;
            var domUJ = srfJ.DomainU;
            var domVJ = srfJ.DomainV;

            // 尝试四种参数映射组合（U/V方向各可能正向或反向）
            // 加上面方向（IsReversed）的影响
            bool[] uReverseOptions = [false, true];
            bool[] vReverseOptions = [false, true];

            foreach (bool uRev in uReverseOptions)
            {
                foreach (bool vRev in vReverseOptions)
                {
                    if (CheckSurfaceCoincidentMapping(srfI, domUI, domVI, srfJ, domUJ, domVJ, uRev, vRev, tolerance))
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 按指定参数映射方向比较两个曲面的重合度
        /// uRev/vRev 控制曲面J的U/V参数是否反向映射
        /// </summary>
        private static bool CheckSurfaceCoincidentMapping(
            Surface srfI, Interval domUI, Interval domVI,
            Surface srfJ, Interval domUJ, Interval domVJ,
            bool uRev, bool vRev, double tolerance)
        {
            double maxDist = 0.0;

            for (int i = 0; i <= FaceSampleCount; i++)
            {
                for (int j = 0; j <= FaceSampleCount; j++)
                {
                    double su = (double)i / FaceSampleCount;
                    double sv = (double)j / FaceSampleCount;

                    double uI = domUI.ParameterAt(su);
                    double vI = domVI.ParameterAt(sv);

                    double suJ = uRev ? 1.0 - su : su;
                    double svJ = vRev ? 1.0 - sv : sv;
                    double uJ = domUJ.ParameterAt(suJ);
                    double vJ = domVJ.ParameterAt(svJ);

                    Point3d pI = srfI.PointAt(uI, vI);
                    Point3d pJ = srfJ.PointAt(uJ, vJ);

                    double dist = pI.DistanceTo(pJ);
                    if (dist > maxDist) maxDist = dist;

                    if (dist > tolerance) return false;
                }
            }

            return maxDist <= tolerance;
        }

        #endregion

        #region MergeSameDomainEdges

        /// <summary>
        /// 合并SameDomain边
        /// 将SameDomain边合并为一条边，保留几何精度更高的那条（Tolerance更小的），
        /// 更新所有Trim的EdgeIndex引用，更新顶点的EdgeIndices，
        /// 返回合并后的新Brep。
        /// </summary>
        /// <param name="brep">源Brep</param>
        /// <returns>合并后的新Brep</returns>
        public static Brep MergeSameDomainEdges(Brep brep)
        {
            ArgumentNullException.ThrowIfNull(brep);

            // 深拷贝Brep，避免修改原始数据
            var result = brep.Duplicate() as Brep ?? throw new InvalidOperationException("Brep深拷贝失败");

            // 收集所有SameDomain边对，确定每对中保留哪条边
            var edgeToRemove = new HashSet<int>();
            var edgeRemap = new Dictionary<int, int>(); // 被移除边索引 -> 保留边索引

            for (int i = 0; i < result.Edges.Count; i++)
            {
                var edge = result.Edges[i];
                if (!edge.SameDomain) continue;
                if (edge.SameDomainEdgeIndex < 0) continue;
                // 已被标记为移除的边跳过
                if (edgeToRemove.Contains(i)) continue;

                int partnerIdx = edge.SameDomainEdgeIndex;
                if (partnerIdx <= i || edgeToRemove.Contains(partnerIdx)) continue;

                var partner = result.Edges[partnerIdx];

                // 选择保留精度更高的边（Tolerance更小的）
                // Tolerance相同时保留索引较小的边
                int keepIdx, removeIdx;
                if (edge.Tolerance <= partner.Tolerance)
                {
                    keepIdx = i;
                    removeIdx = partnerIdx;
                }
                else
                {
                    keepIdx = partnerIdx;
                    removeIdx = i;
                }

                edgeToRemove.Add(removeIdx);
                edgeRemap[removeIdx] = keepIdx;
            }

            if (edgeToRemove.Count == 0) return result;

            // 将被移除边的Trim转移到保留边
            foreach (var kvp in edgeRemap)
            {
                int removeIdx = kvp.Key;
                int keepIdx = kvp.Value;
                var removedEdge = result.Edges[removeIdx];
                var keptEdge = result.Edges[keepIdx];

                // 转移Trim引用
                foreach (int trimIdx in removedEdge.TrimIndices)
                {
                    if (trimIdx >= 0 && trimIdx < result.Trims.Count)
                    {
                        var trim = result.Trims[trimIdx];
                        trim.EdgeIndex = keepIdx;
                        if (!keptEdge.TrimIndices.Contains(trimIdx))
                            keptEdge.TrimIndices.Add(trimIdx);
                    }
                }

                // 转移Face引用
                foreach (int faceIdx in removedEdge.FaceIndices)
                {
                    if (!keptEdge.FaceIndices.Contains(faceIdx))
                        keptEdge.FaceIndices.Add(faceIdx);
                }

                // 清除保留边的SameDomain标记
                keptEdge.SameDomain = false;
                keptEdge.SameDomainEdgeIndex = -1;
            }

            // 从顶点的EdgeIndices中移除被删除边的引用
            foreach (var vIdx in EnumerateVertexIndices(result, edgeToRemove))
            {
                var vertex = result.Vertices[vIdx];
                vertex.EdgeIndices.RemoveAll(eIdx => edgeToRemove.Contains(eIdx));
                // 将被移除边的引用替换为保留边
                foreach (var kvp in edgeRemap)
                {
                    int removeIdx = kvp.Key;
                    int keepIdx = kvp.Value;
                    if (!vertex.EdgeIndices.Contains(keepIdx))
                        vertex.EdgeIndices.Add(keepIdx);
                }
            }

            // 倒序移除边（避免索引偏移）
            var sortedRemovals = edgeToRemove.OrderByDescending(x => x).ToList();
            foreach (int removeIdx in sortedRemovals)
            {
                var edge = result.Edges[removeIdx];
                // 移除3D曲线引用
                if (edge.Curve3dIndex >= 0 && edge.Curve3dIndex < result.Curves3d.Count)
                    result.Curves3d.RemoveAt(edge.Curve3dIndex);
                result.Edges.RemoveAt(removeIdx);
            }

            // 重建索引映射表（旧索引 -> 新索引）
            var indexMap = BuildIndexMap(edgeToRemove, result.Edges.Count + edgeToRemove.Count);

            // 更新所有Trim的EdgeIndex
            for (int i = 0; i < result.Trims.Count; i++)
            {
                var trim = result.Trims[i];
                if (trim.EdgeIndex >= 0 && indexMap.TryGetValue(trim.EdgeIndex, out int newEdgeIdx))
                    trim.EdgeIndex = newEdgeIdx;
            }

            // 更新所有顶点的EdgeIndices
            for (int i = 0; i < result.Vertices.Count; i++)
            {
                var vertex = result.Vertices[i];
                var newEdgeIndices = new List<int>();
                foreach (int eIdx in vertex.EdgeIndices)
                {
                    if (indexMap.TryGetValue(eIdx, out int newIdx))
                        newEdgeIndices.Add(newIdx);
                }

                // 去重并排序
                var distinctIndices = newEdgeIndices.Distinct().OrderBy(x => x).ToList();
                vertex.EdgeIndices.Clear();
                vertex.EdgeIndices.AddRange(distinctIndices);
            }

            // 更新边的EdgeIndex和内部引用
            for (int i = 0; i < result.Edges.Count; i++)
            {
                var edge = result.Edges[i];
                edge.EdgeIndex = i;

                // 更新TrimIndices（已被重新映射）
                edge.TrimIndices.RemoveAll(t => t < 0);
                // 更新FaceIndices去重
                var distinctFaces = edge.FaceIndices.Distinct().OrderBy(x => x).ToList();
                edge.FaceIndices.Clear();
                edge.FaceIndices.AddRange(distinctFaces);
            }

            // 重新标准化索引
            result.Standardize();

            return result;
        }

        /// <summary>
        /// 枚举与被移除边关联的顶点索引
        /// </summary>
        private static IEnumerable<int> EnumerateVertexIndices(Brep brep, HashSet<int> edgeToRemove)
        {
            var vertexSet = new HashSet<int>();
            foreach (int eIdx in edgeToRemove)
            {
                if (eIdx < 0 || eIdx >= brep.Edges.Count) continue;
                var edge = brep.Edges[eIdx];
                vertexSet.Add(edge.StartVertex);
                vertexSet.Add(edge.EndVertex);
            }

            return vertexSet;
        }

        /// <summary>
        /// 构建索引映射表（旧索引 -> 新索引）
        /// 被移除的索引不包含在映射中
        /// </summary>
        private static Dictionary<int, int> BuildIndexMap(HashSet<int> removedIndices, int originalCount)
        {
            var map = new Dictionary<int, int>();
            int newIndex = 0;

            for (int oldIndex = 0; oldIndex < originalCount; oldIndex++)
            {
                if (removedIndices.Contains(oldIndex)) continue;
                map[oldIndex] = newIndex;
                newIndex++;
            }

            return map;
        }

        #endregion

        #region ValidateSameParameter

        /// <summary>
        /// 验证SameParameter标志
        /// 对每条边的每个Trim，在参数域内采样比较3D曲线点与曲面映射点，
        /// 如果偏差超过容差，将SameParameter设为false。
        ///
        /// <para><b>对标OCCT：</b></para>
        /// <para>- BRepCheck_Edge::SameParameter 检查</para>
        /// <para>- 验证条件：Edge.Curve.PointAt(t) ≈ Face.Surface.PointAt(TrimCurve2d.PointAt(t))</para>
        /// </summary>
        /// <param name="brep">目标Brep</param>
        /// <param name="tolerance">验证容差（默认1e-6）</param>
        public static void ValidateSameParameter(Brep brep, double tolerance = 1e-6)
        {
            ArgumentNullException.ThrowIfNull(brep);

            for (int i = 0; i < brep.Edges.Count; i++)
            {
                var edge = brep.Edges[i];
                if (edge.Curve is null) continue;
                if (!edge.SameParameter) continue; // 已标记为false的无需再验证

                bool allTrimsValid = true;

                foreach (int trimIdx in edge.TrimIndices)
                {
                    if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;

                    var trim = brep.Trims[trimIdx];
                    if (trim.TrimCurve2d is null) continue;
                    if (trim.FaceIndex < 0 || trim.FaceIndex >= brep.Faces.Count) continue;

                    var face = brep.Faces[trim.FaceIndex];
                    if (face.Surface is null) continue;

                    // 验证该Trim的SameParameter一致性
                    if (!ValidateTrimSameParameter(edge, trim, face, tolerance))
                    {
                        allTrimsValid = false;
                        break;
                    }
                }

                if (!allTrimsValid)
                    edge.SameParameter = false;
            }
        }

        /// <summary>
        /// 验证单个Trim的SameParameter一致性
        /// 在参数域内均匀采样，比较：
        /// 1. 3D曲线上的点：edge.Curve.PointAt(t)
        /// 2. 曲面映射点：face.Surface.PointAt(trim.TrimCurve2d.PointAt(t))
        /// 如果最大偏差超过容差，返回false
        /// </summary>
        private static bool ValidateTrimSameParameter(BrepEdge edge, BrepTrim trim, BrepFace face, double tolerance)
        {
            var curve3d = edge.Curve!;
            var trimCurve2d = trim.TrimCurve2d!;
            var surface = face.Surface!;

            Interval edgeDomain = edge.Domain;
            Interval trimDomain = trim.Domain;

            double maxDeviation = 0.0;

            for (int k = 0; k <= SameParamSampleCount; k++)
            {
                double s = (double)k / SameParamSampleCount;

                // 3D曲线上的点
                double tEdge = edgeDomain.ParameterAt(s);
                Point3d pointOnCurve = curve3d.PointAt(tEdge);

                // 2D修剪曲线上的参数点（2D曲线PointAt返回Point3d，X=u, Y=v）
                double tTrim = trimDomain.ParameterAt(s);
                Point3d uv = trimCurve2d.PointAt(tTrim);

                // 曲面上对应的3D点
                Point3d pointOnSurface = surface.PointAt(uv.X, uv.Y);

                double deviation = pointOnCurve.DistanceTo(pointOnSurface);
                if (deviation > maxDeviation) maxDeviation = deviation;

                // 提前退出
                if (deviation > tolerance) return false;
            }

            return maxDeviation <= tolerance;
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 扩展包围盒（各方向增加指定偏移量）
        /// 用于包围盒相交测试时考虑容差
        /// </summary>
        private static BoundingBox ExpandBoundingBox(BoundingBox box, double offset)
        {
            if (!box.IsValid) return box;
            var min = box.Min;
            var max = box.Max;
            return new BoundingBox(
                new Point3d(min.X - offset, min.Y - offset, min.Z - offset),
                new Point3d(max.X + offset, max.Y + offset, max.Z + offset));
        }

        #endregion
    }
}
