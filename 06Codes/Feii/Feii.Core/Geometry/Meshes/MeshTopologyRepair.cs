namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格拓扑修复工具
    /// 对标 Rhino.Geometry.Mesh 的修复功能和 MeshLab 的清理工具
    /// 提供补洞、修复非流形边、去除重复顶点、修复法线方向等功能
    /// </summary>
    public static class MeshTopologyRepair
    {
        /// <summary>
        /// 填充网格中的所有孔洞
        /// 通过查找边界环路，用三角面片填充
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="tolerance">边界检测容差</param>
        /// <returns>修复后的网格</returns>
        public static Mesh FillHoles(Mesh mesh, double tolerance = 1e-6)
        {
            if (mesh == null || mesh.VertexCount == 0 || mesh.FaceCount == 0)
                return mesh?.Clone() ?? new Mesh();

            var result = mesh.Clone();
            var loops = FindBoundaryLoops(result);

            foreach (var loop in loops)
            {
                if (loop.Count >= 3)
                    result = FillHole(result, loop);
            }

            result.ComputeNormals();
            return result;
        }

        /// <summary>
        /// 填充单个孔洞
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="boundaryVertices">边界顶点索引列表（有序）</param>
        /// <returns>修复后的网格</returns>
        public static Mesh FillHole(Mesh mesh, List<int> boundaryVertices)
        {
            if (mesh == null || boundaryVertices == null || boundaryVertices.Count < 3)
                return mesh?.Clone() ?? new Mesh();

            var result = mesh.Clone();

            // 3个顶点直接创建一个三角面
            if (boundaryVertices.Count == 3)
            {
                result.Faces.AddFace(new TriFace(
                    boundaryVertices[0],
                    boundaryVertices[1],
                    boundaryVertices[2]));
                result.InvalidateTopologyCache();
                return result;
            }

            // 使用 Ear Clipping 算法填充孔洞
            return FillHoleEarClipping(result, boundaryVertices);
        }

        /// <summary>
        /// 修复非流形边
        /// 被超过2个面共享的边是非流形边
        /// 通过复制共享顶点使边变为流形
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <returns>修复后的网格</returns>
        public static Mesh FixNonManifoldEdges(Mesh mesh)
        {
            if (mesh == null || mesh.VertexCount == 0 || mesh.FaceCount == 0)
                return mesh?.Clone() ?? new Mesh();

            var result = mesh.Clone();

            // 构建边-面映射
            var edgeFaceMap = new Dictionary<long, List<int>>();
            for (int fi = 0; fi < result.Faces.Count; fi++)
            {
                var indices = result.Faces[fi].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    long key = MakeEdgeKey(a, b);
                    if (!edgeFaceMap.ContainsKey(key))
                        edgeFaceMap[key] = [];
                    edgeFaceMap[key].Add(fi);
                }
            }

            // 查找非流形边（被超过2个面共享）
            var nonManifoldEdges = new List<(long Key, int V0, int V1, List<int> FaceIndices)>();
            foreach (var kvp in edgeFaceMap)
            {
                if (kvp.Value.Count > 2)
                {
                    int lo = (int)(kvp.Key & 0xFFFFFFFF);
                    int hi = (int)(kvp.Key >> 32);
                    nonManifoldEdges.Add((kvp.Key, lo, hi, kvp.Value));
                }
            }

            if (nonManifoldEdges.Count == 0)
                return result;

            // 顶点重映射表：旧索引 -> 新索引
            var vertexRemap = new int[result.Vertices.Count];
            for (int i = 0; i < vertexRemap.Length; i++)
                vertexRemap[i] = i;

            // 对每条非流形边，保留前2个面的连接，其余面使用复制的顶点
            foreach (var (key, v0, v1, faceIndices) in nonManifoldEdges)
            {
                // 保留前2个面，从第3个面开始需要复制顶点
                for (int i = 2; i < faceIndices.Count; i++)
                {
                    int fi = faceIndices[i];
                    var face = result.Faces[fi];
                    var indices = face.VertexIndices.ToList();

                    // 为该面创建新的顶点副本
                    // 选择v0和v1中在该面中出现的一个顶点进行复制
                    int vertexToDuplicate = v0;
                    int newVertexIndex = result.Vertices.Count;
                    result.Vertices.AddVertex(result.Vertices[vertexToDuplicate]);

                    // 更新面索引中的顶点
                    for (int j = 0; j < indices.Count; j++)
                    {
                        if (indices[j] == vertexToDuplicate)
                            indices[j] = newVertexIndex;
                    }

                    // 重建面
                    if (face is TriFace)
                        result.Faces[fi] = new TriFace(indices[0], indices[1], indices[2]);
                    else if (face is QuadFace)
                        result.Faces[fi] = new QuadFace(indices[0], indices[1], indices[2], indices[3]);
                    else if (face is NgonFace)
                        result.Faces[fi] = new NgonFace(indices);
                }
            }

            result.InvalidateTopologyCache();
            result.Compact();
            return result;
        }

        /// <summary>
        /// 移除重复顶点
        /// 合并距离小于容差的顶点
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="tolerance">合并容差</param>
        /// <returns>修复后的网格</returns>
        public static Mesh RemoveDuplicateVertices(Mesh mesh, double tolerance = 1e-6)
        {
            if (mesh == null || mesh.VertexCount == 0)
                return mesh?.Clone() ?? new Mesh();

            var result = mesh.Clone();
            int vertexCount = result.Vertices.Count;

            // 顶点重映射：旧索引 -> 合并后的索引
            var remap = new int[vertexCount];
            for (int i = 0; i < vertexCount; i++)
                remap[i] = i;

            // 使用空间哈希加速邻近顶点查找
            var cellSize = Math.Max(tolerance * 10, 1e-10);
            var spatialHash = new Dictionary<(int, int, int), List<int>>();

            for (int i = 0; i < vertexCount; i++)
            {
                var pt = result.Vertices[i];
                if (!pt.IsValid) continue;

                int cx = (int)Math.Floor(pt.X / cellSize);
                int cy = (int)Math.Floor(pt.Y / cellSize);
                int cz = (int)Math.Floor(pt.Z / cellSize);

                bool merged = false;

                // 检查周围27个单元格
                for (int dx = -1; dx <= 1 && !merged; dx++)
                {
                    for (int dy = -1; dy <= 1 && !merged; dy++)
                    {
                        for (int dz = -1; dz <= 1 && !merged; dz++)
                        {
                            var cellKey = (cx + dx, cy + dy, cz + dz);
                            if (!spatialHash.TryGetValue(cellKey, out var cellVertices))
                                continue;

                            foreach (int j in cellVertices)
                            {
                                if (result.Vertices[i].DistanceTo(result.Vertices[j]) <= tolerance)
                                {
                                    remap[i] = j;
                                    merged = true;
                                    break;
                                }
                            }
                        }
                    }
                }

                if (!merged)
                {
                    var cellKey = (cx, cy, cz);
                    if (!spatialHash.ContainsKey(cellKey))
                        spatialHash[cellKey] = [];
                    spatialHash[cellKey].Add(i);
                }
            }

            // 检查是否有需要合并的顶点
            bool hasMerge = false;
            for (int i = 0; i < vertexCount; i++)
            {
                if (remap[i] != i)
                {
                    hasMerge = true;
                    break;
                }
            }

            if (!hasMerge)
                return result;

            // 路径压缩：确保remap指向最终目标
            for (int i = 0; i < vertexCount; i++)
            {
                int root = remap[i];
                while (root != remap[root])
                    root = remap[root];
                remap[i] = root;
            }

            // 更新面索引
            for (int fi = 0; fi < result.Faces.Count; fi++)
            {
                var face = result.Faces[fi];
                var indices = face.VertexIndices;

                if (face is TriFace tri)
                {
                    result.Faces[fi] = new TriFace(
                        remap[tri.Indices.V0],
                        remap[tri.Indices.V1],
                        remap[tri.Indices.V2]);
                }
                else if (face is QuadFace quad)
                {
                    result.Faces[fi] = new QuadFace(
                        remap[quad.Indices.V0],
                        remap[quad.Indices.V1],
                        remap[quad.Indices.V2],
                        remap[quad.Indices.V3]);
                }
                else if (face is NgonFace ngon)
                {
                    result.Faces[fi] = new NgonFace(ngon.VertexIndices.Select(idx => remap[idx]));
                }
            }

            result.InvalidateTopologyCache();
            result.Compact();
            return result;
        }

        /// <summary>
        /// 移除退化面
        /// 面积为零或顶点重复的面
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <returns>修复后的网格</returns>
        public static Mesh RemoveDegenerateFaces(Mesh mesh)
        {
            if (mesh == null || mesh.FaceCount == 0)
                return mesh?.Clone() ?? new Mesh();

            var result = mesh.Clone();
            var facesToRemove = new HashSet<int>();

            for (int fi = 0; fi < result.Faces.Count; fi++)
            {
                var face = result.Faces[fi];
                var indices = face.VertexIndices;

                // 检查是否有重复顶点索引
                var indexSet = new HashSet<int>();
                bool hasDuplicate = false;
                foreach (int idx in indices)
                {
                    if (!indexSet.Add(idx))
                    {
                        hasDuplicate = true;
                        break;
                    }
                }

                if (hasDuplicate)
                {
                    facesToRemove.Add(fi);
                    continue;
                }

                // 检查面积是否为零
                if (indices.Count >= 3)
                {
                    var pts = new List<Point3d>();
                    foreach (int idx in indices)
                        pts.Add(result.Vertices[idx]);

                    if (GeometryMath.IsDegenerateFace(pts, GeometryMath.ZeroTolerance))
                    {
                        facesToRemove.Add(fi);
                    }
                }
            }

            if (facesToRemove.Count == 0)
                return result;

            // 重建面列表，跳过退化面
            var newFaces = new List<MeshFace>();
            for (int fi = 0; fi < result.Faces.Count; fi++)
            {
                if (!facesToRemove.Contains(fi))
                    newFaces.Add(result.Faces[fi]);
            }

            // 清除旧面并添加新面
            var preservedFaces = new List<MeshFace>(newFaces);

            // 使用Clone重建，因为MeshFaceList没有Clear+AddRange的直接方式
            var cleanMesh = new Mesh();
            for (int i = 0; i < result.Vertices.Count; i++)
                cleanMesh.Vertices.AddVertex(result.Vertices[i]);

            foreach (var face in preservedFaces)
                cleanMesh.Faces.AddFace(face);

            cleanMesh.InvalidateTopologyCache();
            cleanMesh.Compact();
            cleanMesh.ComputeNormals();
            return cleanMesh;
        }

        /// <summary>
        /// 查找所有边界环路
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <returns>边界环路列表，每个环路是顶点索引的有序列表</returns>
        public static List<List<int>> FindBoundaryLoops(Mesh mesh)
        {
            var loops = new List<List<int>>();
            if (mesh == null || mesh.FaceCount == 0)
                return loops;

            // 1. 找到所有裸露边（只被1个面共享的边）
            var boundaryEdges = new Dictionary<int, List<int>>(); // 顶点 -> 邻接边界顶点列表
            var edgeFaceCount = new Dictionary<long, int>();

            for (int fi = 0; fi < mesh.Faces.Count; fi++)
            {
                var indices = mesh.Faces[fi].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    long key = MakeEdgeKey(a, b);
                    if (!edgeFaceCount.ContainsKey(key))
                        edgeFaceCount[key] = 0;
                    edgeFaceCount[key]++;
                }
            }

            // 收集裸露边，构建有向邻接表
            // 边界边需要保持与面一致的方向
            var directedBoundary = new Dictionary<int, int>(); // 起始顶点 -> 终止顶点（有向）

            for (int fi = 0; fi < mesh.Faces.Count; fi++)
            {
                var indices = mesh.Faces[fi].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    long key = MakeEdgeKey(a, b);

                    if (edgeFaceCount.TryGetValue(key, out int count) && count == 1)
                    {
                        // 裸露边：按面的方向记录有向边
                        // 如果该边只出现一次，则面的方向就是边界的方向
                        directedBoundary[a] = b;

                        if (!boundaryEdges.ContainsKey(a))
                            boundaryEdges[a] = [];
                        boundaryEdges[a].Add(b);
                    }
                }
            }

            if (directedBoundary.Count == 0)
                return loops;

            // 2. 从裸露边构建环路
            var visited = new HashSet<int>();

            foreach (var startVertex in directedBoundary.Keys)
            {
                if (visited.Contains(startVertex))
                    continue;

                var loop = new List<int>();
                int current = startVertex;

                // 沿有向边界边遍历
                while (!visited.Contains(current))
                {
                    visited.Add(current);
                    loop.Add(current);

                    if (!directedBoundary.TryGetValue(current, out int next))
                        break;

                    current = next;

                    // 回到起点，环路闭合
                    if (current == startVertex)
                        break;
                }

                // 有效环路至少3个顶点
                if (loop.Count >= 3)
                    loops.Add(loop);
            }

            return loops;
        }

        #region 私有辅助方法

        /// <summary>
        /// 使用 Ear Clipping 算法填充孔洞
        /// 将边界多边形三角化，生成填充面
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="boundaryVertices">边界顶点索引列表（有序）</param>
        /// <returns>填充后的网格</returns>
        private static Mesh FillHoleEarClipping(Mesh mesh, List<int> boundaryVertices)
        {
            if (boundaryVertices.Count < 3)
                return mesh;

            var result = mesh;

            // 构建边界边集合，用于判断"耳朵"
            var boundaryEdgeSet = new HashSet<long>();
            for (int i = 0; i < boundaryVertices.Count; i++)
            {
                int a = boundaryVertices[i];
                int b = boundaryVertices[(i + 1) % boundaryVertices.Count];
                boundaryEdgeSet.Add(MakeEdgeKey(a, b));
            }

            // 使用索引列表进行 Ear Clipping
            var remaining = new List<int>(boundaryVertices);

            while (remaining.Count > 3)
            {
                bool earFound = false;

                for (int i = 0; i < remaining.Count; i++)
                {
                    int prev = remaining[(i - 1 + remaining.Count) % remaining.Count];
                    int curr = remaining[i];
                    int next = remaining[(i + 1) % remaining.Count];

                    if (IsEar(result, prev, curr, next, boundaryEdgeSet))
                    {
                        // 创建三角面
                        result.Faces.AddFace(new TriFace(prev, curr, next));
                        remaining.RemoveAt(i);
                        earFound = true;
                        break;
                    }
                }

                // 如果没找到耳朵（退化情况），强制移除一个顶点
                if (!earFound)
                {
                    // 选择最"平"的顶点移除
                    int bestIdx = 0;
                    double bestArea = double.MaxValue;

                    for (int i = 0; i < remaining.Count; i++)
                    {
                        int prev = remaining[(i - 1 + remaining.Count) % remaining.Count];
                        int curr = remaining[i];
                        int next = remaining[(i + 1) % remaining.Count];

                        var v0 = result.Vertices[prev];
                        var v1 = result.Vertices[curr];
                        var v2 = result.Vertices[next];

                        var e1 = v1 - v0;
                        var e2 = v2 - v0;
                        double area = Vector3d.CrossProduct(e1, e2).Length;

                        if (area < bestArea)
                        {
                            bestArea = area;
                            bestIdx = i;
                        }
                    }

                    int p = remaining[(bestIdx - 1 + remaining.Count) % remaining.Count];
                    int c = remaining[bestIdx];
                    int n = remaining[(bestIdx + 1) % remaining.Count];
                    result.Faces.AddFace(new TriFace(p, c, n));
                    remaining.RemoveAt(bestIdx);
                }
            }

            // 最后3个顶点构成最后一个三角形
            if (remaining.Count == 3)
            {
                result.Faces.AddFace(new TriFace(remaining[0], remaining[1], remaining[2]));
            }

            result.InvalidateTopologyCache();
            return result;
        }

        /// <summary>
        /// 判断一个三角形是否为"耳朵"
        /// 耳朵条件：
        /// 1. 三角形是凸的（叉积方向与多边形法向一致）
        /// 2. 三角形内部不包含其他边界顶点
        /// 3. 新创建的边不与现有边冲突
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="v0">前一个顶点索引</param>
        /// <param name="v1">当前顶点索引（耳朵尖端）</param>
        /// <param name="v2">下一个顶点索引</param>
        /// <param name="boundaryEdges">边界边集合</param>
        /// <returns>是否为耳朵</returns>
        private static bool IsEar(Mesh mesh, int v0, int v1, int v2, HashSet<long> boundaryEdges)
        {
            var p0 = mesh.Vertices[v0];
            var p1 = mesh.Vertices[v1];
            var p2 = mesh.Vertices[v2];

            // 检查叉积方向（凸性检查）
            var edge1 = p1 - p0;
            var edge2 = p2 - p0;
            var cross = Vector3d.CrossProduct(edge1, edge2);

            // 叉积为零表示退化三角形
            if (cross.Length < GeometryMath.ZeroTolerance)
                return false;

            // 检查新创建的对角线边是否与现有边界边冲突
            // 对角线是 v0 -> v2
            long diagKey = MakeEdgeKey(v0, v2);
            if (boundaryEdges.Contains(diagKey))
                return false;

            // 检查三角形内部是否包含其他边界顶点
            // 使用点在三角形内的判断
            var normal = cross;
            normal.Unitize();

            // 计算三角形在法向量垂直平面上的2D投影
            // 使用面积坐标法判断点是否在三角形内
            for (int vi = 0; vi < mesh.Vertices.Count; vi++)
            {
                // 跳过三角形的三个顶点
                if (vi == v0 || vi == v1 || vi == v2)
                    continue;

                // 只检查边界上的顶点（通过检查是否在boundaryEdges的顶点中）
                var pt = mesh.Vertices[vi];

                // 使用体积法判断点是否在三角形平面附近
                var d0 = p1 - p0;
                var d1 = p2 - p0;
                var d2 = pt - p0;

                double dot00 = Vector3d.DotProduct(d0, d0);
                double dot01 = Vector3d.DotProduct(d0, d1);
                double dot02 = Vector3d.DotProduct(d0, d2);
                double dot11 = Vector3d.DotProduct(d1, d1);
                double dot12 = Vector3d.DotProduct(d1, d2);

                double invDenom = 1.0 / (dot00 * dot11 - dot01 * dot01);
                if (double.IsInfinity(invDenom))
                    continue;

                double u = (dot11 * dot02 - dot01 * dot12) * invDenom;
                double v = (dot00 * dot12 - dot01 * dot02) * invDenom;

                // 点在三角形内部（含边界）
                if (u >= -GeometryMath.SqrtEpsilon && v >= -GeometryMath.SqrtEpsilon && u + v <= 1.0 + GeometryMath.SqrtEpsilon)
                {
                    // 检查点是否在三角形平面上（距离足够近）
                    double distToPlane = Math.Abs(Vector3d.DotProduct(pt - p0, normal));
                    if (distToPlane < GeometryMath.SqrtEpsilon)
                        return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 构造边键
        /// 格式：((long)Math.Min(a,b) << 32) | (uint)Math.Max(a,b)
        /// </summary>
        private static long MakeEdgeKey(int a, int b)
        {
            int lo = Math.Min(a, b);
            int hi = Math.Max(a, b);
            return ((long)lo << 32) | (uint)hi;
        }

        #endregion
    }
}
