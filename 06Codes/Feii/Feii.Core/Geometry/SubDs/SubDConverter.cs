using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.SubDs
{
    /// <summary>
    /// SubD转换器
    /// 对标 Rhino.Geometry.SubD 转换功能
    /// 支持SubD到BRep/Mesh的转换，使用极限曲面插值生成NurbsSurface
    /// </summary>
    public static class SubDConverter
    {
        #region 公共API

        /// <summary>
        /// SubD转Mesh
        /// </summary>
        public static Mesh ToMesh(SubD subd, int subdivisionLevel = 0)
        {
            if (subd == null || subd.Vertices.Count == 0)
                return new Mesh();

            if (subdivisionLevel < 0)
                throw new ArgumentException("细分级别不能为负数", nameof(subdivisionLevel));

            SubD workSubD = subd;

            for (int i = 0; i < subdivisionLevel; i++)
                workSubD = SubdivideSubD(workSubD);

            return ConvertSubDToMesh(workSubD);
        }

        /// <summary>
        /// SubD转Brep（使用极限曲面插值生成NurbsSurface）
        /// 对标 Rhino的SubD.ToBrep()，生成真正的曲面BRep而非平面面片
        /// </summary>
        public static Brep ToBrep(SubD subd)
        {
            return ToBrep(subd, SubDToBrepOptions.Default);
        }

        /// <summary>
        /// SubD转Brep（带选项，使用极限曲面插值生成NurbsSurface）
        /// </summary>
        public static Brep ToBrep(SubD subd, SubDToBrepOptions options)
        {
            if (subd == null || subd.Vertices.Count == 0)
                return new Brep();

            options ??= SubDToBrepOptions.Default;

            // 执行一次Catmull-Clark细分，使所有面变为四边形
            SubD subdivided = SubdivideSubD(subd);

            // 使用SubDSurfaceInterpolator计算极限曲面点
            var interpolator = new SubDSurfaceInterpolator(subdivided);
            var limitResult = interpolator.InterpolateAll();
            Point3d[] limitPoints = limitResult.IsFailed
                ? ComputeFallbackLimitPoints(subdivided)
                : limitResult.Value!;

            // 计算极限法线
            var limitNormals = new Vector3d[subdivided.Vertices.Count];
            for (int i = 0; i < subdivided.Vertices.Count; i++)
            {
                var normalResult = interpolator.InterpolateNormal(i);
                limitNormals[i] = normalResult.IsFailed ? Vector3d.ZAxis : normalResult.Value!;
            }

            // 构建BRep
            Brep brep = new();

            var vertexIndexMap = new Dictionary<int, int>();
            for (int i = 0; i < subdivided.Vertices.Count; i++)
            {
                var vertex = brep.AddVertex(limitPoints[i]);
                vertexIndexMap[i] = vertex.VertexIndex;
            }

            // 为每个面创建NurbsSurface面片
            foreach (var face in subdivided.Faces)
                CreateSmoothBrepFace(brep, subdivided, face, vertexIndexMap, limitPoints, limitNormals);

            // 应用PackFaces选项
            if (options.PackFaces)
                PackBrepFaces(brep);

            // 应用MergeFaces选项
            if (options.MergeFaces)
                MergeCoplanarFaces(brep);

            return brep;
        }

        /// <summary>
        /// 从Mesh创建SubD
        /// </summary>
        public static SubD FromMesh(Mesh mesh)
        {
            if (mesh == null || mesh.Vertices.Count == 0 || mesh.Faces.Count == 0)
                return new SubD();

            var subd = new SubD();

            for (int i = 0; i < mesh.Vertices.Count; i++)
                subd.AddVertex(mesh.Vertices[i]);

            var edgeMap = new Dictionary<(int, int), int>();
            var edgeFaceCount = new Dictionary<(int, int), int>();

            foreach (var f in mesh.Faces)
            {
                var indices = GetFaceIndicesFromMesh(f);
                for (int i = 0; i < indices.Length; i++)
                {
                    int a = indices[i], b = indices[(i + 1) % indices.Length];
                    var key = (Math.Min(a, b), Math.Max(a, b));
                    if (!edgeMap.ContainsKey(key))
                    {
                        var edge = subd.AddEdge(a, b);
                        edgeMap[key] = edge.EdgeIndex;
                    }
                    if (!edgeFaceCount.ContainsKey(key))
                        edgeFaceCount[key] = 0;
                    edgeFaceCount[key]++;
                }
            }

            foreach (var kvp in edgeFaceCount)
            {
                if (kvp.Value == 1)
                {
                    if (edgeMap.TryGetValue(kvp.Key, out int edgeIdx))
                        subd.Edges[edgeIdx].SetCrease();
                }
            }

            foreach (var f in mesh.Faces)
            {
                var indices = GetFaceIndicesFromMesh(f);
                var edgeIndices = new List<int>();
                for (int i = 0; i < indices.Length; i++)
                {
                    int a = indices[i], b = indices[(i + 1) % indices.Length];
                    var key = (Math.Min(a, b), Math.Max(a, b));
                    edgeIndices.Add(edgeMap[key]);
                }
                subd.AddFace(edgeIndices);
            }

            return subd;
        }

        /// <summary>
        /// Loop细分（三角形网格专用）
        /// </summary>
        public static SubD LoopSubdivide(SubD subd)
        {
            if (subd == null || subd.Vertices.Count == 0)
                return new SubD();

            var result = new SubD();

            var edgeMidpoints = new Dictionary<long, int>();
            var newVertexPositions = new Point3d[subd.Vertices.Count];

            for (int v = 0; v < subd.Vertices.Count; v++)
            {
                var adjEdges = FindVertexAdjacentEdges(subd, v);
                int n = adjEdges.Count;

                if (n == 0)
                {
                    newVertexPositions[v] = subd.Vertices[v].Location;
                    continue;
                }

                bool isBoundary = adjEdges.Any(e => e.IsCrease || FindAdjacentFaces(subd, e).Count < 2);

                if (isBoundary)
                {
                    var boundaryNeighbors = new List<int>();
                    foreach (var edge in adjEdges)
                    {
                        if (edge.IsCrease || FindAdjacentFaces(subd, edge).Count < 2)
                        {
                            int neighbor = edge.StartVertex == v ? edge.EndVertex : edge.StartVertex;
                            boundaryNeighbors.Add(neighbor);
                        }
                    }

                    if (boundaryNeighbors.Count == 2)
                    {
                        Point3d s = subd.Vertices[v].Location;
                        Point3d n0 = subd.Vertices[boundaryNeighbors[0]].Location;
                        Point3d n1 = subd.Vertices[boundaryNeighbors[1]].Location;
                        newVertexPositions[v] = new Point3d(
                            1.0 / 8.0 * n0.X + 6.0 / 8.0 * s.X + 1.0 / 8.0 * n1.X,
                            1.0 / 8.0 * n0.Y + 6.0 / 8.0 * s.Y + 1.0 / 8.0 * n1.Y,
                            1.0 / 8.0 * n0.Z + 6.0 / 8.0 * s.Z + 1.0 / 8.0 * n1.Z);
                    }
                    else
                    {
                        newVertexPositions[v] = subd.Vertices[v].Location;
                    }
                }
                else
                {
                    double beta = n > 3 ? 3.0 / (8.0 * n) : 3.0 / 16.0;
                    Point3d s = subd.Vertices[v].Location;
                    double sx = (1 - n * beta) * s.X;
                    double sy = (1 - n * beta) * s.Y;
                    double sz = (1 - n * beta) * s.Z;

                    foreach (var edge in adjEdges)
                    {
                        int neighbor = edge.StartVertex == v ? edge.EndVertex : edge.StartVertex;
                        var nPt = subd.Vertices[neighbor].Location;
                        sx += beta * nPt.X;
                        sy += beta * nPt.Y;
                        sz += beta * nPt.Z;
                    }

                    newVertexPositions[v] = new Point3d(sx, sy, sz);
                }
            }

            for (int v = 0; v < subd.Vertices.Count; v++)
                result.AddVertex(newVertexPositions[v]);

            for (int ei = 0; ei < subd.Edges.Count; ei++)
            {
                var edge = subd.Edges[ei];
                Point3d ev0 = subd.Vertices[edge.StartVertex].Location;
                Point3d ev1 = subd.Vertices[edge.EndVertex].Location;

                var adjFaces = FindAdjacentFaces(subd, edge);
                Point3d midpoint;

                if (adjFaces.Count == 2 && !edge.IsCrease)
                {
                    var face0 = subd.Faces[adjFaces[0]];
                    var face1 = subd.Faces[adjFaces[1]];
                    var oppVerts = FindOppositeVertices(subd, edge, face0, face1);
                    Point3d o0 = subd.Vertices[oppVerts.Item1].Location;
                    Point3d o1 = subd.Vertices[oppVerts.Item2].Location;

                    midpoint = new Point3d(
                        3.0 / 8.0 * (ev0.X + ev1.X) + 1.0 / 8.0 * (o0.X + o1.X),
                        3.0 / 8.0 * (ev0.Y + ev1.Y) + 1.0 / 8.0 * (o0.Y + o1.Y),
                        3.0 / 8.0 * (ev0.Z + ev1.Z) + 1.0 / 8.0 * (o0.Z + o1.Z));
                }
                else
                {
                    midpoint = new Point3d(
                        (ev0.X + ev1.X) / 2.0,
                        (ev0.Y + ev1.Y) / 2.0,
                        (ev0.Z + ev1.Z) / 2.0);
                }

                var newV = result.AddVertex(midpoint);
                edgeMidpoints[GetEdgeKey(edge.StartVertex, edge.EndVertex)] = newV.VertexIndex;
            }

            for (int fi = 0; fi < subd.Faces.Count; fi++)
            {
                var face = subd.Faces[fi];
                var edgeIndices = face.EdgeIndices;

                if (edgeIndices.Count == 3)
                {
                    int e0 = edgeIndices[0], e1 = edgeIndices[1], e2 = edgeIndices[2];
                    var edge0 = subd.Edges[e0];
                    var edge1 = subd.Edges[e1];
                    var edge2 = subd.Edges[e2];

                    int m0 = edgeMidpoints[GetEdgeKey(edge0.StartVertex, edge0.EndVertex)];
                    int m1 = edgeMidpoints[GetEdgeKey(edge1.StartVertex, edge1.EndVertex)];
                    int m2 = edgeMidpoints[GetEdgeKey(edge2.StartVertex, edge2.EndVertex)];

                    int v0 = edge0.StartVertex;
                    int v1 = edge0.EndVertex;
                    int v2 = (edge1.StartVertex == v0 || edge1.StartVertex == v1) ? edge1.EndVertex : edge1.StartVertex;

                    var ne0 = result.AddEdge(v0, m0);
                    var ne1 = result.AddEdge(m0, v1);
                    var ne2 = result.AddEdge(v1, m1);
                    var ne3 = result.AddEdge(m1, v2);
                    var ne4 = result.AddEdge(v2, m2);
                    var ne5 = result.AddEdge(m2, v0);
                    var ne6 = result.AddEdge(m0, m1);
                    var ne7 = result.AddEdge(m1, m2);
                    var ne8 = result.AddEdge(m2, m0);

                    result.AddFace([ne0.EdgeIndex, ne6.EdgeIndex, ne8.EdgeIndex]);
                    result.AddFace([ne1.EdgeIndex, ne2.EdgeIndex, ne7.EdgeIndex, ne6.EdgeIndex]);
                    result.AddFace([ne3.EdgeIndex, ne4.EdgeIndex, ne8.EdgeIndex, ne7.EdgeIndex]);
                    result.AddFace([ne6.EdgeIndex, ne7.EdgeIndex, ne8.EdgeIndex]);
                }
            }

            return result;
        }

        #endregion

        #region NurbsSurface面片构建

        /// <summary>
        /// 使用极限曲面插值创建平滑BRep面
        /// 对标 Rhino的SubD面到NurbsSurface转换
        /// 对于四边形面：构建4x4控制点网格的bicubic NurbsSurface
        /// 对于非四边形面：三角化后构建双二次NurbsSurface
        /// </summary>
        private static void CreateSmoothBrepFace(Brep brep, SubD subd, SubDFace face,
            Dictionary<int, int> vertexIndexMap, Point3d[] limitPoints, Vector3d[] limitNormals)
        {
            var vertexIndices = ResolveFaceVertexIndices(subd, face);
            if (vertexIndices.Count < 3)
                return;

            if (vertexIndices.Count == 4)
            {
                // 四边形面：构建bicubic NurbsSurface
                CreateQuadNurbsFace(brep, subd, face, vertexIndices, vertexIndexMap, limitPoints);
            }
            else if (vertexIndices.Count == 3)
            {
                // 三角形面：构建biquadratic NurbsSurface
                CreateTriNurbsFace(brep, vertexIndices, vertexIndexMap, limitPoints, limitNormals);
            }
            else
            {
                // N边形面：三角化处理
                CreateNgonsBrepFaces(brep, vertexIndices, vertexIndexMap, limitPoints, limitNormals);
            }
        }

        /// <summary>
        /// 为四边形面创建bicubic NurbsSurface
        /// 使用4x4控制点网格，控制点来自极限曲面位置和邻域拓扑
        /// </summary>
        private static void CreateQuadNurbsFace(Brep brep, SubD subd, SubDFace face,
            List<int> vertexIndices, Dictionary<int, int> vertexIndexMap,
            Point3d[] limitPoints)
        {
            int v0 = vertexIndices[0], v1 = vertexIndices[1];
            int v2 = vertexIndices[2], v3 = vertexIndices[3];

            // 构建4x4控制点网格
            var controlGrid = BuildQuadControlGrid(subd, face, vertexIndices, limitPoints);
            if (controlGrid == null)
            {
                // 无法构建完整4x4网格，回退到双线性面片
                CreateBilinearNurbsFace(brep, vertexIndices, vertexIndexMap, limitPoints);
                return;
            }

            // 创建bicubic NurbsSurface
            var cp = new ControlPoint[4, 4];
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                    cp[i, j] = new ControlPoint(controlGrid[i, j]);

            // clamped均匀节点向量 {0,0,0,0,1,1,1,1}
            var knots = new List<double> { 0, 0, 0, 0, 1, 1, 1, 1 };

            var surface = new NurbsSurface(3, 3, knots, knots, cp);

            BrepFace brepFace = brep.AddFace(surface);
            BrepLoop loop = brep.AddLoop(brepFace.FaceIndex);

            // 创建4条边和修剪曲线
            CreateFaceEdgesAndTrims(brep, surface, loop, vertexIndices, vertexIndexMap, limitPoints);
        }

        /// <summary>
        /// 构建4x4控制点网格
        /// 对于正则（valence=4）内部顶点，Catmull-Clark极限曲面等价于bicubic B-spline
        /// 控制点来自面的4x4邻域顶点的极限位置
        ///
        /// 网格布局（面角点在[1,1],[2,1],[2,2],[1,2]）：
        ///   [0,0]  [1,0]  [2,0]  [3,0]
        ///   [0,1]  [1,1]  [2,1]  [3,1]
        ///   [0,2]  [1,2]  [2,2]  [3,2]
        ///   [0,3]  [1,3]  [2,3]  [3,3]
        /// </summary>
        private static Point3d[,]? BuildQuadControlGrid(SubD subd, SubDFace face,
            List<int> vertexIndices, Point3d[] limitPoints)
        {
            int v0 = vertexIndices[0], v1 = vertexIndices[1];
            int v2 = vertexIndices[2], v3 = vertexIndices[3];

            var grid = new Point3d[4, 4];

            // 面的4个角点
            grid[1, 1] = limitPoints[v0];
            grid[2, 1] = limitPoints[v1];
            grid[2, 2] = limitPoints[v2];
            grid[1, 2] = limitPoints[v3];

            // 查找每条边的对侧顶点（相邻面中共享该边但不属于当前面的顶点）
            // 边 v0→v1 的对侧顶点 → grid[1,0] 和 grid[2,0]
            int? opp01 = FindOppositeVertexOnEdge(subd, face.FaceIndex, v0, v1);
            int? opp10 = FindOppositeVertexOnEdge(subd, face.FaceIndex, v1, v0);

            // 边 v1→v2 的对侧顶点 → grid[3,1] 和 grid[3,2]
            int? opp12 = FindOppositeVertexOnEdge(subd, face.FaceIndex, v1, v2);
            int? opp21 = FindOppositeVertexOnEdge(subd, face.FaceIndex, v2, v1);

            // 边 v2→v3 的对侧顶点 → grid[2,3] 和 grid[1,3]
            int? opp23 = FindOppositeVertexOnEdge(subd, face.FaceIndex, v2, v3);
            int? opp32 = FindOppositeVertexOnEdge(subd, face.FaceIndex, v3, v2);

            // 边 v3→v0 的对侧顶点 → grid[0,2] 和 grid[0,1]
            int? opp30 = FindOppositeVertexOnEdge(subd, face.FaceIndex, v3, v0);
            int? opp03 = FindOppositeVertexOnEdge(subd, face.FaceIndex, v0, v3);

            // 填充边控制点
            grid[1, 0] = opp01.HasValue ? limitPoints[opp01.Value] : ExtrapolatePoint(limitPoints[v0], limitPoints[v1], limitPoints[v3]);
            grid[2, 0] = opp10.HasValue ? limitPoints[opp10.Value] : ExtrapolatePoint(limitPoints[v1], limitPoints[v0], limitPoints[v2]);
            grid[3, 1] = opp12.HasValue ? limitPoints[opp12.Value] : ExtrapolatePoint(limitPoints[v1], limitPoints[v2], limitPoints[v0]);
            grid[3, 2] = opp21.HasValue ? limitPoints[opp21.Value] : ExtrapolatePoint(limitPoints[v2], limitPoints[v1], limitPoints[v3]);
            grid[2, 3] = opp23.HasValue ? limitPoints[opp23.Value] : ExtrapolatePoint(limitPoints[v2], limitPoints[v3], limitPoints[v1]);
            grid[1, 3] = opp32.HasValue ? limitPoints[opp32.Value] : ExtrapolatePoint(limitPoints[v3], limitPoints[v2], limitPoints[v0]);
            grid[0, 2] = opp30.HasValue ? limitPoints[opp30.Value] : ExtrapolatePoint(limitPoints[v3], limitPoints[v0], limitPoints[v2]);
            grid[0, 1] = opp03.HasValue ? limitPoints[opp03.Value] : ExtrapolatePoint(limitPoints[v0], limitPoints[v3], limitPoints[v1]);

            // 填充4个角控制点（对角线邻域）
            grid[0, 0] = FindDiagonalVertex(subd, v0, v1, v3, limitPoints);
            grid[3, 0] = FindDiagonalVertex(subd, v1, v0, v2, limitPoints);
            grid[3, 3] = FindDiagonalVertex(subd, v2, v1, v3, limitPoints);
            grid[0, 3] = FindDiagonalVertex(subd, v3, v0, v2, limitPoints);

            return grid;
        }

        /// <summary>
        /// 查找边的对侧顶点
        /// 给定面F和边(vA→vB)，在共享该边的另一个面中，找到从vA出发沿vA→vB方向"前方"的下一个顶点
        /// 即：在相邻面中，vA的另一个邻居（不是vB，也不在当前面F中）
        /// </summary>
        private static int? FindOppositeVertexOnEdge(SubD subd, int currentFaceIndex, int vA, int vB)
        {
            // 找到连接vA和vB的边
            var edge = FindEdgeBetween(subd, vA, vB);
            if (edge == null)
                return null;

            // 找到共享该边的另一个面
            int? otherFaceIdx = null;
            foreach (int fi in edge.FaceIndices)
            {
                if (fi != currentFaceIndex)
                {
                    otherFaceIdx = fi;
                    break;
                }
            }

            if (!otherFaceIdx.HasValue)
                return null;

            // 在另一个面中，找到vA的邻居（不是vB）
            var otherFace = subd.Faces[otherFaceIdx.Value];
            var otherVerts = ResolveFaceVertexIndices(subd, otherFace);

            for (int i = 0; i < otherVerts.Count; i++)
            {
                if (otherVerts[i] == vA)
                {
                    // vA的前一个顶点（不是vB的那个）
                    int prevIdx = (i - 1 + otherVerts.Count) % otherVerts.Count;
                    int prevVert = otherVerts[prevIdx];
                    if (prevVert != vB)
                        return prevVert;

                    // vA的后一个顶点（不是vB的那个）
                    int nextIdx = (i + 1) % otherVerts.Count;
                    int nextVert = otherVerts[nextIdx];
                    if (nextVert != vB)
                        return nextVert;
                }
            }

            return null;
        }

        /// <summary>
        /// 查找对角线方向的邻域顶点
        /// 用于填充4x4网格的4个角控制点
        /// 在与corner共享两条非当前面边的相邻面中查找
        /// </summary>
        private static Point3d FindDiagonalVertex(SubD subd,
            int corner, int edgeNeighbor1, int edgeNeighbor2, Point3d[] limitPoints)
        {
            // 查找corner的邻居中，既不是edgeNeighbor1也不是edgeNeighbor2的顶点
            // 这些顶点位于与当前面对角相邻的面中
            var cornerVertex = subd.Vertices[corner];

            // 收集corner的所有邻居
            var neighbors = new List<int>();
            foreach (int ei in cornerVertex.EdgeIndices)
            {
                var e = subd.Edges[ei];
                int other = e.GetOtherVertex(corner);
                if (other != edgeNeighbor1 && other != edgeNeighbor2)
                    neighbors.Add(other);
            }

            // 优先选择与当前面不相邻的邻居（对角方向的）
            foreach (int ni in neighbors)
            {
                var nVertex = subd.Vertices[ni];
                // 检查该邻居是否与edgeNeighbor1和edgeNeighbor2都相邻
                bool adjToE1 = false, adjToE2 = false;
                foreach (int ei in nVertex.EdgeIndices)
                {
                    var e = subd.Edges[ei];
                    int other = e.GetOtherVertex(ni);
                    if (other == edgeNeighbor1) adjToE1 = true;
                    if (other == edgeNeighbor2) adjToE2 = true;
                }

                if (adjToE1 && adjToE2)
                    return limitPoints[ni];
            }

            // 回退：使用外推法
            return ExtrapolateDiagonal(limitPoints[corner], limitPoints[edgeNeighbor1], limitPoints[edgeNeighbor2]);
        }

        /// <summary>
        /// 为三角形面创建biquadratic NurbsSurface
        /// 使用3x3控制点网格，将三角形嵌入参数域的一个角
        /// </summary>
        private static void CreateTriNurbsFace(Brep brep,
            List<int> vertexIndices, Dictionary<int, int> vertexIndexMap,
            Point3d[] limitPoints, Vector3d[] limitNormals)
        {
            int v0 = vertexIndices[0], v1 = vertexIndices[1], v2 = vertexIndices[2];

            Point3d p0 = limitPoints[v0], p1 = limitPoints[v1], p2 = limitPoints[v2];
            Vector3d n0 = limitNormals[v0], n1 = limitNormals[v1], n2 = limitNormals[v2];

            // 计算面中心
            Point3d center = new Point3d(
                (p0.X + p1.X + p2.X) / 3.0,
                (p0.Y + p1.Y + p2.Y) / 3.0,
                (p0.Z + p1.Z + p2.Z) / 3.0);

            // 使用极限法线计算面平均法线
            Vector3d faceNormal = new Vector3d(
                n0.X + n1.X + n2.X,
                n0.Y + n1.Y + n2.Y,
                n0.Z + n1.Z + n2.Z);
            if (faceNormal.Length > 1e-10)
                faceNormal.Unitize();
            else
            {
                faceNormal = Vector3d.CrossProduct(p1 - p0, p2 - p0);
                if (faceNormal.Length > 1e-10) faceNormal.Unitize();
            }

            // 为三角形面构建3x3控制点网格的NurbsSurface
            // 使用切线外推法构建控制点
            var cp = new ControlPoint[3, 3];

            // 角点控制点
            cp[0, 0] = new ControlPoint(p0);
            cp[2, 0] = new ControlPoint(p1);
            cp[0, 2] = new ControlPoint(p2);

            // 边中点控制点（使用极限曲面插值偏移）
            Point3d e01 = ComputeEdgeControlPoint(p0, p1, n0, n1);
            Point3d e12 = ComputeEdgeControlPoint(p1, p2, n1, n2);
            Point3d e20 = ComputeEdgeControlPoint(p2, p0, n2, n0);

            cp[1, 0] = new ControlPoint(e01);
            cp[2, 1] = new ControlPoint(e12);
            cp[0, 1] = new ControlPoint(e20);

            // 内部控制点
            Point3d inner = new Point3d(
                (center.X * 4.0 - e01.X - e12.X - e20.X) / 1.0,
                (center.Y * 4.0 - e01.Y - e12.Y - e20.Y) / 1.0,
                (center.Z * 4.0 - e01.Z - e12.Z - e20.Z) / 1.0);
            cp[1, 1] = new ControlPoint(inner);
            cp[2, 2] = new ControlPoint(inner);
            cp[1, 2] = new ControlPoint(inner);

            // clamped均匀节点向量 {0,0,0,1,1,1}
            var knots = new List<double> { 0, 0, 0, 1, 1, 1 };

            var surface = new NurbsSurface(2, 2, knots, knots, cp);

            BrepFace brepFace = brep.AddFace(surface);
            BrepLoop loop = brep.AddLoop(brepFace.FaceIndex);

            CreateFaceEdgesAndTrims(brep, surface, loop, vertexIndices, vertexIndexMap, limitPoints);
        }

        /// <summary>
        /// N边形面三角化处理
        /// </summary>
        private static void CreateNgonsBrepFaces(Brep brep,
            List<int> vertexIndices, Dictionary<int, int> vertexIndexMap,
            Point3d[] limitPoints, Vector3d[] limitNormals)
        {
            // 对N边形进行扇形三角化
            for (int i = 1; i < vertexIndices.Count - 1; i++)
            {
                var triVerts = new List<int> { vertexIndices[0], vertexIndices[i], vertexIndices[i + 1] };
                CreateTriNurbsFace(brep, triVerts, vertexIndexMap, limitPoints, limitNormals);
            }
        }

        /// <summary>
        /// 创建双线性NurbsSurface回退面片（当无法构建4x4网格时使用）
        /// </summary>
        private static void CreateBilinearNurbsFace(Brep brep, List<int> vertexIndices,
            Dictionary<int, int> vertexIndexMap, Point3d[] limitPoints)
        {
            if (vertexIndices.Count < 3) return;

            // 使用极限法线计算面法线
            Point3d p0 = limitPoints[vertexIndices[0]];
            Point3d p1 = limitPoints[vertexIndices[1]];
            Point3d p2 = limitPoints[vertexIndices[2]];

            Vector3d normal = Vector3d.CrossProduct(p1 - p0, p2 - p0);
            if (normal.Length > 1e-10) normal.Unitize();

            Point3d center = Point3d.Origin;
            foreach (int vi in vertexIndices)
                center += limitPoints[vi];
            center /= vertexIndices.Count;

            // 创建2x2双线性NurbsSurface
            var cp = new ControlPoint[2, 2];
            if (vertexIndices.Count >= 4)
            {
                cp[0, 0] = new ControlPoint(limitPoints[vertexIndices[0]]);
                cp[1, 0] = new ControlPoint(limitPoints[vertexIndices[1]]);
                cp[1, 1] = new ControlPoint(limitPoints[vertexIndices[2]]);
                cp[0, 1] = new ControlPoint(limitPoints[vertexIndices[3]]);
            }
            else
            {
                // 三角形退化为双线性
                cp[0, 0] = new ControlPoint(limitPoints[vertexIndices[0]]);
                cp[1, 0] = new ControlPoint(limitPoints[vertexIndices[1]]);
                cp[1, 1] = new ControlPoint(limitPoints[vertexIndices[2]]);
                cp[0, 1] = new ControlPoint(center);
            }

            var knots = new List<double> { 0, 0, 1, 1 };

            var surface = new NurbsSurface(1, 1, knots, knots, cp);

            BrepFace brepFace = brep.AddFace(surface);
            BrepLoop loop = brep.AddLoop(brepFace.FaceIndex);

            CreateFaceEdgesAndTrims(brep, surface, loop, vertexIndices, vertexIndexMap, limitPoints);
        }

        /// <summary>
        /// 为面创建边和修剪曲线
        /// 使用NurbsCurve替代LineCurve，以匹配NurbsSurface的参数域
        /// </summary>
        private static void CreateFaceEdgesAndTrims(Brep brep, NurbsSurface surface,
            BrepLoop loop, List<int> vertexIndices, Dictionary<int, int> vertexIndexMap,
            Point3d[] limitPoints)
        {
            for (int i = 0; i < vertexIndices.Count; i++)
            {
                int v0Idx = vertexIndices[i];
                int v1Idx = vertexIndices[(i + 1) % vertexIndices.Count];

                Point3d startPt = limitPoints[v0Idx];
                Point3d endPt = limitPoints[v1Idx];

                // 创建3D边曲线——使用NurbsCurve以保持曲面连续性
                Curve edgeCurve = CreateEdgeCurve(startPt, endPt, surface, i, vertexIndices.Count);

                BrepEdge edge = brep.AddEdge(edgeCurve, vertexIndexMap[v0Idx], vertexIndexMap[v1Idx], new Interval(0, 1));

                // 创建2D修剪曲线
                Curve? trimCurve2d = CreateTrimCurve(i, vertexIndices.Count);
                brep.AddTrim(edge.EdgeIndex, loop.LoopIndex, trimCurve2d, false);
            }
        }

        /// <summary>
        /// 创建边曲线
        /// 对于NurbsSurface面片的边，使用线性NurbsCurve
        /// </summary>
        private static Curve CreateEdgeCurve(Point3d startPt, Point3d endPt,
            NurbsSurface surface, int edgeIndex, int edgeCount)
        {
            // 在曲面上采样边上的点来构建更精确的边曲线
            var samples = new List<Point3d>();
            int sampleCount = 5;

            for (int s = 0; s <= sampleCount; s++)
            {
                double t = (double)s / sampleCount;
                Point3d? pt = SampleSurfaceEdge(surface, edgeIndex, edgeCount, t);
                samples.Add(pt ?? new Point3d(
                    startPt.X + t * (endPt.X - startPt.X),
                    startPt.Y + t * (endPt.Y - startPt.Y),
                    startPt.Z + t * (endPt.Z - startPt.Z)));
            }

            // 如果采样点共线，使用LineCurve
            if (IsCollinear(samples, 1e-8))
                return new LineCurve(startPt, endPt);

            // 否则用NurbsCurve插值
            return CreateInterpolatingNurbsCurve(samples);
        }

        /// <summary>
        /// 在NurbsSurface的参数域边上采样点
        /// </summary>
        private static Point3d? SampleSurfaceEdge(NurbsSurface surface, int edgeIndex, int edgeCount, double t)
        {
            try
            {
                double u, v;
                switch (edgeIndex % edgeCount)
                {
                    case 0: u = t; v = 0; break;       // 底边 v=0
                    case 1: u = 1; v = t; break;       // 右边 u=1
                    case 2: u = 1 - t; v = 1; break;   // 顶边 v=1
                    case 3: u = 0; v = 1 - t; break;   // 左边 u=0
                    default: return null;
                }

                return surface.PointAt(u, v);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 创建2D修剪曲线（参数域中的线性曲线）
        /// </summary>
        private static Curve? CreateTrimCurve(int edgeIndex, int edgeCount)
        {
            // 修剪曲线在参数域[0,1]x[0,1]中
            // 对于四边形面，4条边分别是底、右、顶、左
            Point3d start2d, end2d;
            switch (edgeIndex % edgeCount)
            {
                case 0: start2d = new Point3d(0, 0, 0); end2d = new Point3d(1, 0, 0); break;
                case 1: start2d = new Point3d(1, 0, 0); end2d = new Point3d(1, 1, 0); break;
                case 2: start2d = new Point3d(1, 1, 0); end2d = new Point3d(0, 1, 0); break;
                case 3: start2d = new Point3d(0, 1, 0); end2d = new Point3d(0, 0, 0); break;
                default: return null;
            }

            return new LineCurve(start2d, end2d);
        }

        /// <summary>
        /// 创建通过采样点的NurbsCurve（degree 3插值）
        /// </summary>
        private static NurbsCurve CreateInterpolatingNurbsCurve(List<Point3d> points)
        {
            if (points.Count <= 2)
                return new NurbsCurve(1, [0, 0, 1, 1],
                    [.. points.Select(p => new ControlPoint(p))]);

            // 使用均匀节点向量的degree 3 NurbsCurve
            int degree = Math.Min(3, points.Count - 1);
            int n = points.Count - 1;
            int m = n + degree + 1;

            var knots = new List<double>(m + 1);
            for (int i = 0; i <= degree; i++)
                knots.Add(0);
            for (int i = 1; i <= n - degree; i++)
                knots.Add((double)i / (n - degree + 1));
            for (int i = 0; i <= degree; i++)
                knots.Add(1);

            var controlPoints = points.Select(p => new ControlPoint(p)).ToList();

            return new NurbsCurve(degree, knots, controlPoints);
        }

        /// <summary>
        /// 计算边控制点——使用极限法线偏移使曲面在边处更光滑
        /// </summary>
        private static Point3d ComputeEdgeControlPoint(Point3d p0, Point3d p1, Vector3d n0, Vector3d n1)
        {
            // 边中点
            Point3d mid = new Point3d(
                (p0.X + p1.X) / 2.0,
                (p0.Y + p1.Y) / 2.0,
                (p0.Z + p1.Z) / 2.0);

            // 使用法线偏移来创建微小的曲面弯曲
            Vector3d avgNormal = new Vector3d(
                (n0.X + n1.X) / 2.0,
                (n0.Y + n1.Y) / 2.0,
                (n0.Z + n1.Z) / 2.0);

            // 计算边方向
            Vector3d edgeDir = p1 - p0;
            double edgeLen = edgeDir.Length;

            // 微小偏移量，使曲面在边处有轻微弯曲
            double offset = edgeLen * 0.05;

            return new Point3d(
                mid.X + avgNormal.X * offset,
                mid.Y + avgNormal.Y * offset,
                mid.Z + avgNormal.Z * offset);
        }

        /// <summary>
        /// 外推法计算缺失的边控制点
        /// 当边是边界边（没有相邻面）时使用
        /// </summary>
        private static Point3d ExtrapolatePoint(Point3d corner, Point3d alongEdge, Point3d acrossEdge)
        {
            // 沿对角线方向外推
            return new Point3d(
                corner.X + (alongEdge.X - corner.X) + (acrossEdge.X - corner.X),
                corner.Y + (alongEdge.Y - corner.Y) + (acrossEdge.Y - corner.Y),
                corner.Z + (alongEdge.Z - corner.Z) + (acrossEdge.Z - corner.Z));
        }

        /// <summary>
        /// 外推对角控制点
        /// </summary>
        private static Point3d ExtrapolateDiagonal(Point3d corner, Point3d e1, Point3d e2)
        {
            return new Point3d(
                corner.X + (e1.X - corner.X) + (e2.X - corner.X),
                corner.Y + (e1.Y - corner.Y) + (e2.Y - corner.Y),
                corner.Z + (e1.Z - corner.Z) + (e2.Z - corner.Z));
        }

        /// <summary>
        /// 检查点集是否共线
        /// </summary>
        private static bool IsCollinear(List<Point3d> points, double tolerance)
        {
            if (points.Count <= 2) return true;

            Vector3d dir = points[^1] - points[0];
            if (dir.Length < tolerance) return true;
            dir.Unitize();

            for (int i = 1; i < points.Count - 1; i++)
            {
                Vector3d v = points[i] - points[0];
                double projLen = v.X * dir.X + v.Y * dir.Y + v.Z * dir.Z;
                Vector3d perp = new Vector3d(
                    v.X - projLen * dir.X,
                    v.Y - projLen * dir.Y,
                    v.Z - projLen * dir.Z);
                if (perp.Length > tolerance)
                    return false;
            }
            return true;
        }

        #endregion

        #region PackFaces / MergeFaces

        /// <summary>
        /// 打包BRep面——重新排列面索引以优化内存布局
        /// 对标 Rhino的Brep.PackFaces()
        /// </summary>
        private static void PackBrepFaces(Brep brep)
        {
            if (brep.FaceCount == 0) return;
            // Brep.Standardize() 已包含面索引整理逻辑
            brep.Standardize();
        }

        /// <summary>
        /// 合并共面的相邻BRep面
        /// 对标 Rhino的Brep.MergeCoplanarFaces()
        /// 检测共享边且法线一致的相邻面，合并为更大的面
        /// </summary>
        private static void MergeCoplanarFaces(Brep brep)
        {
            if (brep.FaceCount <= 1) return;

            bool merged;
            int maxIterations = brep.FaceCount;
            int iteration = 0;

            do
            {
                merged = false;
                iteration++;
                if (iteration > maxIterations) break;

                // 查找可以合并的面对
                for (int i = 0; i < brep.FaceCount && !merged; i++)
                {
                    for (int j = i + 1; j < brep.FaceCount && !merged; j++)
                    {
                        if (AreFacesCoplanarAndAdjacent(brep, i, j))
                        {
                            MergeTwoFaces(brep, i, j);
                            merged = true;
                        }
                    }
                }
            } while (merged);
        }

        /// <summary>
        /// 检查两个面是否共面且相邻
        /// </summary>
        private static bool AreFacesCoplanarAndAdjacent(Brep brep, int faceIdx1, int faceIdx2)
        {
            if (faceIdx1 >= brep.FaceCount || faceIdx2 >= brep.FaceCount)
                return false;

            var face1 = brep.Faces[faceIdx1];
            var face2 = brep.Faces[faceIdx2];

            if (face1.Surface == null || face2.Surface == null)
                return false;

            // 检查是否共享边
            bool shareEdge = false;
            var edges1 = GetFaceEdgeIndices(brep, faceIdx1);
            var edges2 = GetFaceEdgeIndices(brep, faceIdx2);

            foreach (int e1 in edges1)
            {
                if (edges2.Contains(e1))
                {
                    shareEdge = true;
                    break;
                }
            }

            if (!shareEdge) return false;

            // 检查法线是否一致（共面判定）
            try
            {
                Vector3d normal1 = face1.Surface.NormalAt(0.5, 0.5);
                Vector3d normal2 = face2.Surface.NormalAt(0.5, 0.5);

                double dot = normal1.X * normal2.X + normal1.Y * normal2.Y + normal1.Z * normal2.Z;

                // 法线平行（共面）
                if (Math.Abs(Math.Abs(dot) - 1.0) > 1e-6) return false;

                // 检查距离——在face2上取一点，看是否在face1的平面上
                Point3d pt2 = face2.Surface.PointAt(0.5, 0.5);
                Point3d pt1 = face1.Surface.PointAt(0.5, 0.5);

                Vector3d diff = pt2 - pt1;
                double dist = Math.Abs(diff.X * normal1.X + diff.Y * normal1.Y + diff.Z * normal1.Z);

                return dist < 1e-6;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 合并两个共面相邻面
        /// </summary>
        private static void MergeTwoFaces(Brep brep, int faceIdx1, int faceIdx2)
        {
            // 简化实现：移除共享边，将face2的环合并到face1
            // 完整实现需要重新构建拓扑，此处使用Standardize确保一致性
            var face1 = brep.Faces[faceIdx1];
            var face2 = brep.Faces[faceIdx2];

            // 将face2的所有环转移到face1
            var loopsToAdd = new List<int>();
            foreach (int li in face2.LoopIndices)
                loopsToAdd.Add(li);

            foreach (int li in loopsToAdd)
            {
                var loop = brep.Loops[li];
                loop.FaceIndex = faceIdx1;
                face1.LoopIndices.Add(li);
            }

            // 清空face2的环引用
            face2.LoopIndices.Clear();

            brep.Standardize();
        }

        /// <summary>
        /// 获取面的所有边索引
        /// </summary>
        private static List<int> GetFaceEdgeIndices(Brep brep, int faceIndex)
        {
            var edges = new List<int>();
            var face = brep.Faces[faceIndex];
            foreach (int li in face.LoopIndices)
            {
                var loop = brep.Loops[li];
                foreach (int ti in loop.TrimIndices)
                {
                    var trim = brep.Trims[ti];
                    if (trim.EdgeIndex >= 0 && !edges.Contains(trim.EdgeIndex))
                        edges.Add(trim.EdgeIndex);
                }
            }
            return edges;
        }

        #endregion

        #region Catmull-Clark细分

        private static SubD SubdivideSubD(SubD subd)
        {
            SubD result = new();

            Dictionary<long, int> edgeVertexMap = new();
            Dictionary<int, int> vertexMap = new();
            Dictionary<int, Point3d> facePoints = new();

            for (int faceIdx = 0; faceIdx < subd.Faces.Count; faceIdx++)
            {
                var face = subd.Faces[faceIdx];
                Point3d facePoint = CalculateFacePoint(subd, face);
                facePoints[faceIdx] = facePoint;
            }

            for (int edgeIdx = 0; edgeIdx < subd.Edges.Count; edgeIdx++)
            {
                var edge = subd.Edges[edgeIdx];
                Point3d edgePoint = CalculateEdgePoint(subd, edge, facePoints);
                SubDVertex newVertex = result.AddVertex(edgePoint);
                edgeVertexMap[GetEdgeKey(edge.StartVertex, edge.EndVertex)] = newVertex.VertexIndex;
            }

            for (int vIdx = 0; vIdx < subd.Vertices.Count; vIdx++)
            {
                Point3d newLocation = CalculateNewVertexPosition(subd, vIdx, facePoints);
                SubDVertex newVertex = result.AddVertex(newLocation);
                vertexMap[vIdx] = newVertex.VertexIndex;
            }

            Dictionary<int, int> facePointVertexMap = new();
            foreach (var kvp in facePoints)
            {
                SubDVertex newVertex = result.AddVertex(kvp.Value);
                facePointVertexMap[kvp.Key] = newVertex.VertexIndex;
            }

            for (int faceIdx = 0; faceIdx < subd.Faces.Count; faceIdx++)
            {
                var face = subd.Faces[faceIdx];
                List<int> faceEdges = [.. face.EdgeIndices];

                for (int i = 0; i < faceEdges.Count; i++)
                {
                    int edgeIdx = faceEdges[i];
                    int nextEdgeIdx = faceEdges[(i + 1) % faceEdges.Count];

                    var edge = subd.Edges[edgeIdx];
                    var nextEdge = subd.Edges[nextEdgeIdx];

                    int v0 = facePointVertexMap[faceIdx];
                    int v1 = edgeVertexMap[GetEdgeKey(edge.StartVertex, edge.EndVertex)];
                    int v2 = vertexMap[edge.EndVertex];
                    int v3 = edgeVertexMap[GetEdgeKey(nextEdge.StartVertex, nextEdge.EndVertex)];

                    result.AddFace([v0, v1, v2, v3]);
                }
            }

            return result;
        }

        private static Point3d CalculateFacePoint(SubD subd, SubDFace face)
        {
            Point3d sum = new(0, 0, 0);
            int count = 0;

            foreach (int edgeIdx in face.EdgeIndices)
            {
                var edge = subd.Edges[edgeIdx];
                sum = new Point3d(
                    sum.X + subd.Vertices[edge.StartVertex].Location.X,
                    sum.Y + subd.Vertices[edge.StartVertex].Location.Y,
                    sum.Z + subd.Vertices[edge.StartVertex].Location.Z
                );
                count++;
            }

            return new Point3d(sum.X / count, sum.Y / count, sum.Z / count);
        }

        private static Point3d CalculateEdgePoint(SubD subd, SubDEdge edge, Dictionary<int, Point3d> facePoints)
        {
            Point3d v0 = subd.Vertices[edge.StartVertex].Location;
            Point3d v1 = subd.Vertices[edge.EndVertex].Location;

            var adjacentFaces = FindAdjacentFaces(subd, edge);

            if (adjacentFaces.Count == 2)
            {
                Point3d f0 = facePoints[adjacentFaces[0]];
                Point3d f1 = facePoints[adjacentFaces[1]];
                return new Point3d(
                    (v0.X + v1.X + f0.X + f1.X) / 4.0,
                    (v0.Y + v1.Y + f0.Y + f1.Y) / 4.0,
                    (v0.Z + v1.Z + f0.Z + f1.Z) / 4.0
                );
            }

            return new Point3d(
                (v0.X + v1.X) / 2.0,
                (v0.Y + v1.Y) / 2.0,
                (v0.Z + v1.Z) / 2.0
            );
        }

        private static Point3d CalculateNewVertexPosition(SubD subd, int vertexIndex, Dictionary<int, Point3d> facePoints)
        {
            Point3d s = subd.Vertices[vertexIndex].Location;

            var adjacentFaces = FindVertexAdjacentFaces(subd, vertexIndex);
            var adjacentEdges = FindVertexAdjacentEdges(subd, vertexIndex);

            bool isBoundary = adjacentEdges.Any(e =>
            {
                var adjFaces = FindAdjacentFaces(subd, e);
                return adjFaces.Count < 2;
            });

            if (isBoundary)
            {
                var boundaryEdges = adjacentEdges.Where(e => FindAdjacentFaces(subd, e).Count < 2).ToList();
                if (boundaryEdges.Count == 0) return s;

                Point3d r = Point3d.Origin;
                foreach (var edge in boundaryEdges)
                {
                    Point3d ev0 = subd.Vertices[edge.StartVertex].Location;
                    Point3d ev1 = subd.Vertices[edge.EndVertex].Location;
                    r = new Point3d(r.X + (ev0.X + ev1.X) / 2.0, r.Y + (ev0.Y + ev1.Y) / 2.0, r.Z + (ev0.Z + ev1.Z) / 2.0);
                }
                int bn = boundaryEdges.Count;
                return new Point3d(
                    (r.X / bn + s.X) / 2.0,
                    (r.Y / bn + s.Y) / 2.0,
                    (r.Z / bn + s.Z) / 2.0
                );
            }

            int n = adjacentFaces.Count;
            if (n == 0) return s;

            Point3d q = Point3d.Origin;
            foreach (int fi in adjacentFaces)
                q = new Point3d(q.X + facePoints[fi].X, q.Y + facePoints[fi].Y, q.Z + facePoints[fi].Z);
            q = new Point3d(q.X / n, q.Y / n, q.Z / n);

            Point3d r2 = Point3d.Origin;
            foreach (var edge in adjacentEdges)
            {
                Point3d ev0 = subd.Vertices[edge.StartVertex].Location;
                Point3d ev1 = subd.Vertices[edge.EndVertex].Location;
                r2 = new Point3d(r2.X + (ev0.X + ev1.X) / 2.0, r2.Y + (ev0.Y + ev1.Y) / 2.0, r2.Z + (ev0.Z + ev1.Z) / 2.0);
            }
            r2 = new Point3d(r2.X / n, r2.Y / n, r2.Z / n);

            return new Point3d(
                (q.X + 2 * r2.X + (n - 3) * s.X) / n,
                (q.Y + 2 * r2.Y + (n - 3) * s.Y) / n,
                (q.Z + 2 * r2.Z + (n - 3) * s.Z) / n
            );
        }

        #endregion

        #region 辅助方法

        private static List<int> FindAdjacentFaces(SubD subd, SubDEdge edge)
        {
            var result = new List<int>();
            for (int fi = 0; fi < subd.Faces.Count; fi++)
            {
                var face = subd.Faces[fi];
                foreach (int eIdx in face.EdgeIndices)
                {
                    if (eIdx == edge.EdgeIndex)
                    {
                        result.Add(fi);
                        break;
                    }
                }
            }
            return result;
        }

        private static List<int> FindVertexAdjacentFaces(SubD subd, int vertexIndex)
        {
            var result = new List<int>();
            for (int fi = 0; fi < subd.Faces.Count; fi++)
            {
                var face = subd.Faces[fi];
                foreach (int eIdx in face.EdgeIndices)
                {
                    var edge = subd.Edges[eIdx];
                    if (edge.StartVertex == vertexIndex || edge.EndVertex == vertexIndex)
                    {
                        result.Add(fi);
                        break;
                    }
                }
            }
            return result;
        }

        private static List<SubDEdge> FindVertexAdjacentEdges(SubD subd, int vertexIndex)
        {
            var result = new List<SubDEdge>();
            for (int ei = 0; ei < subd.Edges.Count; ei++)
            {
                var edge = subd.Edges[ei];
                if (edge.StartVertex == vertexIndex || edge.EndVertex == vertexIndex)
                    result.Add(edge);
            }
            return result;
        }

        /// <summary>
        /// 查找连接两个顶点的边
        /// </summary>
        private static SubDEdge? FindEdgeBetween(SubD subd, int vA, int vB)
        {
            for (int ei = 0; ei < subd.Edges.Count; ei++)
            {
                var edge = subd.Edges[ei];
                if ((edge.StartVertex == vA && edge.EndVertex == vB) ||
                    (edge.StartVertex == vB && edge.EndVertex == vA))
                    return edge;
            }
            return null;
        }

        /// <summary>
        /// 解析面的顶点索引序列
        /// </summary>
        private static List<int> ResolveFaceVertexIndices(SubD subd, SubDFace face)
        {
            var indices = new List<int>();
            if (face.EdgeIndices.Count == 0)
                return indices;

            var firstEdge = subd.Edges[face.EdgeIndices[0]];
            indices.Add(firstEdge.StartVertex);
            indices.Add(firstEdge.EndVertex);

            for (int i = 1; i < face.EdgeIndices.Count; i++)
            {
                var edge = subd.Edges[face.EdgeIndices[i]];
                if (edge.StartVertex == indices[^1])
                    indices.Add(edge.EndVertex);
                else
                    indices.Add(edge.StartVertex);
            }

            if (indices.Count > 0 && indices[^1] == indices[0])
                indices.RemoveAt(indices.Count - 1);

            return indices;
        }

        /// <summary>
        /// 回退极限点计算（当SubDSurfaceInterpolator失败时使用）
        /// 直接使用顶点位置作为极限点的近似
        /// </summary>
        private static Point3d[] ComputeFallbackLimitPoints(SubD subd)
        {
            var points = new Point3d[subd.Vertices.Count];
            for (int i = 0; i < subd.Vertices.Count; i++)
                points[i] = subd.Vertices[i].Location;
            return points;
        }

        private static Mesh ConvertSubDToMesh(SubD subd)
        {
            Mesh mesh = new();

            foreach (var vertex in subd.Vertices)
                mesh.Vertices.AddVertex(vertex.Location);

            foreach (var face in subd.Faces)
            {
                var vertexIndices = ResolveFaceVertexIndices(subd, face);

                if (vertexIndices.Count == 3)
                    mesh.Faces.AddTriFace(vertexIndices[0], vertexIndices[1], vertexIndices[2]);
                else if (vertexIndices.Count == 4)
                    mesh.Faces.AddQuadFace(vertexIndices[0], vertexIndices[1], vertexIndices[2], vertexIndices[3]);
                else if (vertexIndices.Count > 4)
                {
                    for (int i = 1; i < vertexIndices.Count - 1; i++)
                        mesh.Faces.AddTriFace(vertexIndices[0], vertexIndices[i], vertexIndices[i + 1]);
                }
            }

            return mesh;
        }

        private static long GetEdgeKey(int v0, int v1)
        {
            int min = Math.Min(v0, v1);
            int max = Math.Max(v0, v1);
            return ((long)min << 32) | (long)max;
        }

        private static int[] GetFaceIndicesFromMesh(MeshFace face)
        {
            var result = new int[face.VertexCount];
            for (int i = 0; i < face.VertexCount; i++)
                result[i] = face[i];
            return result;
        }

        private static (int, int) FindOppositeVertices(SubD subd, SubDEdge edge, SubDFace face0, SubDFace face1)
        {
            var v0Edges = new HashSet<int>();

            foreach (int eIdx in face0.EdgeIndices)
            {
                var e = subd.Edges[eIdx];
                if (e.StartVertex != edge.StartVertex && e.StartVertex != edge.EndVertex)
                    v0Edges.Add(e.StartVertex);
                if (e.EndVertex != edge.StartVertex && e.EndVertex != edge.EndVertex)
                    v0Edges.Add(e.EndVertex);
            }

            int opp0 = -1, opp1 = -1;
            foreach (int eIdx in face1.EdgeIndices)
            {
                var e = subd.Edges[eIdx];
                if (e.StartVertex != edge.StartVertex && e.StartVertex != edge.EndVertex)
                {
                    if (opp1 < 0) opp1 = e.StartVertex;
                }
                if (e.EndVertex != edge.StartVertex && e.EndVertex != edge.EndVertex)
                {
                    if (opp1 < 0) opp1 = e.EndVertex;
                }
            }

            foreach (var v in v0Edges)
            {
                opp0 = v;
                break;
            }

            return (opp0 >= 0 ? opp0 : edge.StartVertex, opp1 >= 0 ? opp1 : edge.EndVertex);
        }

        #endregion
    }
}
