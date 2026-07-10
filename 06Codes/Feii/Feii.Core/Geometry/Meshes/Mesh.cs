using System.Linq;
using System.Threading.Tasks;
using Feii.Core.Geometry.Advanced;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Collections;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Numerics;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格主类
    /// 对标 Rhino.Geometry.Mesh
    /// 支持三角面、四边面和Ngon面的混合网格
    /// </summary>
    public class Mesh : GeometryBase
    {
        /// <summary>
        /// 拓扑缓存
        /// 缓存边-面映射、顶点-面映射、闭合性、流形性等拓扑查询结果
        /// 修改时标记失效，查询时按需重建
        /// </summary>
        private class TopologyCache
        {
            public Dictionary<long, int>? EdgeFaceCountMap;
            public Dictionary<long, List<int>>? EdgeFaceMap;
            public Dictionary<int, List<int>>? VertexFaceMap;
            public bool? IsClosed;
            public bool? IsManifold;

            public void Invalidate()
            {
                EdgeFaceCountMap = null;
                EdgeFaceMap = null;
                VertexFaceMap = null;
                IsClosed = null;
                IsManifold = null;
            }
        }

        private readonly TopologyCache _topologyCache = new();

        private readonly MeshVertexList _vertices;
        private readonly MeshVertexNormalList _normals;
        private readonly MeshVertexColorList _colors;
        private readonly MeshFaceList _faces;
        private readonly MeshTextureCoordinateList _textureCoordinates;
        private readonly MeshTopologyVertexList _topologyVertices;
        private readonly MeshTopologyEdgeList _topologyEdges;
        private readonly MeshNgonList _ngons;

        private OffsetIndices? _vertexFaceAdjacency;
        private OffsetIndices? _edgeFaceAdjacency;
#pragma warning disable CS0414 // 字段用于缓存拓扑数据，预留扩展
        private OffsetIndices? _faceEdgeAdjacency;
#pragma warning restore CS0414
        private bool _topologyCacheValid;
        private HashSet<int>? _modifiedVertices;
        private HashSet<int>? _modifiedFaces;
        private long _topologyVersion;
#pragma warning disable CS0414 // 字段用于版本追踪，预留扩展
        private long _lastRebuildVersion;
#pragma warning restore CS0414

        /// <summary>源几何对象ID（该Mesh由哪个几何对象派生而来）</summary>
        public Guid? SourceGeometryId { get; set; }

        /// <summary>派生数据ID列表（由该Mesh派生出的其他几何对象）</summary>
        public List<Guid> DerivedDataIds { get; set; } = [];

        /// <summary>网格类型（默认/三角/四边/混合/Ngon）</summary>
        public MeshType MeshType { get; set; } = MeshType.Default;

        /// <summary>网格置换信息</summary>
        public MeshDisplacementInfo? Displacement { get; set; }

        /// <summary>
        /// 线框渲染边线索引（每对顶点构成一条边，不包含三角化对角线）
        /// 从原始QuadFace/NgonFace拓扑构建，用于显示四边形和多边形网格边线
        /// </summary>
        public List<int>? WireframeEdgeIndices { get; set; }

        public override ObjectType ObjectType => ObjectType.Mesh;
        public override bool IsDeformable => true;

        /// <summary>顶点列表</summary>
        public MeshVertexList Vertices => _vertices;

        /// <summary>顶点法线列表</summary>
        public MeshVertexNormalList Normals => _normals;

        /// <summary>顶点颜色列表</summary>
        public MeshVertexColorList Colors => _colors;

        /// <summary>面列表（可由派生类覆盖以提供类型安全的访问）</summary>
        public virtual MeshFaceList Faces => _faces;

        /// <summary>纹理坐标列表</summary>
        public MeshTextureCoordinateList TextureCoordinates => _textureCoordinates;

        /// <summary>拓扑顶点列表</summary>
        public MeshTopologyVertexList TopologyVertices
        {
            get
            {
                EnsureTopologyCache();
                return _topologyVertices;
            }
        }

        /// <summary>拓扑边列表</summary>
        public MeshTopologyEdgeList TopologyEdges
        {
            get
            {
                EnsureTopologyCache();
                return _topologyEdges;
            }
        }

        /// <summary>Ngon列表</summary>
        public MeshNgonList Ngons => _ngons;

        /// <summary>顶点数量</summary>
        public int VertexCount => _vertices.Count;

        /// <summary>面数量</summary>
        public int FaceCount => _faces.Count;

        /// <summary>法线数量</summary>
        public int NormalCount => _normals.Count;

        /// <summary>纹理坐标数量</summary>
        public int TextureCoordinateCount => _textureCoordinates.Count;

        /// <summary>是否有顶点法线</summary>
        public bool HasVertexNormals => _normals.Count == _vertices.Count;

        /// <summary>是否有纹理坐标</summary>
        public bool HasTextureCoordinates => _textureCoordinates.Count > 0;

        /// <summary>是否有顶点颜色</summary>
        public bool HasVertexColors => _colors.Count > 0;

        /// <summary>是否缓存了纹理坐标</summary>
        public bool HasCachedTextureCoordinates { get; private set; }

        /// <summary>
        /// 判断网格是否闭合（无裸露边）
        /// 使用边-面邻接表实现O(n)算法，结果缓存
        /// </summary>
        public bool IsClosed
        {
            get
            {
                if (_faces.Count == 0) return false;
                if (_topologyCache.IsClosed.HasValue)
                    return _topologyCache.IsClosed.Value;

                var edgeFaceCount = GetCachedEdgeFaceCountMap();
                foreach (var kvp in edgeFaceCount)
                {
                    if (kvp.Value < 2)
                    {
                        _topologyCache.IsClosed = false;
                        return false;
                    }
                }
                _topologyCache.IsClosed = true;
                return true;
            }
        }

        /// <summary>
        /// 判断网格是否为流形
        /// 流形条件：每条边恰好被1或2个面共享，结果缓存
        /// </summary>
        public bool IsManifold
        {
            get
            {
                if (_faces.Count == 0) return true;
                if (_topologyCache.IsManifold.HasValue)
                    return _topologyCache.IsManifold.Value;

                var edgeFaceCount = GetCachedEdgeFaceCountMap();
                foreach (var kvp in edgeFaceCount)
                {
                    if (kvp.Value > 2)
                    {
                        _topologyCache.IsManifold = false;
                        return false;
                    }
                }

                // 顶点流形性检查
                var vertexFaceMap = GetCachedVertexFaceMap();
                foreach (var kvp in vertexFaceMap)
                {
                    if (!IsVertexManifoldCached(kvp.Key, edgeFaceCount, kvp.Value))
                    {
                        _topologyCache.IsManifold = false;
                        return false;
                    }
                }
                _topologyCache.IsManifold = true;
                return true;
            }
        }

        /// <summary>
        /// 使用缓存的顶点-面映射判断顶点流形性
        /// </summary>
        private bool IsVertexManifoldCached(int vertexIndex, Dictionary<long, int> edgeFaceCount, List<int> adjacentFaces)
        {
            if (adjacentFaces.Count == 0) return true;
            if (adjacentFaces.Count == 1)
            {
                var indices = _faces[adjacentFaces[0]].VertexIndices;
                int pos = IndexOfVertex(indices, vertexIndex);
                if (pos < 0) return false;
                int prev = indices[(pos - 1 + indices.Count) % indices.Count];
                int next = indices[(pos + 1) % indices.Count];
                long key1 = MakeEdgeKey(vertexIndex, prev);
                long key2 = MakeEdgeKey(vertexIndex, next);
                bool isBoundary1 = edgeFaceCount.TryGetValue(key1, out int c1) && c1 == 1;
                bool isBoundary2 = edgeFaceCount.TryGetValue(key2, out int c2) && c2 == 1;
                return isBoundary1 || isBoundary2;
            }

            var edgeCount = new Dictionary<long, int>();
            foreach (int fi in adjacentFaces)
            {
                var indices = _faces[fi].VertexIndices;
                int pos = IndexOfVertex(indices, vertexIndex);
                if (pos < 0) continue;
                int prev = indices[(pos - 1 + indices.Count) % indices.Count];
                int next = indices[(pos + 1) % indices.Count];
                long key1 = MakeEdgeKey(vertexIndex, prev);
                long key2 = MakeEdgeKey(vertexIndex, next);
                if (!edgeCount.ContainsKey(key1)) edgeCount[key1] = 0;
                if (!edgeCount.ContainsKey(key2)) edgeCount[key2] = 0;
                edgeCount[key1]++;
                edgeCount[key2]++;
            }

            int boundaryEdges = 0;
            foreach (var kvp in edgeCount)
            {
                if (kvp.Value == 1) boundaryEdges++;
                else if (kvp.Value != 2) return false;
            }

            return boundaryEdges == 0 || boundaryEdges == 2;
        }

        private static int IndexOfVertex(IReadOnlyList<int> indices, int vertex)
        {
            for (int i = 0; i < indices.Count; i++)
                if (indices[i] == vertex) return i;
            return -1;
        }

        /// <summary>
        /// 判断网格是否方向一致（所有相邻面法向一致），使用缓存
        /// </summary>
        public bool IsOriented
        {
            get
            {
                if (_faces.Count <= 1) return true;
                var edgeFaceMap = GetCachedEdgeFaceMap();
                foreach (var kvp in edgeFaceMap)
                {
                    if (kvp.Value.Count == 2)
                    {
                        var face0 = _faces[kvp.Value[0]];
                        var face1 = _faces[kvp.Value[1]];
                        if (!CheckEdgeConsistency(face0, face1, kvp.Key))
                            return false;
                    }
                }
                return true;
            }
        }

        public Mesh()
        {
            _vertices = new MeshVertexList();
            _normals = new MeshVertexNormalList();
            _colors = new MeshVertexColorList();
            _faces = new MeshFaceList();
            _textureCoordinates = new MeshTextureCoordinateList();
            _topologyVertices = new MeshTopologyVertexList();
            _topologyEdges = new MeshTopologyEdgeList();
            _ngons = new MeshNgonList();

            // 设置修改回调，顶点/面修改时自动失效拓扑缓存
            _vertices.OnModified = InvalidateTopologyCache;
            _faces.OnModified = InvalidateTopologyCache;
        }

        #region 变换与包围盒

        /// <summary>
        /// 应用变换矩阵
        /// 大规模网格（≥1000顶点）自动使用GPU/SIMD加速
        /// </summary>
        /// <param name="xform">4x4变换矩阵</param>
        /// <returns>是否成功</returns>
        public override bool Transform(Transform xform)
        {
            // 尝试GPU加速顶点变换
            if (GeometryAccelerationService.Instance.IsVertexTransformAvailable && _vertices.Count >= 1000)
            {
                var vertices = new Point3d[_vertices.Count];
                for (int i = 0; i < _vertices.Count; i++)
                    vertices[i] = _vertices[i];

                var result = GeometryAccelerationService.Instance.TryTransformVertices(vertices, xform);
                if (result != null && !result.IsFailed && result.Value != null)
                {
                    var transformed = result.Value;
                    for (int i = 0; i < _vertices.Count; i++)
                        _vertices[i] = transformed[i];

                    // 法线也需要变换
                    if (_normals.Count > 0)
                    {
                        var normals = new Point3d[_normals.Count];
                        for (int i = 0; i < _normals.Count; i++)
                            normals[i] = new Point3d(_normals[i].X, _normals[i].Y, _normals[i].Z);

                        var normalResult = GeometryAccelerationService.Instance.TryTransformVertices(normals, xform);
                        if (normalResult != null && !normalResult.IsFailed && normalResult.Value != null)
                        {
                            var transformedNormals = normalResult.Value;
                            for (int i = 0; i < _normals.Count; i++)
                                _normals[i] = new Vector3d(transformedNormals[i].X, transformedNormals[i].Y, transformedNormals[i].Z);
                        }
                        else
                        {
                            for (int i = 0; i < _normals.Count; i++) { var n = _normals[i]; n.Transform(xform); _normals[i] = n; }
                        }
                    }
                    return true;
                }
            }

            // CPU回退路径
            for (int i = 0; i < _vertices.Count; i++)
            {
                var v = _vertices[i];
                v.Transform(xform);
                _vertices[i] = v;
            }
            for (int i = 0; i < _normals.Count; i++)
            {
                var n = _normals[i];
                n.Transform(xform);
                _normals[i] = n;
            }
            return true;
        }

        /// <summary>
        /// 获取轴对齐包围盒
        /// </summary>
        /// <param name="accurate">是否精确计算</param>
        /// <returns>轴对齐包围盒</returns>
        public override BoundingBox GetBoundingBox(bool accurate)
        {
            return _vertices.Count > 0 ? new BoundingBox(_vertices.ToArray().AsSpan()) : BoundingBox.Unset;
        }

        /// <summary>
        /// 深度复制网格
        /// </summary>
        /// <returns>复制的网格对象</returns>
        public override GeometryBase Duplicate()
        {
            var mesh = new Mesh();
            mesh._vertices.AddRange(_vertices);
            mesh._normals.AddRange(_normals);
            mesh._colors.AddRange(_colors);
            mesh._textureCoordinates.AddRange(_textureCoordinates);
            mesh._faces.AddRange(_faces);
            mesh._ngons.AddRange(_ngons);
            mesh.SourceGeometryId = SourceGeometryId;
            mesh.DerivedDataIds = [.. DerivedDataIds];
            mesh.MeshType = MeshType;
            mesh.Displacement = Displacement;
            return mesh;
        }

        /// <summary>克隆网格</summary>
        public Mesh Clone() => (Mesh)Duplicate();

        #endregion

        #region 网格操作

        /// <summary>
        /// 将另一个网格追加到当前网格
        /// </summary>
        /// <param name="other">要追加的网格</param>
        public void Append(Mesh? other)
        {
            if (other == null) return;
            int vertexOffset = _vertices.Count;

            _vertices.AddRange(other._vertices);
            _normals.AddRange(other._normals);
            _textureCoordinates.AddRange(other._textureCoordinates);
            _colors.AddRange(other._colors);

            for (int i = 0; i < other._faces.Count; i++)
            {
                var face = other._faces[i];
                var indices = face.VertexIndices;
                if (face is TriFace)
                {
                    _faces.AddFace(new TriFace(indices[0] + vertexOffset, indices[1] + vertexOffset, indices[2] + vertexOffset));
                }
                else if (face is QuadFace)
                {
                    _faces.AddFace(new QuadFace(indices[0] + vertexOffset, indices[1] + vertexOffset, indices[2] + vertexOffset, indices[3] + vertexOffset));
                }
                else if (face is NgonFace ngonFace)
                {
                    var ngvi = ngonFace.VertexIndices;
                    var newVertexIndices = new int[ngvi.Count];
                    for (int k = 0; k < ngvi.Count; k++) newVertexIndices[k] = ngvi[k] + vertexOffset;
                    _faces.AddFace(new NgonFace(newVertexIndices));
                }
            }

            for (int i = 0; i < other._ngons.Count; i++)
            {
                var ngon = other._ngons[i];
                var bvi = ngon.BoundaryVertexIndices;
                var newBoundary = new int[bvi.Count];
                for (int k = 0; k < bvi.Count; k++) newBoundary[k] = bvi[k] + vertexOffset;
                var fci = ngon.FaceIndices;
                var newFaceIndices = new int[fci.Count];
                for (int k = 0; k < fci.Count; k++) newFaceIndices[k] = fci[k] + _faces.Count - other._faces.Count;
                _ngons.AddNgonFromIndices(newBoundary, newFaceIndices);
            }

            _topologyCache.Invalidate();
        }

        /// <summary>
        /// 翻转网格法线和/或面
        /// </summary>
        /// <param name="flipNormals">是否翻转法线</param>
        /// <param name="flipFaces">是否翻转面顶点顺序</param>
        public void Flip(bool flipNormals, bool flipFaces)
        {
            if (flipNormals)
            {
                for (int i = 0; i < _normals.Count; i++)
                    _normals[i] = -_normals[i];
            }
            if (flipFaces)
            {
                for (int i = 0; i < _faces.Count; i++)
                {
                    var face = _faces[i];
                    var indices = face.VertexIndices;
                    if (face is TriFace)
                        _faces[i] = new TriFace(indices[0], indices[2], indices[1]);
                    else if (face is QuadFace)
                        _faces[i] = new QuadFace(indices[0], indices[3], indices[2], indices[1]);
                }
                _topologyCache.Invalidate();
            }
        }

        /// <summary>
        /// 翻转网格（法线和面同时翻转）
        /// </summary>
        public void Flip() => Flip(true, true);

        /// <summary>
        /// 压缩内部数据结构，释放多余容量
        /// 移除未被任何面引用的顶点，重建拓扑边，更新边界标志
        /// </summary>
        public void Compact()
        {
            if (_vertices.Count == 0)
            {
                _normals.Clear();
                _colors.Clear();
                _textureCoordinates.Clear();
                _faces.Clear();
                _topologyVertices.Clear();
                _topologyEdges.Clear();
                _ngons.Clear();
                _topologyCache.Invalidate();
                return;
            }

            var referencedVerts = new HashSet<int>();
            for (int i = 0; i < _faces.Count; i++)
            {
                var indices = _faces[i].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    if (indices[j] >= 0 && indices[j] < _vertices.Count)
                        referencedVerts.Add(indices[j]);
                }
            }

            var unreferencedVerts = new HashSet<int>();
            for (int i = 0; i < _vertices.Count; i++)
            {
                if (!referencedVerts.Contains(i))
                    unreferencedVerts.Add(i);
            }

            int[] remap;
            if (unreferencedVerts.Count > 0)
            {
                remap = _vertices.RemoveAtIndices(unreferencedVerts);
                _normals.RemapAndCompact(remap);
                _colors.RemapAndCompact(remap);
                _textureCoordinates.RemapAndCompact(remap);

                for (int i = 0; i < _faces.Count; i++)
                {
                    var face = _faces[i];
                    if (face is TriFace tri)
                    {
                        _faces[i] = new TriFace(remap[tri.Indices.V0], remap[tri.Indices.V1], remap[tri.Indices.V2]);
                    }
                    else if (face is QuadFace quad)
                    {
                        _faces[i] = new QuadFace(remap[quad.Indices.V0], remap[quad.Indices.V1], remap[quad.Indices.V2], remap[quad.Indices.V3]);
                    }
                    else if (face is NgonFace ngon)
                    {
                        _faces[i] = new NgonFace(ngon.VertexIndices.Select(idx => remap[idx]));
                    }
                }

                for (int i = 0; i < _ngons.Count; i++)
                {
                    var ngon = _ngons[i];
                    var bvi = ngon.BoundaryVertexIndices;
                    var newBoundary = new int[bvi.Count];
                    for (int k = 0; k < bvi.Count; k++) newBoundary[k] = remap[bvi[k]];
                    _ngons[i] = new MeshNgon(newBoundary, ngon.FaceIndices);
                }
            }

            _vertices.TrimExcess();
            _normals.TrimExcess();
            _colors.TrimExcess();
            _textureCoordinates.TrimExcess();
            _faces.TrimExcess();
            _ngons.TrimExcess();

            _topologyCache.Invalidate();
            RebuildTopologyEdges();
        }

        /// <summary>
        /// 重建拓扑边列表
        /// 从面数据中提取所有唯一边，并建立边-面邻接关系
        /// </summary>
        private void RebuildTopologyEdges()
        {
            _topologyEdges.Clear();
            _topologyVertices.Clear();

            var edgeAdjFaces = new Dictionary<long, List<int>>();

            for (int fi = 0; fi < _faces.Count; fi++)
            {
                var indices = _faces[fi].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    long key = MakeEdgeKey(a, b);
                    if (!edgeAdjFaces.ContainsKey(key))
                        edgeAdjFaces[key] = [];
                    edgeAdjFaces[key].Add(fi);
                }
            }

            foreach (var kvp in edgeAdjFaces)
            {
                long key = kvp.Key;
                int lo = (int)(key & 0xFFFFFFFF);
                int hi = (int)(key >> 32);
                int edgeIdx = _topologyEdges.AddEdge((lo, hi));
                foreach (int fi in kvp.Value)
                    _topologyEdges.AddAdjacentFace(edgeIdx, fi);
            }

            var vertexToTopo = new Dictionary<int, int>();
            for (int i = 0; i < _vertices.Count; i++)
            {
                if (!vertexToTopo.ContainsKey(i))
                {
                    int topoIdx = _topologyVertices.AddTopologyVertex(_vertices[i], i);
                    vertexToTopo[i] = topoIdx;
                }
            }

            _topologyVertices.TrimExcess();
            _topologyEdges.TrimExcess();
        }

        /// <summary>
        /// 计算顶点法线
        /// 基于面法线的面积加权平均
        /// 大规模网格使用FeiiParallel并行计算
        /// </summary>
        public void ComputeNormals()
        {
            _normals.Clear();
            var normals = new Vector3d[_vertices.Count];

            // 并行计算面法线并累积到顶点
            var faceNormals = new Vector3d[_faces.Count];
            FeiiParallel.BlockStartEnd(_faces.Count, (start, end) =>
            {
                for (int fi = start; fi < end; fi++)
                {
                    var face = _faces[fi];
                    var indices = face.VertexIndices;
                    if (indices.Count < 3) continue;

                    var v0 = _vertices[indices[0]];
                    var v1 = _vertices[indices[1]];
                    var v2 = _vertices[indices[2]];
                    faceNormals[fi] = Vector3d.CrossProduct(v1 - v0, v2 - v0);
                }
            });

            // 局部累加面法线到顶点（线程安全）
            var localNormals = new Vector3d[Environment.ProcessorCount][];
            for (int i = 0; i < localNormals.Length; i++)
                localNormals[i] = new Vector3d[normals.Length];

            Parallel.For(0, _faces.Count, fi =>
            {
                var face = _faces[fi];
                var indices = face.VertexIndices;
                var n = faceNormals[fi];
                // 跳过退化面（叉积长度为零），避免累积NaN法线
                if (n.SquareLength < 1e-20) return;
                int threadIdx = Environment.CurrentManagedThreadId % localNormals.Length;
                var local = localNormals[threadIdx];
                for (int j = 0; j < indices.Count; j++)
                {
                    if (indices[j] >= 0 && indices[j] < local.Length)
                        local[indices[j]] += n;
                }
            });

            // 合并局部结果
            for (int t = 0; t < localNormals.Length; t++)
            {
                var local = localNormals[t];
                for (int i = 0; i < normals.Length; i++)
                    normals[i] += local[i];
            }

            // 并行归一化
            FeiiParallel.BlockStartEnd(normals.Length, (start, end) =>
            {
                for (int i = start; i < end; i++)
                {
                    normals[i].Unitize();
                }
            });

            for (int i = 0; i < normals.Length; i++)
                _normals.AddNormal(normals[i]);
        }

        /// <summary>
        /// 统一法线方向，使相邻面法向一致
        /// </summary>
        public void UnifyNormals()
        {
            MeshOperations.UnifyNormals(this);
        }

        /// <summary>
        /// 使法线朝向一致（朝外）
        /// </summary>
        public void OrientNormals()
        {
            if (_faces.Count == 0 || _vertices.Count == 0) return;

            ComputeNormals();

            double totalSignedVolume = 0;
            for (int i = 0; i < _faces.Count; i++)
            {
                var face = _faces[i];
                var indices = face.VertexIndices;
                if (indices.Count < 3) continue;
                var v0 = _vertices[indices[0]];
                var v1 = _vertices[indices[1]];
                var v2 = _vertices[indices[2]];
                totalSignedVolume += Vector3d.DotProduct(new Vector3d(v0), Vector3d.CrossProduct(new Vector3d(v1), new Vector3d(v2)));
            }
            totalSignedVolume /= 6.0;

            if (totalSignedVolume < 0)
                Flip(true, true);
        }

        /// <summary>
        /// 验证网格有效性
        /// </summary>
        /// <returns>验证结果</returns>
        public Result<MeshOperations.MeshValidationReport> Validate()
        {
            var report = MeshOperations.Validate(this);
            return Result<MeshOperations.MeshValidationReport>.Success(report);
        }

        /// <summary>
        /// 获取Ngon和面的数量统计
        /// </summary>
        /// <param name="ngonCount">Ngon数量</param>
        /// <param name="faceCount">面数量</param>
        public void GetNgonAndFacesCount(out int ngonCount, out int faceCount)
        {
            ngonCount = _ngons.Count;
            faceCount = _faces.Count;
        }

        /// <summary>
        /// 获取重叠冲突的面
        /// </summary>
        /// <returns>冲突面索引对列表</returns>
        public List<(int, int)> GetOverlappingClashingFaces()
        {
            var clashes = new List<(int, int)>();
            for (int i = 0; i < _faces.Count; i++)
            {
                for (int j = i + 1; j < _faces.Count; j++)
                {
                    if (AreFacesOverlapping(i, j))
                        clashes.Add((i, j));
                }
            }
            return clashes;
        }

        /// <summary>
        /// 转换为Brep
        /// 将网格的每个面转换为Brep面，然后合并为一个Brep
        /// </summary>
        /// <returns>Brep对象，失败返回null</returns>
        public Brep? ToBrep()
        {
            if (_faces.Count == 0 || _vertices.Count == 0)
                return null;

            var brep = new Brep();

            var vertexMap = new Dictionary<int, int>();
            for (int i = 0; i < _vertices.Count; i++)
            {
                int brepVertexIdx = brep.AddVertex(_vertices[i]).VertexIndex;
                vertexMap[i] = brepVertexIdx;
            }

            var allTriangles = new List<(int A, int B, int C)>();

            for (int faceIdx = 0; faceIdx < _faces.Count; faceIdx++)
            {
                var face = _faces[faceIdx];
                var indices = face.VertexIndices;
                if (indices.Count < 3) continue;

                if (indices.Count == 3)
                {
                    allTriangles.Add((indices[0], indices[1], indices[2]));
                }
                else if (indices.Count == 4)
                {
                    allTriangles.Add((indices[0], indices[1], indices[2]));
                    allTriangles.Add((indices[0], indices[2], indices[3]));
                }
                else
                {
                    for (int j = 1; j < indices.Count - 1; j++)
                    {
                        allTriangles.Add((indices[0], indices[j], indices[j + 1]));
                    }
                }
            }

            if (allTriangles.Count == 0)
                return null;

            var brepTriangles = new List<Brep>();
            foreach (var (A, B, C) in allTriangles)
            {
                if (A < 0 || A >= _vertices.Count ||
                    B < 0 || B >= _vertices.Count ||
                    C < 0 || C >= _vertices.Count)
                    continue;

                var p0 = _vertices[A];
                var p1 = _vertices[B];
                var p2 = _vertices[C];

                var triangleBrep = CreateTriangleBrep(p0, p1, p2);
                if (triangleBrep != null && triangleBrep.Faces.Count > 0)
                {
                    brepTriangles.Add(triangleBrep);
                }
            }

            if (brepTriangles.Count == 0)
                return null;

            if (brepTriangles.Count == 1)
                return brepTriangles[0];

            var result = brepTriangles[0];
            for (int i = 1; i < brepTriangles.Count; i++)
            {
                var joined = Brep.Join([result, brepTriangles[i]]);
                if (joined.IsSuccess && joined.Value != null && joined.Value.Faces.Count > 0)
                    result = joined.Value;
            }

            return result.Faces.Count > 0 ? result : null;
        }

        private static Brep? CreateTriangleBrep(Point3d p0, Point3d p1, Point3d p2)
        {
            var normal = GeometryMath.TriangleNormal(p0, p1, p2);
            if (normal == Vector3d.Zero) return null;

            // 创建平面用于后续可能的扩展
            // var plane = new Plane(p0, normal);
            var bbox = new BoundingBox(new Point3d[] { p0, p1, p2 }.AsSpan());
            double size = Math.Max(bbox.Diagonal.Length, 1.0);

            var surface = new NurbsSurface(1, 1, 2, 2);
            surface.SetControlPoint(0, 0, new ControlPoint(p0));
            surface.SetControlPoint(1, 0, new ControlPoint(p1));
            surface.SetControlPoint(0, 1, new ControlPoint(p0 + normal * size));
            surface.SetControlPoint(1, 1, new ControlPoint(p1 + normal * size));
            surface.KnotsU[0] = 0; surface.KnotsU[1] = 0; surface.KnotsU[2] = 1; surface.KnotsU[3] = 1;
            surface.KnotsV[0] = 0; surface.KnotsV[1] = 0; surface.KnotsV[2] = 1; surface.KnotsV[3] = 1;

            var brep = new Brep();
            var brepFace = brep.AddFace(surface);
            var loop = brep.AddLoop(brepFace.FaceIndex);
            loop.LoopType = BrepLoopType.Outer;

            var edge0 = CreateLineEdge(brep, p0, p1);
            var edge1 = CreateLineEdge(brep, p1, p2);
            var edge2 = CreateLineEdge(brep, p2, p0);

            if (edge0 != null && edge1 != null && edge2 != null)
            {
                brep.AddTrim(edge0.EdgeIndex, loop.LoopIndex, null, false);
                brep.AddTrim(edge1.EdgeIndex, loop.LoopIndex, null, false);
                brep.AddTrim(edge2.EdgeIndex, loop.LoopIndex, null, false);
            }

            return brep;
        }

        /// <summary>
        /// 创建四边形Brep（预留扩展，暂未使用）
        /// </summary>
#pragma warning disable CS0162 // 方法预留扩展，暂未调用
        private static Brep? CreateQuadBrep(Point3d p0, Point3d p1, Point3d p2, Point3d p3)
#pragma warning restore CS0162
        {
            var normal = GeometryMath.TriangleNormal(p0, p1, p3);
            if (normal == Vector3d.Zero)
            {
                normal = GeometryMath.TriangleNormal(p1, p2, p3);
            }
            if (normal == Vector3d.Zero) return null;

            var surface = new NurbsSurface(1, 1, 2, 2);
            surface.SetControlPoint(0, 0, new ControlPoint(p0));
            surface.SetControlPoint(1, 0, new ControlPoint(p1));
            surface.SetControlPoint(0, 1, new ControlPoint(p3));
            surface.SetControlPoint(1, 1, new ControlPoint(p2));
            surface.KnotsU[0] = 0; surface.KnotsU[1] = 0; surface.KnotsU[2] = 1; surface.KnotsU[3] = 1;
            surface.KnotsV[0] = 0; surface.KnotsV[1] = 0; surface.KnotsV[2] = 1; surface.KnotsV[3] = 1;

            var brep = new Brep();
            var brepFace = brep.AddFace(surface);
            var loop = brep.AddLoop(brepFace.FaceIndex);
            loop.LoopType = BrepLoopType.Outer;

            var edge0 = CreateLineEdge(brep, p0, p1);
            var edge1 = CreateLineEdge(brep, p1, p2);
            var edge2 = CreateLineEdge(brep, p2, p3);
            var edge3 = CreateLineEdge(brep, p3, p0);

            if (edge0 != null && edge1 != null && edge2 != null && edge3 != null)
            {
                brep.AddTrim(edge0.EdgeIndex, loop.LoopIndex, null, false);
                brep.AddTrim(edge1.EdgeIndex, loop.LoopIndex, null, false);
                brep.AddTrim(edge2.EdgeIndex, loop.LoopIndex, null, false);
                brep.AddTrim(edge3.EdgeIndex, loop.LoopIndex, null, false);
            }

            return brep;
        }

        private static BrepEdge? CreateLineEdge(Brep brep, Point3d start, Point3d end)
        {
            var v0 = brep.AddVertex(start);
            var v1 = brep.AddVertex(end);
            var curve = CreateLineNurbsCurve(start, end);
            if (curve == null) return null;
            return brep.AddEdge(curve, v0.VertexIndex, v1.VertexIndex, new Interval(0, 1));
        }

        private static NurbsCurve? CreateLineNurbsCurve(Point3d start, Point3d end)
        {
            if (!start.IsValid || !end.IsValid) return null;
            var dir = end - start;
            if (dir.Length < 1e-10) return null;

            var curve = new NurbsCurve(1, 2);
            curve.ControlPoints.Add(new ControlPoint(start, 1.0));
            curve.ControlPoints.Add(new ControlPoint(end, 1.0));
            curve.SetKnots([0.0, 0.0, 1.0, 1.0]);
            return curve;
        }

        /// <summary>
        /// 转换为多段线
        /// </summary>
        /// <returns>多段线对象</returns>
        public Polyline? ToPolyline()
        {
            if (_vertices.Count < 2) return null;
            return new Polyline([.. _vertices]);
        }

        /// <summary>
        /// 转换为纯三角网格
        /// </summary>
        /// <returns>三角网格</returns>
        public TriMesh ToTriMesh()
        {
            var wireframeEdges = BuildWireframeEdgeIndices();

            var triMesh = new TriMesh();
            for (int i = 0; i < _vertices.Count; i++)
                triMesh.Vertices.AddVertex(_vertices[i]);

            for (int i = 0; i < _normals.Count; i++)
                triMesh.Normals.AddNormal(_normals[i]);

            for (int i = 0; i < _faces.Count; i++)
            {
                var face = _faces[i];
                var indices = face.VertexIndices;

                if (face is TriFace)
                {
                    triMesh.Faces.AddFace(indices[0], indices[1], indices[2]);
                }
                else if (face is QuadFace)
                {
                    triMesh.Faces.AddFace(indices[0], indices[1], indices[2]);
                    triMesh.Faces.AddFace(indices[0], indices[2], indices[3]);
                }
                else if (face is NgonFace)
                {
                    for (int j = 1; j < indices.Count - 1; j++)
                    {
                        triMesh.Faces.AddFace(indices[0], indices[j], indices[j + 1]);
                    }
                }
            }

            if (wireframeEdges.Count > 0)
            {
                triMesh.WireframeEdgeIndices = wireframeEdges;
            }
            else if (WireframeEdgeIndices != null)
            {
                triMesh.WireframeEdgeIndices = new List<int>(WireframeEdgeIndices);
            }

            return triMesh;
        }

        /// <summary>
        /// 从当前面列表构建线框边线索引（每对顶点表示一条边，无重复边和三角化对角线）
        /// </summary>
        private List<int> BuildWireframeEdgeIndices()
        {
            var edges = new List<int>();
            var edgeSet = new HashSet<long>();

            for (int i = 0; i < _faces.Count; i++)
            {
                var face = _faces[i];
                var indices = face.VertexIndices;
                int count = indices.Count;
                if (count < 2) continue;

                for (int j = 0; j < count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % count];
                    long key = MakeEdgeKey(a, b);
                    if (edgeSet.Add(key))
                    {
                        edges.Add(Math.Min(a, b));
                        edges.Add(Math.Max(a, b));
                    }
                }
            }

            return edges;
        }

        /// <summary>
        /// 清除所有网格数据
        /// </summary>
        public void Clear()
        {
            _vertices.Clear();
            _normals.Clear();
            _colors.Clear();
            _faces.Clear();
            _textureCoordinates.Clear();
            _topologyVertices.Clear();
            _topologyEdges.Clear();
            _ngons.Clear();
            _topologyCache.Invalidate();
        }

        /// <summary>
        /// 获取裸露边顶点状态，使用缓存
        /// </summary>
        /// <returns>布尔数组，true表示该顶点在裸露边上</returns>
        public bool[] GetNakedEdgePointStatus()
        {
            var status = new bool[_vertices.Count];
            var edgeFaceCount = GetCachedEdgeFaceCountMap();

            for (int i = 0; i < _faces.Count; i++)
            {
                var face = _faces[i];
                var indices = face.VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    long key = MakeEdgeKey(a, b);
                    if (edgeFaceCount.TryGetValue(key, out int fc) && fc < 2)
                    {
                        status[a] = true;
                        status[b] = true;
                    }
                }
            }
            return status;
        }

        /// <summary>
        /// 获取网格的固体方向
        /// </summary>
        public int SolidOrientation
        {
            get
            {
                if (!IsClosed) return 0;
                double totalSignedVolume = 0;
                for (int i = 0; i < _faces.Count; i++)
                {
                    var face = _faces[i];
                    var indices = face.VertexIndices;
                    if (indices.Count < 3) continue;
                    var v0 = _vertices[indices[0]];
                    var v1 = _vertices[indices[1]];
                    var v2 = _vertices[indices[2]];
                    totalSignedVolume += Vector3d.DotProduct(new Vector3d(v0), Vector3d.CrossProduct(new Vector3d(v1), new Vector3d(v2)));
                }
                totalSignedVolume /= 6.0;
                return totalSignedVolume > 0 ? 1 : -1;
            }
        }

        #endregion

        #region 拓扑查询

        /// <summary>
        /// 构建顶点邻接表
        /// </summary>
        /// <returns>顶点索引到邻接顶点列表的映射</returns>
        public Dictionary<int, List<int>> BuildVertexAdjacency()
        {
            var adj = new Dictionary<int, List<int>>();
            for (int i = 0; i < _faces.Count; i++)
            {
                var face = _faces[i];
                var indices = face.VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    AddAdjacency(adj, a, b);
                    AddAdjacency(adj, b, a);
                }
            }
            return adj;
        }

        /// <summary>
        /// 获取顶点的相邻顶点
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>相邻顶点索引列表</returns>
        public List<int> GetVertexAdjacentVertices(int vertexIndex)
        {
            if (vertexIndex < 0 || vertexIndex >= _vertices.Count) return [];
            var adj = BuildVertexAdjacency();
            return adj.TryGetValue(vertexIndex, out var list) ? list : [];
        }

        /// <summary>
        /// 获取顶点的相邻面，使用缓存
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>相邻面索引列表</returns>
        public List<int> GetVertexAdjacentFaces(int vertexIndex)
        {
            if (vertexIndex < 0 || vertexIndex >= _vertices.Count) return [];
            var vertexFaceMap = GetCachedVertexFaceMap();
            return vertexFaceMap.TryGetValue(vertexIndex, out var list) ? [.. list] : [];
        }

        /// <summary>
        /// 获取边的相邻面，使用缓存
        /// </summary>
        /// <param name="v0">边的第一个顶点索引</param>
        /// <param name="v1">边的第二个顶点索引</param>
        /// <returns>相邻面索引列表</returns>
        public List<int> GetEdgeAdjacentFaces(int v0, int v1)
        {
            var edgeFaceMap = GetCachedEdgeFaceMap();
            long key = MakeEdgeKey(v0, v1);
            return edgeFaceMap.TryGetValue(key, out var list) ? [.. list] : [];
        }

        /// <summary>
        /// 获取所有边
        /// </summary>
        /// <returns>边列表（顶点索引对）</returns>
        public List<(int, int)> GetEdges()
        {
            var edgeSet = new HashSet<(int, int)>();
            for (int i = 0; i < _faces.Count; i++)
            {
                var indices = _faces[i].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    edgeSet.Add((Math.Min(a, b), Math.Max(a, b)));
                }
            }
            return [.. edgeSet];
        }

        /// <summary>
        /// 获取边界顶点，使用缓存
        /// </summary>
        /// <returns>边界顶点索引列表</returns>
        public List<int> GetBoundaryVertices()
        {
            var edgeFaceCount = GetCachedEdgeFaceCountMap();
            var boundaryVerts = new HashSet<int>();

            for (int i = 0; i < _faces.Count; i++)
            {
                var indices = _faces[i].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    long key = MakeEdgeKey(a, b);
                    if (edgeFaceCount.TryGetValue(key, out int count) && count == 1)
                    {
                        boundaryVerts.Add(a);
                        boundaryVerts.Add(b);
                    }
                }
            }
            return [.. boundaryVerts];
        }

        #endregion

        #region 静态工厂方法

        /// <summary>
        /// 从长方体创建网格
        /// </summary>
        /// <param name="box">长方体</param>
        /// <returns>网格</returns>
        public static Mesh CreateFromBox(Box box)
        {
            var mesh = new Mesh();
            for (int i = 0; i < 8; i++)
                mesh._vertices.AddVertex(box.Corner(i & 1, (i >> 1) & 1, (i >> 2) & 1));

            mesh._faces.AddFace(new QuadFace(0, 1, 2, 3));
            mesh._faces.AddFace(new QuadFace(4, 5, 6, 7));
            mesh._faces.AddFace(new QuadFace(0, 1, 5, 4));
            mesh._faces.AddFace(new QuadFace(2, 3, 7, 6));
            mesh._faces.AddFace(new QuadFace(0, 3, 7, 4));
            mesh._faces.AddFace(new QuadFace(1, 2, 6, 5));
            
            mesh.ValidateAndFixNormals(box.Center);
            return mesh;
        }

        /// <summary>
        /// 验证并修正法线方向（确保向外）
        /// </summary>
        /// <param name="center">中心点</param>
        public void ValidateAndFixNormals(Point3d center)
        {
            for (int fi = 0; fi < _faces.Count; fi++)
            {
                var face = _faces[fi];
                if (face.IsQuad)
                {
                    var v0 = _vertices[face[0]];
                    var v1 = _vertices[face[1]];
                    var v2 = _vertices[face[2]];

                    var normal = GeometryMath.TriangleNormal(v0, v1, v2);

                    var faceCenter = new Point3d(
                        (v0.X + v1.X + v2.X + _vertices[face[3]].X) / 4,
                        (v0.Y + v1.Y + v2.Y + _vertices[face[3]].Y) / 4,
                        (v0.Z + v1.Z + v2.Z + _vertices[face[3]].Z) / 4);

                    var toCenter = center - faceCenter;

                    if (Vector3d.DotProduct(normal, toCenter) > 0)
                    {
                        _faces[fi] = new QuadFace(face[3], face[2], face[1], face[0]);
                    }
                }
                else
                {
                    var v0 = _vertices[face[0]];
                    var v1 = _vertices[face[1]];
                    var v2 = _vertices[face[2]];

                    var normal = GeometryMath.TriangleNormal(v0, v1, v2);

                    var faceCenter = new Point3d(
                        (v0.X + v1.X + v2.X) / 3,
                        (v0.Y + v1.Y + v2.Y) / 3,
                        (v0.Z + v1.Z + v2.Z) / 3);

                    var toCenter = center - faceCenter;

                    if (Vector3d.DotProduct(normal, toCenter) > 0)
                    {
                        _faces[fi] = new TriFace(face[2], face[1], face[0]);
                    }
                }
            }

            _topologyCache.Invalidate();
            ComputeNormals();
        }

        /// <summary>
        /// 从球体创建UV球网格（经纬参数化，混合四边形+三角形）
        /// <para>★ [2026-06-27修复] 极点单顶点+seam共用顶点，消除重复顶点和退化四边形</para>
        /// <para>对标Blender mesh_primitive_uv_sphere、OCCT Prs3d_ToolSphere</para>
        /// <para>拓扑：北极三角扇 + 中间四边形带 + 南极三角扇</para>
        /// </summary>
        /// <param name="sphere">球体</param>
        /// <param name="uSegments">经线方向分段数（≥3）</param>
        /// <param name="vSegments">纬线方向分段数（≥2）</param>
        /// <returns>UV球网格</returns>
        public static Mesh CreateFromSphere(Sphere sphere, int uSegments, int vSegments)
        {
            if (uSegments < 3) uSegments = 3;
            if (vSegments < 2) vSegments = 2;

            var mesh = new Mesh();
            double R = sphere.Radius;
            var center = sphere.Center;

            // 北极点（单顶点，v=0）
            int northPoleIdx = mesh.VertexCount;
            mesh._vertices.AddVertex(center + new Vector3d(0, 0, R));

            // 中间纬线顶点（j从1到vSegments-1），seam处j==uSegments复用j==0的顶点
            for (int j = 1; j < vSegments; j++)
            {
                double phi = Math.PI * j / vSegments;
                double sinPhi = Math.Sin(phi);
                double cosPhi = Math.Cos(phi);
                for (int i = 0; i < uSegments; i++)
                {
                    double theta = 2 * Math.PI * i / uSegments;
                    double x = R * sinPhi * Math.Cos(theta);
                    double y = R * sinPhi * Math.Sin(theta);
                    double z = R * cosPhi;
                    mesh._vertices.AddVertex(center + new Vector3d(x, y, z));
                }
            }

            // 南极点（单顶点，v=π）
            int southPoleIdx = mesh.VertexCount;
            mesh._vertices.AddVertex(center + new Vector3d(0, 0, -R));

            // 北极三角扇
            int firstRowStart = northPoleIdx + 1;
            for (int i = 0; i < uSegments; i++)
            {
                int i2 = (i + 1) % uSegments;
                mesh._faces.AddFace(new TriFace(northPoleIdx, firstRowStart + i, firstRowStart + i2));
            }

            // 中间四边形带
            for (int j = 1; j < vSegments - 1; j++)
            {
                int currentRow = firstRowStart + (j - 1) * uSegments;
                int nextRow = currentRow + uSegments;
                for (int i = 0; i < uSegments; i++)
                {
                    int i2 = (i + 1) % uSegments;
                    mesh._faces.AddFace(new QuadFace(currentRow + i, nextRow + i, nextRow + i2, currentRow + i2));
                }
            }

            // 南极三角扇（反向绕序，确保法线朝外）
            int lastRowStart = firstRowStart + (vSegments - 2) * uSegments;
            for (int i = 0; i < uSegments; i++)
            {
                int i2 = (i + 1) % uSegments;
                mesh._faces.AddFace(new TriFace(southPoleIdx, lastRowStart + i2, lastRowStart + i));
            }

            mesh.OrientNormals();
            return mesh;
        }

        /// <summary>
        /// 创建二十面体球网格（IcoSphere），全三角形，无极点奇异点
        /// <para>★ [2026-06-27新增] 对标Blender Ico Sphere、OCCT BRepMesh自适应三角化</para>
        /// <para>拓扑特征：均匀三角形分布，无极点奇异点，适合雕塑/均匀变形/物理模拟</para>
        /// <para>构造步骤：正二十面体 → Loop细分(subdivision) → 顶点投影回球面</para>
        /// </summary>
        /// <param name="sphere">球体</param>
        /// <param name="subdivisions">细分次数（0=正二十面体12顶点20面，1=42顶点80面，2=162顶点320面）</param>
        /// <returns>二十面体球网格（全三角形）</returns>
        public static Mesh CreateFromIcoSphere(Sphere sphere, int subdivisions)
        {
            if (subdivisions < 0) subdivisions = 0;
            if (subdivisions > 7) subdivisions = 7;

            var mesh = new Mesh();
            double R = sphere.Radius;
            var center = sphere.Center;

            // 正二十面体基础数据（Blender bmo_primitive.cc）
            double t = (1.0 + Math.Sqrt(5.0)) / 2.0; // 黄金比例
            double len = Math.Sqrt(1.0 + t * t);

            // 12个归一化顶点（缩放到球面）
            var icoVerts = new Vector3d[12];
            icoVerts[0] = new Vector3d(-1, t, 0) / len;
            icoVerts[1] = new Vector3d(1, t, 0) / len;
            icoVerts[2] = new Vector3d(-1, -t, 0) / len;
            icoVerts[3] = new Vector3d(1, -t, 0) / len;
            icoVerts[4] = new Vector3d(0, -1, t) / len;
            icoVerts[5] = new Vector3d(0, 1, t) / len;
            icoVerts[6] = new Vector3d(0, -1, -t) / len;
            icoVerts[7] = new Vector3d(0, 1, -t) / len;
            icoVerts[8] = new Vector3d(t, 0, -1) / len;
            icoVerts[9] = new Vector3d(t, 0, 1) / len;
            icoVerts[10] = new Vector3d(-t, 0, -1) / len;
            icoVerts[11] = new Vector3d(-t, 0, 1) / len;

            // 20个三角面
            var icoFaces = new (int, int, int)[]
            {
                (0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11),
                (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8),
                (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9),
                (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)
            };

            // 细分：每次将每条边中点投影回球面
            var vertices = new List<Vector3d>(icoVerts);
            var faces = new List<(int A, int B, int C)>(icoFaces);

            for (int s = 0; s < subdivisions; s++)
            {
                var midpointCache = new Dictionary<(int, int), int>();
                var newFaces = new List<(int, int, int)>(faces.Count * 4);

                foreach (var face in faces)
                {
                    int a = face.A, b = face.B, c = face.C;
                    int ab = GetMidpointOnSphere(a, b, vertices, midpointCache);
                    int bc = GetMidpointOnSphere(b, c, vertices, midpointCache);
                    int ca = GetMidpointOnSphere(c, a, vertices, midpointCache);
                    newFaces.Add((a, ab, ca));
                    newFaces.Add((b, bc, ab));
                    newFaces.Add((c, ca, bc));
                    newFaces.Add((ab, bc, ca));
                }
                faces = newFaces;
            }

            // 生成Mesh
            foreach (var v in vertices)
                mesh._vertices.AddVertex(center + v * R);

            foreach (var f in faces)
                mesh._faces.AddFace(new TriFace(f.A, f.B, f.C));

            mesh.OrientNormals();
            return mesh;
        }

        /// <summary>
        /// IcoSphere细分辅助：获取边中点（投影回球面）
        /// </summary>
        private static int GetMidpointOnSphere(int i1, int i2, List<Vector3d> vertices, Dictionary<(int, int), int> cache)
        {
            var key = i1 < i2 ? (i1, i2) : (i2, i1);
            if (cache.TryGetValue(key, out int cachedIdx))
                return cachedIdx;

            var mid = (vertices[i1] + vertices[i2]) * 0.5;
            mid = mid / mid.Length; // 投影回单位球面
            int newIdx = vertices.Count;
            vertices.Add(mid);
            cache[key] = newIdx;
            return newIdx;
        }

        /// <summary>
        /// 创建立方体球网格（CubeSphere），全四边形（无三角形），无极点奇异点
        /// <para>★ [2026-06-27新增] 将立方体6面网格投影到球面，所有面均为四边形</para>
        /// <para>拓扑特征：均匀四边形分布，无极点奇异点，适合纹理映射和 subdivision surface</para>
        /// <para>对标Maya CubeSphere、3ds Max GeoSphere的立方体模式</para>
        /// </summary>
        /// <param name="sphere">球体</param>
        /// <param name="segments">每条边的分段数（≥1，所有6面相同）</param>
        /// <returns>立方体球网格（全四边形）</returns>
        public static Mesh CreateFromCubeSphere(Sphere sphere, int segments)
        {
            if (segments < 1) segments = 1;

            var mesh = new Mesh();
            double R = sphere.Radius;
            var center = sphere.Center;

            // 为6个面生成参数化网格，每个面(segments+1)x(segments+1)顶点
            // 面的顶点去重通过共享边顶点实现
            // 使用立方体法线方向映射，保证均匀分布
            var vertMap = new Dictionary<(int face, int i, int j), int>();

            // 6个面的法线方向和切线方向
            // face 0: +Z (top),    face 1: -Z (bottom)
            // face 2: +X (right),  face 3: -X (left)
            // face 4: +Y (front),  face 5: -Y (back)
            var faceNormals = new Vector3d[]
            {
                new Vector3d(0, 0, 1), new Vector3d(0, 0, -1),
                new Vector3d(1, 0, 0), new Vector3d(-1, 0, 0),
                new Vector3d(0, 1, 0), new Vector3d(0, -1, 0)
            };
            var faceTangents = new Vector3d[]
            {
                new Vector3d(1, 0, 0), new Vector3d(-1, 0, 0),
                new Vector3d(0, 1, 0), new Vector3d(0, -1, 0),
                new Vector3d(1, 0, 0), new Vector3d(-1, 0, 0)
            };
            var faceBinormals = new Vector3d[]
            {
                new Vector3d(0, 1, 0), new Vector3d(0, 1, 0),
                new Vector3d(0, 0, 1), new Vector3d(0, 0, 1),
                new Vector3d(0, 0, 1), new Vector3d(0, 0, 1)
            };

            // 生成立方体顶点并投影到球面
            for (int face = 0; face < 6; face++)
            {
                for (int j = 0; j <= segments; j++)
                {
                    for (int i = 0; i <= segments; i++)
                    {
                        double u = (double)i / segments * 2.0 - 1.0; // [-1, 1]
                        double v = (double)j / segments * 2.0 - 1.0;

                        // 立方体上的点
                        var cubePoint = faceNormals[face] + faceTangents[face] * u + faceBinormals[face] * v;

                        // 投影到球面（归一化后缩放到半径）
                        var spherePoint = cubePoint / cubePoint.Length * R;
                        int idx = mesh.VertexCount;
                        mesh._vertices.AddVertex(center + spherePoint);
                        vertMap[(face, i, j)] = idx;
                    }
                }
            }

            // 为每个面生成四边形
            for (int face = 0; face < 6; face++)
            {
                int faceOffset = face * (segments + 1) * (segments + 1);
                for (int j = 0; j < segments; j++)
                {
                    for (int i = 0; i < segments; i++)
                    {
                        int a = vertMap[(face, i, j)];
                        int b = vertMap[(face, i + 1, j)];
                        int c = vertMap[(face, i + 1, j + 1)];
                        int d = vertMap[(face, i, j + 1)];
                        mesh._faces.AddFace(new QuadFace(a, b, c, d));
                    }
                }
            }

            mesh.OrientNormals();
            return mesh;
        }

        /// <summary>
        /// 从圆柱体创建网格
        /// </summary>
        /// <param name="cylinder">圆柱体</param>
        /// <param name="uSegments">U方向分段数</param>
        /// <param name="vSegments">V方向分段数</param>
        /// <returns>网格</returns>
        public static Mesh CreateFromCylinder(Cylinder cylinder, int uSegments, int vSegments)
        {
            var mesh = new Mesh();
            double height = cylinder.TotalHeight;
            for (int i = 0; i <= vSegments; i++)
            {
                double v = (double)i / vSegments;
                for (int j = 0; j <= uSegments; j++)
                {
                    double u = 2 * Math.PI * j / uSegments;
                    double x = cylinder.Radius * Math.Cos(u);
                    double y = cylinder.Radius * Math.Sin(u);
                    double z = height * v;
                    mesh._vertices.AddVertex(cylinder.Center + new Vector3d(x, y, z));
                }
            }
            // ★ [2026-06-24修复] 侧面四边形：QuadFace(a,b,d,c) 绕序参考Blender确保法线朝外
            for (int i = 0; i < vSegments; i++)
            {
                for (int j = 0; j < uSegments; j++)
                {
                    int a = i * (uSegments + 1) + j;
                    int b = a + 1;
                    int c = a + uSegments + 1;
                    int d = c + 1;
                    mesh._faces.AddFace(new QuadFace(a, b, d, c));
                }
            }

            // ★ [2026-06-24新增] 底面封盖（参考Blender圆柱体创建）
            // 底面中心点
            int bottomCenterIdx = mesh._vertices.Count;
            mesh._vertices.AddVertex(cylinder.Center + new Vector3d(0, 0, 0));
            // 底面三角扇：绕序确保法线朝下（朝外）
            for (int j = 0; j < uSegments; j++)
            {
                int next = (j + 1) % (uSegments + 1);
                // 从底面看，顺时针绕序使法线朝下（朝外）
                mesh._faces.AddFace(new TriFace(bottomCenterIdx, j + 1, j));
            }

            // ★ [2026-06-24新增] 顶面封盖
            // 顶面中心点
            int topCenterIdx = mesh._vertices.Count;
            mesh._vertices.AddVertex(cylinder.Center + new Vector3d(0, 0, height));
            // 顶面三角扇：绕序确保法线朝上（朝外）
            int topRingStart = vSegments * (uSegments + 1);
            for (int j = 0; j < uSegments; j++)
            {
                int next = j + 1;
                // 从顶面看，逆时针绕序使法线朝上（朝外）
                mesh._faces.AddFace(new TriFace(topCenterIdx, topRingStart + j, topRingStart + next));
            }

            // ★ [2026-06-24修复] 使用OrientNormals确保所有面法线朝外（封闭体用有符号体积判断）
            mesh.OrientNormals();
            return mesh;
        }

        /// <summary>
        /// 从圆锥体创建网格
        /// </summary>
        /// <param name="cone">圆锥体</param>
        /// <param name="uSegments">U方向分段数</param>
        /// <param name="vSegments">V方向分段数</param>
        /// <returns>网格</returns>
        public static Mesh CreateFromCone(Cone cone, int uSegments, int vSegments)
        {
            var mesh = new Mesh();
            mesh._vertices.AddVertex(cone.Apex);
            for (int i = 0; i <= vSegments; i++)
            {
                double v = (double)i / vSegments;
                for (int j = 0; j <= uSegments; j++)
                {
                    double u = 2 * Math.PI * j / uSegments;
                    double r = cone.Radius * (1 - v);
                    double x = r * Math.Cos(u);
                    double y = r * Math.Sin(u);
                    double z = cone.Height * v;
                    mesh._vertices.AddVertex(cone.Center + new Vector3d(x, y, z));
                }
            }
            // ★ [2026-06-24修复] 顶部三角扇：绕序确保法线朝外
            for (int j = 0; j < uSegments; j++)
            {
                mesh._faces.AddFace(new TriFace(0, 2 + j, 1 + j));
            }
            for (int i = 0; i < vSegments - 1; i++)
            {
                for (int j = 0; j < uSegments; j++)
                {
                    int a = 1 + i * (uSegments + 1) + j;
                    int b = a + 1;
                    int c = a + uSegments + 1;
                    int d = c + 1;
                    mesh._faces.AddFace(new QuadFace(a, b, d, c));
                }
            }
            // ★ [2026-06-24修复] 使用OrientNormals确保所有面法线朝外（封闭体用有符号体积判断）
            mesh.OrientNormals();
            return mesh;
        }

        /// <summary>
        /// 从圆环体创建网格
        /// </summary>
        /// <param name="torus">圆环体</param>
        /// <param name="uSegments">U方向分段数</param>
        /// <param name="vSegments">V方向分段数</param>
        /// <returns>网格</returns>
        public static Mesh CreateFromTorus(Torus torus, int uSegments, int vSegments)
        {
            var mesh = new Mesh();
            for (int i = 0; i <= uSegments; i++)
            {
                double u = 2 * Math.PI * i / uSegments;
                for (int j = 0; j <= vSegments; j++)
                {
                    double v = 2 * Math.PI * j / vSegments;
                    double x = (torus.MajorRadius + torus.MinorRadius * Math.Cos(v)) * Math.Cos(u);
                    double y = (torus.MajorRadius + torus.MinorRadius * Math.Cos(v)) * Math.Sin(u);
                    double z = torus.MinorRadius * Math.Sin(v);
                    mesh._vertices.AddVertex(torus.Center + new Vector3d(x, y, z));
                }
            }
            for (int i = 0; i < uSegments; i++)
            {
                for (int j = 0; j < vSegments; j++)
                {
                    int a = i * (vSegments + 1) + j;
                    int b = a + 1;
                    int c = a + vSegments + 1;
                    int d = c + 1;
                    mesh._faces.AddFace(new QuadFace(a, b, d, c));
                }
            }
            // ★ [2026-06-24修复] 使用OrientNormals确保所有面法线朝外（封闭体用有符号体积判断）
            mesh.OrientNormals();
            return mesh;
        }

        /// <summary>
        /// 从平面创建网格
        /// </summary>
        /// <param name="plane">平面</param>
        /// <param name="uExtents">U方向范围</param>
        /// <param name="vExtents">V方向范围</param>
        /// <param name="uSegments">U方向分段数</param>
        /// <param name="vSegments">V方向分段数</param>
        /// <returns>网格</returns>
        public static Mesh CreateFromPlane(Plane plane, Interval uExtents, Interval vExtents, int uSegments, int vSegments)
        {
            var mesh = new Mesh();
            for (int i = 0; i <= vSegments; i++)
            {
                double v = vExtents.T0 + (vExtents.T1 - vExtents.T0) * i / vSegments;
                for (int j = 0; j <= uSegments; j++)
                {
                    double u = uExtents.T0 + (uExtents.T1 - uExtents.T0) * j / uSegments;
                    mesh._vertices.AddVertex(plane.PointAt(u, v));
                }
            }
            for (int i = 0; i < vSegments; i++)
            {
                for (int j = 0; j < uSegments; j++)
                {
                    int a = i * (uSegments + 1) + j;
                    int b = a + 1;
                    int c = a + uSegments + 1;
                    int d = c + 1;
                    mesh._faces.AddFace(new QuadFace(a, b, d, c));
                }
            }
            mesh.ComputeNormals();
            return mesh;
        }

        /// <summary>
        /// 从多段线创建网格（扇形三角化）
        /// </summary>
        /// <param name="polyline">多段线</param>
        /// <returns>网格</returns>
        public static Mesh CreateFromPolyline(Polyline polyline)
        {
            var mesh = new Mesh();
            if (polyline == null || polyline.Count < 3) return mesh;

            for (int i = 0; i < polyline.Count; i++)
                mesh._vertices.AddVertex(polyline[i]);

            for (int i = 1; i < polyline.Count - 1; i++)
                mesh._faces.AddFace(new TriFace(0, i, i + 1));

            mesh.ComputeNormals();
            return mesh;
        }

        /// <summary>
        /// 网格布尔并集
        /// </summary>
        /// <param name="meshes">参与运算的网格数组</param>
        /// <returns>布尔运算结果网格数组</returns>
        public static Result<Mesh[]> CreateMeshBooleanUnion(Mesh[] meshes)
        {
            if (meshes == null || meshes.Length < 2)
                return Result<Mesh[]>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔并集至少需要2个网格", "Mesh");

            var booleanOp = new MeshBoolean();
            var current = meshes[0];

            for (int i = 1; i < meshes.Length; i++)
            {
                var result = booleanOp.BooleanUnion(current, meshes[i]);
                if (!result.IsSuccess)
                    return Result<Mesh[]>.Failure(ErrorCodes.Geom.BooleanFailed, $"布尔并集在第{i}个网格处失败: {result.Message}", "Mesh");
                current = result.Value!;
            }

            return Result<Mesh[]>.Success([current]);
        }

        /// <summary>
        /// 网格布尔差集
        /// </summary>
        /// <param name="meshA">被减网格</param>
        /// <param name="meshesB">减去的网格数组</param>
        /// <returns>布尔运算结果网格数组</returns>
        public static Result<Mesh[]> CreateMeshBooleanDifference(Mesh meshA, Mesh[] meshesB)
        {
            if (meshA == null || meshesB == null || meshesB.Length == 0)
                return Result<Mesh[]>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔差集参数无效", "Mesh");

            var booleanOp = new MeshBoolean();
            var current = meshA;

            for (int i = 0; i < meshesB.Length; i++)
            {
                var result = booleanOp.BooleanDifference(current, meshesB[i]);
                if (!result.IsSuccess)
                    return Result<Mesh[]>.Failure(ErrorCodes.Geom.BooleanFailed, $"布尔差集在第{i}个减数网格处失败: {result.Message}", "Mesh");
                current = result.Value!;
            }

            return Result<Mesh[]>.Success([current]);
        }

        /// <summary>
        /// 网格布尔交集
        /// </summary>
        /// <param name="meshes">参与运算的网格数组</param>
        /// <returns>布尔运算结果网格数组</returns>
        public static Result<Mesh[]> CreateMeshBooleanIntersection(Mesh[] meshes)
        {
            if (meshes == null || meshes.Length < 2)
                return Result<Mesh[]>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔交集至少需要2个网格", "Mesh");

            var booleanOp = new MeshBoolean();
            var current = meshes[0];

            for (int i = 1; i < meshes.Length; i++)
            {
                var result = booleanOp.BooleanIntersection(current, meshes[i]);
                if (!result.IsSuccess)
                    return Result<Mesh[]>.Failure(ErrorCodes.Geom.BooleanFailed, $"布尔交集在第{i}个网格处失败: {result.Message}", "Mesh");
                current = result.Value!;
            }

            return Result<Mesh[]>.Success([current]);
        }

        #endregion

        #region 内部辅助方法

        internal void ReplaceDataFrom(Mesh source)
        {
            Clear();
            if (source == null) return;
            _vertices.AddRange(source._vertices);
            _normals.AddRange(source._normals);
            _textureCoordinates.AddRange(source._textureCoordinates);
            _colors.AddRange(source._colors);
            _faces.AddRange(source._faces);
            _ngons.AddRange(source._ngons);
            InvalidateTopologyCache();
        }

        public void EnsureTopologyCache()
        {
            if (_topologyCacheValid) return;
            BuildTopologyCache();
        }

        private void BuildTopologyCache()
        {
            BuildVertexFaceAdjacency();
            BuildEdgeFaceAdjacency();
            RebuildTopologyEdges();
            _topologyCacheValid = true;
        }

        private void BuildVertexFaceAdjacency()
        {
            var vertexFaces = new List<int>[_vertices.Count];
            for (int i = 0; i < vertexFaces.Length; i++)
                vertexFaces[i] = [];

            for (int fi = 0; fi < _faces.Count; fi++)
            {
                var indices = _faces[fi].VertexIndices;
                foreach (var vi in indices)
                {
                    if (vi >= 0 && vi < vertexFaces.Length && !vertexFaces[vi].Contains(fi))
                        vertexFaces[vi].Add(fi);
                }
            }

            _vertexFaceAdjacency = OffsetIndices.FromLists(vertexFaces);
        }

        private void BuildEdgeFaceAdjacency()
        {
            var edgeFaceMap = BuildEdgeFaceMap();
            var edgeKeys = edgeFaceMap.Keys.ToList();
            int edgeCount = edgeKeys.Count;

            var edgeFaces = new List<int>[edgeCount];
            for (int i = 0; i < edgeCount; i++)
                edgeFaces[i] = edgeFaceMap[edgeKeys[i]];

            _edgeFaceAdjacency = OffsetIndices.FromLists(edgeFaces);
        }

        public void InvalidateTopologyCache()
        {
            _topologyCacheValid = false;
            _vertexFaceAdjacency = null;
            _edgeFaceAdjacency = null;
            _faceEdgeAdjacency = null;
            _topologyVersion++;
            _topologyCache.Invalidate();
        }

        /// <summary>
        /// 标记顶点已修改（增量更新用）
        /// </summary>
        public void MarkVertexModified(int vertexIndex)
        {
            if (vertexIndex < 0 || vertexIndex >= _vertices.Count) return;
            _modifiedVertices ??= [];
            _modifiedVertices.Add(vertexIndex);
            _topologyVersion++;
            _topologyCache.Invalidate();
        }

        /// <summary>
        /// 标记面已修改（增量更新用）
        /// </summary>
        public void MarkFaceModified(int faceIndex)
        {
            if (faceIndex < 0 || faceIndex >= _faces.Count) return;
            _modifiedFaces ??= [];
            _modifiedFaces.Add(faceIndex);
            _topologyVersion++;
            _topologyCache.Invalidate();
        }

        /// <summary>
        /// 增量更新拓扑缓存
        /// 仅更新受影响的顶点/面，避免全量重建
        /// 借鉴Godot BVH的增量更新设计
        /// </summary>
        public void IncrementalUpdateTopologyCache()
        {
            if (_topologyCacheValid && _modifiedVertices == null && _modifiedFaces == null)
                return;

            // 如果修改量超过50%，直接全量重建更高效
            int totalElements = _vertices.Count + _faces.Count;
            int modifiedCount = (_modifiedVertices?.Count ?? 0) + (_modifiedFaces?.Count ?? 0);

            if (!_topologyCacheValid || totalElements == 0 || modifiedCount > totalElements / 2)
            {
                BuildTopologyCache();
                _modifiedVertices?.Clear();
                _modifiedFaces?.Clear();
                _lastRebuildVersion = _topologyVersion;
                return;
            }

            // 增量更新顶点-面邻接
            if (_modifiedFaces != null && _modifiedFaces.Count > 0 && _vertexFaceAdjacency != null)
            {
                IncrementalUpdateVertexFaceAdjacency(_modifiedFaces);
            }

            // 边-面邻接需要重建（边键依赖面的顶点）
            if (_modifiedFaces != null && _modifiedFaces.Count > 0)
            {
                BuildEdgeFaceAdjacency();
                RebuildTopologyEdges();
            }

            _modifiedVertices?.Clear();
            _modifiedFaces?.Clear();
            _topologyCacheValid = true;
            _lastRebuildVersion = _topologyVersion;
        }

        /// <summary>
        /// 增量更新顶点-面邻接关系
        /// 仅重新计算受影响面的顶点映射
        /// </summary>
        private void IncrementalUpdateVertexFaceAdjacency(HashSet<int> modifiedFaceIndices)
        {
            // 先从现有邻接中移除受影响面的引用
            var vertexFaces = new List<int>[_vertices.Count];
            for (int i = 0; i < vertexFaces.Length; i++)
                vertexFaces[i] = [];

            // 保留未修改面的邻接关系
            for (int fi = 0; fi < _faces.Count; fi++)
            {
                if (modifiedFaceIndices.Contains(fi)) continue;
                var indices = _faces[fi].VertexIndices;
                foreach (var vi in indices)
                {
                    if (vi >= 0 && vi < vertexFaces.Length && !vertexFaces[vi].Contains(fi))
                        vertexFaces[vi].Add(fi);
                }
            }

            // 添加修改后的面
            foreach (int fi in modifiedFaceIndices)
            {
                if (fi >= _faces.Count) continue;
                var indices = _faces[fi].VertexIndices;
                foreach (var vi in indices)
                {
                    if (vi >= 0 && vi < vertexFaces.Length && !vertexFaces[vi].Contains(fi))
                        vertexFaces[vi].Add(fi);
                }
            }

            _vertexFaceAdjacency = OffsetIndices.FromLists(vertexFaces);
        }

        public OffsetIndices VertexFaceAdjacency
        {
            get
            {
                EnsureTopologyCache();
                return _vertexFaceAdjacency!;
            }
        }

        public OffsetIndices EdgeFaceAdjacency
        {
            get
            {
                EnsureTopologyCache();
                return _edgeFaceAdjacency!;
            }
        }

        #region 拓扑缓存访问方法

        /// <summary>
        /// 获取缓存的边-面计数映射，按需构建
        /// </summary>
        private Dictionary<long, int> GetCachedEdgeFaceCountMap()
        {
            if (_topologyCache.EdgeFaceCountMap is not null)
                return _topologyCache.EdgeFaceCountMap;
            _topologyCache.EdgeFaceCountMap = BuildEdgeFaceCountMap();
            return _topologyCache.EdgeFaceCountMap;
        }

        /// <summary>
        /// 获取缓存的边-面映射，按需构建
        /// </summary>
        private Dictionary<long, List<int>> GetCachedEdgeFaceMap()
        {
            if (_topologyCache.EdgeFaceMap is not null)
                return _topologyCache.EdgeFaceMap;
            _topologyCache.EdgeFaceMap = BuildEdgeFaceMap();
            return _topologyCache.EdgeFaceMap;
        }

        /// <summary>
        /// 获取缓存的顶点-面映射，按需构建
        /// </summary>
        private Dictionary<int, List<int>> GetCachedVertexFaceMap()
        {
            if (_topologyCache.VertexFaceMap is not null)
                return _topologyCache.VertexFaceMap;
            _topologyCache.VertexFaceMap = BuildVertexFaceMap();
            return _topologyCache.VertexFaceMap;
        }

        /// <summary>
        /// 构建顶点-面映射
        /// </summary>
        private Dictionary<int, List<int>> BuildVertexFaceMap()
        {
            var map = new Dictionary<int, List<int>>();
            for (int fi = 0; fi < _faces.Count; fi++)
            {
                var indices = _faces[fi].VertexIndices;
                foreach (int vi in indices)
                {
                    if (!map.TryGetValue(vi, out var list))
                    {
                        list = [];
                        map[vi] = list;
                    }
                    list.Add(fi);
                }
            }
            return map;
        }

        #endregion

        private Dictionary<long, int> BuildEdgeFaceCountMap()
        {
            var edgeFaceCount = new Dictionary<long, int>();
            for (int i = 0; i < _faces.Count; i++)
            {
                var indices = _faces[i].VertexIndices;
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
            return edgeFaceCount;
        }

        private Dictionary<long, List<int>> BuildEdgeFaceMap()
        {
            var map = new Dictionary<long, List<int>>();
            for (int fi = 0; fi < _faces.Count; fi++)
            {
                var indices = _faces[fi].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    long key = MakeEdgeKey(a, b);
                    if (!map.ContainsKey(key))
                        map[key] = [];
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

        private static void AddAdjacency(Dictionary<int, List<int>> adj, int from, int to)
        {
            if (!adj.ContainsKey(from))
                adj[from] = [];
            if (!adj[from].Contains(to))
                adj[from].Add(to);
        }

        private bool AreFacesOverlapping(int fi, int fj)
        {
            var indices0 = _faces[fi].VertexIndices;
            var indices1 = _faces[fj].VertexIndices;
            var set0 = new HashSet<int>(indices0);
            var set1 = new HashSet<int>(indices1);
            return set0.SetEquals(set1);
        }

        private static bool CheckEdgeConsistency(MeshFace faceA, MeshFace faceB, long edgeKey)
        {
            int v0 = (int)(edgeKey & 0xFFFFFFFF);
            int v1 = (int)(edgeKey >> 32);

            var indicesA = faceA.VertexIndices;
            var indicesB = faceB.VertexIndices;

            bool foundA = FindDirectedEdge(indicesA, v0, v1);
            bool foundB = FindDirectedEdge(indicesB, v0, v1);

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

        #endregion
    }
}
