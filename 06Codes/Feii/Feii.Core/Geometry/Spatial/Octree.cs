using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Spatial
{
    /// <summary>
    /// 八叉树节点
    /// </summary>
    internal class OctreeNode
    {
        public BoundingBox Bounds;
        public OctreeNode?[] Children = new OctreeNode?[8];
        public List<int> PointIndices = new();
        public bool IsLeaf => Children[0] == null;

        public void Dispose()
        {
            foreach (var child in Children)
                child?.Dispose();
        }
    }

    /// <summary>
    /// 八叉树空间索引
    /// 对标通用Octree实现，用于3D空间分区和区域查询
    /// 将空间递归划分为8个子区域，支持高效的空间查询
    /// </summary>
    public class Octree : IDisposable
    {
        /// <summary>
        /// 删除比例阈值：当已删除点数超过总点数的此比例时触发重建
        /// </summary>
        private const double RebuildDeletionRatio = 0.5;

        /// <summary>
        /// 默认射线查询容差（点到射线的最大距离）
        /// </summary>
        private const double DefaultRayTolerance = 1e-6;

        private OctreeNode? _root;
        private readonly List<Point3d> _points = new();
        private readonly List<int> _pointIds = new();
        private readonly HashSet<int> _deletedIndices = new();
        private bool _disposed;
        private readonly int _maxDepth;
        private readonly int _maxItemsPerNode;

        /// <summary>八叉树边界</summary>
        public BoundingBox Bounds { get; }

        /// <summary>最大深度</summary>
        public int MaxDepth => _maxDepth;

        /// <summary>索引中的点数量（含已标记删除但未重建的）</summary>
        public int Count => _points.Count - _deletedIndices.Count;

        /// <summary>已标记删除但未重建的点数</summary>
        public int DeletedCount => _deletedIndices.Count;

        public Octree(BoundingBox bounds, int maxDepth = 8, int maxItemsPerNode = 4)
        {
            Bounds = bounds;
            _maxDepth = maxDepth;
            _maxItemsPerNode = maxItemsPerNode;
        }

        /// <summary>
        /// 插入点和关联ID
        /// </summary>
        /// <param name="point">空间点</param>
        /// <param name="id">关联ID</param>
        /// <returns>操作结果</returns>
        public VoidResult Insert(Point3d point, int id)
        {
            if (!point.IsValid)
                return VoidResult.Failure("Octree.InvalidPoint", "点无效", "Octree");

            if (!Bounds.Contains(point))
                return VoidResult.Failure("Octree.PointOutOfBounds", "点超出八叉树边界", "Octree");

            _points.Add(point);
            _pointIds.Add(id);

            if (_root == null)
                _root = new OctreeNode { Bounds = Bounds };

            InsertIntoNode(_root, point, _points.Count - 1, 0);
            return VoidResult.Success();
        }

        /// <summary>
        /// 按包围盒搜索
        /// </summary>
        /// <param name="bbox">查询包围盒</param>
        /// <returns>范围内的点ID列表</returns>
        public List<int> Search(BoundingBox bbox)
        {
            var results = new List<int>();

            if (_root == null)
            {
                for (int i = 0; i < _points.Count; i++)
                {
                    if (_deletedIndices.Contains(i)) continue;
                    if (bbox.Contains(_points[i]))
                        results.Add(_pointIds[i]);
                }
                return results;
            }

            SearchNode(_root, bbox, results);
            return results;
        }

        /// <summary>
        /// 获取指定区域内的所有对象
        /// </summary>
        /// <param name="region">查询区域</param>
        /// <returns>区域内的点ID列表</returns>
        public List<int> GetObjectsInRegion(BoundingBox region) => Search(region);

        /// <summary>
        /// 射线查询：返回所有与射线距离小于容差的点ID
        /// 使用射线-AABB相交测试剪枝节点，对叶节点中的点逐一计算到射线的距离
        /// </summary>
        /// <param name="ray">查询射线</param>
        /// <param name="tolerance">点到射线的最大距离容差，默认1e-6</param>
        /// <param name="maxDistance">射线最大查询距离（沿射线方向），默认无限制</param>
        /// <returns>命中点ID列表，按沿射线距离升序排序</returns>
        public List<int> Raycast(Ray3d ray, double tolerance = DefaultRayTolerance, double maxDistance = double.MaxValue)
        {
            var results = new List<(int Id, double Distance)>();

            if (_root == null)
            {
                for (int i = 0; i < _points.Count; i++)
                {
                    if (_deletedIndices.Contains(i)) continue;
                    if (TryRayPointHit(ray, _points[i], tolerance, maxDistance, out double t))
                        results.Add((_pointIds[i], t));
                }
                results.Sort((a, b) => a.Distance.CompareTo(b.Distance));
                return results.ConvertAll(r => r.Id);
            }

            RaycastNode(_root, ray, tolerance, maxDistance, results);
            results.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            return results.ConvertAll(r => r.Id);
        }

        /// <summary>
        /// 查找距离射线最近的命中点
        /// </summary>
        /// <param name="ray">查询射线</param>
        /// <param name="tolerance">点到射线的最大距离容差，默认1e-6</param>
        /// <param name="maxDistance">射线最大查询距离，默认无限制</param>
        /// <returns>命中结果（ID和沿射线距离）；未命中返回(-1, double.MaxValue)</returns>
        public (int Id, double Distance) ClosestRayIntersection(Ray3d ray, double tolerance = DefaultRayTolerance, double maxDistance = double.MaxValue)
        {
            if (_root == null)
            {
                double bestT = double.MaxValue;
                int bestId = -1;
                for (int i = 0; i < _points.Count; i++)
                {
                    if (_deletedIndices.Contains(i)) continue;
                    if (TryRayPointHit(ray, _points[i], tolerance, maxDistance, out double t) && t < bestT)
                    {
                        bestT = t;
                        bestId = _pointIds[i];
                    }
                }
                return (bestId, bestT);
            }

            double bestDistance = double.MaxValue;
            int bestPointId = -1;
            RaycastNearestNode(_root, ray, tolerance, maxDistance, ref bestDistance, ref bestPointId);
            return (bestPointId, bestDistance);
        }

        /// <summary>
        /// 按ID删除点
        /// 采用惰性删除策略：标记删除，查询时跳过；当删除比例超过阈值时触发重建
        /// </summary>
        /// <param name="id">要删除的点ID</param>
        /// <returns>删除成功返回true；未找到返回false</returns>
        public bool Remove(int id)
        {
            int index = _pointIds.IndexOf(id);
            if (index < 0) return false;

            // 已删除的索引不重复处理
            if (_deletedIndices.Add(index))
            {
                // 删除比例超过阈值时触发重建，回收内存并优化查询性能
                if (_deletedIndices.Count > _points.Count * RebuildDeletionRatio)
                    Rebuild();
            }
            return true;
        }

        /// <summary>
        /// 检查指定ID的点是否存在（未被删除）
        /// </summary>
        /// <param name="id">点ID</param>
        /// <returns>存在且未删除返回true；否则返回false</returns>
        public bool Contains(int id)
        {
            int index = _pointIds.IndexOf(id);
            return index >= 0 && !_deletedIndices.Contains(index);
        }

        /// <summary>
        /// 重建八叉树：清除所有已删除的点，重新构建树结构
        /// </summary>
        public void Rebuild()
        {
            if (_deletedIndices.Count == 0) return;

            // 收集存活点
            var alivePoints = new List<Point3d>(_points.Count - _deletedIndices.Count);
            var aliveIds = new List<int>(_points.Count - _deletedIndices.Count);
            for (int i = 0; i < _points.Count; i++)
            {
                if (!_deletedIndices.Contains(i))
                {
                    alivePoints.Add(_points[i]);
                    aliveIds.Add(_pointIds[i]);
                }
            }

            // 清空并重新填充
            _root?.Dispose();
            _root = null;
            _points.Clear();
            _pointIds.Clear();
            _deletedIndices.Clear();

            for (int i = 0; i < alivePoints.Count; i++)
            {
                _points.Add(alivePoints[i]);
                _pointIds.Add(aliveIds[i]);
                if (_root == null)
                    _root = new OctreeNode { Bounds = Bounds };
                InsertIntoNode(_root, alivePoints[i], _points.Count - 1, 0);
            }
        }

        /// <summary>
        /// 清空八叉树
        /// </summary>
        public void Clear()
        {
            _root?.Dispose();
            _root = null;
            _points.Clear();
            _pointIds.Clear();
            _deletedIndices.Clear();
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

        private void InsertIntoNode(OctreeNode node, Point3d point, int pointListIndex, int depth)
        {
            if (depth >= _maxDepth || (node.IsLeaf && node.PointIndices.Count < _maxItemsPerNode))
            {
                node.PointIndices.Add(pointListIndex);
                return;
            }

            if (node.IsLeaf && node.PointIndices.Count >= _maxItemsPerNode)
            {
                var existingIndices = new List<int>(node.PointIndices);
                node.PointIndices.Clear();

                foreach (int idx in existingIndices)
                {
                    int octant = GetOctant(node, _points[idx]);
                    if (node.Children[octant] == null)
                        node.Children[octant] = CreateChildNode(node, octant);
                    InsertIntoNode(node.Children[octant]!, _points[idx], idx, depth + 1);
                }
            }

            int childOctant = GetOctant(node, point);
            if (node.Children[childOctant] == null)
                node.Children[childOctant] = CreateChildNode(node, childOctant);

            InsertIntoNode(node.Children[childOctant]!, point, pointListIndex, depth + 1);
        }

        private static OctreeNode CreateChildNode(OctreeNode parent, int octant)
        {
            var childBounds = new BoundingBox[8];
            ComputeChildBounds(parent.Bounds, childBounds);
            return new OctreeNode { Bounds = childBounds[octant] };
        }

        private static void ComputeChildBounds(BoundingBox parentBounds, BoundingBox[] childBounds)
        {
            Point3d center = new(
                (parentBounds.Min.X + parentBounds.Max.X) * 0.5,
                (parentBounds.Min.Y + parentBounds.Max.Y) * 0.5,
                (parentBounds.Min.Z + parentBounds.Max.Z) * 0.5);

            childBounds[0] = new BoundingBox(parentBounds.Min, center);
            childBounds[1] = new BoundingBox(
                new Point3d(center.X, parentBounds.Min.Y, parentBounds.Min.Z),
                new Point3d(parentBounds.Max.X, center.Y, center.Z));
            childBounds[2] = new BoundingBox(
                new Point3d(parentBounds.Min.X, center.Y, parentBounds.Min.Z),
                new Point3d(center.X, parentBounds.Max.Y, center.Z));
            childBounds[3] = new BoundingBox(
                new Point3d(center.X, center.Y, parentBounds.Min.Z),
                new Point3d(parentBounds.Max.X, parentBounds.Max.Y, center.Z));
            childBounds[4] = new BoundingBox(
                new Point3d(parentBounds.Min.X, parentBounds.Min.Y, center.Z),
                new Point3d(center.X, center.Y, parentBounds.Max.Z));
            childBounds[5] = new BoundingBox(
                new Point3d(center.X, parentBounds.Min.Y, center.Z),
                new Point3d(parentBounds.Max.X, center.Y, parentBounds.Max.Z));
            childBounds[6] = new BoundingBox(
                new Point3d(parentBounds.Min.X, center.Y, center.Z),
                new Point3d(center.X, parentBounds.Max.Y, parentBounds.Max.Z));
            childBounds[7] = new BoundingBox(center, parentBounds.Max);
        }

        private static int GetOctant(OctreeNode node, Point3d point)
        {
            Point3d center = new(
                (node.Bounds.Min.X + node.Bounds.Max.X) * 0.5,
                (node.Bounds.Min.Y + node.Bounds.Max.Y) * 0.5,
                (node.Bounds.Min.Z + node.Bounds.Max.Z) * 0.5);

            int octant = 0;
            if (point.X >= center.X) octant |= 1;
            if (point.Y >= center.Y) octant |= 2;
            if (point.Z >= center.Z) octant |= 4;
            return octant;
        }

        private void SearchNode(OctreeNode node, BoundingBox bbox, List<int> results)
        {
            if (!node.Bounds.Intersects(bbox)) return;

            foreach (var idx in node.PointIndices)
            {
                if (idx >= 0 && idx < _points.Count && !_deletedIndices.Contains(idx) && bbox.Contains(_points[idx]))
                    results.Add(_pointIds[idx]);
            }

            for (int i = 0; i < 8; i++)
            {
                if (node.Children[i] != null)
                    SearchNode(node.Children[i]!, bbox, results);
            }
        }

        /// <summary>
        /// 射线遍历节点：收集所有命中点
        /// </summary>
        private void RaycastNode(OctreeNode node, Ray3d ray, double tolerance, double maxDistance, List<(int Id, double Distance)> results)
        {
            // 射线-AABB剪枝：跳过不相交的节点
            if (!RayBoxIntersect(ray, node.Bounds, maxDistance, out _))
                return;

            // 检查叶节点中的点
            foreach (var idx in node.PointIndices)
            {
                if (idx < 0 || idx >= _points.Count) continue;
                if (_deletedIndices.Contains(idx)) continue;
                if (TryRayPointHit(ray, _points[idx], tolerance, maxDistance, out double t))
                    results.Add((_pointIds[idx], t));
            }

            // 递归子节点
            for (int i = 0; i < 8; i++)
            {
                if (node.Children[i] != null)
                    RaycastNode(node.Children[i]!, ray, tolerance, maxDistance, results);
            }
        }

        /// <summary>
        /// 射线遍历节点：查找最近命中点
        /// </summary>
        private void RaycastNearestNode(OctreeNode node, Ray3d ray, double tolerance, double maxDistance, ref double bestDistance, ref int bestId)
        {
            // 射线-AABB剪枝：跳过不相交或比当前最佳更远的节点
            if (!RayBoxIntersect(ray, node.Bounds, maxDistance, out double nodeTMin))
                return;

            // 若节点最近距离已超过当前最佳，剪枝
            if (nodeTMin > bestDistance)
                return;

            // 检查叶节点中的点
            foreach (var idx in node.PointIndices)
            {
                if (idx < 0 || idx >= _points.Count) continue;
                if (_deletedIndices.Contains(idx)) continue;
                if (TryRayPointHit(ray, _points[idx], tolerance, maxDistance, out double t) && t < bestDistance)
                {
                    bestDistance = t;
                    bestId = _pointIds[idx];
                }
            }

            // 递归子节点
            for (int i = 0; i < 8; i++)
            {
                if (node.Children[i] != null)
                    RaycastNearestNode(node.Children[i]!, ray, tolerance, maxDistance, ref bestDistance, ref bestId);
            }
        }

        /// <summary>
        /// 测试点是否命中射线（点到射线距离 <= tolerance 且投影参数在有效范围内）
        /// </summary>
        /// <param name="ray">射线</param>
        /// <param name="point">测试点</param>
        /// <param name="tolerance">距离容差</param>
        /// <param name="maxDistance">最大射线距离</param>
        /// <param name="t">命中时输出沿射线的距离参数</param>
        /// <returns>命中返回true；否则false</returns>
        private static bool TryRayPointHit(Ray3d ray, Point3d point, double tolerance, double maxDistance, out double t)
        {
            t = 0;
            Vector3d op = point - ray.Position;
            double projection = Vector3d.DotProduct(op, ray.Direction);

            // 投影在射线反方向，未命中
            if (projection < 0)
                return false;

            // 超过最大距离
            if (projection > maxDistance)
                return false;

            // 计算点到射线的垂直距离
            Point3d closest = ray.Position + projection * ray.Direction;
            double perpendicularDist = point.DistanceTo(closest);

            if (perpendicularDist > tolerance)
                return false;

            t = projection;
            return true;
        }

        /// <summary>
        /// 射线-AABB相交测试（Slab方法）
        /// </summary>
        /// <param name="ray">射线</param>
        /// <param name="box">包围盒</param>
        /// <param name="maxDistance">最大有效距离</param>
        /// <param name="tMin">输出：最近相交距离</param>
        /// <returns>是否相交</returns>
        private static bool RayBoxIntersect(Ray3d ray, BoundingBox box, double maxDistance, out double tMin)
        {
            tMin = 0;
            double tMax = double.MaxValue;

            Vector3d dir = ray.Direction;
            Point3d origin = ray.Position;
            Point3d min = box.Min;
            Point3d max = box.Max;

            // X轴
            if (Math.Abs(dir.X) < 1e-12)
            {
                if (origin.X < min.X || origin.X > max.X) return false;
            }
            else
            {
                double invD = 1.0 / dir.X;
                double t0 = (min.X - origin.X) * invD;
                double t1 = (max.X - origin.X) * invD;
                if (t0 > t1) (t0, t1) = (t1, t0);
                if (t0 > tMin) tMin = t0;
                if (t1 < tMax) tMax = t1;
                if (tMin > tMax) return false;
            }

            // Y轴
            if (Math.Abs(dir.Y) < 1e-12)
            {
                if (origin.Y < min.Y || origin.Y > max.Y) return false;
            }
            else
            {
                double invD = 1.0 / dir.Y;
                double t0 = (min.Y - origin.Y) * invD;
                double t1 = (max.Y - origin.Y) * invD;
                if (t0 > t1) (t0, t1) = (t1, t0);
                if (t0 > tMin) tMin = t0;
                if (t1 < tMax) tMax = t1;
                if (tMin > tMax) return false;
            }

            // Z轴
            if (Math.Abs(dir.Z) < 1e-12)
            {
                if (origin.Z < min.Z || origin.Z > max.Z) return false;
            }
            else
            {
                double invD = 1.0 / dir.Z;
                double t0 = (min.Z - origin.Z) * invD;
                double t1 = (max.Z - origin.Z) * invD;
                if (t0 > t1) (t0, t1) = (t1, t0);
                if (t0 > tMin) tMin = t0;
                if (t1 < tMax) tMax = t1;
                if (tMin > tMax) return false;
            }

            // 射线起点在包围盒内时 tMin < 0，此时相交距离为0
            if (tMin < 0) tMin = 0;

            // 超过最大距离
            return tMin <= maxDistance;
        }

        #endregion
    }
}
