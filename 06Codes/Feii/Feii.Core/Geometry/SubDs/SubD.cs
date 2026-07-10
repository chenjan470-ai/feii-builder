using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Collections;
using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.MeshRefinements;

namespace Feii.Core.Geometry.SubDs
{
    /// <summary>
    /// 细分曲面
    /// 对标 Rhino.Geometry.SubD
    /// 支持Catmull-Clark细分算法，包含顶点、边、面的完整拓扑结构
    /// </summary>
    public class SubD : GeometryBase
    {
        private readonly SubDVertexList _vertices = new();
        private readonly SubDEdgeList _edges = new();
        private readonly SubDFaceList _faces = new();
        private int _level;

        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.SubD;

        /// <summary>是否可变形</summary>
        public override bool IsDeformable => true;

        /// <summary>顶点列表</summary>
        public SubDVertexList Vertices => _vertices;

        /// <summary>边列表</summary>
        public SubDEdgeList Edges => _edges;

        /// <summary>面列表</summary>
        public SubDFaceList Faces => _faces;

        /// <summary>是否为流形</summary>
        public bool IsManifold => CheckManifold();

        /// <summary>当前细分级别</summary>
        public int Level { get => _level; set => _level = Math.Max(0, value); }

        public SubD() { }

        /// <summary>
        /// 添加顶点
        /// </summary>
        /// <param name="location">顶点位置</param>
        /// <returns>新顶点</returns>
        public SubDVertex AddVertex(Point3d location)
        {
            return _vertices.AddVertex(location);
        }

        /// <summary>
        /// 添加边
        /// </summary>
        /// <param name="startVertex">起始顶点索引</param>
        /// <param name="endVertex">终止顶点索引</param>
        /// <returns>新边</returns>
        public SubDEdge AddEdge(int startVertex, int endVertex)
        {
            var edge = _edges.AddEdge(startVertex, endVertex);
            if (startVertex >= 0 && startVertex < _vertices.Count)
                _vertices[startVertex].AddEdgeIndex(edge.EdgeIndex);
            if (endVertex >= 0 && endVertex < _vertices.Count)
                _vertices[endVertex].AddEdgeIndex(edge.EdgeIndex);
            return edge;
        }

        /// <summary>
        /// 添加面
        /// </summary>
        /// <param name="edgeIndices">边索引集合</param>
        /// <returns>新面</returns>
        public SubDFace AddFace(IEnumerable<int> edgeIndices)
        {
            var face = _faces.AddFace(edgeIndices);
            foreach (int ei in face.EdgeIndices)
            {
                if (ei >= 0 && ei < _edges.Count)
                    _edges[ei].AddFaceIndex(face.FaceIndex);
            }

            var vertexIndices = ResolveFaceVertexIndices(face);
            face.SetVertexIndices(vertexIndices);

            foreach (int vi in vertexIndices)
            {
                if (vi >= 0 && vi < _vertices.Count)
                    _vertices[vi].AddFaceIndex(face.FaceIndex);
            }

            return face;
        }

        /// <summary>
        /// 设置指定索引的边为折痕边
        /// 折痕边在细分时保持尖锐（新点取中点）
        /// </summary>
        public void SetEdgeCrease(int edgeIndex)
        {
            if (edgeIndex >= 0 && edgeIndex < _edges.Count)
                _edges[edgeIndex].SetCrease();
        }

        /// <summary>
        /// 设置指定索引的边为半尖锐边
        /// 锐度0.0=完全光滑, 1.0=完全尖锐(等同于折痕)
        /// </summary>
        public void SetEdgeSharpness(int edgeIndex, double sharpness)
        {
            if (edgeIndex >= 0 && edgeIndex < _edges.Count)
                _edges[edgeIndex].SetSharpness(sharpness);
        }

        /// <summary>
        /// 设置指定索引的顶点为角点
        /// 角点在细分时位置不变
        /// </summary>
        public void SetVertexCorner(int vertexIndex)
        {
            if (vertexIndex >= 0 && vertexIndex < _vertices.Count)
                _vertices[vertexIndex].SetCorner();
        }

        /// <summary>
        /// 自动检测并设置边界顶点和边界边标签
        /// 边界边自动设为折痕边，边界顶点自动标记
        /// </summary>
        public void AutoDetectBoundaryTags()
        {
            var boundaryEdges = FindBoundaryEdges();
            foreach (var ei in boundaryEdges)
                _edges[ei].SetCrease();

            var boundaryVertices = FindBoundaryVertices(boundaryEdges);
            foreach (var vi in boundaryVertices)
            {
                if (IsCornerVertex(vi))
                    _vertices[vi].SetCorner();
                else
                    _vertices[vi].SetCrease();
            }
        }

        /// <summary>
        /// 应用变换矩阵
        /// </summary>
        public override bool Transform(Transform xform)
        {
            foreach (var v in _vertices)
            {
                var loc = v.Location;
                loc.Transform(xform);
                v.Location = loc;
            }
            return true;
        }

        /// <summary>
        /// 获取轴对齐包围盒
        /// </summary>
        public override BoundingBox GetBoundingBox(bool accurate)
        {
            if (_vertices.Count == 0)
                return BoundingBox.Unset;

            // 预分配容量以提高性能，不适合使用集合表达式
#pragma warning disable CA1860 // 集合初始化可以简化 - 但这里需要指定容量
            var points = new List<Point3d>(_vertices.Count);
#pragma warning restore CA1860
            foreach (var v in _vertices)
                points.Add(v.Location);
            return new BoundingBox(points.ToArray().AsSpan());
        }

        /// <summary>
        /// 深度复制细分曲面
        /// </summary>
        public override GeometryBase Duplicate()
        {
            // 后续有属性赋值，不适合使用目标类型 new 表达式
#pragma warning disable CA1859 // 对象初始化可以简化 - 但后续有属性赋值
            var copy = new SubD();
#pragma warning restore CA1859
            copy._level = _level;

            for (int i = 0; i < _vertices.Count; i++)
            {
                var v = _vertices[i];
                var newV = copy.AddVertex(v.Location);
                newV.Tag = v.Tag;
            }

            for (int i = 0; i < _edges.Count; i++)
            {
                var e = _edges[i];
                var newE = copy.AddEdge(e.StartVertex, e.EndVertex);
                newE.Tag = e.Tag;
                newE.Sharpness = e.Sharpness;
            }

            for (int i = 0; i < _faces.Count; i++)
            {
                var f = _faces[i];
                copy.AddFace(f.EdgeIndices);
            }

            return copy;
        }

        /// <summary>
        /// 转换为网格
        /// </summary>
        /// <param name="subdivisionLevel">细分级别</param>
        /// <returns>转换后的网格</returns>
        public Result<Mesh> ToMesh(int subdivisionLevel)
        {
            if (_vertices.Count == 0 || _faces.Count == 0)
                return Result<Mesh>.Success(new Mesh());

            if (subdivisionLevel < 0)
                return Result<Mesh>.Failure("SubD.InvalidSubdivisionLevel", "细分级别不能为负数", "SubD");

            var mesh = new Mesh();

            foreach (var vertex in _vertices)
                mesh.Vertices.AddVertex(vertex.Location);

            foreach (var face in _faces)
            {
                var vertexIndices = face.VertexIndices.Count > 0
                    ? face.VertexIndices
                    : ResolveFaceVertexIndices(face);

                if (vertexIndices.Count < 3)
                    continue;

                if (vertexIndices.Count == 3)
                    mesh.Faces.AddTriFace(vertexIndices[0], vertexIndices[1], vertexIndices[2]);
                else if (vertexIndices.Count == 4)
                    mesh.Faces.AddQuadFace(vertexIndices[0], vertexIndices[1], vertexIndices[2], vertexIndices[3]);
                else
                {
                    for (int i = 1; i < vertexIndices.Count - 1; i++)
                        mesh.Faces.AddTriFace(vertexIndices[0], vertexIndices[i], vertexIndices[i + 1]);
                }
            }

            mesh.ComputeNormals();

            for (int level = 0; level < subdivisionLevel; level++)
                mesh = MeshSubdivision.CatmullClarkSubdivide(mesh);

            return Result<Mesh>.Success(mesh);
        }

        /// <summary>
        /// 转换为Brep（使用极限曲面插值生成NurbsSurface）
        /// 对标 Rhino的SubD.ToBrep()
        /// </summary>
        /// <returns>转换后的Brep</returns>
        public Result<Brep> ToBrep()
        {
            var brep = SubDConverter.ToBrep(this);
            return brep != null
                ? Result<Brep>.Success(brep)
                : Result<Brep>.Failure("SubD.BrepConversionFailed", "SubD转Brep失败", "SubD");
        }

        /// <summary>
        /// 转换为Brep（带选项，使用极限曲面插值生成NurbsSurface）
        /// </summary>
        /// <param name="options">转换选项（PackFaces/MergeFaces）</param>
        /// <returns>转换后的Brep</returns>
        public Result<Brep> ToBrep(SubDToBrepOptions options)
        {
            var brep = SubDConverter.ToBrep(this, options);
            return brep != null
                ? Result<Brep>.Success(brep)
                : Result<Brep>.Failure("SubD.BrepConversionFailed", "SubD转Brep失败", "SubD");
        }

        /// <summary>
        /// 执行一次Catmull-Clark细分，返回新的SubD
        /// </summary>
        /// <returns>细分后的新SubD</returns>
        public Result<SubD> Subdivide()
        {
            if (_vertices.Count == 0 || _faces.Count == 0)
                return Result<SubD>.Success(new SubD());

            // 后续有属性赋值，不适合使用目标类型 new 表达式
#pragma warning disable CA1859 // 对象初始化可以简化 - 但后续有属性赋值
            var result = new SubD();
#pragma warning restore CA1859
            result._level = _level + 1;

            var edgeVertexMap = new Dictionary<long, int>();
            var vertexMap = new Dictionary<int, int>();
            var facePoints = new Dictionary<int, Point3d>();

            for (int faceIdx = 0; faceIdx < _faces.Count; faceIdx++)
            {
                var face = _faces[faceIdx];
                Point3d facePoint = CalculateFacePoint(face);
                facePoints[faceIdx] = facePoint;
            }

            for (int edgeIdx = 0; edgeIdx < _edges.Count; edgeIdx++)
            {
                var edge = _edges[edgeIdx];
                Point3d edgePoint = CalculateEdgePoint(edge, facePoints);
                var newVertex = result.AddVertex(edgePoint);
                edgeVertexMap[GetEdgeKey(edge.StartVertex, edge.EndVertex)] = newVertex.VertexIndex;
            }

            for (int vIdx = 0; vIdx < _vertices.Count; vIdx++)
            {
                Point3d newLocation = CalculateNewVertexPosition(vIdx, facePoints);
                var newVertex = result.AddVertex(newLocation);
                vertexMap[vIdx] = newVertex.VertexIndex;
            }

            var facePointVertexMap = new Dictionary<int, int>();
            foreach (var kvp in facePoints)
            {
                var newVertex = result.AddVertex(kvp.Value);
                facePointVertexMap[kvp.Key] = newVertex.VertexIndex;
            }

            for (int faceIdx = 0; faceIdx < _faces.Count; faceIdx++)
            {
                var face = _faces[faceIdx];
                var faceEdges = new List<int>(face.EdgeIndices);

                for (int i = 0; i < faceEdges.Count; i++)
                {
                    int edgeIdx = faceEdges[i];
                    int nextEdgeIdx = faceEdges[(i + 1) % faceEdges.Count];

                    var edge = _edges[edgeIdx];
                    var nextEdge = _edges[nextEdgeIdx];

                    int v0 = facePointVertexMap[faceIdx];
                    int v1 = edgeVertexMap[GetEdgeKey(edge.StartVertex, edge.EndVertex)];
                    int v2 = vertexMap[edge.EndVertex];
                    int v3 = edgeVertexMap[GetEdgeKey(nextEdge.StartVertex, nextEdge.EndVertex)];

                    result.AddFace([v0, v1, v2, v3]);
                }
            }

            return Result<SubD>.Success(result);
        }

        /// <summary>
        /// 清除所有数据
        /// </summary>
        public void Clear()
        {
            _vertices.Clear();
            _edges.Clear();
            _faces.Clear();
            _level = 0;
        }

        /// <summary>
        /// 从网格创建SubD
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <returns>创建的SubD</returns>
        public static Result<SubD> CreateFromMesh(Mesh mesh)
        {
            if (mesh == null)
                return Result<SubD>.Failure("SubD.NullMesh", "输入网格不能为null", "SubD");

            if (mesh.VertexCount == 0 || mesh.FaceCount == 0)
                return Result<SubD>.Success(new SubD());

            var subd = new SubD();

            for (int i = 0; i < mesh.VertexCount; i++)
                subd.AddVertex(mesh.Vertices[i]);

            var edgeMap = new Dictionary<(int, int), int>();
            var edgeFaceCount = new Dictionary<(int, int), int>();

            foreach (var f in mesh.Faces)
            {
                var indices = GetFaceIndicesFromMeshFace(f);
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
                var indices = GetFaceIndicesFromMeshFace(f);
                var edgeIndices = new List<int>();
                for (int i = 0; i < indices.Length; i++)
                {
                    int a = indices[i], b = indices[(i + 1) % indices.Length];
                    var key = (Math.Min(a, b), Math.Max(a, b));
                    edgeIndices.Add(edgeMap[key]);
                }
                subd.AddFace(edgeIndices);
            }

            return Result<SubD>.Success(subd);
        }

        /// <summary>
        /// 从Brep创建SubD
        /// </summary>
        /// <param name="brep">输入Brep</param>
        /// <returns>创建的SubD</returns>
        public static Result<SubD> CreateFromBrep(Brep brep)
        {
            if (brep == null)
                return Result<SubD>.Failure("SubD.NullBrep", "输入Brep不能为null", "SubD");

            var mesh = new Mesh();
            foreach (var vertex in brep.Vertices)
                mesh.Vertices.AddVertex(vertex.Location);

            foreach (var face in brep.Faces)
            {
                var loopVerts = GetBrepFaceVertexIndices(brep, face);
                if (loopVerts.Count >= 3)
                {
                    if (loopVerts.Count == 3)
                        mesh.Faces.AddTriFace(loopVerts[0], loopVerts[1], loopVerts[2]);
                    else if (loopVerts.Count == 4)
                        mesh.Faces.AddQuadFace(loopVerts[0], loopVerts[1], loopVerts[2], loopVerts[3]);
                    else
                    {
                        for (int i = 1; i < loopVerts.Count - 1; i++)
                            mesh.Faces.AddTriFace(loopVerts[0], loopVerts[i], loopVerts[i + 1]);
                    }
                }
            }

            return CreateFromMesh(mesh);
        }

        #region 私有方法

        private List<int> FindBoundaryEdges()
        {
            var boundary = new List<int>();
            for (int ei = 0; ei < _edges.Count; ei++)
            {
                if (_edges[ei].FaceIndices.Count < 2)
                    boundary.Add(ei);
            }
            return boundary;
        }

        private HashSet<int> FindBoundaryVertices(List<int> boundaryEdgeIndices)
        {
            var verts = new HashSet<int>();
            foreach (var ei in boundaryEdgeIndices)
            {
                verts.Add(_edges[ei].StartVertex);
                verts.Add(_edges[ei].EndVertex);
            }
            return verts;
        }

        private bool IsCornerVertex(int vertexIndex)
        {
            int creaseCount = 0;
            foreach (int ei in _vertices[vertexIndex].EdgeIndices)
            {
                if (_edges[ei].IsCrease)
                    creaseCount++;
            }
            return creaseCount >= 2;
        }

        private bool CheckManifold()
        {
            foreach (var edge in _edges)
            {
                if (edge.FaceIndices.Count > 2)
                    return false;
            }
            return true;
        }

        private List<int> ResolveFaceVertexIndices(SubDFace face)
        {
            var indices = new List<int>();
            if (face.EdgeIndices.Count == 0)
                return indices;

            var firstEdge = _edges[face.EdgeIndices[0]];
            indices.Add(firstEdge.StartVertex);
            indices.Add(firstEdge.EndVertex);

            for (int i = 1; i < face.EdgeIndices.Count; i++)
            {
                var edge = _edges[face.EdgeIndices[i]];
                if (edge.StartVertex == indices[^1])
                    indices.Add(edge.EndVertex);
                else
                    indices.Add(edge.StartVertex);
            }

            if (indices.Count > 0 && indices[^1] == indices[0])
                indices.RemoveAt(indices.Count - 1);

            return indices;
        }

        private Point3d CalculateFacePoint(SubDFace face)
        {
            var vertexIndices = face.VertexIndices.Count > 0
                ? face.VertexIndices
                : ResolveFaceVertexIndices(face);

            if (vertexIndices.Count == 0)
                return Point3d.Origin;

            double x = 0, y = 0, z = 0;
            foreach (int vi in vertexIndices)
            {
                var v = _vertices[vi].Location;
                x += v.X;
                y += v.Y;
                z += v.Z;
            }
            int n = vertexIndices.Count;
            return new Point3d(x / n, y / n, z / n);
        }

        private Point3d CalculateEdgePoint(SubDEdge edge, Dictionary<int, Point3d> facePoints)
        {
            Point3d v0 = _vertices[edge.StartVertex].Location;
            Point3d v1 = _vertices[edge.EndVertex].Location;

            if (edge.IsCrease || edge.FaceIndices.Count < 2)
            {
                return new Point3d(
                    (v0.X + v1.X) / 2.0,
                    (v0.Y + v1.Y) / 2.0,
                    (v0.Z + v1.Z) / 2.0);
            }

            Point3d f0 = facePoints[edge.FaceIndices[0]];
            Point3d f1 = facePoints[edge.FaceIndices[1]];
            return new Point3d(
                (v0.X + v1.X + f0.X + f1.X) / 4.0,
                (v0.Y + v1.Y + f0.Y + f1.Y) / 4.0,
                (v0.Z + v1.Z + f0.Z + f1.Z) / 4.0);
        }

        private Point3d CalculateNewVertexPosition(int vertexIndex, Dictionary<int, Point3d> facePoints)
        {
            var vertex = _vertices[vertexIndex];
            Point3d s = vertex.Location;

            bool isBoundary = vertex.EdgeIndices.Any(ei =>
                _edges[ei].IsCrease || _edges[ei].FaceIndices.Count < 2);

            if (isBoundary)
            {
                var boundaryEdges = vertex.EdgeIndices
                    .Where(ei => _edges[ei].IsCrease || _edges[ei].FaceIndices.Count < 2)
                    .ToList();

                if (boundaryEdges.Count == 0) return s;

                Point3d r = Point3d.Origin;
                foreach (int ei in boundaryEdges)
                {
                    var edge = _edges[ei];
                    Point3d v0 = _vertices[edge.StartVertex].Location;
                    Point3d v1 = _vertices[edge.EndVertex].Location;
                    r += new Point3d((v0.X + v1.X) / 2.0, (v0.Y + v1.Y) / 2.0, (v0.Z + v1.Z) / 2.0);
                }
                int bn = boundaryEdges.Count;
                return new Point3d(
                    (r.X / bn + s.X) / 2.0,
                    (r.Y / bn + s.Y) / 2.0,
                    (r.Z / bn + s.Z) / 2.0);
            }

            int n = vertex.FaceIndices.Count;
            if (n == 0) return s;

            Point3d q = Point3d.Origin;
            foreach (int fi in vertex.FaceIndices)
            {
                if (facePoints.TryGetValue(fi, out var fp))
                    q += fp;
            }
            q /= n;

            Point3d r2 = Point3d.Origin;
            foreach (int ei in vertex.EdgeIndices)
            {
                var edge = _edges[ei];
                Point3d v0 = _vertices[edge.StartVertex].Location;
                Point3d v1 = _vertices[edge.EndVertex].Location;
                r2 += new Point3d((v0.X + v1.X) / 2.0, (v0.Y + v1.Y) / 2.0, (v0.Z + v1.Z) / 2.0);
            }
            r2 /= n;

            return new Point3d(
                (q.X + 2 * r2.X + (n - 3) * s.X) / n,
                (q.Y + 2 * r2.Y + (n - 3) * s.Y) / n,
                (q.Z + 2 * r2.Z + (n - 3) * s.Z) / n);
        }

        private static int[] GetFaceIndicesFromMeshFace(MeshFace face)
        {
            return face.IsTriangle
                ? [face[0], face[1], face[2]]
                : [face[0], face[1], face[2], face[3]];
        }

        private static long GetEdgeKey(int v0, int v1)
        {
            int min = Math.Min(v0, v1);
            int max = Math.Max(v0, v1);
            return ((long)min << 32) | (long)max;
        }

        private static List<int> GetBrepFaceVertexIndices(Brep brep, BrepFace face)
        {
            var result = new List<int>();
            if (face.LoopIndices.Count == 0) return result;
            var loop = brep.Loops[face.LoopIndices[0]];
            if (loop == null) return result;

            foreach (int trimIdx in loop.TrimIndices)
            {
                var trim = brep.Trims[trimIdx];
                if (trim != null && trim.EdgeIndex >= 0 && trim.EdgeIndex < brep.Edges.Count)
                {
                    var edge = brep.Edges[trim.EdgeIndex];
                    if (!result.Contains(edge.StartVertex))
                        result.Add(edge.StartVertex);
                    if (!result.Contains(edge.EndVertex))
                        result.Add(edge.EndVertex);
                }
            }
            return result;
        }

        #endregion
    }
}
