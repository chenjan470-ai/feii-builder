using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 网格切割结果
    /// </summary>
    public class MeshCutResult
    {
        /// <summary>切割后的目标网格</summary>
        public Mesh Target;

        /// <summary>切割路径上的顶点索引列表</summary>
        public List<int> CutVertices;

        /// <summary>切割路径上的边列表（顶点索引对）</summary>
        public List<(int V0, int V1)> CutEdges;

        /// <summary>面子映射：子面索引 -> 原始面索引</summary>
        public Dictionary<int, int> FaceParentMap;

        public MeshCutResult(Mesh target)
        {
            Target = target;
            CutVertices = [];
            CutEdges = [];
            FaceParentMap = [];
        }
    }

    /// <summary>
    /// 网格-网格切割
    /// 参考 geometry4Sharp MeshMeshCut 和 Blender BM_mesh_intersect
    ///
    /// 核心流程：
    /// 1. 查找相交线段
    /// 2. 将交点分类为：在已有顶点上 / 在边上 / 在面内
    /// 3. 插入面内顶点（PokeTriangle）
    /// 4. 插入边上顶点（SplitEdge）
    /// 5. 连接交线段形成切割路径
    /// </summary>
    public class MeshMeshCut
    {
        /// <summary>顶点合并容差</summary>
        public double VertexSnapTolerance = Precision.Confusion;

        /// <summary>目标网格</summary>
        public Mesh Target;

        /// <summary>切割网格</summary>
        public Mesh CutMesh;

        // 内部数据结构

        /// <summary>交线段顶点</summary>
        private class SegmentVertex
        {
            public Point3d Point;
            /// <summary>类型: 0=已有顶点, 1=在边上, 2=在面内</summary>
            public int Type = -1;
            public int InitialType = -1;
            public int VertexId = -1;
            /// <summary>关联的元素ID（边或面的索引）</summary>
            public int ElementId = -1;
        }

        /// <summary>交线段</summary>
        private class IntersectSegment
        {
            public int BaseFaceId;
            public SegmentVertex? V0;
            public SegmentVertex? V1;
        }

        private List<SegmentVertex> _segVertices = [];
        private Dictionary<(int, int, int), SegmentVertex> _segVertexMap = [];
        private Dictionary<int, List<SegmentVertex>> _faceVertices = [];
        private Dictionary<int, List<SegmentVertex>> _edgeVertices = [];
        private List<IntersectSegment> _segments = [];
        private Dictionary<int, HashSet<int>> _subFaces = [];
        private Dictionary<int, int> _parentFaces = [];
        private HashSet<int> _segmentInsertVertices = [];

        /// <summary>顶点位置哈希，用于快速查找已有顶点</summary>
        private Dictionary<(int, int, int), List<int>> _pointHash = [];

        /// <summary>空间哈希单元大小</summary>
        private double _cellSize;

        public MeshMeshCut(Mesh target, Mesh cutMesh)
        {
            Target = target;
            CutMesh = cutMesh;
        }

        /// <summary>
        /// 执行切割操作
        /// </summary>
        /// <returns>切割结果</returns>
        public MeshCutResult Compute()
        {
            var result = new MeshCutResult(Target);

            // 构建顶点位置哈希
            BuildPointHash();

            // 初始化内部数据
            Initialize();

            // 查找相交线段
            FindSegments();

            // 插入面内顶点
            InsertFaceVertices();

            // 插入边上顶点
            InsertEdgeVertices();

            // 连接交线段
            ConnectEdges();

            // 构建结果
            result.CutVertices = new List<int>(_segmentInsertVertices);
            result.FaceParentMap = new Dictionary<int, int>(_parentFaces);

            // 收集切割边
            foreach (var seg in _segments)
            {
                if (seg.V0 != null && seg.V1 != null && seg.V0.VertexId >= 0 && seg.V1.VertexId >= 0 && seg.V0.VertexId != seg.V1.VertexId)
                {
                    result.CutEdges.Add((seg.V0.VertexId, seg.V1.VertexId));
                }
            }

            return result;
        }

        /// <summary>
        /// 构建顶点位置哈希，用于快速查找已有顶点
        /// </summary>
        private void BuildPointHash()
        {
            _pointHash = new Dictionary<(int, int, int), List<int>>();
            _cellSize = VertexSnapTolerance * 2.0;
            if (_cellSize < 1e-10) _cellSize = 1e-6;

            for (int i = 0; i < Target.VertexCount; i++)
            {
                var v = Target.Vertices[i];
                var key = ((int)Math.Floor(v.X / _cellSize), (int)Math.Floor(v.Y / _cellSize), (int)Math.Floor(v.Z / _cellSize));
                if (!_pointHash.ContainsKey(key))
                    _pointHash[key] = [];
                _pointHash[key].Add(i);
            }
        }

        private void Initialize()
        {
            _segVertices = [];
            _segVertexMap = [];
            _faceVertices = [];
            _edgeVertices = [];
            _segments = [];
            _subFaces = [];
            _parentFaces = [];
            _segmentInsertVertices = [];
        }

        /// <summary>
        /// 查找相交线段并分类顶点
        /// </summary>
        private void FindSegments()
        {
            // 使用 MeshIntersection 查找所有相交线段
            var intersectionResult = MeshIntersection.FindAllIntersections(Target, CutMesh);

            foreach (var seg in intersectionResult.Segments)
            {
                if (seg.IntersectionType != RobustPredicates.TriTriIntersectionType.Segment)
                    continue;

                var iseg = new IntersectSegment { BaseFaceId = seg.FaceIndexA };

                // 处理线段两端点
                for (int j = 0; j < 2; j++)
                {
                    var point = j == 0 ? seg.Point0 : seg.Point1;

                    // 使用空间哈希检查是否已有相同位置的顶点
                    var existingSv = FindExistingSegmentVertex(point);
                    if (existingSv != null)
                    {
                        if (j == 0) iseg.V0 = existingSv;
                        else iseg.V1 = existingSv;
                        continue;
                    }

                    var sv = new SegmentVertex { Point = point };
                    _segVertices.Add(sv);
                    AddSegmentVertexToMap(point, sv);

                    if (j == 0) iseg.V0 = sv;
                    else iseg.V1 = sv;

                    // 检查是否在已有顶点上
                    int existingV = FindExistingVertex(point);
                    if (existingV >= 0)
                    {
                        sv.InitialType = sv.Type = 0;
                        sv.ElementId = existingV;
                        sv.VertexId = existingV;
                        continue;
                    }

                    // 检查是否在边上
                    var face = Target.Faces[seg.FaceIndexA];
                    var edgeIdx = FindPointOnEdge(face, point);
                    if (edgeIdx >= 0)
                    {
                        sv.InitialType = sv.Type = 1;
                        var indices = face.VertexIndices;
                        sv.ElementId = FindEdgeKey(indices[edgeIdx], indices[(edgeIdx + 1) % indices.Count]);
                        AddEdgeVertex(sv.ElementId, sv);
                        continue;
                    }

                    // 在面内
                    sv.InitialType = sv.Type = 2;
                    sv.ElementId = seg.FaceIndexA;
                    AddFaceVertex(sv.ElementId, sv);
                }

                _segments.Add(iseg);
            }
        }

        /// <summary>
        /// 插入面内顶点
        /// 参考 geometry4Sharp insert_face_vertices
        /// </summary>
        private void InsertFaceVertices()
        {
            while (_faceVertices.Count > 0)
            {
                var pair = _faceVertices.First();
                int faceId = pair.Key;
                var triVerts = pair.Value;
                var sv = triVerts[^1];
                triVerts.RemoveAt(triVerts.Count - 1);

                if (triVerts.Count == 0)
                    _faceVertices.Remove(faceId);

                // PokeTriangle
                var pokeResult = MeshEditor.PokeTriangle(Target, faceId, sv.Point);
                if (!pokeResult.Success) continue;

                sv.VertexId = pokeResult.NewVertexIndex;

                // 更新面子映射
                AddPokeSubFaces(faceId, ref pokeResult);

                // 重新分类剩余顶点
                foreach (var remainingSv in triVerts)
                {
                    UpdateFromPoke(remainingSv, faceId, pokeResult);
                    if (remainingSv.Type == 1)
                        AddEdgeVertex(remainingSv.ElementId, remainingSv);
                    else if (remainingSv.Type == 2)
                        AddFaceVertex(remainingSv.ElementId, remainingSv);
                }
            }
        }

        /// <summary>
        /// 插入边上顶点
        /// 参考 geometry4Sharp insert_edge_vertices
        /// </summary>
        private void InsertEdgeVertices()
        {
            while (_edgeVertices.Count > 0)
            {
                var pair = _edgeVertices.First();
                int edgeKey = pair.Key;
                var edgeVerts = pair.Value;
                var sv = edgeVerts[^1];
                edgeVerts.RemoveAt(edgeVerts.Count - 1);

                if (edgeVerts.Count == 0)
                    _edgeVertices.Remove(edgeKey);

                // 解码边的两个顶点
                int ev0 = (int)(edgeKey >> 32);
                int ev1 = (int)(edgeKey & 0xFFFFFFFF);

                // SplitEdge
                var splitResult = MeshEditor.SplitEdge(Target, ev0, ev1, sv.Point);
                if (!splitResult.Success) continue;

                sv.VertexId = splitResult.NewVertexIndex;

                // 更新面子映射
                AddSplitSubFaces(edgeKey, ref splitResult);

                // 重新分类剩余顶点
                foreach (var remainingSv in edgeVerts)
                {
                    // 简化处理：重新检查是否在已有顶点上
                    int existingV = FindExistingVertex(remainingSv.Point);
                    if (existingV >= 0)
                    {
                        remainingSv.Type = 0;
                        remainingSv.ElementId = existingV;
                        remainingSv.VertexId = existingV;
                    }
                    // 否则保持原边分类
                }
            }
        }

        /// <summary>
        /// 连接交线段，确保每条交线段由网格中的边表示
        /// </summary>
        private void ConnectEdges()
        {
            foreach (var seg in _segments)
            {
                if (seg.V0 == null || seg.V1 == null) continue;
                if (seg.V0 == seg.V1) continue;
                if (seg.V0.VertexId < 0 || seg.V1.VertexId < 0) continue;
                if (seg.V0.VertexId == seg.V1.VertexId) continue;

                int a = seg.V0.VertexId;
                int b = seg.V1.VertexId;

                // 检查是否已有边连接
                var adjFaces = Target.GetEdgeAdjacentFaces(a, b);
                if (adjFaces.Count > 0) continue; // 已有边

                // 尝试通过 FlipEdge 建立连接
                // 查找 a 和 b 的共同邻接面
                var facesA = Target.GetVertexAdjacentFaces(a);
                var facesB = Target.GetVertexAdjacentFaces(b);
                var commonFaces = facesA.Intersect(facesB).ToList();

                if (commonFaces.Count >= 2)
                {
                    // 尝试翻转两个共同面之间的边
                    // 找到这两个面共享的边（不是 a-b）
                    foreach (int fiA in commonFaces)
                    {
                        foreach (int fiB in commonFaces)
                        {
                            if (fiA >= fiB) continue;
                            // 查找这两个面共享的边
                            var faceA = Target.Faces[fiA];
                            var faceB = Target.Faces[fiB];
                            if (!faceA.IsTriangle || !faceB.IsTriangle) continue;

                            var idxA = faceA.VertexIndices;
                            var idxB = faceB.VertexIndices;

                            // 找到共享边
                            for (int i = 0; i < 3; i++)
                            {
                                int va = idxA[i];
                                int vb = idxA[(i + 1) % 3];
                                if (idxB.Contains(va) && idxB.Contains(vb))
                                {
                                    // 翻转这条边可能产生 a-b 边
                                    // 检查翻转后是否产生 a-b 边
                                    int otherA = -1, otherB = -1;
                                    foreach (int vi in idxA) if (vi != va && vi != vb) otherA = vi;
                                    foreach (int vi in idxB) if (vi != va && vi != vb) otherB = vi;

                                    if ((otherA == a && otherB == b) || (otherA == b && otherB == a))
                                    {
                                        MeshEditor.FlipEdge(Target, va, vb);
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }

                _segmentInsertVertices.Add(a);
                _segmentInsertVertices.Add(b);
            }
        }

        #region 辅助方法

        /// <summary>
        /// 查找已有顶点
        /// </summary>
        private int FindExistingVertex(Point3d point)
        {
            int cx = (int)Math.Floor(point.X / _cellSize);
            int cy = (int)Math.Floor(point.Y / _cellSize);
            int cz = (int)Math.Floor(point.Z / _cellSize);

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        var key = (cx + dx, cy + dy, cz + dz);
                        if (_pointHash.TryGetValue(key, out var cellVerts))
                        {
                            foreach (int vi in cellVerts)
                            {
                                if (Target.Vertices[vi].DistanceTo(point) < VertexSnapTolerance)
                                    return vi;
                            }
                        }
                    }
                }
            }

            return -1;
        }

        /// <summary>
        /// 查找点在面的哪条边上
        /// 返回边的起始顶点在面中的位置索引，-1表示不在边上
        /// </summary>
        private int FindPointOnEdge(MeshFace face, Point3d point)
        {
            var indices = face.VertexIndices;
            double tolSq = VertexSnapTolerance * VertexSnapTolerance;

            for (int i = 0; i < indices.Count; i++)
            {
                int next = (i + 1) % indices.Count;
                var v0 = Target.Vertices[indices[i]];
                var v1 = Target.Vertices[indices[next]];

                // 计算点到线段的距离平方
                double distSq = PointToSegmentDistanceSq(point, v0, v1);
                if (distSq < tolSq)
                    return i;
            }

            return -1;
        }

        /// <summary>
        /// 计算点到线段的距离平方
        /// </summary>
        private static double PointToSegmentDistanceSq(Point3d point, Point3d segStart, Point3d segEnd)
        {
            var dir = segEnd - segStart;
            double lenSq = dir.SquareLength;
            if (lenSq < Precision.SquareComputational)
                return point.DistanceToSquared(segStart);

            double t = Vector3d.DotProduct(point - segStart, dir) / lenSq;
            t = Math.Max(0, Math.Min(1, t));
            var closest = segStart + dir * t;
            return point.DistanceToSquared(closest);
        }

        /// <summary>
        /// 生成边键
        /// </summary>
        private static int FindEdgeKey(int v0, int v1)
        {
            // 使用64位键存储两个顶点索引
            int lo = Math.Min(v0, v1);
            int hi = Math.Max(v0, v1);
            return (lo << 16) | hi; // 假设顶点索引不超过65536
        }

        /// <summary>
        /// 使用空间哈希查找已有的交线段顶点
        /// </summary>
        private SegmentVertex? FindExistingSegmentVertex(Point3d point)
        {
            int cx = (int)Math.Floor(point.X / _cellSize);
            int cy = (int)Math.Floor(point.Y / _cellSize);
            int cz = (int)Math.Floor(point.Z / _cellSize);

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        var key = (cx + dx, cy + dy, cz + dz);
                        if (_segVertexMap.TryGetValue(key, out var sv))
                        {
                            if (sv.Point.DistanceTo(point) < VertexSnapTolerance)
                                return sv;
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// 将交线段顶点添加到空间哈希映射
        /// </summary>
        private void AddSegmentVertexToMap(Point3d point, SegmentVertex sv)
        {
            var key = ((int)Math.Floor(point.X / _cellSize),
                       (int)Math.Floor(point.Y / _cellSize),
                       (int)Math.Floor(point.Z / _cellSize));
            _segVertexMap[key] = sv;
        }

        private void AddEdgeVertex(int edgeKey, SegmentVertex sv)
        {
            if (!_edgeVertices.TryGetValue(edgeKey, out var list))
            {
                list = [];
                _edgeVertices[edgeKey] = list;
            }
            list.Add(sv);
        }

        private void AddFaceVertex(int faceId, SegmentVertex sv)
        {
            if (!_faceVertices.TryGetValue(faceId, out var list))
            {
                list = [];
                _faceVertices[faceId] = list;
            }
            list.Add(sv);
        }

        /// <summary>
        /// PokeTriangle 后更新子面映射
        /// </summary>
        private void AddPokeSubFaces(int faceId, ref MeshEditor.PokeTriangleResult pokeInfo)
        {
            int parent = GetParent(faceId);
            var subfaces = GetSubFaces(parent);

            if (faceId != parent)
                AddSubFace(subfaces, parent, faceId);

            foreach (int newFi in pokeInfo.NewFaceIndices)
                AddSubFace(subfaces, parent, newFi);
        }

        /// <summary>
        /// SplitEdge 后更新子面映射
        /// </summary>
        private void AddSplitSubFaces(int edgeKey, ref MeshEditor.SplitEdgeResult splitInfo)
        {
            // 简化处理：标记新面为需要跟踪
            foreach (int newFi in splitInfo.NewFaceIndices)
            {
                if (!_parentFaces.ContainsKey(newFi))
                    _parentFaces[newFi] = newFi; // 新面自成为父面
            }
        }

        /// <summary>
        /// PokeTriangle 后重新分类剩余顶点
        /// </summary>
        private void UpdateFromPoke(SegmentVertex sv, int originalFaceId, MeshEditor.PokeTriangleResult pokeInfo)
        {
            // 检查是否在已有顶点上
            int existingV = FindExistingVertex(sv.Point);
            if (existingV >= 0)
            {
                sv.Type = 0;
                sv.ElementId = existingV;
                sv.VertexId = existingV;
                return;
            }

            // 检查是否在新边上
            var allFaces = new List<int> { pokeInfo.OriginalFaceIndex };
            allFaces.AddRange(pokeInfo.NewFaceIndices);

            foreach (int fi in allFaces)
            {
                if (fi < 0 || fi >= Target.FaceCount) continue;
                int edgeIdx = FindPointOnEdge(Target.Faces[fi], sv.Point);
                if (edgeIdx >= 0)
                {
                    sv.Type = 1;
                    var indices = Target.Faces[fi].VertexIndices;
                    sv.ElementId = FindEdgeKey(indices[edgeIdx], indices[(edgeIdx + 1) % indices.Count]);
                    return;
                }
            }

            // 保持在面内
            sv.Type = 2;
            sv.ElementId = pokeInfo.OriginalFaceIndex;
        }

        private int GetParent(int faceId)
        {
            return _parentFaces.TryGetValue(faceId, out int parent) ? parent : faceId;
        }

        private HashSet<int> GetSubFaces(int parent)
        {
            if (!_subFaces.TryGetValue(parent, out var subfaces))
            {
                subfaces = [];
                _subFaces[parent] = subfaces;
            }
            return subfaces;
        }

        private void AddSubFace(HashSet<int> subfaces, int parent, int faceId)
        {
            subfaces.Add(faceId);
            _parentFaces[faceId] = parent;
        }

        #endregion
    }
}
