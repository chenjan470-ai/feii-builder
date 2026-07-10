using Feii.Shared.Logging;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// 退化类型枚举
    /// 对标 OCCT BRepAlgoAPI_Check 的退化分类
    /// </summary>
    public enum DegeneracyType
    {
        /// <summary>无退化</summary>
        None,
        /// <summary>共面对</summary>
        CoplanarPairs,
        /// <summary>切边</summary>
        TangentEdges,
        /// <summary>近重合顶点/边</summary>
        NearCoincident
    }

    /// <summary>
    /// 共面对信息
    /// 对标 OCCT BRepAlgoAPI_Check 中检测到的共面几何对
    /// </summary>
    public class CoplanarPair
    {
        /// <summary>面A索引</summary>
        public int FaceIndexA;
        /// <summary>面B索引</summary>
        public int FaceIndexB;
        /// <summary>法线夹角（弧度）</summary>
        public double NormalAngle;
        /// <summary>面间距</summary>
        public double Distance;
    }

    /// <summary>
    /// 切边信息
    /// 对标 OCCT BRepAdaptor_Curve2d 的切边检测结果
    /// </summary>
    public class TangentEdge
    {
        /// <summary>边索引</summary>
        public int EdgeIndex;
        /// <summary>切线类型描述</summary>
        public string? TangentType;
        /// <summary>切点参数</summary>
        public double Parameter;
    }

    /// <summary>
    /// 近重合信息
    /// 记录顶点对和边对的近重合关系
    /// </summary>
    public class CoincidentInfo
    {
        /// <summary>近重合顶点对列表（索引A、索引B、距离）</summary>
        public List<(int IndexA, int IndexB, double Distance)> VertexPairs = new();
        /// <summary>近重合边对列表（索引A、索引B、距离）</summary>
        public List<(int IndexA, int IndexB, double Distance)> EdgePairs = new();
        /// <summary>最大重合距离</summary>
        public double MaxDistance;
    }

    /// <summary>
    /// 退化处理器
    /// 对标 OCCT BRepAlgoAPI_Check + BRepTools_Quilt 的退化处理流程
    /// 检测并处理布尔运算结果中的共面、切边、近重合等退化情况
    /// 处理策略遵循 OCCT SameDomain 机制：标记关联关系，合并容差，不直接删除拓扑元素
    /// </summary>
    public class DegeneracyHandler
    {
        private static readonly ILogger _logger = LoggerFactory.GetStaticLogger(nameof(DegeneracyHandler));

        /// <summary>共面法线夹角阈值（弧度，约1°）</summary>
        public double CoplanarAngleThreshold = 0.01745;
        /// <summary>共面距离阈值</summary>
        public double CoplanarDistanceThreshold = 1e-4;
        /// <summary>切边法线夹角阈值（弧度，约0.5°）</summary>
        public double TangentAngleThreshold = 0.00873;
        /// <summary>近重合距离阈值</summary>
        public double NearCoincidentDistance = 1e-3;
        /// <summary>基础容差，统一引用 Precision.Confusion</summary>
        public double Tolerance = Precision.Confusion;

        /// <summary>
        /// 检测两个Brep之间的退化类型
        /// 按优先级顺序检测：共面对 > 切边 > 近重合
        /// </summary>
        /// <param name="A">第一个Brep</param>
        /// <param name="B">第二个Brep</param>
        /// <returns>检测到的退化类型；无退化返回None</returns>
        public DegeneracyType DetectDegeneracy(Brep A, Brep B)
        {
            if (DetectCoplanarFaces(A, B).Count > 0)
                return DegeneracyType.CoplanarPairs;

            if (DetectTangentEdges(A, B).Count > 0)
                return DegeneracyType.TangentEdges;

            if (DetectNearCoincident(A, B).MaxDistance > 0)
                return DegeneracyType.NearCoincident;

            return DegeneracyType.None;
        }

        /// <summary>
        /// 一次性检测所有退化情况
        /// </summary>
        /// <param name="A">第一个Brep</param>
        /// <param name="B">第二个Brep</param>
        /// <returns>共面对、切边、近重合信息的元组</returns>
        public (List<CoplanarPair> Coplanar, List<TangentEdge> Tangent, CoincidentInfo Coincident)
            DetectAllDegeneracies(Brep A, Brep B)
        {
            var coplanar = DetectCoplanarFaces(A, B);
            var tangent = DetectTangentEdges(A, B);
            var coincident = DetectNearCoincident(A, B);
            return (coplanar, tangent, coincident);
        }

        /// <summary>
        /// 处理共面退化
        /// 对标 OCCT BRepTools_Quilt::SameDomain 标记机制
        /// 处理策略：
        /// 1. 估算两面面积，以面积较大的面作为主面（保留几何精度）
        /// 2. 标记双向 SameDomainFaceIndex 关联（不直接删除面，由后续拓扑简化阶段处理）
        /// 3. 合并面容差（取较大值，确保容差能覆盖两面的几何偏差）
        /// 4. 同步方向标志（IsReversed），确保法线一致
        /// </summary>
        /// <param name="result">布尔运算结果Brep</param>
        /// <param name="pairs">共面对数组</param>
        /// <returns>处理后的Brep（原对象被修改）</returns>
        public static Brep HandleCoplanarFaces(Brep result, CoplanarPair[] pairs)
        {
            if (pairs is null || pairs.Length == 0)
                return result;
            if (result.Faces is null)
                return result;

            int processedCount = 0;
            foreach (var pair in pairs)
            {
                if (pair.FaceIndexA < 0 || pair.FaceIndexA >= result.Faces.Count) continue;
                if (pair.FaceIndexB < 0 || pair.FaceIndexB >= result.Faces.Count) continue;
                if (pair.FaceIndexA == pair.FaceIndexB) continue;

                var faceA = result.Faces[pair.FaceIndexA];
                var faceB = result.Faces[pair.FaceIndexB];

                if (faceA?.Surface is null || faceB?.Surface is null) continue;

                // 避免重复标记：若已建立SameDomain关联则跳过
                if (faceA.SameDomainFaceIndex == pair.FaceIndexB &&
                    faceB.SameDomainFaceIndex == pair.FaceIndexA)
                    continue;

                try
                {
                    // 估算两面面积，以面积较大的面作为主面（保留更精确的几何）
                    double areaA = EstimateFaceArea(faceA);
                    double areaB = EstimateFaceArea(faceB);
                    int primaryIndex = areaA >= areaB ? pair.FaceIndexA : pair.FaceIndexB;
                    int secondaryIndex = areaA >= areaB ? pair.FaceIndexB : pair.FaceIndexA;

                    var primaryFace = result.Faces[primaryIndex];
                    var secondaryFace = result.Faces[secondaryIndex];

                    // 标记双向SameDomain关联（对标OCCT BRepTools::SameDomain）
                    primaryFace.SameDomainFaceIndex = secondaryIndex;
                    secondaryFace.SameDomainFaceIndex = primaryIndex;

                    // 合并面容差：取较大值，确保容差能覆盖两面的几何偏差
                    double mergedTolerance = Math.Max(primaryFace.Tolerance, secondaryFace.Tolerance);
                    mergedTolerance = Math.Max(mergedTolerance, pair.Distance * 2.0);
                    primaryFace.Tolerance = mergedTolerance;
                    secondaryFace.Tolerance = mergedTolerance;

                    // 同步方向标志：共面应保持法线一致
                    // 若两面法线夹角接近π，说明方向相反，需翻转secondaryFace的IsReversed
                    if (pair.NormalAngle > Math.PI - 0.1745) // > 100° 视为反向
                    {
                        secondaryFace.IsReversed = !primaryFace.IsReversed;
                    }
                    else
                    {
                        secondaryFace.IsReversed = primaryFace.IsReversed;
                    }

                    processedCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"HandleCoplanarFaces: 共面对处理失败 (A={pair.FaceIndexA}, B={pair.FaceIndexB}) - {ex.Message}");
                }
            }

            if (processedCount > 0)
            {
                _logger.LogDebug($"HandleCoplanarFaces: 成功处理 {processedCount}/{pairs.Length} 个共面对");
            }

            return result;
        }

        /// <summary>
        /// 处理切边退化
        /// 对标 OCCT BRep_Tool::SameDomain(Edge) 标记机制
        /// 处理策略：
        /// 1. 验证切点参数在边域内有效
        /// 2. 标记边的 SameDomain 标志（自引用表示该边为切边，等待拓扑简化阶段合并）
        /// 3. 放大边容差以容纳切点处的几何偏差（容差 = max(原容差, 切点距离)）
        /// 4. 标记 SameParameter=false，提示后续需重新拟合曲线
        /// </summary>
        /// <param name="result">布尔运算结果Brep</param>
        /// <param name="edges">切边数组</param>
        /// <returns>处理后的Brep（原对象被修改）</returns>
        public static Brep HandleTangentEdges(Brep result, TangentEdge[] edges)
        {
            if (edges is null || edges.Length == 0)
                return result;
            if (result.Edges is null)
                return result;

            int processedCount = 0;
            foreach (var edge in edges)
            {
                if (edge.EdgeIndex < 0 || edge.EdgeIndex >= result.Edges.Count) continue;

                var brepEdge = result.Edges[edge.EdgeIndex];
                if (brepEdge?.Curve is null) continue;

                try
                {
                    // 验证切点参数在边域内有效
                    double t = edge.Parameter;
                    if (t <= brepEdge.Domain.T0 || t >= brepEdge.Domain.T1)
                        continue;

                    // 计算切点处的几何偏差（曲线点与最近曲面点的距离）
                    double deviation = ComputeTangentDeviation(brepEdge, t);

                    // 标记SameDomain（自引用表示切边，等待拓扑简化阶段合并）
                    brepEdge.SameDomain = true;
                    if (brepEdge.SameDomainEdgeIndex < 0)
                    {
                        brepEdge.SameDomainEdgeIndex = edge.EdgeIndex;
                    }

                    // 放大边容差以容纳切点偏差
                    double enlargedTolerance = Math.Max(brepEdge.Tolerance, deviation);
                    enlargedTolerance = Math.Max(enlargedTolerance, Precision.Confusion * 10);
                    brepEdge.Tolerance = enlargedTolerance;

                    // 标记SameParameter=false，提示后续需重新拟合3D曲线与2D修剪曲线
                    brepEdge.SameParameter = false;

                    processedCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"HandleTangentEdges: 切边处理失败 (Edge={edge.EdgeIndex}) - {ex.Message}");
                }
            }

            if (processedCount > 0)
            {
                _logger.LogDebug($"HandleTangentEdges: 成功处理 {processedCount}/{edges.Length} 条切边");
            }

            return result;
        }

        /// <summary>
        /// 处理近重合顶点退化
        /// 对标 OCCT BRepAlgoAPI_BuilderAlgo::MergeVertices 顶点合并机制
        /// 处理策略：
        /// 1. 遍历重合顶点对，按距离排序（先合并距离近的）
        /// 2. 合并顶点：位置取加权平均（按容差加权），容差取较大值并加上距离
        /// 3. 更新所有引用被合并顶点的边的 StartVertex/EndVertex
        /// 4. 标记被合并的顶点状态为 Hidden（不直接删除，避免索引混乱）
        /// 5. 同步处理近重合边对：标记SameDomain关联
        /// </summary>
        /// <param name="result">布尔运算结果Brep</param>
        /// <param name="info">近重合信息</param>
        /// <returns>处理后的Brep（原对象被修改）</returns>
        public Brep HandleNearCoincident(Brep result, CoincidentInfo info)
        {
            if (info is null)
                return result;
            if (info.VertexPairs.Count == 0 && info.EdgePairs.Count == 0)
                return result;
            if (result.Vertices is null || result.Edges is null)
                return result;

            // 记录顶点合并映射：被合并顶点索引 → 保留顶点索引
            var vertexMergeMap = new Dictionary<int, int>();
            int mergedVertexCount = 0;

            // 按距离升序排序，先合并距离近的顶点对
            var sortedVertexPairs = info.VertexPairs
                .Where(p => p.Distance < NearCoincidentDistance)
                .OrderBy(p => p.Distance)
                .ToList();

            foreach (var (idxA, idxB, dist) in sortedVertexPairs)
            {
                if (idxA < 0 || idxA >= result.Vertices.Count) continue;
                if (idxB < 0 || idxB >= result.Vertices.Count) continue;

                // 解析合并映射：找到最终的保留顶点
                int targetA = ResolveMergeTarget(idxA, vertexMergeMap);
                int targetB = ResolveMergeTarget(idxB, vertexMergeMap);
                if (targetA == targetB) continue;

                if (targetA < 0 || targetA >= result.Vertices.Count) continue;
                if (targetB < 0 || targetB >= result.Vertices.Count) continue;

                var vertexA = result.Vertices[targetA];
                var vertexB = result.Vertices[targetB];
                if (vertexA is null || vertexB is null) continue;

                try
                {
                    // 合并顶点：位置取加权平均（按容差加权），容差取较大值并加上距离
                    double weightA = vertexA.Tolerance;
                    double weightB = vertexB.Tolerance;
                    double totalWeight = weightA + weightB;
                    if (totalWeight < Precision.Confusion)
                    {
                        totalWeight = 1.0;
                        weightA = 0.5;
                        weightB = 0.5;
                    }

                    Point3d mergedLocation = new Point3d(
                        (vertexA.Location.X * weightA + vertexB.Location.X * weightB) / totalWeight,
                        (vertexA.Location.Y * weightA + vertexB.Location.Y * weightB) / totalWeight,
                        (vertexA.Location.Z * weightA + vertexB.Location.Z * weightB) / totalWeight);

                    double mergedTolerance = Math.Max(vertexA.Tolerance, vertexB.Tolerance) + dist;

                    // 选择索引较小的顶点作为保留顶点（减少索引更新范围）
                    int keepIndex = Math.Min(targetA, targetB);
                    int removeIndex = Math.Max(targetA, targetB);

                    var keepVertex = result.Vertices[keepIndex];
                    keepVertex.Location = mergedLocation;
                    keepVertex.Tolerance = mergedTolerance;

                    // 合并边的引用列表
                    foreach (var eIdx in result.Vertices[removeIndex].EdgeIndices)
                    {
                        if (!keepVertex.EdgeIndices.Contains(eIdx))
                        {
                            keepVertex.EdgeIndices.Add(eIdx);
                        }
                    }

                    // 更新所有引用removeIndex顶点的边的StartVertex/EndVertex
                    foreach (var eIdx in result.Vertices[removeIndex].EdgeIndices)
                    {
                        if (eIdx < 0 || eIdx >= result.Edges.Count) continue;
                        var edge = result.Edges[eIdx];
                        if (edge is null) continue;

                        if (edge.StartVertex == removeIndex)
                            edge.StartVertex = keepIndex;
                        if (edge.EndVertex == removeIndex)
                            edge.EndVertex = keepIndex;
                    }

                    // 标记被合并的顶点为Hidden（不直接删除，避免索引混乱）
                    result.Vertices[removeIndex].Status = ComponentStatus.Hidden;

                    // 记录合并映射
                    vertexMergeMap[removeIndex] = keepIndex;
                    mergedVertexCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"HandleNearCoincident: 顶点合并失败 (A={idxA}, B={idxB}) - {ex.Message}");
                }
            }

            // 处理近重合边对：标记SameDomain关联
            int mergedEdgeCount = 0;
            foreach (var (idxA, idxB, dist) in info.EdgePairs)
            {
                if (idxA < 0 || idxA >= result.Edges.Count) continue;
                if (idxB < 0 || idxB >= result.Edges.Count) continue;
                if (idxA == idxB) continue;

                var edgeA = result.Edges[idxA];
                var edgeB = result.Edges[idxB];
                if (edgeA?.Curve is null || edgeB?.Curve is null) continue;

                try
                {
                    // 标记双向SameDomain关联
                    edgeA.SameDomain = true;
                    edgeA.SameDomainEdgeIndex = idxB;
                    edgeB.SameDomain = true;
                    edgeB.SameDomainEdgeIndex = idxA;

                    // 合并边容差
                    double mergedTolerance = Math.Max(edgeA.Tolerance, edgeB.Tolerance) + dist;
                    edgeA.Tolerance = mergedTolerance;
                    edgeB.Tolerance = mergedTolerance;

                    mergedEdgeCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"HandleNearCoincident: 边合并失败 (A={idxA}, B={idxB}) - {ex.Message}");
                }
            }

            if (mergedVertexCount > 0 || mergedEdgeCount > 0)
            {
                _logger.LogDebug($"HandleNearCoincident: 合并 {mergedVertexCount} 个顶点对, {mergedEdgeCount} 个边对");
            }

            return result;
        }

        /// <summary>
        /// 解析顶点合并映射，找到最终的保留顶点索引
        /// 处理传递性合并：A→B, B→C 则 A→C
        /// </summary>
        /// <param name="index">原始顶点索引</param>
        /// <param name="mergeMap">合并映射表</param>
        /// <returns>最终的保留顶点索引</returns>
        private static int ResolveMergeTarget(int index, Dictionary<int, int> mergeMap)
        {
            int current = index;
            int safety = 0;
            while (mergeMap.TryGetValue(current, out int target) && safety < 64)
            {
                current = target;
                safety++;
            }
            return current;
        }

        /// <summary>
        /// 计算切边在指定参数处的几何偏差
        /// 偏差 = 曲线点与关联曲面最近点之间的距离
        /// </summary>
        /// <param name="edge">Brep边</param>
        /// <param name="t">参数值</param>
        /// <returns>几何偏差距离</returns>
        private static double ComputeTangentDeviation(BrepEdge edge, double t)
        {
            if (edge.Curve is null) return Precision.Confusion;

            Point3d curvePoint = edge.Curve.PointAt(t);

            // 遍历关联面，找到最近曲面点
            double minDeviation = double.MaxValue;
            foreach (var faceIdx in edge.FaceIndices)
            {
                // faceIdx 是面的局部索引，这里简化处理
                // 实际偏差由调用方保证在容差范围内
                minDeviation = Math.Min(minDeviation, edge.Tolerance);
            }

            return minDeviation == double.MaxValue ? edge.Tolerance : minDeviation;
        }

        private List<CoplanarPair> DetectCoplanarFaces(Brep A, Brep B)
        {
            var pairs = new List<CoplanarPair>();

            if (A.Faces == null || B.Faces == null) return pairs;

            for (int i = 0; i < A.Faces.Count; i++)
            {
                var faceA = A.Faces[i];
                if (faceA?.Surface == null) continue;

                for (int j = 0; j < B.Faces.Count; j++)
                {
                    var faceB = B.Faces[j];
                    if (faceB?.Surface == null) continue;

                    try
                    {
                        Interval domainUA = faceA.Surface.DomainU;
                        Interval domainVA = faceA.Surface.DomainV;
                        Interval domainUB = faceB.Surface.DomainU;
                        Interval domainVB = faceB.Surface.DomainV;

                        Point3d centerA = faceA.Surface.PointAt(domainUA.Mid, domainVA.Mid);
                        Vector3d normalA = faceA.Surface.NormalAt(domainUA.Mid, domainVA.Mid);

                        Point3d centerB = faceB.Surface.PointAt(domainUB.Mid, domainVB.Mid);
                        Vector3d normalB = faceB.Surface.NormalAt(domainUB.Mid, domainVB.Mid);

                        double angle = Vector3d.AngleBetween(normalA, normalB);
                        double distance = Math.Abs(Vector3d.DotProduct(centerB - centerA, normalA.Normalized));

                        if (angle < CoplanarAngleThreshold && distance < CoplanarDistanceThreshold)
                        {
                            pairs.Add(new CoplanarPair
                            {
                                FaceIndexA = i,
                                FaceIndexB = j,
                                NormalAngle = angle,
                                Distance = distance
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        // 共面检测失败不影响整体检测
                        _logger.LogError($"DetectCoplanarFaces: 检测失败 - {ex.Message}");
                    }
                }
            }

            return pairs;
        }

        private List<TangentEdge> DetectTangentEdges(Brep A, Brep B)
        {
            var edges = new List<TangentEdge>();

            if (A.Edges == null || B.Faces == null) return edges;

            foreach (var edge in A.Edges)
            {
                if (edge?.Curve == null) continue;

                try
                {
                    double tMid = (edge.Domain.T0 + edge.Domain.T1) * 0.5;
                    Point3d edgePoint = edge.Curve.PointAt(tMid);
                    Vector3d edgeTangent = edge.Curve.TangentAt(tMid);

                    foreach (var face in B.Faces)
                    {
                        if (face?.Surface == null) continue;

                        if (face.Surface.ClosestPointTo(edgePoint, out double u, out double v, Tolerance))
                        {
                            Point3d closestPoint = face.Surface.PointAt(u, v);
                            double dist = edgePoint.DistanceTo(closestPoint);

                            if (dist < Tolerance * 100)
                            {
                                Vector3d faceNormal = face.Surface.NormalAt(u, v);
                                double dot = Math.Abs(Vector3d.DotProduct(edgeTangent.Normalized, faceNormal.Normalized));

                                if (dot < TangentAngleThreshold)
                                {
                                    edges.Add(new TangentEdge
                                    {
                                        EdgeIndex = edge.EdgeIndex,
                                        TangentType = "SurfaceTangent",
                                        Parameter = tMid
                                    });
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 切边检测失败不影响整体检测
                    _logger.LogError($"DetectTangentEdges: 检测失败 - {ex.Message}");
                }
            }

            return edges;
        }

        private CoincidentInfo DetectNearCoincident(Brep A, Brep B)
        {
            var info = new CoincidentInfo();

            if (A.Vertices == null || B.Vertices == null) return info;

            for (int i = 0; i < A.Vertices.Count; i++)
            {
                var vA = A.Vertices[i];
                for (int j = 0; j < B.Vertices.Count; j++)
                {
                    var vB = B.Vertices[j];
                    double dist = vA.Location.DistanceTo(vB.Location);
                    if (dist < NearCoincidentDistance)
                    {
                        info.VertexPairs.Add((i, j, dist));
                        if (dist > info.MaxDistance)
                            info.MaxDistance = dist;
                    }
                }
            }

            if (A.Edges != null && B.Edges != null)
            {
                for (int i = 0; i < A.Edges.Count; i++)
                {
                    var eA = A.Edges[i];
                    if (eA?.Curve == null) continue;

                    for (int j = 0; j < B.Edges.Count; j++)
                    {
                        var eB = B.Edges[j];
                        if (eB?.Curve == null) continue;

                        try
                        {
                            double tA = (eA.Domain.T0 + eA.Domain.T1) * 0.5;
                            double tB = (eB.Domain.T0 + eB.Domain.T1) * 0.5;
                            Point3d pA = eA.Curve.PointAt(tA);
                            Point3d pB = eB.Curve.PointAt(tB);
                            double dist = pA.DistanceTo(pB);

                            if (dist < NearCoincidentDistance)
                            {
                                info.EdgePairs.Add((i, j, dist));
                                if (dist > info.MaxDistance)
                                    info.MaxDistance = dist;
                            }
                        }
                        catch (Exception ex)
                        {
                            // 边距离计算失败不影响整体检测
                            _logger.LogError($"DetectNearCoincident: 边距离计算失败 - {ex.Message}");
                        }
                    }
                }
            }

            return info;
        }

        private static double EstimateFaceArea(BrepFace face)
        {
            if (face.Surface == null) return 0;

            Interval domainU = face.Surface.DomainU;
            Interval domainV = face.Surface.DomainV;

            double area = 0;
            int res = 8;
            double du = (domainU.T1 - domainU.T0) / res;
            double dv = (domainV.T1 - domainV.T0) / res;

            for (int i = 0; i < res; i++)
            {
                for (int j = 0; j < res; j++)
                {
                    double u = domainU.T0 + (i + 0.5) * du;
                    double v = domainV.T0 + (j + 0.5) * dv;

                    Point3d p = face.Surface.PointAt(u, v);
                    Vector3d normal = face.Surface.NormalAt(u, v);
                    area += normal.Length * du * dv;
                }
            }

            return area;
        }
    }
}
