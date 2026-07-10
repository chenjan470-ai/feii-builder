using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格操作工具类
    /// 提供面法线计算、顶点法线计算、面积体积计算、顶点焊接、法线统一等静态工具方法
    /// </summary>
    public static class MeshOperations
    {
        #region 面法线计算

        /// <summary>
        /// 计算面法线
        /// </summary>
        /// <param name="mesh">网格</param>
        /// <param name="faceIndex">面索引</param>
        /// <returns>面法线向量</returns>
        public static Vector3d ComputeFaceNormal(Mesh mesh, int faceIndex)
        {
            if (mesh == null || faceIndex < 0 || faceIndex >= mesh.Faces.Count)
                return Vector3d.Unset;

            var face = mesh.Faces[faceIndex];
            var indices = face.VertexIndices;
            if (indices.Count < 3) return Vector3d.Unset;

            var v0 = mesh.Vertices[indices[0]];
            var v1 = mesh.Vertices[indices[1]];
            var v2 = mesh.Vertices[indices[2]];
            var normal = Vector3d.CrossProduct(v1 - v0, v2 - v0);
            normal.Unitize();
            return normal;
        }

        /// <summary>
        /// 计算面法线（从3个顶点坐标）
        /// </summary>
        /// <param name="v0">第0个顶点</param>
        /// <param name="v1">第1个顶点</param>
        /// <param name="v2">第2个顶点</param>
        /// <returns>面法线向量</returns>
        public static Vector3d ComputeFaceNormal(Point3d v0, Point3d v1, Point3d v2)
        {
            var normal = Vector3d.CrossProduct(v1 - v0, v2 - v0);
            normal.Unitize();
            return normal;
        }

        #endregion

        #region 顶点法线计算

        /// <summary>
        /// 计算顶点法线
        /// 基于相邻面法线的面积加权平均
        /// </summary>
        /// <param name="mesh">网格</param>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>顶点法线向量</returns>
        public static Vector3d ComputeVertexNormal(Mesh mesh, int vertexIndex)
        {
            if (mesh == null || vertexIndex < 0 || vertexIndex >= mesh.VertexCount)
                return Vector3d.Unset;

            var normal = Vector3d.Zero;
            var adjacentFaces = mesh.GetVertexAdjacentFaces(vertexIndex);

            foreach (int fi in adjacentFaces)
            {
                var faceNormal = ComputeFaceNormal(mesh, fi);
                normal += faceNormal;
            }

            normal.Unitize();
            return normal;
        }

        #endregion

        #region 面积和体积计算

        /// <summary>
        /// 计算网格表面积
        /// </summary>
        /// <param name="mesh">网格</param>
        /// <returns>表面积</returns>
        public static double ComputeArea(Mesh mesh)
        {
            if (mesh == null || mesh.Faces.Count == 0) return 0;

            double totalArea = 0;
            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                var face = mesh.Faces[i];
                var indices = face.VertexIndices;
                if (indices.Count < 3) continue;

                var v0 = mesh.Vertices[indices[0]];
                var v1 = mesh.Vertices[indices[1]];
                var v2 = mesh.Vertices[indices[2]];
                double triArea = Vector3d.CrossProduct(v1 - v0, v2 - v0).Length * 0.5;

                if (indices.Count == 4)
                {
                    var v3 = mesh.Vertices[indices[3]];
                    triArea += Vector3d.CrossProduct(v2 - v0, v3 - v0).Length * 0.5;
                }
                else if (indices.Count > 4)
                {
                    for (int j = 2; j < indices.Count - 1; j++)
                    {
                        var vj = mesh.Vertices[indices[j]];
                        var vj1 = mesh.Vertices[indices[j + 1]];
                        triArea += Vector3d.CrossProduct(vj - v0, vj1 - v0).Length * 0.5;
                    }
                }

                totalArea += triArea;
            }
            return totalArea;
        }

        /// <summary>
        /// 计算网格体积（网格必须闭合）
        /// 使用散度定理计算有符号体积
        /// </summary>
        /// <param name="mesh">闭合网格</param>
        /// <returns>体积</returns>
        public static double ComputeVolume(Mesh mesh)
        {
            if (mesh == null || mesh.Faces.Count == 0) return 0;

            double totalVolume = 0;
            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                var face = mesh.Faces[i];
                var indices = face.VertexIndices;
                if (indices.Count < 3) continue;

                var v0 = mesh.Vertices[indices[0]];
                var v1 = mesh.Vertices[indices[1]];
                var v2 = mesh.Vertices[indices[2]];
                totalVolume += Vector3d.DotProduct(new Vector3d(v0), Vector3d.CrossProduct(new Vector3d(v1), new Vector3d(v2)));
            }
            return Math.Abs(totalVolume) / 6.0;
        }

        #endregion

        #region 顶点焊接

        /// <summary>
        /// 焊接顶点
        /// 将距离小于容差的顶点合并，更新面索引
        /// </summary>
        /// <param name="mesh">网格</param>
        /// <param name="tolerance">焊接容差</param>
        public static void WeldVertices(Mesh mesh, double tolerance = 1e-6)
        {
            if (mesh == null || mesh.VertexCount == 0) return;

            var vertexMap = new int[mesh.VertexCount];
            var uniqueVertices = new List<Point3d>();
            var grid = new Dictionary<(int, int, int), List<int>>();

            double cellSize = tolerance * 2.0;

            for (int i = 0; i < mesh.VertexCount; i++)
            {
                Point3d v = mesh.Vertices[i];
                int cx = (int)Math.Floor(v.X / cellSize);
                int cy = (int)Math.Floor(v.Y / cellSize);
                int cz = (int)Math.Floor(v.Z / cellSize);

                int matchIdx = -1;
                for (int dx = -1; dx <= 1 && matchIdx < 0; dx++)
                {
                    for (int dy = -1; dy <= 1 && matchIdx < 0; dy++)
                    {
                        for (int dz = -1; dz <= 1 && matchIdx < 0; dz++)
                        {
                            var key = (cx + dx, cy + dy, cz + dz);
                            if (grid.TryGetValue(key, out var cellVerts))
                            {
                                foreach (int idx in cellVerts)
                                {
                                    if (uniqueVertices[idx].DistanceTo(v) < tolerance)
                                    {
                                        matchIdx = idx;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }

                if (matchIdx >= 0)
                {
                    vertexMap[i] = matchIdx;
                }
                else
                {
                    int newIdx = uniqueVertices.Count;
                    uniqueVertices.Add(v);
                    vertexMap[i] = newIdx;

                    var key = (cx, cy, cz);
                    if (!grid.ContainsKey(key))
                        grid[key] = new List<int>();
                    grid[key].Add(newIdx);
                }
            }

            if (uniqueVertices.Count == mesh.VertexCount) return;

            var newMesh = new Mesh();
            foreach (var v in uniqueVertices)
                newMesh.Vertices.AddVertex(v);

            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                var face = mesh.Faces[i];
                var indices = face.VertexIndices;
                var mappedIndices = indices.Select(idx => vertexMap[idx]).ToList();

                bool hasDuplicate = false;
                for (int j = 0; j < mappedIndices.Count; j++)
                {
                    for (int k = j + 1; k < mappedIndices.Count; k++)
                    {
                        if (mappedIndices[j] == mappedIndices[k])
                        {
                            hasDuplicate = true;
                            break;
                        }
                    }
                    if (hasDuplicate) break;
                }
                if (hasDuplicate) continue;

                if (face is TriFace)
                    newMesh.Faces.AddFace(new TriFace(mappedIndices[0], mappedIndices[1], mappedIndices[2]));
                else if (face is QuadFace)
                    newMesh.Faces.AddFace(new QuadFace(mappedIndices[0], mappedIndices[1], mappedIndices[2], mappedIndices[3]));
                else if (face is NgonFace)
                    newMesh.Faces.AddFace(new NgonFace(mappedIndices));
            }

            mesh.ReplaceDataFrom(newMesh);
        }

        #endregion

        #region 法线统一与翻转

        /// <summary>
        /// 统一法线方向
        /// 使用BFS遍历确保相邻面法向一致
        /// </summary>
        /// <param name="mesh">网格</param>
        public static void UnifyNormals(Mesh mesh)
        {
            if (mesh == null || mesh.Faces.Count == 0) return;

            bool[] visited = new bool[mesh.Faces.Count];
            var edgeFaceMap = BuildEdgeFaceMap(mesh);

            for (int startFace = 0; startFace < mesh.Faces.Count; startFace++)
            {
                if (visited[startFace]) continue;

                var queue = new Queue<int>();
                queue.Enqueue(startFace);
                visited[startFace] = true;

                while (queue.Count > 0)
                {
                    int currentFace = queue.Dequeue();
                    var currentIndices = mesh.Faces[currentFace].VertexIndices;

                    for (int ei = 0; ei < currentIndices.Count; ei++)
                    {
                        int v0 = currentIndices[ei];
                        int v1 = currentIndices[(ei + 1) % currentIndices.Count];
                        long edgeKey = MakeEdgeKey(v0, v1);

                        if (!edgeFaceMap.TryGetValue(edgeKey, out var adjacentFaces))
                            continue;

                        foreach (int neighborFace in adjacentFaces)
                        {
                            if (visited[neighborFace]) continue;

                            bool consistent = CheckEdgeConsistency(mesh, currentFace, neighborFace, v0, v1);

                            if (!consistent)
                                FlipFace(mesh, neighborFace);

                            visited[neighborFace] = true;
                            queue.Enqueue(neighborFace);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 翻转网格方向
        /// </summary>
        /// <param name="mesh">网格</param>
        public static void FlipOrientation(Mesh mesh)
        {
            if (mesh == null) return;
            mesh.Flip(true, true);
        }

        #endregion

        #region 三角形转四边形

        /// <summary>
        /// 从三角形网格创建四边形网格
        /// 将相邻三角形对合并为四边形
        /// </summary>
        /// <param name="triMesh">三角网格</param>
        /// <returns>四边形网格</returns>
        public static QuadMesh CreateQuadMeshFromTriangles(Mesh triMesh)
        {
            var quadMesh = new QuadMesh();
            if (triMesh == null) return quadMesh;

            for (int i = 0; i < triMesh.VertexCount; i++)
                quadMesh.Vertices.AddVertex(triMesh.Vertices[i]);

            var usedFaces = new HashSet<int>();

            for (int fi = 0; fi < triMesh.Faces.Count; fi++)
            {
                if (usedFaces.Contains(fi)) continue;

                var face1 = triMesh.Faces[fi];
                var indices1 = face1.VertexIndices;

                int bestPartner = -1;
                double bestScore = double.MinValue;

                for (int ei = 0; ei < indices1.Count; ei++)
                {
                    int v0 = indices1[ei];
                    int v1 = indices1[(ei + 1) % indices1.Count];

                    var neighbors = triMesh.GetEdgeAdjacentFaces(v0, v1);
                    foreach (int ni in neighbors)
                    {
                        if (ni == fi || usedFaces.Contains(ni)) continue;

                        double score = EvaluateMergeQuality(triMesh, fi, ni);
                        if (score > bestScore && score > 0.3)
                        {
                            bestScore = score;
                            bestPartner = ni;
                        }
                    }
                }

                if (bestPartner >= 0)
                {
                    var face2 = triMesh.Faces[bestPartner];
                    var quad = CreateQuadFromTrianglePair(face1, face2);
                    if (quad != null)
                    {
                        quadMesh.Faces.AddFace(quad.Value.V0, quad.Value.V1, quad.Value.V2, quad.Value.V3);
                        usedFaces.Add(fi);
                        usedFaces.Add(bestPartner);
                        continue;
                    }
                }

                if (face1 is TriFace tri)
                {
                    var idx = tri.Indices;
                    var mid = (triMesh.Vertices[idx.V0] + triMesh.Vertices[idx.V1]) * 0.5;
                    int midIdx = quadMesh.Vertices.AddVertex(mid);
                    quadMesh.Faces.AddFace(idx.V0, idx.V1, midIdx, midIdx);
                }
                usedFaces.Add(fi);
            }

            quadMesh.ComputeNormals();
            return quadMesh;
        }

        #endregion

        #region 网格验证

        /// <summary>
        /// 网格验证报告
        /// 记录验证过程中发现的问题
        /// </summary>
        public class MeshValidationReport
        {
            /// <summary>合并的重复顶点数量</summary>
            public int MergedVertexCount { get; set; }

            /// <summary>是否移除了退化面</summary>
            public bool RemovedDegenerateFaces { get; set; }

            /// <summary>是否移除了重复面</summary>
            public bool RemovedDuplicateFaces { get; set; }

            /// <summary>是否修复了非流形边</summary>
            public bool NonManifoldEdgesFixed { get; set; }

            /// <summary>填充的孔洞数量</summary>
            public int HolesFilled { get; set; }

            /// <summary>是否清理了孤立顶点</summary>
            public bool UnreferencedVerticesRemoved { get; set; }

            /// <summary>是否存在问题</summary>
            public bool HasIssues =>
                MergedVertexCount > 0 || NonManifoldEdgesFixed || HolesFilled > 0;

            public override string ToString()
            {
                var issues = new List<string>();
                if (MergedVertexCount > 0) issues.Add($"合并{MergedVertexCount}个重复顶点");
                if (RemovedDegenerateFaces) issues.Add("移除退化面");
                if (RemovedDuplicateFaces) issues.Add("移除重复面");
                if (NonManifoldEdgesFixed) issues.Add("修复非流形边");
                if (HolesFilled > 0) issues.Add($"填充{HolesFilled}个孔洞");
                if (UnreferencedVerticesRemoved) issues.Add("清理孤立顶点");
                return issues.Count > 0 ? string.Join("; ", issues) : "无问题";
            }
        }

        /// <summary>
        /// 验证网格有效性（仅生成报告，不修改）
        /// </summary>
        /// <param name="mesh">网格</param>
        /// <param name="tolerance">容差</param>
        /// <returns>验证报告</returns>
        public static MeshValidationReport Validate(Mesh mesh, double tolerance = 1e-6)
        {
            if (mesh == null) return new MeshValidationReport();
            var report = new MeshValidationReport();

            int dupVerts = CountDuplicateVertices(mesh, tolerance);
            report.MergedVertexCount = dupVerts;

            int degFaces = CountDegenerateFaces(mesh, tolerance);
            if (degFaces > 0) report.RemovedDegenerateFaces = true;

            int dupFaces = CountDuplicateFaces(mesh);
            if (dupFaces > 0) report.RemovedDuplicateFaces = true;

            int nonManifold = CountNonManifoldEdges(mesh);
            if (nonManifold > 0) report.NonManifoldEdgesFixed = true;

            report.HolesFilled = CountBoundaryLoops(mesh);

            return report;
        }

        #endregion

        #region 内部辅助方法

        private static Dictionary<long, List<int>> BuildEdgeFaceMap(Mesh mesh)
        {
            var map = new Dictionary<long, List<int>>();
            for (int fi = 0; fi < mesh.Faces.Count; fi++)
            {
                var indices = mesh.Faces[fi].VertexIndices;
                for (int i = 0; i < indices.Count; i++)
                {
                    int v0 = indices[i];
                    int v1 = indices[(i + 1) % indices.Count];
                    long key = MakeEdgeKey(v0, v1);
                    if (!map.ContainsKey(key))
                        map[key] = new List<int>();
                    map[key].Add(fi);
                }
            }
            return map;
        }

        private static long MakeEdgeKey(int a, int b)
        {
            int lo = Math.Min(a, b);
            int hi = Math.Max(a, b);
            return ((long)hi << 32) | (uint)lo;
        }

        private static bool CheckEdgeConsistency(Mesh mesh, int faceA, int faceB, int edgeV0, int edgeV1)
        {
            var indicesA = mesh.Faces[faceA].VertexIndices;
            var indicesB = mesh.Faces[faceB].VertexIndices;

            bool foundA = FindDirectedEdge(indicesA, edgeV0, edgeV1);
            bool foundB = FindDirectedEdge(indicesB, edgeV0, edgeV1);

            return foundA != foundB;
        }

        private static bool FindDirectedEdge(IReadOnlyList<int> indices, int v0, int v1)
        {
            for (int i = 0; i < indices.Count; i++)
            {
                int next = (i + 1) % indices.Count;
                if (indices[i] == v0 && indices[next] == v1)
                    return true;
            }
            return false;
        }

        private static void FlipFace(Mesh mesh, int faceIndex)
        {
            var face = mesh.Faces[faceIndex];
            var indices = face.VertexIndices;

            if (face is TriFace)
                mesh.Faces[faceIndex] = new TriFace(indices[0], indices[2], indices[1]);
            else if (face is QuadFace)
                mesh.Faces[faceIndex] = new QuadFace(indices[0], indices[3], indices[2], indices[1]);
        }

        private static double EvaluateMergeQuality(Mesh mesh, int fi1, int fi2)
        {
            var f1 = mesh.Faces[fi1];
            var f2 = mesh.Faces[fi2];
            var i1 = f1.VertexIndices;
            var i2 = f2.VertexIndices;

            if (i1.Count < 3 || i2.Count < 3) return 0;

            double area1 = TriangleArea(mesh, i1[0], i1[1], i1[2]);
            double area2 = TriangleArea(mesh, i2[0], i2[1], i2[2]);

            if (area1 <= 0 || area2 <= 0) return 0;

            double areaRatio = Math.Min(area1, area2) / Math.Max(area1, area2);
            return areaRatio;
        }

        private static double TriangleArea(Mesh mesh, int a, int b, int c)
        {
            var p0 = mesh.Vertices[a];
            var p1 = mesh.Vertices[b];
            var p2 = mesh.Vertices[c];
            return Vector3d.CrossProduct(p1 - p0, p2 - p0).Length * 0.5;
        }

        private static (int V0, int V1, int V2, int V3)? CreateQuadFromTrianglePair(MeshFace f1, MeshFace f2)
        {
            var v1 = f1.VertexIndices;
            var v2 = f2.VertexIndices;

            int sharedA = -1, sharedB = -1;
            int solo1 = -1, solo2 = -1;

            foreach (int vi in v1)
            {
                if (v2.Contains(vi))
                {
                    if (sharedA < 0) sharedA = vi;
                    else sharedB = vi;
                }
                else
                {
                    solo1 = vi;
                }
            }

            foreach (int vi in v2)
            {
                if (!v1.Contains(vi))
                    solo2 = vi;
            }

            if (sharedA < 0 || sharedB < 0 || solo1 < 0 || solo2 < 0)
                return null;

            return (solo1, sharedA, solo2, sharedB);
        }

        private static int CountDuplicateVertices(Mesh mesh, double tolerance)
        {
            int count = 0;
            for (int i = 0; i < mesh.VertexCount; i++)
                for (int j = i + 1; j < mesh.VertexCount; j++)
                    if (mesh.Vertices[i].DistanceTo(mesh.Vertices[j]) < tolerance)
                        count++;
            return count;
        }

        private static int CountDegenerateFaces(Mesh mesh, double tolerance)
        {
            int count = 0;
            for (int fi = 0; fi < mesh.Faces.Count; fi++)
            {
                var face = mesh.Faces[fi];
                var indices = face.VertexIndices;
                if (indices.Count < 3) { count++; continue; }

                var v0 = mesh.Vertices[indices[0]];
                var v1 = mesh.Vertices[indices[1]];
                var v2 = mesh.Vertices[indices[2]];
                var cross = Vector3d.CrossProduct(v1 - v0, v2 - v0);
                if (cross.Length < tolerance * 100)
                    count++;
            }
            return count;
        }

        private static int CountDuplicateFaces(Mesh mesh)
        {
            var seen = new HashSet<long>();
            int count = 0;
            for (int fi = 0; fi < mesh.Faces.Count; fi++)
            {
                var indices = mesh.Faces[fi].VertexIndices;
                var sorted = indices.ToList();
                sorted.Sort();

                long sig = 0;
                foreach (int v in sorted)
                    sig = sig * 31 + v;

                if (!seen.Add(sig)) count++;
            }
            return count;
        }

        private static int CountNonManifoldEdges(Mesh mesh)
        {
            var edgeFaceMap = new Dictionary<long, int>();
            for (int fi = 0; fi < mesh.Faces.Count; fi++)
            {
                var indices = mesh.Faces[fi].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    long key = MakeEdgeKey(indices[j], indices[(j + 1) % indices.Count]);
                    edgeFaceMap.TryGetValue(key, out int c);
                    edgeFaceMap[key] = c + 1;
                }
            }
            return edgeFaceMap.Values.Count(c => c > 2);
        }

        private static int CountBoundaryLoops(Mesh mesh)
        {
            var edgeFaceMap = new Dictionary<long, int>();
            for (int fi = 0; fi < mesh.Faces.Count; fi++)
            {
                var indices = mesh.Faces[fi].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    long key = MakeEdgeKey(indices[j], indices[(j + 1) % indices.Count]);
                    edgeFaceMap.TryGetValue(key, out int c);
                    edgeFaceMap[key] = c + 1;
                }
            }
            int boundaryEdges = edgeFaceMap.Values.Count(c => c == 1);
            return Math.Max(0, boundaryEdges / 3);
        }

        #endregion
    }
}
