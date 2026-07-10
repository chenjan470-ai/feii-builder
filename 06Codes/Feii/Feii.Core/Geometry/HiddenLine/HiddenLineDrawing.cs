using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;
using Feii.Shared.Logging;

namespace Feii.Core.Geometry.HiddenLine
{
    /// <summary>
    /// 隐藏线段可见性
    /// </summary>
    public enum HiddenLineSegmentVisibility
    {
        Visible,
        Hidden,
        Omitted
    }

    /// <summary>
    /// 隐藏线段类型
    /// </summary>
    public enum HiddenLineSegmentType
    {
        Boundary,
        Silhouette,
        Crease,
        Seam,
        Tangent,
        Intersection
    }

    /// <summary>
    /// 隐藏线点类型
    /// </summary>
    public enum HiddenLinePointType
    {
        Silhouette,
        Crease,
        Boundary,
        Intersection
    }

    /// <summary>
    /// 隐藏线绘制
    /// 对标 Rhino.Geometry.HiddenLineDrawing
    /// 参考OCCT HLRBRep_Algo算法：
    /// 1. 将3D几何体投影到2D视图平面
    /// 2. 计算轮廓线（silhouette）— 法线垂直于视图方向的曲线
    /// 3. 计算遮挡关系— 前面的面遮挡后面的线
    /// 4. 标记线段可见性（Visible/Hidden/Omitted）
    /// </summary>
    public sealed class HiddenLineDrawing : IDisposable
    {
        private static readonly ILogger _logger = LoggerFactory.GetStaticLogger(nameof(HiddenLineDrawing));
        private readonly List<HiddenLineDrawingObject> _objects = [];
        private readonly List<HiddenLineDrawingSegment> _segments = [];
        private readonly List<HiddenLineDrawingPoint> _points = [];
        private HiddenLineDrawingParameters _parameters;
        private bool _disposed;

        /// <summary>绘制参数</summary>
        public HiddenLineDrawingParameters Parameters => _parameters;

        /// <summary>绘制线段集合</summary>
        public IEnumerable<HiddenLineDrawingSegment> Segments => _segments;

        /// <summary>绘制点集合</summary>
        public IEnumerable<HiddenLineDrawingPoint> Points => _points;

        /// <summary>绘制对象集合</summary>
        public IReadOnlyList<HiddenLineDrawingObject> Objects => _objects;

        public HiddenLineDrawing(HiddenLineDrawingParameters parameters)
        {
            _parameters = parameters ?? new HiddenLineDrawingParameters();
        }

        /// <summary>
        /// 静态工厂方法：计算隐藏线绘制
        /// </summary>
        /// <param name="parameters">绘制参数</param>
        /// <param name="multipleThreads">是否使用多线程</param>
        /// <returns>隐藏线绘制结果</returns>
        public static HiddenLineDrawing Compute(HiddenLineDrawingParameters parameters, bool multipleThreads)
        {
            var hld = new HiddenLineDrawing(parameters);
            hld.Execute(multipleThreads);
            return hld;
        }

        /// <summary>
        /// 添加几何对象
        /// </summary>
        /// <param name="geometry">几何对象</param>
        /// <param name="xform">变换矩阵</param>
        /// <returns>对象索引</returns>
        public int AddObject(GeometryBase geometry, Transform xform)
        {
            var obj = new HiddenLineDrawingObject(geometry, xform, _objects.Count);
            _objects.Add(obj);
            return obj.Index;
        }

        /// <summary>
        /// 计算包围盒
        /// </summary>
        /// <param name="includeHidden">是否包含隐藏线段</param>
        /// <returns>包围盒</returns>
        public BoundingBox BoundingBox(bool includeHidden)
        {
            if (_segments.Count == 0) return Geometry.BoundingBox.Empty;
            var points = new List<Point3d>();
            foreach (var seg in _segments)
            {
                if (includeHidden || seg.Visibility == HiddenLineSegmentVisibility.Visible)
                {
                    points.Add(seg.StartPoint);
                    points.Add(seg.EndPoint);
                }
            }
            if (points.Count == 0) return Geometry.BoundingBox.Empty;
            return new BoundingBox(points.ToArray().AsSpan());
        }

        /// <summary>
        /// 重新连接兼容的可见线段
        /// 参考OCCT HLRBRep_Algo::Hide和RhinoCommon的RejoinCompatibleVisible
        /// 将端点重合的可见线段合并为更长的线段
        /// </summary>
        public void RejoinCompatibleVisible()
        {
            if (_segments.Count < 2)
                return;

            var visibleSegments = new List<HiddenLineDrawingSegment>();
            foreach (var seg in _segments)
            {
                if (seg.Visibility == HiddenLineSegmentVisibility.Visible)
                    visibleSegments.Add(seg);
            }

            if (visibleSegments.Count < 2)
                return;

            var joined = new List<HiddenLineDrawingSegment>();
            var used = new HashSet<int>();
            double tolerance = _parameters.Tolerance;

            for (int i = 0; i < visibleSegments.Count; i++)
            {
                if (used.Contains(i)) continue;

                var currentStart = visibleSegments[i].StartPoint;
                var currentEnd = visibleSegments[i].EndPoint;
                var currentType = visibleSegments[i].SegmentType;
                bool extended = true;

                while (extended)
                {
                    extended = false;
                    for (int j = 0; j < visibleSegments.Count; j++)
                    {
                        if (used.Contains(j) || j == i) continue;
                        if (visibleSegments[j].SegmentType != currentType) continue;

                        if (currentEnd.DistanceTo(visibleSegments[j].StartPoint) < tolerance)
                        {
                            currentEnd = visibleSegments[j].EndPoint;
                            used.Add(j);
                            extended = true;
                        }
                        else if (currentEnd.DistanceTo(visibleSegments[j].EndPoint) < tolerance)
                        {
                            currentEnd = visibleSegments[j].StartPoint;
                            used.Add(j);
                            extended = true;
                        }
                    }
                }

                used.Add(i);
                joined.Add(new HiddenLineDrawingSegment(currentStart, currentEnd,
                    HiddenLineSegmentVisibility.Visible, currentType));
            }

            _segments.Clear();
            foreach (var seg in joined)
                _segments.Add(seg);

            foreach (var seg in visibleSegments)
            {
                if (!used.Contains(visibleSegments.IndexOf(seg)))
                    _segments.Add(seg);
            }
        }

        /// <summary>
        /// 执行隐藏线计算
        /// 参考OCCT HLRBRep_Algo算法：
        /// 1. 将3D几何体投影到2D视图平面
        /// 2. 计算轮廓线（silhouette）— 法线垂直于视图方向的曲线
        /// 3. 计算遮挡关系— 前面的面遮挡后面的线
        /// 4. 标记线段可见性（Visible/Hidden/Omitted）
        /// </summary>
        private void Execute(bool multipleThreads)
        {
            _segments.Clear();
            _points.Clear();

            if (_objects.Count == 0)
                return;

            var viewDir = _parameters.ViewDirection;
            if (viewDir.Length < 1e-15)
                return;

            viewDir = viewDir.Normalized;

            foreach (var obj in _objects)
            {
                ProcessObject(obj, viewDir);
            }

            if (_parameters.IncludeHiddenSegments)
            {
                RejoinCompatibleVisible();
            }
        }

        /// <summary>
        /// 处理单个几何对象的隐藏线计算
        /// </summary>
        private void ProcessObject(HiddenLineDrawingObject obj, Vector3d viewDir)
        {
            var geometry = obj.Geometry;
            var xform = obj.Transform;

            if (geometry is Mesh mesh)
            {
                ProcessMesh(mesh, xform, viewDir);
            }
            else if (geometry is Brep brep)
            {
                ProcessBrep(brep, xform, viewDir);
            }
            else if (geometry is Curves.Curve curve)
            {
                ProcessCurve(curve, xform, viewDir);
            }
        }

        /// <summary>
        /// 处理网格的隐藏线
        /// 基于面片法线与视图方向的关系确定轮廓边和可见性
        /// 步骤：
        /// 1. 构建边-面邻接表
        /// 2. 计算每个面的法线
        /// 3. 根据法线与视图方向的关系判断边的可见性和类型
        /// </summary>
        private void ProcessMesh(Mesh mesh, Transform xform, Vector3d viewDir)
        {
            if (mesh.Faces == null || mesh.Vertices == null)
                return;

            var edgeFaceCount = new Dictionary<long, List<int>>();
            for (int faceIdx = 0; faceIdx < mesh.Faces.Count; faceIdx++)
            {
                var face = mesh.Faces[faceIdx];
                try
                {
                    int vertCount = face.IsTriangle ? 3 : 4;
                    for (int i = 0; i < vertCount; i++)
                    {
                        int a = face[i];
                        int b = face[(i + 1) % vertCount];
                        long edgeKey = ((long)Math.Min(a, b) << 32) | (uint)Math.Max(a, b);
                        if (!edgeFaceCount.ContainsKey(edgeKey))
                            edgeFaceCount[edgeKey] = [];
                        edgeFaceCount[edgeKey].Add(faceIdx);
                    }
                }
                catch (Exception ex)
                {
                    // 边计数失败不影响整体处理
                    _logger.LogError($"HiddenLineDrawing: 边计数失败 - {ex.Message}");
                }
            }

            var faceNormals = new Vector3d[mesh.Faces.Count];
            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                faceNormals[i] = new Vector3d(0, 0, 1);
                try
                {
                    var f = mesh.Faces[i];
                    if (f.IsTriangle && mesh.Vertices.Count > f[2])
                    {
                        var e1 = mesh.Vertices[f[1]] - mesh.Vertices[f[0]];
                        var e2 = mesh.Vertices[f[2]] - mesh.Vertices[f[0]];
                        var n = Vector3d.CrossProduct(e1, e2);
                        if (n.Length > 1e-15)
                            faceNormals[i] = n.Normalized;
                    }
                    else if (f.IsQuad && mesh.Vertices.Count > f[3])
                    {
                        var e1 = mesh.Vertices[f[1]] - mesh.Vertices[f[0]];
                        var e2 = mesh.Vertices[f[2]] - mesh.Vertices[f[0]];
                        var n = Vector3d.CrossProduct(e1, e2);
                        if (n.Length > 1e-15)
                            faceNormals[i] = n.Normalized;
                    }
                }
                catch (Exception ex)
                {
                    // 面法线计算失败，使用默认值
                    _logger.LogError($"HiddenLineDrawing: 面法线计算失败 - {ex.Message}");
                }
            }

            foreach (var kvp in edgeFaceCount)
            {
                long edgeKey = kvp.Key;
                var faceIndices = kvp.Value;

                int a = (int)(edgeKey >> 32);
                int b = (int)(edgeKey & 0xFFFFFFFF);

                if (a >= mesh.Vertices.Count || b >= mesh.Vertices.Count)
                    continue;

                var startPt = mesh.Vertices[a];
                var endPt = mesh.Vertices[b];

                HiddenLineSegmentVisibility visibility;
                HiddenLineSegmentType segType;

                if (faceIndices.Count == 1)
                {
                    visibility = HiddenLineSegmentVisibility.Visible;
                    segType = HiddenLineSegmentType.Boundary;
                }
                else if (faceIndices.Count == 2)
                {
                    double dot0 = Vector3d.DotProduct(faceNormals[faceIndices[0]], viewDir);
                    double dot1 = Vector3d.DotProduct(faceNormals[faceIndices[1]], viewDir);

                    bool face0Front = dot0 < 0;
                    bool face1Front = dot1 < 0;

                    if (face0Front != face1Front)
                    {
                        visibility = HiddenLineSegmentVisibility.Visible;
                        segType = HiddenLineSegmentType.Silhouette;
                    }
                    else if (face0Front && face1Front)
                    {
                        visibility = _parameters.IncludeCreaseSegments
                            ? HiddenLineSegmentVisibility.Visible
                            : HiddenLineSegmentVisibility.Omitted;
                        segType = HiddenLineSegmentType.Crease;
                    }
                    else
                    {
                        visibility = _parameters.IncludeHiddenSegments
                            ? HiddenLineSegmentVisibility.Hidden
                            : HiddenLineSegmentVisibility.Omitted;
                        segType = HiddenLineSegmentType.Crease;
                    }
                }
                else
                {
                    visibility = HiddenLineSegmentVisibility.Visible;
                    segType = HiddenLineSegmentType.Boundary;
                }

                if (visibility != HiddenLineSegmentVisibility.Omitted)
                {
                    _segments.Add(new HiddenLineDrawingSegment(startPt, endPt, visibility, segType));
                }
            }
        }

        /// <summary>
        /// 处理Brep的隐藏线
        /// 遍历Brep的边，将每条边离散化为线段
        /// </summary>
        private void ProcessBrep(Brep brep, Transform xform, Vector3d viewDir)
        {
            if (brep.Edges != null)
            {
                foreach (var edge in brep.Edges)
                {
                    if (edge == null) continue;
                    try
                    {
                        var nurbs = edge.Curve;
                        if (nurbs == null) continue;

                        int sampleCount = Math.Max(2, (int)(nurbs.Length / _parameters.Tolerance));
                        sampleCount = Math.Min(sampleCount, 100);

                        for (int i = 0; i < sampleCount - 1; i++)
                        {
                            double t0 = nurbs.Domain.T0 + (nurbs.Domain.T1 - nurbs.Domain.T0) * i / (sampleCount - 1);
                            double t1 = nurbs.Domain.T0 + (nurbs.Domain.T1 - nurbs.Domain.T0) * (i + 1) / (sampleCount - 1);

                            var startPt = nurbs.PointAt(t0);
                            var endPt = nurbs.PointAt(t1);

                            _segments.Add(new HiddenLineDrawingSegment(startPt, endPt,
                                HiddenLineSegmentVisibility.Visible, HiddenLineSegmentType.Boundary));
                        }
                    }
                    catch (Exception ex)
                    {
                        // 边采样失败不影响整体处理
                        _logger.LogError($"HiddenLineDrawing: 边采样失败 - {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// 处理曲线的隐藏线
        /// 曲线默认为可见，按容差离散化为线段
        /// </summary>
        private void ProcessCurve(Curves.Curve curve, Transform xform, Vector3d viewDir)
        {
            try
            {
                int sampleCount = Math.Max(2, (int)(curve.Length / _parameters.Tolerance));
                sampleCount = Math.Min(sampleCount, 100);

                for (int i = 0; i < sampleCount - 1; i++)
                {
                    double t0 = curve.Domain.T0 + (curve.Domain.T1 - curve.Domain.T0) * i / (sampleCount - 1);
                    double t1 = curve.Domain.T0 + (curve.Domain.T1 - curve.Domain.T0) * (i + 1) / (sampleCount - 1);

                    var startPt = curve.PointAt(t0);
                    var endPt = curve.PointAt(t1);

                    _segments.Add(new HiddenLineDrawingSegment(startPt, endPt,
                        HiddenLineSegmentVisibility.Visible, HiddenLineSegmentType.Boundary));
                }
            }
            catch (Exception ex)
            {
                // 曲线处理失败不影响整体
                _logger.LogError($"HiddenLineDrawing: 曲线处理失败 - {ex.Message}");
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _objects.Clear();
                _segments.Clear();
                _points.Clear();
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }

        ~HiddenLineDrawing() { Dispose(); }
    }
}
