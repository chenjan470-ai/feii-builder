using System;
using System.Collections.Generic;
using System.Linq;
using Feii.Core.Geometry.Advanced;
using Feii.Core.Geometry.Collections;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Config;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// 边界表示（Brep）
    /// 对标 Rhino.Geometry.Brep
    /// 完整的边界表示几何体，包含顶点、边、面、环、修剪等拓扑元素
    /// </summary>
    public class Brep : GeometryBase
    {
        private readonly BrepVertexList _vertices;
        private readonly BrepEdgeList _edges;
        private readonly BrepFaceList _faces;
        private readonly BrepLoopList _loops;
        private readonly BrepTrimList _trims;
        private readonly BrepSurfaceList _surfaces;
        private readonly BrepCurveList _curves2d;
        private readonly BrepCurveList _curves3d;
        private readonly List<BrepShellData> _shells = [];

        public override ObjectType ObjectType => ObjectType.Brep;
        public override bool HasBrepForm => true;
        public override bool IsDeformable
        {
            get
            {
                for (int i = 0; i < _surfaces.Count; i++)
                {
                    if (_surfaces[i] is not null && _surfaces[i].IsDeformable)
                        return true;
                }
                return false;
            }
        }

        /// <summary>
        /// 将Brep转换为Mesh用于显示渲染
        /// 对标 Rhino.Geometry.Brep.GetMesh() 和 OCCT BRepMesh_IncrementalMesh
        /// 使用默认网格化参数
        /// </summary>
        /// <returns>Mesh对象；转换失败返回null</returns>
        public Meshes.Mesh? ToMesh()
        {
            var result = Advanced.BrepMesher.Convert(this);
            return result.IsSuccess ? result.Value : null;
        }

        /// <summary>
        /// 将Brep转换为Mesh用于显示渲染
        /// 使用指定的网格化参数
        /// </summary>
        /// <param name="parameters">网格化参数</param>
        /// <returns>Mesh对象；转换失败返回null</returns>
        public Meshes.Mesh? ToMesh(Advanced.UnifiedMeshParameters parameters)
        {
            var result = Advanced.BrepMesher.Convert(this, parameters);
            return result.IsSuccess ? result.Value : null;
        }

        /// <summary>顶点列表</summary>
        public BrepVertexList Vertices => _vertices;

        /// <summary>边列表</summary>
        public BrepEdgeList Edges => _edges;

        /// <summary>面列表</summary>
        public BrepFaceList Faces => _faces;

        /// <summary>环列表</summary>
        public BrepLoopList Loops => _loops;

        /// <summary>修剪列表</summary>
        public BrepTrimList Trims => _trims;

        /// <summary>底层曲面列表</summary>
        public BrepSurfaceList Surfaces => _surfaces;

        /// <summary>2D参数域曲线列表</summary>
        public BrepCurveList Curves2d => _curves2d;

        /// <summary>3D曲线列表</summary>
        public BrepCurveList Curves3d => _curves3d;

        /// <summary>壳体列表</summary>
        public List<BrepShellData> Shells => _shells;

        /// <summary>
        /// 判断Brep是否为实体（闭合且无裸露边的流形）
        /// 实体判断条件：
        /// 1. 至少有一个面
        /// 2. 是流形（每条边最多被2个面共享）
        /// 3. 闭合（每条边恰好被2个面共享）
        /// </summary>
        public bool IsSolid
        {
            get
            {
                if (_faces.Count == 0) return false;

                var edgeFaceCount = new Dictionary<int, int>();
                for (int fi = 0; fi < _faces.Count; fi++)
                {
                    var face = _faces[fi];
                    foreach (var loopIdx in face.LoopIndices)
                    {
                        if (loopIdx < 0 || loopIdx >= _loops.Count) continue;
                        var loop = _loops[loopIdx];
                        foreach (var trimIdx in loop.TrimIndices)
                        {
                            if (trimIdx < 0 || trimIdx >= _trims.Count) continue;
                            int eIdx = _trims[trimIdx].EdgeIndex;
                            if (eIdx < 0) continue;
                            if (!edgeFaceCount.ContainsKey(eIdx))
                                edgeFaceCount[eIdx] = 0;
                            edgeFaceCount[eIdx]++;
                        }
                    }
                }

                foreach (var kvp in edgeFaceCount)
                {
                    if (kvp.Value != 2) return false;
                }

                return true;
            }
        }

        /// <summary>
        /// 判断Brep是否为流形
        /// 流形条件：每条边最多被2个面共享
        /// </summary>
        public bool IsManifold
        {
            get
            {
                if (_edges.Count == 0) return true;

                var edgeFaceCount = new Dictionary<int, int>();
                for (int fi = 0; fi < _faces.Count; fi++)
                {
                    var face = _faces[fi];
                    foreach (var loopIdx in face.LoopIndices)
                    {
                        if (loopIdx < 0 || loopIdx >= _loops.Count) continue;
                        var loop = _loops[loopIdx];
                        foreach (var trimIdx in loop.TrimIndices)
                        {
                            if (trimIdx < 0 || trimIdx >= _trims.Count) continue;
                            int eIdx = _trims[trimIdx].EdgeIndex;
                            if (eIdx < 0) continue;
                            if (!edgeFaceCount.ContainsKey(eIdx))
                                edgeFaceCount[eIdx] = 0;
                            edgeFaceCount[eIdx]++;
                        }
                    }
                }

                foreach (var kvp in edgeFaceCount)
                {
                    if (kvp.Value > 2) return false;
                }

                return true;
            }
        }

        /// <summary>判断Brep是否为单一曲面（只有一个面且无环）</summary>
        public bool IsSurface => _faces.Count == 1 && _faces[0].LoopIndices.Count == 0;

        /// <summary>面数量</summary>
        public int FaceCount => _faces.Count;

        /// <summary>
        /// 实体方向
        /// 表示Brep作为实体时法线的朝向
        /// 通过计算有符号体积确定：如果体积>0则法线朝外，体积<0则法线朝内
        /// </summary>
        public BrepSolidOrientation SolidOrientation
        {
            get
            {
                if (!IsSolid) return BrepSolidOrientation.None;

                // 计算有符号体积：sum over faces of (face normal dot face centroid) * face area / 3
                double signedVolume = 0.0;

                for (int fi = 0; fi < _faces.Count; fi++)
                {
                    var face = _faces[fi];
                    if (face.Surface == null) continue;

                    // 获取面的曲面
                    var surface = face.Surface;

                    // 计算面中心点（参数域中点）
                    double uMid = surface.DomainU.Mid;
                    double vMid = surface.DomainV.Mid;
                    Point3d centroid = surface.PointAt(uMid, vMid);

                    // 计算面法向量（考虑面的IsReversed状态）
                    Vector3d normal = surface.NormalAt(uMid, vMid);
                    if (face.IsReversed)
                        normal = -normal;

                    // 计算面的面积
                    double area = surface.Area;

                    // 有符号体积贡献：(normal · centroid) * area / 3
                    signedVolume += Vector3d.DotProduct(normal, centroid - Point3d.Origin) * area / 3.0;
                }

                // 根据有符号体积确定方向
                if (signedVolume > GeometryMath.Epsilon)
                    return BrepSolidOrientation.Outward;
                else if (signedVolume < -GeometryMath.Epsilon)
                    return BrepSolidOrientation.Inward;
                else
                    return BrepSolidOrientation.Unset;
            }
        }

        /// <summary>
        /// 构造Brep
        /// </summary>
        public Brep()
        {
            _vertices = [];
            _edges = [];
            _faces = [];
            _loops = [];
            _trims = [];
            _surfaces = [];
            _curves2d = [];
            _curves3d = [];
        }

        /// <summary>
        /// 添加顶点
        /// </summary>
        /// <param name="location">顶点坐标</param>
        /// <returns>新创建的顶点</returns>
        public BrepVertex AddVertex(Point3d location)
        {
            var vertex = new BrepVertex(location) { VertexIndex = _vertices.Count };
            _vertices.Add(vertex);
            return vertex;
        }

        /// <summary>
        /// 添加边
        /// </summary>
        /// <param name="curve">3D底层曲线</param>
        /// <param name="startVertex">起始顶点索引</param>
        /// <param name="endVertex">终止顶点索引</param>
        /// <param name="domain">参数域</param>
        /// <returns>新创建的边</returns>
        public BrepEdge AddEdge(Curve? curve, int startVertex, int endVertex, Interval domain)
        {
            if (startVertex < 0 || startVertex >= _vertices.Count)
                throw new ArgumentOutOfRangeException(nameof(startVertex), $"起始顶点索引{startVertex}超出范围[0,{_vertices.Count})");
            if (endVertex < 0 || endVertex >= _vertices.Count)
                throw new ArgumentOutOfRangeException(nameof(endVertex), $"终止顶点索引{endVertex}超出范围[0,{_vertices.Count})");
            if (curve != null && !domain.IsValid)
                throw new ArgumentException("边的参数域无效", nameof(domain));

            var edge = new BrepEdge(curve, startVertex, endVertex, domain)
            {
                EdgeIndex = _edges.Count,
                Curve3dIndex = _curves3d.Count
            };
            _edges.Add(edge);
            if (curve != null)
                _curves3d.Add(curve);

            _vertices[startVertex].EdgeIndices.Add(edge.EdgeIndex);
            _vertices[endVertex].EdgeIndices.Add(edge.EdgeIndex);

            return edge;
        }

        /// <summary>
        /// 添加面
        /// </summary>
        /// <param name="surface">底层曲面</param>
        /// <returns>新创建的面</returns>
        public BrepFace AddFace(Surface? surface)
        {
            int surfaceIndex = _surfaces.Count;
            var face = new BrepFace(surface)
            {
                FaceIndex = _faces.Count,
                SurfaceIndex = surfaceIndex
            };
            _faces.Add(face);
            if (surface != null) _surfaces.Add(surface);
            return face;
        }

        /// <summary>
        /// 添加环
        /// </summary>
        /// <param name="faceIndex">所属面的索引</param>
        /// <returns>新创建的环</returns>
        public BrepLoop AddLoop(int faceIndex)
        {
            if (faceIndex < 0 || faceIndex >= _faces.Count)
                throw new ArgumentOutOfRangeException(nameof(faceIndex), "面索引超出范围");

            var loop = new BrepLoop(faceIndex) { LoopIndex = _loops.Count };
            _loops.Add(loop);
            _faces[faceIndex].AddLoop(loop.LoopIndex);
            return loop;
        }

        /// <summary>
        /// 添加修剪
        /// </summary>
        /// <param name="edgeIndex">关联边的索引</param>
        /// <param name="loopIndex">所属环的索引</param>
        /// <param name="trimCurve2d">2D参数域修剪曲线</param>
        /// <param name="isReversed">修剪方向是否与边方向相反</param>
        /// <returns>新创建的修剪</returns>
        public BrepTrim AddTrim(int edgeIndex, int loopIndex, Curve? trimCurve2d, bool isReversed)
        {
            if (loopIndex < 0 || loopIndex >= _loops.Count)
                throw new ArgumentOutOfRangeException(nameof(loopIndex), "环索引超出范围");

            var trim = new BrepTrim(edgeIndex, loopIndex, trimCurve2d, isReversed)
            {
                TrimIndex = _trims.Count,
                FaceIndex = _loops[loopIndex].FaceIndex,
                Curve2dIndex = trimCurve2d != null ? _curves2d.Count : -1
            };
            _trims.Add(trim);
            _loops[loopIndex].AddTrimIndex(trim.TrimIndex);

            if (trimCurve2d != null) _curves2d.Add(trimCurve2d);

            if (edgeIndex >= 0 && edgeIndex < _edges.Count)
            {
                _edges[edgeIndex].TrimIndices.Add(trim.TrimIndex);
                if (!_edges[edgeIndex].FaceIndices.Contains(trim.FaceIndex))
                    _edges[edgeIndex].FaceIndices.Add(trim.FaceIndex);
            }

            return trim;
        }

        /// <summary>
        /// 添加壳体
        /// 壳体是一组相连的面，代表Brep拓扑中的Shell层
        /// </summary>
        /// <returns>新创建的壳体</returns>
        public BrepShellData AddShell()
        {
            var shell = new BrepShellData { ShellIndex = _shells.Count };
            _shells.Add(shell);
            return shell;
        }

        /// <summary>
        /// 根据面的邻接关系自动构建壳体
        /// 通过共享边连接的面属于同一个壳体
        /// 使用并查集(Union-Find)算法确定面的连通分量
        /// </summary>
        public void RebuildShells()
        {
            _shells.Clear();

            if (_faces.Count == 0) return;

            // 并查集：每个面初始属于自己的集合
            int[] parent = new int[_faces.Count];
            for (int i = 0; i < _faces.Count; i++)
                parent[i] = i;

            // 查找根节点（路径压缩）
            static int FindRoot(int[] p, int x)
            {
                while (p[x] != x)
                {
                    p[x] = p[p[x]]; // 路径压缩
                    x = p[x];
                }
                return x;
            }

            // 通过共享边合并面的连通分量
            for (int i = 0; i < _edges.Count; i++)
            {
                var edge = _edges[i];
                if (edge.FaceIndices.Count < 2) continue;

                // 共享同一条边的面属于同一壳体
                int root = FindRoot(parent, edge.FaceIndices[0]);
                for (int j = 1; j < edge.FaceIndices.Count; j++)
                {
                    int otherRoot = FindRoot(parent, edge.FaceIndices[j]);
                    if (root != otherRoot)
                        parent[otherRoot] = root;
                }
            }

            // 按连通分量分组
            var shellGroups = new Dictionary<int, List<int>>();
            for (int i = 0; i < _faces.Count; i++)
            {
                int root = FindRoot(parent, i);
                if (!shellGroups.TryGetValue(root, out var group))
                {
                    group = [];
                    shellGroups[root] = group;
                }
                group.Add(i);
            }

            // 创建壳体
            foreach (var group in shellGroups.Values)
            {
                var shell = AddShell();
                foreach (int faceIdx in group)
                    shell.AddFace(faceIdx);

                // 检查壳体是否闭合：壳体中所有边恰好被2个面共享
                shell.IsClosed = CheckShellClosed(shell);
            }
        }

        /// <summary>
        /// 检查壳体是否闭合
        /// 闭合条件：壳体中每条边恰好被2个壳体内的面共享
        /// </summary>
        private bool CheckShellClosed(BrepShellData shell)
        {
            var shellFaceSet = new HashSet<int>(shell.FaceIndices);
            var edgeFaceCountInShell = new Dictionary<int, int>();

            foreach (int faceIdx in shell.FaceIndices)
            {
                if (faceIdx < 0 || faceIdx >= _faces.Count) continue;
                var face = _faces[faceIdx];
                foreach (int loopIdx in face.LoopIndices)
                {
                    if (loopIdx < 0 || loopIdx >= _loops.Count) continue;
                    var loop = _loops[loopIdx];
                    foreach (int trimIdx in loop.TrimIndices)
                    {
                        if (trimIdx < 0 || trimIdx >= _trims.Count) continue;
                        int eIdx = _trims[trimIdx].EdgeIndex;
                        if (eIdx < 0) continue;
                        if (!edgeFaceCountInShell.TryGetValue(eIdx, out int count))
                            edgeFaceCountInShell[eIdx] = 0;
                        edgeFaceCountInShell[eIdx]++;
                    }
                }
            }

            foreach (var kvp in edgeFaceCountInShell)
            {
                if (kvp.Value != 2) return false;
            }
            return true;
        }

        /// <summary>
        /// 移除指定索引的面
        /// 同时清理关联的环、修剪、边和孤立顶点，并更新后续元素的索引
        /// </summary>
        /// <param name="faceIndex">要移除的面索引</param>
        public void RemoveFace(int faceIndex)
        {
            if (faceIndex < 0 || faceIndex >= _faces.Count) return;

            var face = _faces[faceIndex];

            // 收集该面关联的所有环索引
            var loopsToRemove = new HashSet<int>(face.LoopIndices);

            // 收集要移除的修剪、边和顶点
            var trimsToRemove = new HashSet<int>();
            var edgesToRemove = new HashSet<int>();
            var verticesToCheck = new HashSet<int>();

            // 遍历所有关联的环，收集修剪
            foreach (var loopIdx in loopsToRemove)
            {
                if (loopIdx < 0 || loopIdx >= _loops.Count) continue;
                var loop = _loops[loopIdx];
                foreach (var trimIdx in loop.TrimIndices)
                {
                    if (trimIdx < 0 || trimIdx >= _trims.Count) continue;
                    trimsToRemove.Add(trimIdx);

                    // 检查修剪关联的边
                    var trim = _trims[trimIdx];
                    if (trim.EdgeIndex >= 0 && trim.EdgeIndex < _edges.Count)
                    {
                        var edge = _edges[trim.EdgeIndex];
                        // 检查边是否只被当前修剪引用（没有其他修剪引用）
                        int trimRefCount = 0;
                        foreach (var tIdx in edge.TrimIndices)
                        {
                            if (!trimsToRemove.Contains(tIdx))
                                trimRefCount++;
                        }
                        if (trimRefCount == 0)
                        {
                            edgesToRemove.Add(trim.EdgeIndex);
                            verticesToCheck.Add(edge.StartVertex);
                            verticesToCheck.Add(edge.EndVertex);
                        }
                    }
                }
            }

            // 检查顶点是否孤立（没有边引用）
            var verticesToRemove = new HashSet<int>();
            foreach (var vIdx in verticesToCheck)
            {
                if (vIdx < 0 || vIdx >= _vertices.Count) continue;
                var vertex = _vertices[vIdx];
                int edgeRefCount = 0;
                foreach (var eIdx in vertex.EdgeIndices)
                {
                    if (!edgesToRemove.Contains(eIdx))
                        edgeRefCount++;
                }
                if (edgeRefCount == 0)
                    verticesToRemove.Add(vIdx);
            }

            // 倒序移除元素（避免索引偏移问题）
            // 1. 移除修剪
            var sortedTrims = trimsToRemove.OrderByDescending(x => x).ToList();
            foreach (var trimIdx in sortedTrims)
            {
                // 从边的TrimIndices中移除该修剪索引
                var trim = _trims[trimIdx];
                if (trim.EdgeIndex >= 0 && trim.EdgeIndex < _edges.Count)
                {
                    _edges[trim.EdgeIndex].TrimIndices.Remove(trimIdx);
                    _edges[trim.EdgeIndex].FaceIndices.Remove(faceIndex);
                }
                // 从2D曲线列表移除
                if (trim.Curve2dIndex >= 0 && trim.Curve2dIndex < _curves2d.Count)
                    _curves2d.RemoveAt(trim.Curve2dIndex);
                _trims.RemoveAt(trimIdx);
            }

            // 2. 移除环
            var sortedLoops = loopsToRemove.OrderByDescending(x => x).ToList();
            foreach (var loopIdx in sortedLoops)
            {
                if (loopIdx < 0 || loopIdx >= _loops.Count) continue;
                _loops.RemoveAt(loopIdx);
            }

            // 3. 移除边
            var sortedEdges = edgesToRemove.OrderByDescending(x => x).ToList();
            foreach (var edgeIdx in sortedEdges)
            {
                if (edgeIdx < 0 || edgeIdx >= _edges.Count) continue;
                var edge = _edges[edgeIdx];
                // 从顶点的EdgeIndices中移除该边索引
                if (edge.StartVertex >= 0 && edge.StartVertex < _vertices.Count)
                    _vertices[edge.StartVertex].EdgeIndices.Remove(edgeIdx);
                if (edge.EndVertex >= 0 && edge.EndVertex < _vertices.Count)
                    _vertices[edge.EndVertex].EdgeIndices.Remove(edgeIdx);
                // 从3D曲线列表移除
                if (edge.Curve3dIndex >= 0 && edge.Curve3dIndex < _curves3d.Count)
                    _curves3d.RemoveAt(edge.Curve3dIndex);
                _edges.RemoveAt(edgeIdx);
            }

            // 4. 移除孤立顶点
            var sortedVertices = verticesToRemove.OrderByDescending(x => x).ToList();
            foreach (var vIdx in sortedVertices)
            {
                if (vIdx < 0 || vIdx >= _vertices.Count) continue;
                _vertices.RemoveAt(vIdx);
            }

            // 5. 移除曲面和面
            if (faceIndex < _surfaces.Count)
                _surfaces.RemoveAt(faceIndex);
            _faces.RemoveAt(faceIndex);

            // 更新索引
            UpdateIndicesAfterRemoval(faceIndex, trimsToRemove, loopsToRemove, edgesToRemove, verticesToRemove);
        }

        /// <summary>
        /// 移除元素后更新所有拓扑元素的索引
        /// </summary>
        private void UpdateIndicesAfterRemoval(
            int removedFaceIndex,
            HashSet<int> removedTrims,
            HashSet<int> removedLoops,
            HashSet<int> removedEdges,
            HashSet<int> removedVertices)
        {
            // 更新面索引
            for (int i = removedFaceIndex; i < _faces.Count; i++)
                _faces[i].FaceIndex = i;

            // 更新环的面索引和环索引
            for (int i = 0; i < _loops.Count; i++)
            {
                _loops[i].LoopIndex = i;
                if (_loops[i].FaceIndex > removedFaceIndex)
                    _loops[i].FaceIndex--;
                else if (_loops[i].FaceIndex == removedFaceIndex)
                    _loops[i].FaceIndex = -1;
            }

            // 更新面的环索引
            foreach (var f in _faces)
            {
                var newLoopIndices = new List<int>();
                foreach (var li in f.LoopIndices)
                {
                    if (!removedLoops.Contains(li))
                    {
                        int offset = removedLoops.Count(x => x < li);
                        newLoopIndices.Add(li - offset);
                    }
                }
                f.LoopIndices.Clear();
                foreach (var li in newLoopIndices)
                    f.AddLoop(li);
            }

            // 更新修剪索引
            for (int i = 0; i < _trims.Count; i++)
                _trims[i].TrimIndex = i;

            // 更新环的修剪索引
            foreach (var loop in _loops)
            {
                var newTrimIndices = new List<int>();
                foreach (var ti in loop.TrimIndices)
                {
                    if (!removedTrims.Contains(ti))
                    {
                        int offset = removedTrims.Count(x => x < ti);
                        newTrimIndices.Add(ti - offset);
                    }
                }
                loop.TrimIndices.Clear();
                foreach (var ti in newTrimIndices)
                    loop.AddTrimIndex(ti);
            }

            // 更新边索引
            for (int i = 0; i < _edges.Count; i++)
                _edges[i].EdgeIndex = i;

            // 更新修剪的边索引
            foreach (var trim in _trims)
            {
                if (trim.EdgeIndex >= 0 && removedEdges.Contains(trim.EdgeIndex))
                {
                    int offset = removedEdges.Count(x => x < trim.EdgeIndex);
                    trim.EdgeIndex = trim.EdgeIndex - offset;
                }
            }

            // 更新边的修剪索引和面索引
            foreach (var edge in _edges)
            {
                var newTrimIndices = new List<int>();
                foreach (var ti in edge.TrimIndices)
                {
                    if (!removedTrims.Contains(ti))
                    {
                        int offset = removedTrims.Count(x => x < ti);
                        newTrimIndices.Add(ti - offset);
                    }
                }
                edge.TrimIndices.Clear();
                edge.TrimIndices.AddRange(newTrimIndices);

                var newFaceIndices = new List<int>();
                foreach (var fi in edge.FaceIndices)
                {
                    if (fi != removedFaceIndex)
                    {
                        int offset = fi > removedFaceIndex ? 1 : 0;
                        newFaceIndices.Add(fi - offset);
                    }
                }
                edge.FaceIndices.Clear();
                edge.FaceIndices.AddRange(newFaceIndices);
            }

            // 更新顶点索引
            for (int i = 0; i < _vertices.Count; i++)
                _vertices[i].VertexIndex = i;

            // 更新边的顶点索引
            foreach (var edge in _edges)
            {
                if (removedVertices.Contains(edge.StartVertex))
                {
                    int offset = removedVertices.Count(x => x < edge.StartVertex);
                    edge.StartVertex = edge.StartVertex - offset;
                }
                if (removedVertices.Contains(edge.EndVertex))
                {
                    int offset = removedVertices.Count(x => x < edge.EndVertex);
                    edge.EndVertex = edge.EndVertex - offset;
                }
            }

            // 更新顶点的边索引
            foreach (var vertex in _vertices)
            {
                var newEdgeIndices = new List<int>();
                foreach (var ei in vertex.EdgeIndices)
                {
                    if (!removedEdges.Contains(ei))
                    {
                        int offset = removedEdges.Count(x => x < ei);
                        newEdgeIndices.Add(ei - offset);
                    }
                }
                vertex.EdgeIndices.Clear();
                vertex.EdgeIndices.AddRange(newEdgeIndices);
            }
        }

        /// <summary>
        /// 应用变换矩阵
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        /// <returns>是否成功</returns>
        public override bool Transform(Transform xform)
        {
            foreach (var v in _vertices) v.Location.Transform(xform);
            foreach (var s in _surfaces) s?.Transform(xform);
            foreach (var c in _curves3d) c?.Transform(xform);
            return true;
        }

        /// <summary>
        /// 获取轴对齐包围盒
        /// </summary>
        /// <param name="accurate">是否精确计算</param>
        /// <returns>轴对齐包围盒</returns>
        public override BoundingBox GetBoundingBox(bool accurate)
        {
            if (_surfaces.Count == 0) return BoundingBox.Unset;
            var bbox = _surfaces[0]?.GetBoundingBox(accurate) ?? BoundingBox.Unset;
            for (int i = 1; i < _surfaces.Count; i++)
            {
                var sbb = _surfaces[i]?.GetBoundingBox(accurate);
                if (sbb != null && sbb.Value.IsValid) bbox = bbox.Union(sbb.Value);
            }
            return bbox;
        }

        /// <summary>
        /// 完整深拷贝Brep，包括所有拓扑元素和几何数据
        /// 拷贝顺序：曲面→3D曲线→2D曲线→顶点→边→环→修剪→面
        /// </summary>
        /// <returns>复制的几何对象</returns>
        public override GeometryBase Duplicate()
        {
            var copy = new Brep();

            for (int i = 0; i < _surfaces.Count; i++)
                copy._surfaces.Add((_surfaces[i]?.Duplicate() as Surface)!);
            for (int i = 0; i < _curves3d.Count; i++)
                copy._curves3d.Add((_curves3d[i]?.Duplicate() as Curve)!);
            for (int i = 0; i < _curves2d.Count; i++)
                copy._curves2d.Add((_curves2d[i]?.Duplicate() as Curve)!);

            for (int i = 0; i < _vertices.Count; i++)
            {
                var v = _vertices[i];
                var newV = new BrepVertex(v.Location)
                {
                    VertexIndex = v.VertexIndex,
                    Tolerance = v.Tolerance,
                    Status = v.Status,
                    EdgeIndices = new List<int>(v.EdgeIndices)
                };
                copy._vertices.Add(newV);
            }

            for (int i = 0; i < _edges.Count; i++)
            {
                var e = _edges[i];
                var newEdge = new BrepEdge(
                    e.Curve?.Duplicate() as Curve,
                    e.StartVertex,
                    e.EndVertex,
                    new Interval(e.Domain.T0, e.Domain.T1))
                {
                    EdgeIndex = e.EdgeIndex,
                    Curve3dIndex = e.Curve3dIndex,
                    Tolerance = e.Tolerance,
                    TrimIndices = new List<int>(e.TrimIndices),
                    FaceIndices = new List<int>(e.FaceIndices),
                    SameParameter = e.SameParameter,
                    SameRange = e.SameRange,
                    SameDomain = e.SameDomain,
                    SameDomainEdgeIndex = e.SameDomainEdgeIndex
                };
                copy._edges.Add(newEdge);
            }

            for (int i = 0; i < _loops.Count; i++)
            {
                var l = _loops[i];
                var newLoop = new BrepLoop(l.FaceIndex)
                {
                    LoopIndex = l.LoopIndex,
                    LoopType = l.LoopType
                };
                foreach (var trimIdx in l.TrimIndices)
                    newLoop.AddTrimIndex(trimIdx);
                copy._loops.Add(newLoop);
            }

            for (int i = 0; i < _trims.Count; i++)
            {
                var t = _trims[i];
                var newTrim = new BrepTrim(
                    t.EdgeIndex,
                    t.LoopIndex,
                    t.TrimCurve2d?.Duplicate() as Curve,
                    t.IsReversed)
                {
                    TrimIndex = t.TrimIndex,
                    FaceIndex = t.FaceIndex,
                    Curve2dIndex = t.Curve2dIndex,
                    IsoStatus = t.IsoStatus,
                    TrimType = t.TrimType,
                    Tolerance = t.Tolerance
                };
                copy._trims.Add(newTrim);
            }

            for (int i = 0; i < _faces.Count; i++)
            {
                var f = _faces[i];
                var newFace = new BrepFace(f.Surface?.Duplicate() as Surface)
                {
                    FaceIndex = f.FaceIndex,
                    SurfaceIndex = f.SurfaceIndex,
                    IsReversed = f.IsReversed,
                    Orientation = f.Orientation,
                    OuterLoopIndex = f.OuterLoopIndex,
                    MaterialIndex = f.MaterialIndex,
                    SameDomainFaceIndex = f.SameDomainFaceIndex
                };
                foreach (var loopIdx in f.LoopIndices)
                    newFace.AddLoop(loopIdx);
                copy._faces.Add(newFace);
            }

            for (int i = 0; i < _shells.Count; i++)
            {
                copy._shells.Add(_shells[i].DuplicateShell());
            }

            return copy;
        }

        /// <summary>
        /// 将Brep的所有面转换为NurbsSurface
        /// </summary>
        /// <returns>NurbsSurface数组</returns>
        public NurbsSurface[] ToNurbsSurface()
        {
            var result = new List<NurbsSurface>();
            foreach (var face in _faces)
            {
                var nurbs = face.ToNurbsSurface();
                if (nurbs != null) result.Add(nurbs);
            }
            return [.. result];
        }

        /// <summary>
        /// 翻转Brep的所有面方向
        /// </summary>
        public void Flip()
        {
            foreach (var face in _faces)
                face.IsReversed = !face.IsReversed;
        }

        /// <summary>
        /// 标准化Brep拓扑结构
        /// 重新编号所有拓扑元素索引，移除无效引用
        /// </summary>
        public void Standardize()
        {
            for (int i = 0; i < _vertices.Count; i++)
                _vertices[i].VertexIndex = i;
            for (int i = 0; i < _edges.Count; i++)
                _edges[i].EdgeIndex = i;
            for (int i = 0; i < _faces.Count; i++)
                _faces[i].FaceIndex = i;
            for (int i = 0; i < _loops.Count; i++)
                _loops[i].LoopIndex = i;
            for (int i = 0; i < _trims.Count; i++)
                _trims[i].TrimIndex = i;
            for (int i = 0; i < _shells.Count; i++)
                _shells[i].ShellIndex = i;
        }

        /// <summary>
        /// 压缩Brep，移除无效的拓扑元素
        /// </summary>
        public void Compact()
        {
            RemoveInvalidItems(_vertices);
            RemoveInvalidItems(_edges);
            RemoveInvalidItems(_trims);
            RemoveInvalidItems(_loops);
            RemoveInvalidItems(_faces);
            Standardize();
        }

        /// <summary>
        /// 从集合中移除无效元素（倒序遍历避免索引偏移）
        /// </summary>
        private static void RemoveInvalidItems<T>(IList<T> list) where T : IValidable
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] == null || !list[i].IsValid)
                    list.RemoveAt(i);
            }
        }

        /// <summary>
        /// 验证Brep拓扑有效性
        /// </summary>
        /// <returns>错误信息列表，空列表表示有效</returns>
        public List<string> ValidateTopology()
        {
            var errors = new List<string>();

            for (int i = 0; i < _edges.Count; i++)
            {
                var edge = _edges[i];
                if (edge.StartVertex < 0 || edge.StartVertex >= _vertices.Count)
                    errors.Add("边" + i + "：起始顶点索引" + edge.StartVertex + "越界");
                if (edge.EndVertex < 0 || edge.EndVertex >= _vertices.Count)
                    errors.Add("边" + i + "：终止顶点索引" + edge.EndVertex + "越界");
                if (edge.StartVertex == edge.EndVertex)
                    errors.Add("边" + i + "：零长度边（起止顶点相同）");
                if (edge.Curve == null)
                    errors.Add("边" + i + "：缺少3D曲线");
            }

            for (int i = 0; i < _faces.Count; i++)
            {
                var face = _faces[i];
                if (face.Surface == null)
                    errors.Add("面" + i + "：缺少曲面");
                if (face.LoopIndices == null || face.LoopIndices.Count == 0)
                    errors.Add("面" + i + "：缺少环");
            }

            for (int i = 0; i < _loops.Count; i++)
            {
                var loop = _loops[i];
                if (loop.FaceIndex < 0 || loop.FaceIndex >= _faces.Count)
                    errors.Add("环" + i + "：面索引" + loop.FaceIndex + "越界");
                if (loop.TrimIndices.Count < 3)
                    errors.Add("环" + i + "：修剪曲线数量不足（至少需要3条）");
            }

            for (int i = 0; i < _trims.Count; i++)
            {
                var trim = _trims[i];
                if (trim.EdgeIndex < -1 || trim.EdgeIndex >= _edges.Count)
                    errors.Add("修剪" + i + "：边索引" + trim.EdgeIndex + "越界");
                if (trim.LoopIndex < 0 || trim.LoopIndex >= _loops.Count)
                    errors.Add("修剪" + i + "：环索引" + trim.LoopIndex + "越界");
                if (trim.TrimCurve2d == null)
                    errors.Add("修剪" + i + "：缺少2D曲线");
            }

            for (int i = 0; i < _faces.Count; i++)
            {
                var face = _faces[i];
                if (face.LoopIndices == null) continue;
                foreach (var li in face.LoopIndices)
                {
                    if (li < 0 || li >= _loops.Count)
                        errors.Add("面" + i + "：环索引" + li + "越界");
                    else if (_loops[li].FaceIndex != i)
                        errors.Add("面" + i + "：环" + li + "的面索引不匹配（期望" + i + "，实际" + _loops[li].FaceIndex + "）");
                }
            }

            return errors;
        }

        /// <summary>
        /// 验证Brep是否有效
        /// </summary>
        public new bool IsValid => ValidateTopology().Count == 0;

        #region 静态工厂方法

        /// <summary>
        /// 从曲面创建Brep
        /// </summary>
        /// <param name="surface">曲面</param>
        /// <returns>Brep</returns>
        public static Brep CreateFromSurface(Surface surface)
        {
            var brep = new Brep();
            brep.AddFace(surface);
            return brep;
        }

        /// <summary>
        /// 从修剪曲面创建Brep
        /// </summary>
        /// <param name="surface">曲面</param>
        /// <param name="trimCurves">修剪曲线集合</param>
        /// <returns>Brep</returns>
        public static Brep CreateFromTrimmedSurface(Surface surface, IEnumerable<Curve> trimCurves)
        {
            var brep = new Brep();
            var face = brep.AddFace(surface);
            var loop = brep.AddLoop(face.FaceIndex);
            loop.LoopType = BrepLoopType.Outer;
            foreach (var trimCurve in trimCurves)
            {
                brep.AddTrim(-1, loop.LoopIndex, trimCurve, false);
            }
            return brep;
        }

        /// <summary>
        /// 从包围盒创建Brep
        /// <para>★ [2026-06-27修复] 工厂Box以原点为中心，Box.Plane定义底面位置</para>
        /// <para>源平面：原点为中心，X/Y/Z轴与世界坐标一致</para>
        /// <para>目标平面：box.Plane（底面平面），将Box中心对齐到box.Plane.Origin + Z*depth/2</para>
        /// </summary>
        public static Brep CreateFromBox(IPrecisionContext precision, Box box)
        {
            if (!box.IsValid)
                throw new ArgumentException("无效的包围盒", nameof(box));
            double width = box.X.Length;
            double height = box.Y.Length;
            double depth = box.Z.Length;
            var brep = BrepFactory.CreateBox(precision, width, height, depth);
            // 工厂Box以原点为中心，PlaneToPlane映射到box.Plane
            // box.Plane.Origin是Box底面的一个角点，但工厂以原点为中心
            // 所以需要将中心从世界原点映射到box的中心位置
            // box中心 = box.Plane.Origin + box.X.Mid * box.Plane.XAxis + box.Y.Mid * box.Plane.YAxis + box.Z.Mid * box.Plane.ZAxis
            var boxCenter = box.Plane.PointAt(box.X.Mid, box.Y.Mid, box.Z.Mid);
            var transform = Feii.Core.Geometry.Transform.PlaneToPlane(Plane.WorldXY, new Plane(boxCenter, box.Plane.XAxis, box.Plane.YAxis));
            brep.Transform(transform);
            return brep;
        }

        /// <summary>
        /// 从球体创建Brep
        /// <para>★ [2026-06-27修复] 工厂球体中心在原点，用Translation映射到sphere.Center</para>
        /// </summary>
        public static Brep CreateFromSphere(IPrecisionContext precision, Sphere sphere)
        {
            if (!sphere.IsValid)
                throw new ArgumentException("无效的球体", nameof(sphere));
            var brep = BrepFactory.CreateSphere(precision, sphere.Radius);
            // 工厂球体中心在原点，映射到sphere.Center
            var transform = Feii.Core.Geometry.Transform.Translation(sphere.Center - Point3d.Origin);
            brep.Transform(transform);
            return brep;
        }

        /// <summary>
        /// 从椭球体创建Brep
        /// 对标Rhino：椭球体 = 球体 + 非均匀缩放
        /// </summary>
        /// <param name="precision">精度上下文</param>
        /// <param name="ellipsoid">椭球体</param>
        /// <returns>Brep</returns>
        public static Brep CreateFromEllipsoid(IPrecisionContext precision, Ellipsoid ellipsoid)
        {
            if (!ellipsoid.IsValid)
                throw new ArgumentException("无效的椭球体", nameof(ellipsoid));
            // 先创建单位球体Brep，再通过非均匀缩放+平移变换得到椭球
            var brep = BrepFactory.CreateSphere(precision, 1.0);
            var scale = Feii.Core.Geometry.Transform.Diagonal(ellipsoid.RadiusA, ellipsoid.RadiusB, ellipsoid.RadiusC);
            brep.Transform(scale);
            // 缩放后球心仍在原点，映射到ellipsoid.Center
            var translation = Feii.Core.Geometry.Transform.Translation(ellipsoid.Center - Point3d.Origin);
            brep.Transform(translation);
            return brep;
        }

        /// <summary>
        /// 从楔体参数创建Brep
        /// 对标Rhino Wedge命令
        /// </summary>
        /// <param name="precision">精度上下文</param>
        /// <param name="basePlane">底面平面</param>
        /// <param name="width">宽度（平面X方向）</param>
        /// <param name="depth">深度（平面Y方向）</param>
        /// <param name="height">高度（平面Z方向）</param>
        /// <returns>Brep</returns>
        public static Brep CreateFromWedge(IPrecisionContext precision, Plane basePlane, double width, double depth, double height)
        {
            if (width <= 0 || depth <= 0 || height <= 0)
                throw new ArgumentException("楔体尺寸必须为正数");
            var brep = BrepFactory.CreateWedge(precision, width, depth, height);
            var transform = Feii.Core.Geometry.Transform.PlaneToPlane(Plane.WorldXY, basePlane);
            brep.Transform(transform);
            return brep;
        }

        /// <summary>
        /// 从圆柱体创建Brep
        /// <para>★ [2026-06-27修复] 工厂圆柱以原点为中心，PlaneToPlane映射到目标位置</para>
        /// <para>工厂默认：底面在Z=-height/2，顶面在Z=+height/2，底面圆心平面为WorldXY</para>
        /// <para>目标位置：底面圆心平面为cylinder.Circle.Plane</para>
        /// </summary>
        public static Brep CreateFromCylinder(IPrecisionContext precision, Cylinder cylinder, bool capBottom = true, bool capTop = true)
        {
            if (!cylinder.IsValid)
                throw new ArgumentException("无效的圆柱", nameof(cylinder));
            var brep = BrepFactory.CreateCylinder(precision, cylinder.Radius, cylinder.TotalHeight, capBottom, capTop);
            // 工厂圆柱以原点为中心(底面在Z=-h/2)，PlaneToPlane映射到cylinder.Circle.Plane
            // 但cylinder.Circle.Plane.Origin是底面圆心，所以需要从原点平移height/2到圆心高度
            var targetCenter = cylinder.Circle.Plane.Origin + cylinder.Circle.Plane.ZAxis * (cylinder.TotalHeight / 2.0);
            var targetPlane = new Plane(targetCenter, cylinder.Circle.Plane.XAxis, cylinder.Circle.Plane.YAxis);
            var transform = Feii.Core.Geometry.Transform.PlaneToPlane(Plane.WorldXY, targetPlane);
            brep.Transform(transform);
            return brep;
        }

        /// <summary>
        /// 从圆锥体创建Brep
        /// <para>★ [2026-06-27修复] 工厂圆锥以原点为中心，PlaneToPlane映射到目标位置</para>
        /// <para>工厂默认：底面在Z=-height/2，锥顶在Z=+height/2</para>
        /// </summary>
        public static Brep CreateFromCone(IPrecisionContext precision, Cone cone, bool capBase = true)
        {
            if (!cone.IsValid)
                throw new ArgumentException("无效的圆锥", nameof(cone));
            var brep = BrepFactory.CreateCone(precision, cone.Radius, cone.Height, capBase);
            // 工厂圆锥以原点为中心(底面在Z=-h/2，锥顶在Z=+h/2)
            // cone.Plane.Origin是底面圆心，需要从原点平移height/2到圆心高度
            var targetCenter = cone.Plane.Origin + cone.Plane.ZAxis * (cone.Height / 2.0);
            var targetPlane = new Plane(targetCenter, cone.Plane.XAxis, cone.Plane.YAxis);
            var transform = Feii.Core.Geometry.Transform.PlaneToPlane(Plane.WorldXY, targetPlane);
            brep.Transform(transform);
            return brep;
        }

        /// <summary>
        /// 从圆环体创建Brep
        /// <para>★ [2026-06-27修复] 工厂圆环中心在原点，PlaneToPlane映射到目标位置</para>
        /// </summary>
        public static Brep CreateFromTorus(IPrecisionContext precision, Torus torus)
        {
            if (!torus.IsValid)
                throw new ArgumentException("无效的圆环体", nameof(torus));
            var brep = BrepFactory.CreateTorus(precision, torus.MajorRadius, torus.MinorRadius);
            // 工厂圆环中心在原点(WorldXY)，映射到torus.Plane
            var transform = Feii.Core.Geometry.Transform.PlaneToPlane(Plane.WorldXY, torus.Plane);
            brep.Transform(transform);
            return brep;
        }

        /// <summary>
        /// 连接多个Brep为一个
        /// </summary>
        /// <param name="breps">Brep集合</param>
        /// <returns>连接后的Brep</returns>
        public static Result<Brep> Join(IEnumerable<Brep> breps)
        {
            var brepList = breps?.ToList();
            if (brepList == null || brepList.Count == 0)
                return Result<Brep>.Failure("GEOM_BREP_JOIN_EMPTY", "输入Brep集合为空");

            if (brepList.Count == 1)
                return Result<Brep>.Success(brepList[0]);

            var result = new Brep();
            foreach (var source in brepList)
            {
                if (source == null) continue;

                int vertexOffset = result._vertices.Count;
                int edgeOffset = result._edges.Count;
                int surfaceOffset = result._surfaces.Count;
                int curve3dOffset = result._curves3d.Count;
                int curve2dOffset = result._curves2d.Count;

                for (int i = 0; i < source._surfaces.Count; i++)
                    result._surfaces.Add((source._surfaces[i]?.Duplicate() as Surface)!);
                for (int i = 0; i < source._curves3d.Count; i++)
                    result._curves3d.Add((source._curves3d[i]?.Duplicate() as Curve)!);
                for (int i = 0; i < source._curves2d.Count; i++)
                    result._curves2d.Add((source._curves2d[i]?.Duplicate() as Curve)!);

                for (int i = 0; i < source._vertices.Count; i++)
                {
                    var v = source._vertices[i];
                    var newV = new BrepVertex(v.Location)
                    {
                        VertexIndex = result._vertices.Count,
                        Tolerance = v.Tolerance,
                        Status = v.Status,
                        EdgeIndices = v.EdgeIndices.Select(idx => idx + edgeOffset).ToList()
                    };
                    result._vertices.Add(newV);
                }

                for (int i = 0; i < source._edges.Count; i++)
                {
                    var e = source._edges[i];
                    var newEdge = new BrepEdge(
                        e.Curve?.Duplicate() as Curve,
                        e.StartVertex + vertexOffset,
                        e.EndVertex + vertexOffset,
                        new Interval(e.Domain.T0, e.Domain.T1))
                    {
                        EdgeIndex = result._edges.Count,
                        Curve3dIndex = e.Curve3dIndex >= 0 ? e.Curve3dIndex + curve3dOffset : -1,
                        Tolerance = e.Tolerance,
                        TrimIndices = e.TrimIndices.Select(idx => idx + result._trims.Count).ToList(),
                        FaceIndices = e.FaceIndices.Select(idx => idx + result._faces.Count).ToList()
                    };
                    result._edges.Add(newEdge);
                }

                int trimOffset = result._trims.Count;
                int loopOffset = result._loops.Count;

                for (int i = 0; i < source._loops.Count; i++)
                {
                    var l = source._loops[i];
                    var newLoop = new BrepLoop(l.FaceIndex + result._faces.Count)
                    {
                        LoopIndex = result._loops.Count,
                        LoopType = l.LoopType
                    };
                    foreach (var trimIdx in l.TrimIndices)
                        newLoop.AddTrimIndex(trimIdx + trimOffset);
                    result._loops.Add(newLoop);
                }

                for (int i = 0; i < source._trims.Count; i++)
                {
                    var t = source._trims[i];
                    var newTrim = new BrepTrim(
                        t.EdgeIndex >= 0 ? t.EdgeIndex + edgeOffset : -1,
                        t.LoopIndex + loopOffset,
                        t.TrimCurve2d?.Duplicate() as Curve,
                        t.IsReversed)
                    {
                        TrimIndex = result._trims.Count,
                        FaceIndex = t.FaceIndex + result._faces.Count,
                        Curve2dIndex = t.Curve2dIndex >= 0 ? t.Curve2dIndex + curve2dOffset : -1,
                        IsoStatus = t.IsoStatus,
                        TrimType = t.TrimType,
                        Tolerance = t.Tolerance
                    };
                    result._trims.Add(newTrim);
                }

                for (int i = 0; i < source._faces.Count; i++)
                {
                    var f = source._faces[i];
                    var newFace = new BrepFace(f.Surface?.Duplicate() as Surface)
                    {
                        FaceIndex = result._faces.Count,
                        SurfaceIndex = f.SurfaceIndex >= 0 ? f.SurfaceIndex + surfaceOffset : -1,
                        IsReversed = f.IsReversed,
                        Orientation = f.Orientation,
                        OuterLoopIndex = f.OuterLoopIndex >= 0 ? f.OuterLoopIndex + loopOffset : -1,
                        MaterialIndex = f.MaterialIndex
                    };
                    foreach (var loopIdx in f.LoopIndices)
                        newFace.AddLoop(loopIdx + loopOffset);
                    result._faces.Add(newFace);
                }
            }

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 创建两个Brep的布尔并集
        /// </summary>
        /// <param name="firstBrep">第一个Brep</param>
        /// <param name="secondBrep">第二个Brep</param>
        /// <returns>并集结果</returns>
        public static Brep? CreateBooleanUnion(Brep firstBrep, Brep secondBrep)
        {
            if (firstBrep == null || secondBrep == null)
                return firstBrep ?? secondBrep;

            var booleanOp = new BrepBoolean();
            var result = booleanOp.Union(firstBrep, secondBrep);
            return result.IsSuccess ? result.Value : null;
        }

        /// <summary>
        /// 创建两个Brep的布尔并集（指定容差）
        /// </summary>
        /// <param name="firstBrep">第一个Brep</param>
        /// <param name="secondBrep">第二个Brep</param>
        /// <param name="tolerance">布尔运算容差（从 IPrecisionContext.AbsoluteTolerance 获取）</param>
        /// <returns>并集结果</returns>
        public static Brep? CreateBooleanUnion(Brep firstBrep, Brep secondBrep, double tolerance)
        {
            if (firstBrep == null || secondBrep == null)
                return firstBrep ?? secondBrep;

            var booleanOp = new BrepBoolean { Tolerance = tolerance };
            var result = booleanOp.Union(firstBrep, secondBrep);
            return result.IsSuccess ? result.Value : null;
        }

        /// <summary>
        /// 创建两个Brep的布尔差集
        /// </summary>
        /// <param name="firstBrep">被减Brep</param>
        /// <param name="secondBrep">减去Brep</param>
        /// <returns>差集结果</returns>
        public static Brep? CreateBooleanDifference(Brep firstBrep, Brep secondBrep)
        {
            if (firstBrep == null) return null;
            if (secondBrep == null) return firstBrep.Duplicate() as Brep;

            var booleanOp = new BrepBoolean();
            var result = booleanOp.Difference(firstBrep, secondBrep);
            return result.IsSuccess ? result.Value : null;
        }

        /// <summary>
        /// 创建两个Brep的布尔差集（指定容差）
        /// </summary>
        /// <param name="firstBrep">被减Brep</param>
        /// <param name="secondBrep">减去Brep</param>
        /// <param name="tolerance">布尔运算容差（从 IPrecisionContext.AbsoluteTolerance 获取）</param>
        /// <returns>差集结果</returns>
        public static Brep? CreateBooleanDifference(Brep firstBrep, Brep secondBrep, double tolerance)
        {
            if (firstBrep == null) return null;
            if (secondBrep == null) return firstBrep.Duplicate() as Brep;

            var booleanOp = new BrepBoolean { Tolerance = tolerance };
            var result = booleanOp.Difference(firstBrep, secondBrep);
            return result.IsSuccess ? result.Value : null;
        }

        /// <summary>
        /// 创建两个Brep的布尔交集
        /// </summary>
        /// <param name="firstBrep">第一个Brep</param>
        /// <param name="secondBrep">第二个Brep</param>
        /// <returns>交集结果</returns>
        public static Brep? CreateBooleanIntersection(Brep firstBrep, Brep secondBrep)
        {
            if (firstBrep == null || secondBrep == null) return null;

            var booleanOp = new BrepBoolean();
            var result = booleanOp.Intersection(firstBrep, secondBrep);
            return result.IsSuccess ? result.Value : null;
        }

        /// <summary>
        /// 创建两个Brep的布尔交集（指定容差）
        /// </summary>
        /// <param name="firstBrep">第一个Brep</param>
        /// <param name="secondBrep">第二个Brep</param>
        /// <param name="tolerance">布尔运算容差（从 IPrecisionContext.AbsoluteTolerance 获取）</param>
        /// <returns>交集结果</returns>
        public static Brep? CreateBooleanIntersection(Brep firstBrep, Brep secondBrep, double tolerance)
        {
            if (firstBrep == null || secondBrep == null) return null;

            var booleanOp = new BrepBoolean { Tolerance = tolerance };
            var result = booleanOp.Intersection(firstBrep, secondBrep);
            return result.IsSuccess ? result.Value : null;
        }

        /// <summary>
        /// 计算Brep与平面的截面曲线
        /// 对标 OCCT BRepAlgoAPI_Section 和 RhinoCommon Brep.CreateContourCurves
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="plane">截面平面</param>
        /// <returns>截面曲线列表</returns>
        public static List<Curves.Curve> CreateSectionCurves(Brep brep, Plane plane)
            => CreateSectionCurves(brep, plane, Precision.Confusion);

        /// <summary>
        /// 计算Brep与平面的截面曲线（指定容差）
        /// 对标 OCCT BRepAlgoAPI_Section 和 RhinoCommon Brep.CreateContourCurves
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="plane">截面平面</param>
        /// <param name="tolerance">截面容差（默认 Precision.Confusion = 1e-7，调用方应从 IPrecisionContext.AbsoluteTolerance 传入）</param>
        /// <returns>截面曲线列表</returns>
        public static List<Curves.Curve> CreateSectionCurves(Brep brep, Plane plane, double tolerance)
        {
            var sectionOp = new BrepSection { Tolerance = tolerance };
            return sectionOp.ComputeSection(brep, plane);
        }

        #endregion
    }
}
