using Feii.Core.Geometry.Collections;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 纯四边形网格
    /// 对标架构文档4.1.6节
    /// 仅包含四边面，提供四边形专用操作
    /// </summary>
    public class QuadMesh : Mesh
    {
        private readonly QuadFaceList _quadFaces;

        /// <summary>四边形面列表（覆盖基类Faces属性，提供类型安全访问）</summary>
        public override MeshFaceList Faces => _quadFaces;

        /// <summary>四边形面列表（类型安全访问）</summary>
        public QuadFaceList QuadFaces => _quadFaces;

        public QuadMesh() : base()
        {
            _quadFaces = new QuadFaceList();
        }

        /// <summary>
        /// 折叠指定边
        /// 将边两端顶点合并到中点位置
        /// </summary>
        /// <param name="v0">边的第一个顶点索引</param>
        /// <param name="v1">边的第二个顶点索引</param>
        /// <returns>操作结果</returns>
        public Result<VoidResult> CollapseEdge(int v0, int v1)
        {
            if (v0 < 0 || v0 >= Vertices.Count || v1 < 0 || v1 >= Vertices.Count)
                return Result<VoidResult>.Failure(ErrorCodes.Geom.InvalidMesh, "顶点索引超出范围", "QuadMesh");

            var midpoint = (Vertices[v0] + Vertices[v1]) * 0.5;
            Vertices[v0] = midpoint;

            var validFaces = new List<QuadFace>();
            for (int i = 0; i < _quadFaces.Count; i++)
            {
                var face = _quadFaces[i];
                var idx = face.Indices;

                int a = idx.V0 == v1 ? v0 : idx.V0;
                int b = idx.V1 == v1 ? v0 : idx.V1;
                int c = idx.V2 == v1 ? v0 : idx.V2;
                int d = idx.V3 == v1 ? v0 : idx.V3;

                if (a == b || b == c || c == d || d == a)
                    continue;

                validFaces.Add(new QuadFace(a, b, c, d));
            }

            _quadFaces.Clear();
            foreach (var face in validFaces)
                _quadFaces.AddFace(face);

            ComputeNormals();
            return Result<VoidResult>.Success(VoidResult.Success());
        }

        /// <summary>
        /// 分割指定边
        /// 在边中点插入新顶点，将相邻四边形各分割为两个
        /// </summary>
        /// <param name="v0">边的第一个顶点索引</param>
        /// <param name="v1">边的第二个顶点索引</param>
        /// <returns>新顶点的索引</returns>
        public Result<int> SplitEdge(int v0, int v1)
        {
            if (v0 < 0 || v0 >= Vertices.Count || v1 < 0 || v1 >= Vertices.Count)
                return Result<int>.Failure(ErrorCodes.Geom.InvalidMesh, "顶点索引超出范围", "QuadMesh");

            var midpoint = (Vertices[v0] + Vertices[v1]) * 0.5;
            int newVertexIdx = Vertices.AddVertex(midpoint);

            var newFaces = new List<QuadFace>();
            for (int i = 0; i < _quadFaces.Count; i++)
            {
                var face = _quadFaces[i];
                var idx = face.Indices;

                int edgeIdx = -1;
                if (idx.V0 == v0 && idx.V1 == v1) edgeIdx = 0;
                else if (idx.V1 == v0 && idx.V2 == v1) edgeIdx = 1;
                else if (idx.V2 == v0 && idx.V3 == v1) edgeIdx = 2;
                else if (idx.V3 == v0 && idx.V0 == v1) edgeIdx = 3;
                else if (idx.V1 == v0 && idx.V0 == v1) edgeIdx = 0;
                else if (idx.V2 == v0 && idx.V1 == v1) edgeIdx = 1;
                else if (idx.V3 == v0 && idx.V2 == v1) edgeIdx = 2;
                else if (idx.V0 == v0 && idx.V3 == v1) edgeIdx = 3;

                if (edgeIdx < 0)
                {
                    newFaces.Add(face);
                    continue;
                }

                int a = idx.V0, b = idx.V1, c = idx.V2, d = idx.V3;
                if (edgeIdx == 0)
                {
                    // Edge (a→b) split at M, opposite edge is (c→d)
                    var oppMid = (Vertices[c] + Vertices[d]) * 0.5;
                    int oppMidIdx = Vertices.AddVertex(oppMid);
                    newFaces.Add(new QuadFace(a, newVertexIdx, oppMidIdx, d));
                    newFaces.Add(new QuadFace(newVertexIdx, b, c, oppMidIdx));
                }
                else if (edgeIdx == 1)
                {
                    // Edge (b→c) split at M, opposite edge is (d→a)
                    var oppMid = (Vertices[d] + Vertices[a]) * 0.5;
                    int oppMidIdx = Vertices.AddVertex(oppMid);
                    newFaces.Add(new QuadFace(a, b, newVertexIdx, oppMidIdx));
                    newFaces.Add(new QuadFace(oppMidIdx, newVertexIdx, c, d));
                }
                else if (edgeIdx == 2)
                {
                    // Edge (c→d) split at M, opposite edge is (a→b)
                    var oppMid = (Vertices[a] + Vertices[b]) * 0.5;
                    int oppMidIdx = Vertices.AddVertex(oppMid);
                    newFaces.Add(new QuadFace(a, oppMidIdx, newVertexIdx, d));
                    newFaces.Add(new QuadFace(oppMidIdx, b, c, newVertexIdx));
                }
                else
                {
                    // Edge (d→a) split at M, opposite edge is (b→c)
                    var oppMid = (Vertices[b] + Vertices[c]) * 0.5;
                    int oppMidIdx = Vertices.AddVertex(oppMid);
                    newFaces.Add(new QuadFace(a, b, oppMidIdx, newVertexIdx));
                    newFaces.Add(new QuadFace(newVertexIdx, oppMidIdx, c, d));
                }
            }

            _quadFaces.Clear();
            foreach (var face in newFaces)
                _quadFaces.AddFace(face);

            ComputeNormals();
            return Result<int>.Success(newVertexIdx);
        }

        /// <summary>
        /// 细分四边形网格
        /// 使用Catmull-Clark细分方案
        /// </summary>
        /// <param name="iterations">细分迭代次数</param>
        /// <returns>细分后的四边形网格</returns>
        public QuadMesh Subdivide(int iterations = 1)
        {
            var result = this;
            for (int i = 0; i < iterations; i++)
            {
                result = SubdivideOnce(result);
            }
            return result;
        }

        /// <summary>
        /// 转换为纯三角网格
        /// 每个四边形面沿对角线分割为两个三角形
        /// </summary>
        /// <returns>三角网格</returns>
        public new TriMesh ToTriMesh()
        {
            var triMesh = new TriMesh();
            for (int i = 0; i < Vertices.Count; i++)
                triMesh.Vertices.AddVertex(Vertices[i]);

            for (int i = 0; i < Normals.Count; i++)
                triMesh.Normals.AddNormal(Normals[i]);

            for (int i = 0; i < _quadFaces.Count; i++)
            {
                var face = _quadFaces[i];
                var idx = face.Indices;
                triMesh.Faces.AddFace(idx.V0, idx.V1, idx.V2);
                triMesh.Faces.AddFace(idx.V0, idx.V2, idx.V3);
            }

            return triMesh;
        }

        /// <summary>
        /// 单次Catmull-Clark细分
        /// 标准算法步骤：
        /// 1. 计算每个面的面点（面顶点平均值）
        /// 2. 计算每条边的边点（内部边：(v1+v2+f1+f2)/4，边界边：(v1+v2)/2）
        /// 3. 计算每个顶点的新位置（内部顶点：(Q+2R+S)/n，边界顶点：(S+2R)/3）
        /// 4. 连接新点形成新的四边形
        /// </summary>
        private static QuadMesh SubdivideOnce(QuadMesh mesh)
        {
            var result = new QuadMesh();

            // 步骤1：计算每个面的面点
            var facePoints = new Point3d[mesh._quadFaces.Count];
            for (int fi = 0; fi < mesh._quadFaces.Count; fi++)
            {
                var face = mesh._quadFaces[fi];
                var idx = face.Indices;
                facePoints[fi] = (mesh.Vertices[idx.V0] + mesh.Vertices[idx.V1]
                                + mesh.Vertices[idx.V2] + mesh.Vertices[idx.V3]) * 0.25;
            }

            // 构建边-面邻接表
            var edgeFaceMap = new Dictionary<(int, int), List<int>>();
            for (int fi = 0; fi < mesh._quadFaces.Count; fi++)
            {
                var face = mesh._quadFaces[fi];
                var idx = face.Indices;
                AddEdgeFace(edgeFaceMap, idx.V0, idx.V1, fi);
                AddEdgeFace(edgeFaceMap, idx.V1, idx.V2, fi);
                AddEdgeFace(edgeFaceMap, idx.V2, idx.V3, fi);
                AddEdgeFace(edgeFaceMap, idx.V3, idx.V0, fi);
            }

            // 构建顶点-面邻接表
            var vertexFaceMap = new Dictionary<int, List<int>>();
            for (int fi = 0; fi < mesh._quadFaces.Count; fi++)
            {
                var face = mesh._quadFaces[fi];
                var idx = face.Indices;
                AddVertexFace(vertexFaceMap, idx.V0, fi);
                AddVertexFace(vertexFaceMap, idx.V1, fi);
                AddVertexFace(vertexFaceMap, idx.V2, fi);
                AddVertexFace(vertexFaceMap, idx.V3, fi);
            }

            // 构建顶点-边邻接表
            var vertexEdgeMap = new Dictionary<int, List<(int, int)>>();
            foreach (var edge in edgeFaceMap.Keys)
            {
                var (v1, v2) = edge;
                AddVertexEdge(vertexEdgeMap, v1, edge);
                AddVertexEdge(vertexEdgeMap, v2, edge);
            }

            // 识别边界顶点和边界边
            var boundaryEdges = new HashSet<(int, int)>();
            var boundaryVertices = new HashSet<int>();
            foreach (var kvp in edgeFaceMap)
            {
                if (kvp.Value.Count == 1)
                {
                    var (bv1, bv2) = kvp.Key;
                    boundaryEdges.Add(kvp.Key);
                    boundaryVertices.Add(bv1);
                    boundaryVertices.Add(bv2);
                }
            }

            // 步骤2：计算每条边的边点
            var edgePoints = new Dictionary<(int, int), Point3d>();
            foreach (var kvp in edgeFaceMap)
            {
                var (ev1, ev2) = kvp.Key;
                var adjFaces = kvp.Value;
                var v1 = mesh.Vertices[ev1];
                var v2 = mesh.Vertices[ev2];

                if (adjFaces.Count == 2)
                {
                    // 内部边：edge_point = (v1 + v2 + f1 + f2) / 4
                    var f1 = facePoints[adjFaces[0]];
                    var f2 = facePoints[adjFaces[1]];
                    edgePoints[kvp.Key] = (v1 + v2 + f1 + f2) * 0.25;
                }
                else
                {
                    // 边界边：edge_point = (v1 + v2) / 2
                    edgePoints[kvp.Key] = (v1 + v2) * 0.5;
                }
            }

            // 步骤3：计算每个顶点的新位置
            var newVertexPositions = new Point3d[mesh.Vertices.Count];
            for (int vi = 0; vi < mesh.Vertices.Count; vi++)
            {
                var S = mesh.Vertices[vi];

                if (boundaryVertices.Contains(vi))
                {
                    // 边界顶点：new_vertex = (S + 2R) / 3
                    // R = 边界边中点的平均值
                    var boundaryEdgesForVertex = vertexEdgeMap[vi]
                        .Where(e => boundaryEdges.Contains(NormalizeEdge(e)))
                        .ToList();

                    if (boundaryEdgesForVertex.Count == 0)
                    {
                        newVertexPositions[vi] = S;
                        continue;
                    }

                    Point3d R = Point3d.Origin;
                    foreach (var e in boundaryEdgesForVertex)
                    {
                        var (ne1, ne2) = NormalizeEdge(e);
                        R += (mesh.Vertices[ne1] + mesh.Vertices[ne2]) * 0.5;
                    }
                    R /= boundaryEdgesForVertex.Count;

                    newVertexPositions[vi] = (S + R * 2) / 3;
                }
                else
                {
                    // 内部顶点：new_vertex = (Q + 2R + S) / n
                    var adjFaces = vertexFaceMap[vi];
                    var n = adjFaces.Count;

                    // Q = 周围面点的平均值
                    Point3d Q = Point3d.Origin;
                    foreach (var fi in adjFaces)
                        Q += facePoints[fi];
                    Q /= n;

                    // R = 周围边中点的平均值（使用原始边的中点，不是边点）
                    var adjEdges = vertexEdgeMap[vi];
                    Point3d R = Point3d.Origin;
                    foreach (var e in adjEdges)
                    {
                        var (re1, re2) = NormalizeEdge(e);
                        R += (mesh.Vertices[re1] + mesh.Vertices[re2]) * 0.5;
                    }
                    R /= adjEdges.Count;

                    newVertexPositions[vi] = (Q + R * 2 + S * (n - 3)) / n;
                }
            }

            // 创建新顶点索引映射
            var vertexIndexMap = new Dictionary<int, int>();
            var edgeIndexMap = new Dictionary<(int, int), int>();
            var faceIndexMap = new Dictionary<int, int>();

            // 添加新位置的顶点
            for (int vi = 0; vi < mesh.Vertices.Count; vi++)
            {
                vertexIndexMap[vi] = result.Vertices.AddVertex(newVertexPositions[vi]);
            }

            // 添加边点
            foreach (var kvp in edgePoints)
            {
                edgeIndexMap[kvp.Key] = result.Vertices.AddVertex(kvp.Value);
            }

            // 添加面点
            for (int fi = 0; fi < mesh._quadFaces.Count; fi++)
            {
                faceIndexMap[fi] = result.Vertices.AddVertex(facePoints[fi]);
            }

            // 步骤4：连接新点形成新的四边形
            for (int fi = 0; fi < mesh._quadFaces.Count; fi++)
            {
                var face = mesh._quadFaces[fi];
                var idx = face.Indices;

                // 获取四条边的边点索引
                int e0 = edgeIndexMap[NormalizeEdge((idx.V0, idx.V1))];
                int e1 = edgeIndexMap[NormalizeEdge((idx.V1, idx.V2))];
                int e2 = edgeIndexMap[NormalizeEdge((idx.V2, idx.V3))];
                int e3 = edgeIndexMap[NormalizeEdge((idx.V3, idx.V0))];

                // 获取面点索引
                int fp = faceIndexMap[fi];

                // 获取原始顶点的新索引
                int v0 = vertexIndexMap[idx.V0];
                int v1 = vertexIndexMap[idx.V1];
                int v2 = vertexIndexMap[idx.V2];
                int v3 = vertexIndexMap[idx.V3];

                // 创建4个新的四边形
                result._quadFaces.AddFace(new QuadFace(v0, e0, fp, e3));
                result._quadFaces.AddFace(new QuadFace(e0, v1, e1, fp));
                result._quadFaces.AddFace(new QuadFace(fp, e1, v2, e2));
                result._quadFaces.AddFace(new QuadFace(e3, fp, e2, v3));
            }

            result.ComputeNormals();
            return result;
        }

        /// <summary>
        /// 规范化边键（确保小索引在前）
        /// </summary>
        private static (int, int) NormalizeEdge((int, int) edge)
        {
            var (e1, e2) = edge;
            return (Math.Min(e1, e2), Math.Max(e1, e2));
        }

        /// <summary>
        /// 添加边-面邻接关系
        /// </summary>
        private static void AddEdgeFace(Dictionary<(int, int), List<int>> map, int v0, int v1, int fi)
        {
            var key = NormalizeEdge((v0, v1));
            if (!map.TryGetValue(key, out var list))
            {
                list = new List<int>();
                map[key] = list;
            }
            list.Add(fi);
        }

        /// <summary>
        /// 添加顶点-面邻接关系
        /// </summary>
        private static void AddVertexFace(Dictionary<int, List<int>> map, int vi, int fi)
        {
            if (!map.TryGetValue(vi, out var list))
            {
                list = new List<int>();
                map[vi] = list;
            }
            if (!list.Contains(fi))
                list.Add(fi);
        }

        /// <summary>
        /// 添加顶点-边邻接关系
        /// </summary>
        private static void AddVertexEdge(Dictionary<int, List<(int, int)>> map, int vi, (int, int) edge)
        {
            if (!map.TryGetValue(vi, out var list))
            {
                list = new List<(int, int)>();
                map[vi] = list;
            }
            var ne = NormalizeEdge(edge);
            if (!list.Contains(ne))
                list.Add(ne);
        }
    }
}
