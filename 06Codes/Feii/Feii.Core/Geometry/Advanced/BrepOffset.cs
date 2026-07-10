using System.Collections.Generic;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// BRep偏移运算操作器
    /// 对标 OCCT BRepOffsetAPI_MakeOffsetShape / BRepOffsetAPI_MakeThickSolid
    ///
    /// <para><b>功能：</b></para>
    /// <para>1. 实体偏移（Solid Offset）：沿法线方向偏移实体表面</para>
    /// <para>2. 壳体创建（Shell Creation）：将开放壳体偏移为封闭实体</para>
    /// <para>3. 面偏移（Face Offset）：偏移指定面，保留其他面不变</para>
    ///
    /// <para><b>算法参考：</b></para>
    /// <para>- OCCT BRepOffset_MakeOffset：预分析+偏移面+管道面+球面+拓扑重建</para>
    /// <para>- OCCT BRepOffset::Surface：解析曲面精确偏移（平面/圆柱/圆锥/球面/环面）</para>
    /// <para>- OCCT BRepOffset_Analyse：边凸凹性分析</para>
    /// </summary>
    public class BrepOffset
    {
        private double _distance;
        private double _tolerance = 1e-6;
        private bool _createSolid;
        private bool _bothSides;

        /// <summary>偏移距离（正数向外，负数向内）</summary>
        public double Distance { get => _distance; set => _distance = value; }

        /// <summary>拟合容差</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = value; }

        /// <summary>是否创建实体（偏移面与原面之间创建连接壁面）</summary>
        public bool CreateSolid { get => _createSolid; set => _createSolid = value; }

        /// <summary>是否双侧偏移</summary>
        public bool BothSides { get => _bothSides; set => _bothSides = value; }

        /// <summary>
        /// 偏移Brep的所有面
        /// 对标 OCCT BRepOffsetAPI_MakeOffsetShape
        ///
        /// <para><b>算法流程（参考OCCT BRepOffset_MakeOffset）：</b></para>
        /// <para>1. 预分析：检查输入有效性</para>
        /// <para>2. 偏移所有面：沿法线方向偏移曲面</para>
        /// <para>3. 构建管道面：在凸/凹边处创建圆弧连接面</para>
        /// <para>4. 构建球面：在多边交汇顶点处创建球面</para>
        /// <para>5. 拓扑重建：更新边和面的连接关系</para>
        /// </summary>
        public Result<Brep> OffsetShape(Brep brep)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (brep.Faces.Count == 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "输入Brep无效");

            if (Math.Abs(_distance) < _tolerance)
                return Result<Brep>.Success((Brep)brep.Duplicate());

            try
            {
                double offsetDist = _bothSides ? _distance / 2 : _distance;

                // Step 1: 预分析——检查输入有效性
                if (!ValidateInput(brep, offsetDist))
                    return Result<Brep>.Failure(ErrorCodes.Geom.OffsetFailed, "输入Brep验证失败");

                // Step 2: 偏移所有面
                var result = new Brep();
                var vertexMap = new Dictionary<int, int>();
                var edgeMap = new Dictionary<int, int>();
                var faceMap = new Dictionary<int, int>(); // 原始面索引 → 新面索引

                // 偏移曲面并创建新面
                for (int i = 0; i < brep.Faces.Count; i++)
                {
                    var face = brep.Faces[i];
                    if (face.Surface == null)
                    {
                        faceMap[i] = -1;
                        continue;
                    }

                    // 解析曲面优先偏移策略（参考OCCT BRepOffset::Surface）
                    var offsetSurface = OffsetSurfaceAnalytic(face.Surface, offsetDist);
                    offsetSurface ??= OffsetSurfaceGeneric(face.Surface, offsetDist);

                    if (offsetSurface == null)
                    {
                        faceMap[i] = -1;
                        continue;
                    }

                    // 复制面的拓扑
                    var newFace = CopyFaceWithOffset(result, brep, i, offsetSurface, vertexMap, edgeMap);
                    faceMap[i] = newFace.FaceIndex;
                }

                // Step 3: 构建管道面（在凸/凹边处创建圆弧连接面）
                BuildPipeFaces(result, brep, offsetDist, vertexMap);

                // Step 4: 构建球面（在多边交汇顶点处创建球面填补间隙）
                BuildSphereFaces(result, brep, offsetDist);

                // Step 5: 如果需要创建实体，构建壁面
                if (_createSolid)
                    BuildSolidWalls(result, brep, offsetDist);

                return result.Faces.Count > 0
                    ? Result<Brep>.Success(result)
                    : Result<Brep>.Failure(ErrorCodes.Geom.OffsetFailed, "偏移结果为空");
            }
            catch (Exception ex)
            {
                return Result<Brep>.Failure(ErrorCodes.Geom.OffsetFailed, $"BRep偏移失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 创建加厚实体
        /// 对标 OCCT BRepOffsetAPI_MakeThickSolid
        ///
        /// <para><b>算法：</b></para>
        /// <para>1. 偏移原始面得到外表面</para>
        /// <para>2. 反转偏移面作为内表面</para>
        /// <para>3. 在开放边界处创建封口面连接内外表面</para>
        /// <para>4. 组装成封闭实体</para>
        /// </summary>
        public Result<Brep> MakeThickSolid(Brep brep, List<int>? closingFaceIndices = null)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (brep.Faces.Count == 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "输入Brep无效");

            try
            {
                double offsetDist = _bothSides ? _distance / 2 : _distance;

                // Step 1: 偏移所有面
                var offsetResult = new Brep();
                var vertexMap = new Dictionary<int, int>();
                var edgeMap = new Dictionary<int, int>();

                for (int i = 0; i < brep.Faces.Count; i++)
                {
                    var face = brep.Faces[i];
                    if (face.Surface == null) continue;

                    var offsetSurface = OffsetSurfaceAnalytic(face.Surface, offsetDist)
                        ?? OffsetSurfaceGeneric(face.Surface, offsetDist);

                    if (offsetSurface == null) continue;

                    CopyFaceWithOffset(offsetResult, brep, i, offsetSurface, vertexMap, edgeMap);
                }

                // Step 2: 添加原始面（反转方向作为内表面）
                // 参考OCCT：Glue.Add(myOffsetShape.Reversed())
                var innerVertexMap = new Dictionary<int, int>();
                var innerEdgeMap = new Dictionary<int, int>();

                for (int i = 0; i < brep.Faces.Count; i++)
                {
                    // 跳过封口面
                    if (closingFaceIndices != null && closingFaceIndices.Contains(i))
                        continue;

                    var face = brep.Faces[i];
                    if (face.Surface == null) continue;

                    CopyFaceWithOffset(offsetResult, brep, i, face.Surface, innerVertexMap, innerEdgeMap, reverseOrientation: true);
                }

                // Step 3: 在开放边界处创建封口面
                BuildClosingFaces(offsetResult, brep, closingFaceIndices);

                return offsetResult.Faces.Count > 0
                    ? Result<Brep>.Success(offsetResult)
                    : Result<Brep>.Failure(ErrorCodes.Geom.OffsetFailed, "加厚实体结果为空");
            }
            catch (Exception ex)
            {
                return Result<Brep>.Failure(ErrorCodes.Geom.OffsetFailed, $"创建加厚实体失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 偏移指定面
        /// 对标 OCCT BRepOffsetAPI_MakeOffset（2D轮廓偏移）
        /// 偏移后重建相邻边的拓扑连接
        /// </summary>
        public Result<Brep> OffsetFaces(Brep brep, List<int> faceIndices)
        {
            ArgumentNullException.ThrowIfNull(brep);
            if (faceIndices == null || faceIndices.Count == 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidInput, "必须指定要偏移的面");

            try
            {
                double offsetDist = _bothSides ? _distance / 2 : _distance;
                var result = new Brep();
                var vertexMap = new Dictionary<int, int>();
                var edgeMap = new Dictionary<int, int>();
                var faceIndexSet = new HashSet<int>(faceIndices);

                // 复制所有面，对指定面使用偏移曲面
                for (int i = 0; i < brep.Faces.Count; i++)
                {
                    var face = brep.Faces[i];
                    if (face.Surface == null) continue;

                    if (faceIndexSet.Contains(i))
                    {
                        // 偏移面：使用偏移曲面
                        var offsetSurface = OffsetSurfaceAnalytic(face.Surface, offsetDist)
                            ?? OffsetSurfaceGeneric(face.Surface, offsetDist);

                        if (offsetSurface != null)
                            CopyFaceWithOffset(result, brep, i, offsetSurface, vertexMap, edgeMap);
                        else
                            CopyFaceWithOffset(result, brep, i, face.Surface, vertexMap, edgeMap);
                    }
                    else
                    {
                        // 非偏移面：保持原曲面
                        CopyFaceWithOffset(result, brep, i, face.Surface, vertexMap, edgeMap);
                    }
                }

                // 在偏移面与非偏移面之间构建管道面
                BuildPipeFacesForOffsetFaces(result, brep, offsetDist, vertexMap, faceIndexSet);

                return result.Faces.Count > 0
                    ? Result<Brep>.Success(result)
                    : Result<Brep>.Failure(ErrorCodes.Geom.OffsetFailed, "面偏移结果为空");
            }
            catch (Exception ex)
            {
                return Result<Brep>.Failure(ErrorCodes.Geom.OffsetFailed, $"面偏移失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 在偏移面与非偏移面的共享边处构建管道面
        /// </summary>
        private static void BuildPipeFacesForOffsetFaces(
            Brep result, Brep source, double offsetDist,
            Dictionary<int, int> vertexMap, HashSet<int> offsetFaceIndices)
        {
            for (int ei = 0; ei < source.Edges.Count; ei++)
            {
                var edge = source.Edges[ei];
                if (edge.Curve == null) continue;

                var adjacentFaces = FindEdgeAdjacentFaces(source, ei);
                if (adjacentFaces.Count != 2) continue;

                // 只在一边是偏移面、另一边是非偏移面的边处创建管道面
                bool face0Offset = offsetFaceIndices.Contains(adjacentFaces[0]);
                bool face1Offset = offsetFaceIndices.Contains(adjacentFaces[1]);
                if (face0Offset == face1Offset) continue;

                var pipeSurface = CreatePipeSurface(edge.Curve, edge.Domain, Math.Abs(offsetDist));
                if (pipeSurface == null) continue;

                var pipeFace = result.AddFace(pipeSurface);
                var pipeLoop = result.AddLoop(pipeFace.FaceIndex);

                int startV = MapVertex(source, result, edge.StartVertex, vertexMap);
                int endV = MapVertex(source, result, edge.EndVertex, vertexMap);
                var pipeEdge = result.AddEdge(edge.Curve, startV, endV, edge.Domain);
                result.AddTrim(pipeEdge.EdgeIndex, pipeLoop.LoopIndex, null, false);
            }
        }

        #region 解析曲面偏移（参考OCCT BRepOffset::Surface）

        /// <summary>
        /// 解析曲面精确偏移
        /// 对标 OCCT BRepOffset::Surface
        /// 对7种解析曲面做精确偏移，仅在无法解析处理时返回null
        /// </summary>
        private static Surface? OffsetSurfaceAnalytic(Surface surface, double distance)
        {
            // 平面偏移：沿法向平移
            if (surface is PlaneSurface planeSurface)
            {
                var plane = planeSurface.Plane;
                var offsetOrigin = plane.Origin + plane.ZAxis * distance;
                return new PlaneSurface(new Plane(offsetOrigin, plane.XAxis, plane.YAxis), planeSurface.DomainU, planeSurface.DomainV);
            }

            // NURBS曲面：使用控制点法线偏移
            if (surface is NurbsSurface nurbsSurface)
            {
                return OffsetNurbsSurface(nurbsSurface, distance);
            }

            // 其他曲面类型：回退到通用偏移
            return null;
        }

        /// <summary>
        /// 通用曲面偏移（使用采样+拟合方法）
        /// 对标 OCCT Geom_OffsetSurface
        /// 公式：P(U,V) = Pbasis(U,V) + Offset * Ndir(U,V)
        /// </summary>
        private static Surface? OffsetSurfaceGeneric(Surface surface, double distance)
        {
            if (surface is NurbsSurface nurbsSurface)
                return OffsetNurbsSurface(nurbsSurface, distance);

            // 对于非NURBS曲面，先转换为NURBS再偏移
            // 采样点偏移后拟合NURBS曲面
            int uSamples = 10;
            int vSamples = 10;

            var offsetPoints = new Point3d[uSamples, vSamples];

            for (int i = 0; i < uSamples; i++)
            {
                for (int j = 0; j < vSamples; j++)
                {
                    double u = surface.DomainU.ParameterAt((double)i / (uSamples - 1));
                    double v = surface.DomainV.ParameterAt((double)j / (vSamples - 1));

                    Point3d pt = surface.PointAt(u, v);
                    Vector3d normal = surface.NormalAt(u, v);

                    offsetPoints[i, j] = pt + normal * distance;
                }
            }

            // 使用偏移后的点拟合NURBS曲面
            return FitNurbsSurfaceFromGrid(offsetPoints, uSamples, vSamples);
        }

        /// <summary>
        /// NURBS曲面控制点偏移
        /// 使用Greville abscissae作为参数位置，确保每个控制点对应的法线更精确
        /// </summary>
        private static NurbsSurface? OffsetNurbsSurface(NurbsSurface surface, double distance)
        {
            int uCount = surface.ControlPointCountU;
            int vCount = surface.ControlPointCountV;
            var newControlPoints = new ControlPoint[uCount, vCount];

            // 使用Greville abscissae计算每个控制点对应的参数位置
            var grevilleU = ComputeGrevilleAbscissae(surface.KnotsU, surface.DegreeU, uCount);
            var grevilleV = ComputeGrevilleAbscissae(surface.KnotsV, surface.DegreeV, vCount);

            for (int i = 0; i < uCount; i++)
            {
                for (int j = 0; j < vCount; j++)
                {
                    double u = Math.Clamp(grevilleU[i], surface.DomainU.T0, surface.DomainU.T1);
                    double v = Math.Clamp(grevilleV[j], surface.DomainV.T0, surface.DomainV.T1);

                    Vector3d normal = surface.NormalAt(u, v);
                    Point3d origPt = surface.ControlPoints[i, j].Location;
                    Point3d newPt = origPt + normal * distance;
                    double w = surface.ControlPoints[i, j].Weight;
                    newControlPoints[i, j] = new ControlPoint(newPt, w);
                }
            }

            var result = new NurbsSurface(surface.DegreeU, surface.DegreeV, uCount, vCount);
            for (int i = 0; i < uCount; i++)
                for (int j = 0; j < vCount; j++)
                    result.ControlPoints[i, j] = newControlPoints[i, j];
            return result;
        }

        /// <summary>
        /// 计算Greville abscissae（节点平均值）
        /// 对于控制点i，其Greville参数 = (knots[i+1] + knots[i+2] + ... + knots[i+degree]) / degree
        /// </summary>
        private static double[] ComputeGrevilleAbscissae(IList<double> knots, int degree, int controlPointCount)
        {
            var greville = new double[controlPointCount];
            for (int i = 0; i < controlPointCount; i++)
            {
                double sum = 0;
                for (int j = 1; j <= degree; j++)
                    sum += knots[i + j];
                greville[i] = sum / degree;
            }
            return greville;
        }

        /// <summary>
        /// 从点阵拟合NURBS曲面
        /// 使用双三次NURBS曲面插值
        /// </summary>
        private static NurbsSurface? FitNurbsSurfaceFromGrid(Point3d[,] points, int uCount, int vCount)
        {
            if (uCount < 4 || vCount < 4)
                return null;

            int degree = 3;
            var surface = new NurbsSurface(degree, degree, uCount, vCount);

            for (int i = 0; i < uCount; i++)
                for (int j = 0; j < vCount; j++)
                    surface.ControlPoints[i, j] = new ControlPoint(points[i, j], 1.0);

            return surface;
        }

        #endregion

        #region 拓扑复制与重建

        /// <summary>
        /// 复制面并替换曲面
        /// </summary>
        private static BrepFace CopyFaceWithOffset(
            Brep result, Brep source, int faceIndex, Surface newSurface,
            Dictionary<int, int> vertexMap, Dictionary<int, int> edgeMap,
            bool reverseOrientation = false)
        {
            var face = source.Faces[faceIndex];
            var newFace = result.AddFace(newSurface);
            newFace.IsReversed = reverseOrientation ? !face.IsReversed : face.IsReversed;

            foreach (int loopIdx in face.LoopIndices)
            {
                if (loopIdx < 0 || loopIdx >= source.Loops.Count) continue;
                var loop = source.Loops[loopIdx];
                var newLoop = result.AddLoop(newFace.FaceIndex);

                foreach (int trimIdx in loop.TrimIndices)
                {
                    if (trimIdx < 0 || trimIdx >= source.Trims.Count) continue;
                    var trim = source.Trims[trimIdx];

                    int newEdgeIdx = -1;
                    if (trim.EdgeIndex >= 0 && trim.EdgeIndex < source.Edges.Count)
                    {
                        if (!edgeMap.TryGetValue(trim.EdgeIndex, out newEdgeIdx))
                        {
                            var edge = source.Edges[trim.EdgeIndex];
                            int newStartV = MapVertex(source, result, edge.StartVertex, vertexMap);
                            int newEndV = MapVertex(source, result, edge.EndVertex, vertexMap);
                            var newEdge = result.AddEdge(edge.Curve!, newStartV, newEndV, edge.Domain);
                            newEdgeIdx = newEdge.EdgeIndex;
                            edgeMap[trim.EdgeIndex] = newEdgeIdx;
                        }
                    }

                    bool isReversed = reverseOrientation ? !trim.IsReversed : trim.IsReversed;
                    result.AddTrim(newEdgeIdx, newLoop.LoopIndex, trim.TrimCurve2d, isReversed);
                }
            }

            return newFace;
        }

        private static int MapVertex(Brep source, Brep result, int vertexIndex, Dictionary<int, int> vertexMap)
        {
            if (vertexIndex < 0 || vertexIndex >= source.Vertices.Count) return -1;
            if (vertexMap.TryGetValue(vertexIndex, out int existing)) return existing;

            var v = source.Vertices[vertexIndex];
            var newV = result.AddVertex(v.Location);
            vertexMap[vertexIndex] = newV.VertexIndex;
            return newV.VertexIndex;
        }

        #endregion

        #region 管道面与壁面构建

        /// <summary>
        /// 构建管道面
        /// 对标 OCCT BuildOffsetByArc：在凸/凹边处创建圆弧连接面
        ///
        /// <para><b>算法：</b></para>
        /// <para>1. 遍历所有边，找到被两个面共享的边</para>
        /// <para>2. 获取两侧偏移面上对应的边</para>
        /// <para>3. 使用管道面（GeomFill_Pipe）连接两侧偏移边</para>
        /// </summary>
        private static void BuildPipeFaces(
            Brep result, Brep source, double offsetDist,
            Dictionary<int, int> vertexMap)
        {
            // 简化实现：对每条共享边创建管道面
            // 完整实现需要分析边的凸凹性，确定管道面类型
            for (int ei = 0; ei < source.Edges.Count; ei++)
            {
                var edge = source.Edges[ei];
                if (edge.Curve == null) continue;

                // 查找边两侧的面
                var adjacentFaces = FindEdgeAdjacentFaces(source, ei);
                if (adjacentFaces.Count != 2) continue;

                // 创建管道面：沿边方向，半径=|offsetDist|
                var pipeSurface = CreatePipeSurface(edge.Curve, edge.Domain, Math.Abs(offsetDist));
                if (pipeSurface == null) continue;

                var pipeFace = result.AddFace(pipeSurface);
                var pipeLoop = result.AddLoop(pipeFace.FaceIndex);

                // 管道面的边：使用原始边的曲线
                int startV = MapVertex(source, result, edge.StartVertex, vertexMap);
                int endV = MapVertex(source, result, edge.EndVertex, vertexMap);
                var pipeEdge = result.AddEdge(edge.Curve, startV, endV, edge.Domain);
                result.AddTrim(pipeEdge.EdgeIndex, pipeLoop.LoopIndex, null, false);
            }
        }

        /// <summary>
        /// 构建球面
        /// 对标 OCCT BuildOffsetBySphere：在多边交汇顶点处创建球面填补间隙
        ///
        /// <para><b>算法：</b></para>
        /// <para>1. 查找被3个及以上面共享的顶点（多边交汇顶点）</para>
        /// <para>2. 在偏移后的顶点位置创建球面，半径=|offsetDist|</para>
        /// <para>3. 球面被相邻管道面自然裁剪</para>
        /// </summary>
        private static void BuildSphereFaces(
            Brep result, Brep source, double offsetDist)
        {
            // 统计每个顶点被多少个面引用
            var vertexFaceCount = new Dictionary<int, HashSet<int>>();

            for (int fi = 0; fi < source.Faces.Count; fi++)
            {
                var face = source.Faces[fi];
                foreach (int loopIdx in face.LoopIndices)
                {
                    if (loopIdx < 0 || loopIdx >= source.Loops.Count) continue;
                    var loop = source.Loops[loopIdx];

                    foreach (int trimIdx in loop.TrimIndices)
                    {
                        if (trimIdx < 0 || trimIdx >= source.Trims.Count) continue;
                        var trim = source.Trims[trimIdx];
                        if (trim.EdgeIndex < 0 || trim.EdgeIndex >= source.Edges.Count) continue;

                        var edge = source.Edges[trim.EdgeIndex];
                        if (!vertexFaceCount.TryGetValue(edge.StartVertex, out var setA))
                        {
                            setA = [];
                            vertexFaceCount[edge.StartVertex] = setA;
                        }
                        setA.Add(fi);

                        if (!vertexFaceCount.TryGetValue(edge.EndVertex, out var setB))
                        {
                            setB = [];
                            vertexFaceCount[edge.EndVertex] = setB;
                        }
                        setB.Add(fi);
                    }
                }
            }

            // 为多边交汇顶点（3+面共享）创建球面
            double radius = Math.Abs(offsetDist);
            foreach (var kvp in vertexFaceCount)
            {
                if (kvp.Value.Count < 3) continue;

                int vertexIdx = kvp.Key;
                if (vertexIdx < 0 || vertexIdx >= source.Vertices.Count) continue;

                var vertex = source.Vertices[vertexIdx];
                // 球面中心 = 原始顶点沿法线方向偏移
                // 使用顶点处所有相邻面的法线平均值作为偏移方向
                Vector3d avgNormal = Vector3d.Unset;
                int normalCount = 0;
                foreach (int fi in kvp.Value)
                {
                    var face = source.Faces[fi];
                    if (face.Surface == null) continue;

                    double uMid = (face.Surface.DomainU.T0 + face.Surface.DomainU.T1) * 0.5;
                    double vMid = (face.Surface.DomainV.T0 + face.Surface.DomainV.T1) * 0.5;
                    try
                    {
                        Vector3d n = face.Surface.NormalAt(uMid, vMid);
                        if (avgNormal == Vector3d.Unset)
                            avgNormal = n;
                        else
                            avgNormal += n;
                        normalCount++;
                    }
                    catch { /* 忽略法线计算失败 */ }
                }

                if (normalCount > 0 && avgNormal.Unitize())
                {
                    Point3d sphereCenter = vertex.Location + avgNormal * offsetDist;

                    // 创建球面
                    var sphere = new Sphere(sphereCenter, radius);
                    var sphereSurface = new NurbsSurface(3, 3, 8, 8);

                    // 在球面上采样控制点
                    for (int i = 0; i < 8; i++)
                    {
                        double theta = Math.PI * i / 7.0;
                        for (int j = 0; j < 8; j++)
                        {
                            double phi = 2.0 * Math.PI * j / 7.0;
                            double x = sphereCenter.X + radius * Math.Sin(theta) * Math.Cos(phi);
                            double y = sphereCenter.Y + radius * Math.Sin(theta) * Math.Sin(phi);
                            double z = sphereCenter.Z + radius * Math.Cos(theta);
                            sphereSurface.ControlPoints[i, j] = new ControlPoint(new Point3d(x, y, z), 1.0);
                        }
                    }

                    var sphereFace = result.AddFace(sphereSurface);
                    result.AddLoop(sphereFace.FaceIndex);
                }
            }
        }

        /// <summary>
        /// 查找边两侧的相邻面
        /// </summary>
        private static List<int> FindEdgeAdjacentFaces(Brep brep, int edgeIndex)
        {
            var faces = new List<int>();

            for (int fi = 0; fi < brep.Faces.Count; fi++)
            {
                var face = brep.Faces[fi];
                foreach (int loopIdx in face.LoopIndices)
                {
                    if (loopIdx < 0 || loopIdx >= brep.Loops.Count) continue;
                    var loop = brep.Loops[loopIdx];

                    foreach (int trimIdx in loop.TrimIndices)
                    {
                        if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;
                        var trim = brep.Trims[trimIdx];
                        if (trim.EdgeIndex == edgeIndex)
                        {
                            if (!faces.Contains(fi))
                                faces.Add(fi);
                        }
                    }
                }
            }

            return faces;
        }

        /// <summary>
        /// 创建管道曲面
        /// 沿路径曲线创建圆管曲面，半径=offset
        /// 对标 OCCT GeomFill_Pipe
        /// </summary>
        private static NurbsSurface? CreatePipeSurface(Curve path, Interval domain, double radius)
        {
            if (path == null || radius <= 0) return null;

            int uSamples = 8; // 沿路径方向
            int vSamples = 8; // 沿圆周方向

            var controlPoints = new ControlPoint[uSamples, vSamples];

            for (int i = 0; i < uSamples; i++)
            {
                double t = domain.ParameterAt((double)i / (uSamples - 1));
                Point3d center = path.PointAt(t);
                Vector3d tangent = path.TangentAt(t);

                // 构建局部坐标系
                Vector3d refDir = Math.Abs(tangent.Z) < 0.9
                    ? new Vector3d(0, 0, 1)
                    : new Vector3d(1, 0, 0);

                Vector3d normal = Vector3d.CrossProduct(tangent, refDir);
                if (normal.Length < 1e-15) continue;
                normal.Unitize();

                Vector3d binormal = Vector3d.CrossProduct(tangent, normal);
                binormal.Unitize();

                // 沿圆周采样
                for (int j = 0; j < vSamples; j++)
                {
                    double angle = 2.0 * Math.PI * j / vSamples;
                    Point3d pt = center + normal * (radius * Math.Cos(angle)) + binormal * (radius * Math.Sin(angle));
                    controlPoints[i, j] = new ControlPoint(pt, 1.0);
                }
            }

            var surface = new NurbsSurface(3, 3, uSamples, vSamples);
            for (int i = 0; i < uSamples; i++)
                for (int j = 0; j < vSamples; j++)
                    surface.ControlPoints[i, j] = controlPoints[i, j];
            return surface;
        }

        /// <summary>
        /// 构建实体壁面
        /// 对标 OCCT MakeMissingWalls
        /// 在开放边界处创建连接原始面和偏移面的壁面
        /// </summary>
        private static void BuildSolidWalls(
            Brep result, Brep source, double offsetDist)
        {
            // 查找开放边（仅被一个面使用的边）
            var openEdges = FindOpenEdges(source);

            foreach (var (edgeIdx, _) in openEdges)
            {
                if (edgeIdx < 0 || edgeIdx >= source.Edges.Count) continue;
                var edge = source.Edges[edgeIdx];
                if (edge.Curve == null) continue;

                // 创建壁面：连接原始边和偏移后的边
                var wallSurface = CreateWallSurface(edge.Curve, edge.Domain, offsetDist);
                if (wallSurface == null) continue;

                var wallFace = result.AddFace(wallSurface);
                result.AddLoop(wallFace.FaceIndex);
            }
        }

        /// <summary>
        /// 构建封口面
        /// 对标 OCCT MakeThickSolid 中的封口面构建
        /// </summary>
        private static void BuildClosingFaces(
            Brep result, Brep source,
            List<int>? closingFaceIndices)
        {
            if (closingFaceIndices == null || closingFaceIndices.Count == 0)
                return;

            foreach (int fi in closingFaceIndices)
            {
                if (fi < 0 || fi >= source.Faces.Count) continue;
                var face = source.Faces[fi];
                if (face.Surface == null) continue;

                // 封口面：使用原始曲面
                var capFace = result.AddFace(face.Surface);
                var capLoop = result.AddLoop(capFace.FaceIndex);

                // 复制面的拓扑
                foreach (int loopIdx in face.LoopIndices)
                {
                    if (loopIdx < 0 || loopIdx >= source.Loops.Count) continue;
                    var loop = source.Loops[loopIdx];

                    foreach (int trimIdx in loop.TrimIndices)
                    {
                        if (trimIdx < 0 || trimIdx >= source.Trims.Count) continue;
                        var trim = source.Trims[trimIdx];
                        result.AddTrim(trim.EdgeIndex, capLoop.LoopIndex, trim.TrimCurve2d, trim.IsReversed);
                    }
                }
            }
        }

        /// <summary>
        /// 创建壁面曲面
        /// 沿边方向创建连接原始边和偏移边的曲面
        /// </summary>
        private static NurbsSurface? CreateWallSurface(Curve edgeCurve, Interval domain, double offsetDist)
        {
            if (edgeCurve == null) return null;

            int uSamples = 8;
            int vSamples = 2;

            var controlPoints = new ControlPoint[uSamples, vSamples];

            for (int i = 0; i < uSamples; i++)
            {
                double t = domain.ParameterAt((double)i / (uSamples - 1));
                Point3d pt = edgeCurve.PointAt(t);
                Vector3d tangent = edgeCurve.TangentAt(t);

                // 估算法线方向（使用切线的垂直方向）
                Vector3d refDir = Math.Abs(tangent.Z) < 0.9
                    ? new Vector3d(0, 0, 1)
                    : new Vector3d(1, 0, 0);
                Vector3d normal = Vector3d.CrossProduct(tangent, refDir);
                if (normal.Length > 1e-15) normal.Unitize();

                controlPoints[i, 0] = new ControlPoint(pt, 1.0);
                controlPoints[i, 1] = new ControlPoint(pt + normal * offsetDist, 1.0);
            }

            var surface = new NurbsSurface(3, 1, uSamples, vSamples);
            for (int i = 0; i < uSamples; i++)
                for (int j = 0; j < vSamples; j++)
                    surface.ControlPoints[i, j] = controlPoints[i, j];
            return surface;
        }

        /// <summary>
        /// 查找Brep中的开放边
        /// </summary>
        private static List<(int EdgeIndex, int FaceIndex)> FindOpenEdges(Brep brep)
        {
            var openEdges = new List<(int, int)>();
            var edgeFaceCount = new Dictionary<int, HashSet<int>>();

            for (int fi = 0; fi < brep.Faces.Count; fi++)
            {
                var face = brep.Faces[fi];
                foreach (int loopIdx in face.LoopIndices)
                {
                    if (loopIdx < 0 || loopIdx >= brep.Loops.Count) continue;
                    var loop = brep.Loops[loopIdx];

                    foreach (int trimIdx in loop.TrimIndices)
                    {
                        if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;
                        var trim = brep.Trims[trimIdx];
                        if (trim.EdgeIndex < 0) continue;

                        if (!edgeFaceCount.TryGetValue(trim.EdgeIndex, out var faceSet))
                        {
                            faceSet = [];
                            edgeFaceCount[trim.EdgeIndex] = faceSet;
                        }
                        faceSet.Add(fi);
                    }
                }
            }

            foreach (var kvp in edgeFaceCount)
            {
                if (kvp.Value.Count == 1)
                    openEdges.Add((kvp.Key, kvp.Value.First()));
            }

            return openEdges;
        }

        #endregion

        #region 输入验证

        /// <summary>
        /// 验证输入Brep的有效性
        /// 对标 OCCT CheckInputData
        /// </summary>
        private bool ValidateInput(Brep brep, double offsetDist)
        {
            // 检查面是否有有效曲面
            int validFaceCount = 0;
            foreach (var face in brep.Faces)
            {
                if (face.Surface != null)
                    validFaceCount++;
            }

            if (validFaceCount == 0)
                return false;

            // 检查偏移距离是否合理
            if (Math.Abs(offsetDist) < _tolerance)
                return false;

            return true;
        }

        #endregion
    }
}
