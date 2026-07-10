using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Spatial
{
    /// <summary>
    /// KD树节点
    /// </summary>
    internal struct KDTreeNode
    {
        public Point3d Point;
        public int PointIndex;
        public int LeftChild;
        public int RightChild;
        public int Depth;
        public readonly bool IsLeaf => LeftChild == -1 && RightChild == -1;
    }

    /// <summary>
    /// KD树空间索引
    /// 对标通用KD树实现，用于最近邻搜索和空间划分
    /// 支持K近邻查询、范围搜索、包围盒查询等操作
    /// </summary>
    public class KDTree : IDisposable
    {
        /// <summary>
        /// 动态重建阈值：当未构建的点数占总点数的此比例时触发自动重建
        /// </summary>
        private const double AutoRebuildRatio = 0.2;

        private readonly List<KDTreeNode> _nodes = new();
        private readonly List<Point3d> _points = new();
        private readonly List<int> _pointIds = new();
        private bool _disposed;
        private int _maxDepth;
        private int _builtPointCount;
        private bool _isStale;

        /// <summary>索引中的点数量</summary>
        public int Count => _points.Count;

        /// <summary>树的最大深度</summary>
        public int MaxDepth => _maxDepth;

        /// <summary>自上次构建以来新增的点数</summary>
        public int PendingBuildCount => _points.Count - _builtPointCount;

        /// <summary>树是否需要重建（有新插入未构建的点）</summary>
        public bool IsStale => _isStale;

        /// <summary>
        /// 插入点
        /// 插入后树标记为stale，查询时按需自动重建
        /// </summary>
        /// <param name="point">空间点</param>
        /// <param name="id">关联ID</param>
        /// <returns>操作结果</returns>
        public VoidResult Insert(Point3d point, int id)
        {
            if (!point.IsValid)
                return VoidResult.Failure("KDTree.InvalidPoint", "点无效", "KDTree");

            _points.Add(point);
            _pointIds.Add(id);
            _isStale = true;
            return VoidResult.Success();
        }

        /// <summary>
        /// 构建KD树
        /// </summary>
        public void Build()
        {
            if (_points.Count == 0) return;

            _nodes.Clear();
            _maxDepth = 0;

            List<int> indices = new();
            for (int i = 0; i < _points.Count; i++)
                indices.Add(i);

            BuildNode(indices, 0, 0);
            _builtPointCount = _points.Count;
            _isStale = false;
        }

        /// <summary>
        /// 检查并按需自动重建
        /// 当未构建点数超过总点数的20%时触发重建
        /// </summary>
        private void EnsureBuilt()
        {
            if (_nodes.Count == 0)
            {
                Build();
                return;
            }

            if (_isStale && _points.Count > 0)
            {
                int pending = _points.Count - _builtPointCount;
                if (pending > 0 && pending >= _builtPointCount * AutoRebuildRatio)
                    Build();
            }
        }

        /// <summary>
        /// 查找最近邻点
        /// </summary>
        /// <param name="point">查询点</param>
        /// <returns>最近点ID和距离</returns>
        public (int Id, double Distance) Nearest(Point3d point)
        {
            if (_points.Count == 0) return (-1, double.MaxValue);

            EnsureBuilt();
            if (_nodes.Count == 0) return LinearNearest(point);

            double minDist = double.MaxValue;
            int closest = -1;

            SearchClosest(0, point, ref minDist, ref closest);

            if (closest >= 0 && closest < _pointIds.Count)
                return (_pointIds[closest], Math.Sqrt(minDist));

            return (-1, double.MaxValue);
        }

        /// <summary>
        /// 查找K个最近邻点
        /// </summary>
        /// <param name="point">查询点</param>
        /// <param name="k">近邻数量</param>
        /// <returns>近邻ID列表（按距离排序）</returns>
        public List<int> KNearest(Point3d point, int k)
        {
            if (_points.Count == 0 || k <= 0) return new List<int>();

            EnsureBuilt();

            var results = new List<(double Dist, int Index)>();

            if (_nodes.Count == 0)
            {
                for (int i = 0; i < _points.Count; i++)
                    results.Add((point.DistanceToSquared(_points[i]), i));
            }
            else
            {
                SearchKNearest(0, point, k, results);
            }

            results.Sort((a, b) => a.Dist.CompareTo(b.Dist));
            return results.Take(k).Select(d => d.Index < _pointIds.Count ? _pointIds[d.Index] : d.Index).ToList();
        }

        /// <summary>
        /// 范围搜索（球形区域）
        /// </summary>
        /// <param name="center">搜索中心</param>
        /// <param name="radius">搜索半径</param>
        /// <returns>范围内的点ID列表</returns>
        public List<int> RangeSearch(Point3d center, double radius)
        {
            if (_points.Count == 0 || radius <= 0) return new List<int>();

            EnsureBuilt();

            double r2 = radius * radius;
            var results = new List<int>();

            if (_nodes.Count == 0)
            {
                for (int i = 0; i < _points.Count; i++)
                {
                    if (center.DistanceToSquared(_points[i]) <= r2)
                        results.Add(_pointIds[i]);
                }
            }
            else
            {
                SearchRadius(0, center, r2, results);
            }

            return results;
        }

        /// <summary>
        /// 包围盒查询：查找位于指定包围盒内的所有点
        /// 利用KD树的轴对齐分割平面进行高效剪枝
        /// </summary>
        /// <param name="bbox">查询包围盒</param>
        /// <returns>包围盒内的点ID列表</returns>
        public List<int> Search(BoundingBox bbox)
        {
            if (_points.Count == 0 || !bbox.IsValid) return new List<int>();

            EnsureBuilt();

            var results = new List<int>();

            if (_nodes.Count == 0)
            {
                for (int i = 0; i < _points.Count; i++)
                {
                    if (bbox.Contains(_points[i]))
                        results.Add(_pointIds[i]);
                }
            }
            else
            {
                SearchBoundingBox(0, bbox, results);
            }

            return results;
        }

        /// <summary>
        /// 清空KD树
        /// </summary>
        public void Clear()
        {
            _nodes.Clear();
            _points.Clear();
            _pointIds.Clear();
            _maxDepth = 0;
            _builtPointCount = 0;
            _isStale = false;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                Clear();
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }

        #region 私有方法

        private int BuildNode(List<int> indices, int depth, int axis)
        {
            _maxDepth = Math.Max(_maxDepth, depth);

            if (indices.Count == 0) return -1;

            int medianIndex = indices.Count / 2;

            indices.Sort((a, b) =>
            {
                int axisCmp = GetAxisCoord(_points[a], axis).CompareTo(GetAxisCoord(_points[b], axis));
                if (axisCmp != 0) return axisCmp;
                return _points[a].X.CompareTo(_points[b].X);
            });

            int median = indices[medianIndex];

            List<int> leftIndices = indices.GetRange(0, medianIndex);
            List<int> rightIndices = medianIndex + 1 < indices.Count
                ? indices.GetRange(medianIndex + 1, indices.Count - medianIndex - 1)
                : new List<int>();

            int nextAxis = (axis + 1) % 3;

            KDTreeNode node = new()
            {
                Point = _points[median],
                PointIndex = median,
                Depth = depth,
                LeftChild = BuildNode(leftIndices, depth + 1, nextAxis),
                RightChild = BuildNode(rightIndices, depth + 1, nextAxis)
            };

            _nodes.Add(node);
            return _nodes.Count - 1;
        }

        private static double GetAxisCoord(Point3d point, int axis)
        {
            return axis switch
            {
                0 => point.X,
                1 => point.Y,
                2 => point.Z,
                _ => point.X
            };
        }

        private void SearchClosest(int nodeIndex, Point3d target, ref double bestDist, ref int bestIndex)
        {
            if (nodeIndex >= _nodes.Count || nodeIndex < 0) return;

            KDTreeNode node = _nodes[nodeIndex];

            double dist = node.Point.DistanceToSquared(target);
            if (dist < bestDist)
            {
                bestDist = dist;
                bestIndex = node.PointIndex;
            }

            int axis = node.Depth % 3;
            double coord = GetAxisCoord(target, axis);
            double nodeCoord = GetAxisCoord(node.Point, axis);

            int firstChild = coord < nodeCoord ? node.LeftChild : node.RightChild;
            int secondChild = firstChild == node.LeftChild ? node.RightChild : node.LeftChild;

            SearchClosest(firstChild, target, ref bestDist, ref bestIndex);

            double delta = coord - nodeCoord;
            if (delta * delta < bestDist)
                SearchClosest(secondChild, target, ref bestDist, ref bestIndex);
        }

        private (int Id, double Distance) LinearNearest(Point3d point)
        {
            double minDist = double.MaxValue;
            int closest = 0;
            for (int i = 0; i < _points.Count; i++)
            {
                double d = point.DistanceToSquared(_points[i]);
                if (d < minDist)
                {
                    minDist = d;
                    closest = i;
                }
            }
            return (_pointIds[closest], Math.Sqrt(minDist));
        }

        private void SearchKNearest(int nodeIndex, Point3d target, int k, List<(double Dist, int Index)> results)
        {
            if (nodeIndex >= _nodes.Count || nodeIndex < 0) return;

            KDTreeNode node = _nodes[nodeIndex];

            double dist = node.Point.DistanceToSquared(target);
            results.Add((dist, node.PointIndex));

            int axis = node.Depth % 3;
            double coord = GetAxisCoord(target, axis);
            double nodeCoord = GetAxisCoord(node.Point, axis);

            int firstChild = coord < nodeCoord ? node.LeftChild : node.RightChild;
            int secondChild = firstChild == node.LeftChild ? node.RightChild : node.LeftChild;

            SearchKNearest(firstChild, target, k, results);

            double delta = coord - nodeCoord;
            if (delta * delta < (results.Count > k ? results[k].Dist : double.MaxValue))
                SearchKNearest(secondChild, target, k, results);
        }

        private void SearchRadius(int nodeIndex, Point3d target, double radiusSquared, List<int> results)
        {
            if (nodeIndex >= _nodes.Count || nodeIndex < 0) return;

            KDTreeNode node = _nodes[nodeIndex];

            if (node.Point.DistanceToSquared(target) <= radiusSquared)
                results.Add(_pointIds[node.PointIndex]);

            int axis = node.Depth % 3;
            double coord = GetAxisCoord(target, axis);
            double nodeCoord = GetAxisCoord(node.Point, axis);

            int firstChild = coord < nodeCoord ? node.LeftChild : node.RightChild;
            int secondChild = firstChild == node.LeftChild ? node.RightChild : node.LeftChild;

            SearchRadius(firstChild, target, radiusSquared, results);

            double delta = coord - nodeCoord;
            if (delta * delta <= radiusSquared)
                SearchRadius(secondChild, target, radiusSquared, results);
        }

        /// <summary>
        /// 包围盒范围搜索：利用分割轴进行剪枝
        /// 若查询包围盒在分割轴上的范围完全在节点的一侧，则只需搜索该侧子树
        /// </summary>
        private void SearchBoundingBox(int nodeIndex, BoundingBox bbox, List<int> results)
        {
            if (nodeIndex >= _nodes.Count || nodeIndex < 0) return;

            KDTreeNode node = _nodes[nodeIndex];

            // 检查当前节点点是否在包围盒内
            if (bbox.Contains(node.Point))
                results.Add(_pointIds[node.PointIndex]);

            int axis = node.Depth % 3;
            double nodeCoord = GetAxisCoord(node.Point, axis);
            double boxMin = GetAxisCoord(bbox.Min, axis);
            double boxMax = GetAxisCoord(bbox.Max, axis);

            // 包围盒左边界 < 节点坐标：需要搜索左子树
            if (boxMin < nodeCoord && node.LeftChild >= 0)
                SearchBoundingBox(node.LeftChild, bbox, results);

            // 包围盒右边界 >= 节点坐标：需要搜索右子树
            if (boxMax >= nodeCoord && node.RightChild >= 0)
                SearchBoundingBox(node.RightChild, bbox, results);
        }

        #endregion
    }
}
