using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Spatial
{
    /// <summary>
    /// AABB树节点
    /// </summary>
    internal struct AABBTreeNode
    {
        public BoundingBox Bounds;
        public int LeftChild;
        public int RightChild;
        public int PrimitiveStart;
        public int PrimitiveCount;
        public int Depth;
        public readonly bool IsLeaf => LeftChild == -1 && RightChild == -1;
    }

    /// <summary>
    /// AABB树（轴对齐包围盒树）
    /// 对标通用AABB树实现，用于高效的碰撞检测和射线追踪
    /// 采用SAH（Surface Area Heuristic）算法构建
    /// </summary>
    public class AABBTree : IDisposable
    {
        private readonly List<AABBTreeNode> _nodes = new();
        private readonly List<BoundingBox> _primitiveBounds = new();
        private readonly List<(BoundingBox Bbox, int Id)> _primitives = new();
        private readonly List<int> _leafPrimitives = new();
        private bool _disposed;
        private int _maxDepth;
        private long _version;
        private const int MaxPrimitivesPerLeaf = 4;

        /// <summary>索引中的条目数量</summary>
        public int Count => _primitives.Count;

        /// <summary>树的最大深度</summary>
        public int MaxDepth => _maxDepth;

        /// <summary>节点数量</summary>
        public int NodeCount => _nodes.Count;

        /// <summary>空间索引版本号，每次结构变更时递增，用于外部缓存失效检测</summary>
        public long Version => _version;

        /// <summary>叶节点包围盒膨胀量，默认 50 * GeometryMath.Epsilon，用于防止浮点误差导致的漏检</summary>
        public double BoundingBoxExpansion { get; set; } = 50 * GeometryMath.Epsilon;

        /// <summary>
        /// 检查缓存的版本号是否过期，用于外部判断空间索引是否需要重新查询
        /// </summary>
        /// <param name="cachedVersion">之前缓存的版本号</param>
        /// <returns>版本号不一致则返回 true，表示索引已变更</returns>
        public bool IsStale(long cachedVersion) => _version != cachedVersion;

        /// <summary>
        /// 插入包围盒和关联ID
        /// </summary>
        /// <param name="bbox">包围盒</param>
        /// <param name="id">关联ID</param>
        public VoidResult Insert(BoundingBox bbox, int id)
        {
            if (!bbox.IsValid)
                return VoidResult.Failure("AABBTree.InvalidBBox", "包围盒无效", "AABBTree");

            _primitives.Add((bbox, id));
            _primitiveBounds.Add(bbox);
            _version++;
            return VoidResult.Success();
        }

        /// <summary>
        /// 插入点和关联ID
        /// </summary>
        /// <param name="point">点</param>
        /// <param name="id">关联ID</param>
        public VoidResult Insert(Point3d point, int id)
        {
            return Insert(new BoundingBox(point, point), id);
        }

        /// <summary>
        /// 构建AABB树
        /// </summary>
        public void Build()
        {
            if (_primitives.Count == 0) return;

            _nodes.Clear();
            _leafPrimitives.Clear();
            _maxDepth = 0;
            _version++;

            List<int> indices = new();
            for (int i = 0; i < _primitives.Count; i++)
                indices.Add(i);

            BuildNode(indices, 0);
        }

        /// <summary>
        /// 使用Morton码快速构建AABB树（并行优化）
        /// 参考NVIDIA的Parallel BVH construction算法
        /// 适用于大规模数据（>1000个图元）
        /// </summary>
        /// <param name="useParallelSort">是否使用并行排序（默认true）</param>
        public void BuildWithMortonCode(bool useParallelSort = true)
        {
            if (_primitives.Count == 0) return;

            _nodes.Clear();
            _leafPrimitives.Clear();
            _maxDepth = 0;
            _version++;

            // 计算场景包围盒
            BoundingBox sceneBounds = BoundingBox.Empty;
            foreach (var prim in _primitives)
                sceneBounds = sceneBounds.Union(prim.Bbox);

            // 批量计算Morton码（并行）
            var codes = MortonCode.EncodeBatch(_primitiveBounds, sceneBounds);

            // 创建索引数组
            var indices = new int[_primitives.Count];
            for (int i = 0; i < _primitives.Count; i++)
                indices[i] = i;

            // 使用Morton码排序（并行）
            if (useParallelSort)
                MortonCode.SortByMortonCode(indices, codes);
            else
            {
                // 串行排序（用于小数据量）
                Array.Sort(codes, indices);
            }

            // 使用排序后的索引构建树
            BuildNodeFromSorted(indices, 0, 0, indices.Length - 1);
        }

        /// <summary>
        /// 从已排序的索引数组构建AABB树（Morton码优化）
        /// 使用递归中点分割，无需再次计算SAH
        /// </summary>
        private int BuildNodeFromSorted(int[] indices, int depth, int start, int end)
        {
            _maxDepth = Math.Max(_maxDepth, depth);

            int count = end - start + 1;

            AABBTreeNode node = new() { Depth = depth };

            BoundingBox bounds = BoundingBox.Empty;
            for (int i = start; i <= end; i++)
                bounds = bounds.Union(_primitiveBounds[indices[i]]);
            node.Bounds = bounds;

            if (count <= MaxPrimitivesPerLeaf || depth > 16)
            {
                ExpandLeafBounds(ref bounds);
                node.Bounds = bounds;
                node.PrimitiveStart = _leafPrimitives.Count;
                node.PrimitiveCount = count;
                for (int i = start; i <= end; i++)
                    _leafPrimitives.Add(indices[i]);
                node.LeftChild = -1;
                node.RightChild = -1;
                _nodes.Add(node);
                return _nodes.Count - 1;
            }

            // 中点分割（Morton码已保证空间局部性）
            int mid = start + count / 2;

            int leftChild = BuildNodeFromSorted(indices, depth + 1, start, mid - 1);
            int rightChild = BuildNodeFromSorted(indices, depth + 1, mid, end);

            node.LeftChild = leftChild;
            node.RightChild = rightChild;
            node.PrimitiveCount = 0;

            _nodes.Add(node);
            return _nodes.Count - 1;
        }

        /// <summary>
        /// 按包围盒搜索
        /// </summary>
        /// <param name="bbox">查询包围盒</param>
        /// <returns>相交的ID列表</returns>
        public List<int> Search(BoundingBox bbox)
        {
            var results = new List<int>();

            if (_nodes.Count == 0)
            {
                if (_primitives.Count > 0) Build();
                if (_nodes.Count == 0)
                {
                    foreach (var prim in _primitives)
                    {
                        if (BoundsIntersect(bbox, prim.Bbox))
                            results.Add(prim.Id);
                    }
                    return results;
                }
            }

            QueryNodeBox(0, bbox, results);
            return results;
        }

        /// <summary>
        /// 射线投射
        /// </summary>
        /// <param name="ray">射线</param>
        /// <returns>相交的ID列表</returns>
        public List<int> Raycast(Ray3d ray)
        {
            var results = new List<int>();

            if (_nodes.Count == 0)
            {
                if (_primitives.Count > 0) Build();
                if (_nodes.Count == 0)
                {
                    foreach (var prim in _primitives)
                    {
                        if (RayBoxIntersect(ray, prim.Bbox))
                            results.Add(prim.Id);
                    }
                    return results;
                }
            }

            QueryNodeRay(0, ray, results);
            return results;
        }

        /// <summary>
        /// 查找距离指定点最近的图元
        /// </summary>
        /// <param name="point">查询点</param>
        /// <returns>最近图元ID和距离</returns>
        public (int Id, double Distance) ClosestPoint(Point3d point)
        {
            if (_primitives.Count == 0)
                return (-1, double.MaxValue);

            if (_nodes.Count == 0) Build();

            if (_nodes.Count == 0)
            {
                int bestId = -1;
                double bestDist = double.MaxValue;
                foreach (var prim in _primitives)
                {
                    double dist = DistancePointToBox(point, prim.Bbox);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestId = prim.Id;
                    }
                }
                return (bestId, bestDist);
            }

            double bestDistance = double.MaxValue;
            int bestPrimitive = -1;
            FindNearestRecursive(0, point, ref bestDistance, ref bestPrimitive);
            return (bestPrimitive, bestDistance);
        }

        /// <summary>
        /// 清空AABB树
        /// </summary>
        public void Clear()
        {
            _nodes.Clear();
            _primitives.Clear();
            _primitiveBounds.Clear();
            _leafPrimitives.Clear();
            _maxDepth = 0;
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

        /// <summary>
        /// 对叶节点包围盒进行膨胀，防止浮点误差导致的漏检
        /// </summary>
        private void ExpandLeafBounds(ref BoundingBox bounds)
        {
            double expansion = BoundingBoxExpansion;
            bounds.Min = new Point3d(bounds.Min.X - expansion, bounds.Min.Y - expansion, bounds.Min.Z - expansion);
            bounds.Max = new Point3d(bounds.Max.X + expansion, bounds.Max.Y + expansion, bounds.Max.Z + expansion);
        }

        private int BuildNode(List<int> indices, int depth)
        {
            _maxDepth = Math.Max(_maxDepth, depth);

            AABBTreeNode node = new() { Depth = depth };

            BoundingBox bounds = BoundingBox.Empty;
            foreach (int idx in indices)
                bounds = bounds.Union(_primitiveBounds[idx]);
            node.Bounds = bounds;

            if (indices.Count <= MaxPrimitivesPerLeaf || depth > 16)
            {
                ExpandLeafBounds(ref bounds);
                node.Bounds = bounds;
                node.PrimitiveStart = _leafPrimitives.Count;
                node.PrimitiveCount = indices.Count;
                foreach (int idx in indices)
                    _leafPrimitives.Add(idx);
                node.LeftChild = -1;
                node.RightChild = -1;
                _nodes.Add(node);
                return _nodes.Count - 1;
            }

            FindBestSplit(indices, out int splitAxis, out int splitIndex);

            if (splitIndex == 0 || splitIndex == indices.Count)
            {
                ExpandLeafBounds(ref bounds);
                node.Bounds = bounds;
                node.PrimitiveStart = _leafPrimitives.Count;
                node.PrimitiveCount = indices.Count;
                foreach (int idx in indices)
                    _leafPrimitives.Add(idx);
                node.LeftChild = -1;
                node.RightChild = -1;
                _nodes.Add(node);
                return _nodes.Count - 1;
            }

            List<int> leftIndices = indices.GetRange(0, splitIndex);
            List<int> rightIndices = indices.GetRange(splitIndex, indices.Count - splitIndex);

            int leftChild = BuildNode(leftIndices, depth + 1);
            int rightChild = BuildNode(rightIndices, depth + 1);

            node.LeftChild = leftChild;
            node.RightChild = rightChild;
            node.PrimitiveCount = 0;

            _nodes.Add(node);
            return _nodes.Count - 1;
        }

        private void FindBestSplit(List<int> indices, out int splitAxis, out int splitIndex)
        {
            double bestCost = double.MaxValue;
            int bestAxis = 0;
            int bestIdx = indices.Count / 2;

            BoundingBox totalBounds = BoundingBox.Empty;
            foreach (int idx in indices)
                totalBounds = totalBounds.Union(_primitiveBounds[idx]);

            double totalArea = totalBounds.Area;
            if (totalArea < 1e-10)
            {
                splitAxis = 0;
                splitIndex = bestIdx;
                return;
            }

            for (int axis = 0; axis < 3; axis++)
            {
                indices.Sort((a, b) =>
                    GetCenter(_primitiveBounds[a], axis).CompareTo(GetCenter(_primitiveBounds[b], axis)));

                for (int i = 1; i < indices.Count; i++)
                {
                    double cost = CalculateSplitCost(indices, i, totalArea);
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        bestAxis = axis;
                        bestIdx = i;
                    }
                }
            }

            splitAxis = bestAxis;
            splitIndex = bestIdx;
        }

        private double CalculateSplitCost(List<int> indices, int splitIndex, double totalArea)
        {
            BoundingBox leftBounds = BoundingBox.Empty;
            BoundingBox rightBounds = BoundingBox.Empty;

            for (int i = 0; i < splitIndex; i++)
                leftBounds = leftBounds.Union(_primitiveBounds[indices[i]]);

            for (int i = splitIndex; i < indices.Count; i++)
                rightBounds = rightBounds.Union(_primitiveBounds[indices[i]]);

            return (leftBounds.Area / totalArea) * splitIndex +
                   (rightBounds.Area / totalArea) * (indices.Count - splitIndex);
        }

        private static double GetCenter(BoundingBox bounds, int axis)
        {
            return axis switch
            {
                0 => (bounds.Min.X + bounds.Max.X) * 0.5,
                1 => (bounds.Min.Y + bounds.Max.Y) * 0.5,
                2 => (bounds.Min.Z + bounds.Max.Z) * 0.5,
                _ => 0
            };
        }

        private void QueryNodeBox(int nodeIndex, BoundingBox queryBounds, List<int> results)
        {
            if (nodeIndex >= _nodes.Count) return;

            AABBTreeNode node = _nodes[nodeIndex];

            if (!BoundsIntersect(queryBounds, node.Bounds)) return;

            if (node.IsLeaf)
            {
                for (int i = 0; i < node.PrimitiveCount; i++)
                {
                    int primIdx = _leafPrimitives[node.PrimitiveStart + i];
                    results.Add(_primitives[primIdx].Id);
                }
                return;
            }

            QueryNodeBox(node.LeftChild, queryBounds, results);
            QueryNodeBox(node.RightChild, queryBounds, results);
        }

        private void QueryNodeRay(int nodeIndex, Ray3d ray, List<int> results)
        {
            if (nodeIndex >= _nodes.Count) return;

            AABBTreeNode node = _nodes[nodeIndex];

            if (!RayBoxIntersect(ray, node.Bounds)) return;

            if (node.IsLeaf)
            {
                for (int i = 0; i < node.PrimitiveCount; i++)
                {
                    int primIdx = _leafPrimitives[node.PrimitiveStart + i];
                    results.Add(_primitives[primIdx].Id);
                }
                return;
            }

            QueryNodeRay(node.LeftChild, ray, results);
            QueryNodeRay(node.RightChild, ray, results);
        }

        private void FindNearestRecursive(int nodeIndex, Point3d point, ref double bestDistance, ref int bestPrimitive)
        {
            if (nodeIndex >= _nodes.Count) return;

            AABBTreeNode node = _nodes[nodeIndex];
            double nodeDist = DistancePointToBox(point, node.Bounds);

            if (nodeDist >= bestDistance) return;

            if (node.IsLeaf)
            {
                for (int i = 0; i < node.PrimitiveCount; i++)
                {
                    int primIdx = _leafPrimitives[node.PrimitiveStart + i];
                    double dist = DistancePointToBox(point, _primitives[primIdx].Bbox);
                    if (dist < bestDistance)
                    {
                        bestDistance = dist;
                        bestPrimitive = _primitives[primIdx].Id;
                    }
                }
                return;
            }

            double leftDist = node.LeftChild >= 0 ? DistancePointToBox(point, _nodes[node.LeftChild].Bounds) : double.MaxValue;
            double rightDist = node.RightChild >= 0 ? DistancePointToBox(point, _nodes[node.RightChild].Bounds) : double.MaxValue;

            if (leftDist < rightDist)
            {
                FindNearestRecursive(node.LeftChild, point, ref bestDistance, ref bestPrimitive);
                FindNearestRecursive(node.RightChild, point, ref bestDistance, ref bestPrimitive);
            }
            else
            {
                FindNearestRecursive(node.RightChild, point, ref bestDistance, ref bestPrimitive);
                FindNearestRecursive(node.LeftChild, point, ref bestDistance, ref bestPrimitive);
            }
        }

        private static bool BoundsIntersect(BoundingBox a, BoundingBox b)
        {
            return a.Min.X <= b.Max.X && a.Max.X >= b.Min.X &&
                   a.Min.Y <= b.Max.Y && a.Max.Y >= b.Min.Y &&
                   a.Min.Z <= b.Max.Z && a.Max.Z >= b.Min.Z;
        }

        private static bool RayBoxIntersect(Ray3d ray, BoundingBox box)
        {
            double tmin = double.NegativeInfinity;
            double tmax = double.PositiveInfinity;

            for (int i = 0; i < 3; i++)
            {
                double min = i == 0 ? box.Min.X : (i == 1 ? box.Min.Y : box.Min.Z);
                double max = i == 0 ? box.Max.X : (i == 1 ? box.Max.Y : box.Max.Z);
                double origin = i == 0 ? ray.Position.X : (i == 1 ? ray.Position.Y : ray.Position.Z);
                double dir = i == 0 ? ray.Direction.X : (i == 1 ? ray.Direction.Y : ray.Direction.Z);

                if (Math.Abs(dir) < 1e-10)
                {
                    if (origin < min || origin > max) return false;
                }
                else
                {
                    double inv = 1.0 / dir;
                    double t1 = (min - origin) * inv;
                    double t2 = (max - origin) * inv;
                    if (t1 > t2) (t1, t2) = (t2, t1);
                    tmin = Math.Max(tmin, t1);
                    tmax = Math.Min(tmax, t2);
                    if (tmax < tmin) return false;
                }
            }

            return true;
        }

        private static double DistancePointToBox(Point3d point, BoundingBox box)
        {
            double dx = Math.Max(0, Math.Max(box.Min.X - point.X, point.X - box.Max.X));
            double dy = Math.Max(0, Math.Max(box.Min.Y - point.Y, point.Y - box.Max.Y));
            double dz = Math.Max(0, Math.Max(box.Min.Z - point.Z, point.Z - box.Max.Z));
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        #endregion

        #region 批量查询接口

        /// <summary>
        /// 查询标志位
        /// </summary>
        [Flags]
        public enum QueryFlags
        {
            None = 0,
            Overlap = 1 << 0,
            Nearest = 1 << 1,
            Raycast = 1 << 2,
            RaycastAll = 1 << 3
        }

        /// <summary>
        /// 批量包围盒查询（回调驱动模式）
        /// </summary>
        /// <param name="boxes">查询包围盒列表</param>
        /// <param name="callback">回调函数，参数为(查询索引, 相交图元ID列表)</param>
        public void SearchBatch(IReadOnlyList<BoundingBox> boxes, Action<int, List<int>> callback)
        {
            ArgumentNullException.ThrowIfNull(callback);
            
            if (_nodes.Count == 0 && _primitives.Count > 0) Build();
            
            var results = new List<int>();
            
            for (int i = 0; i < boxes.Count; i++)
            {
                results.Clear();
                if (_nodes.Count > 0)
                    QueryNodeBox(0, boxes[i], results);
                callback(i, results);
            }
        }

        /// <summary>
        /// 批量射线投射（回调驱动模式）
        /// </summary>
        /// <param name="rays">射线列表</param>
        /// <param name="callback">回调函数</param>
        public void RaycastBatch(IReadOnlyList<Ray3d> rays, Action<int, List<int>> callback)
        {
            ArgumentNullException.ThrowIfNull(callback);
            
            if (_nodes.Count == 0 && _primitives.Count > 0) Build();
            
            var results = new List<int>();
            
            for (int i = 0; i < rays.Count; i++)
            {
                results.Clear();
                if (_nodes.Count > 0)
                    QueryNodeRay(0, rays[i], results);
                callback(i, results);
            }
        }

        /// <summary>
        /// 批量最近点查询（回调驱动模式）
        /// </summary>
        /// <param name="points">查询点列表</param>
        /// <param name="callback">回调函数，参数为(查询索引, 最近图元ID, 距离)</param>
        public void ClosestPointBatch(IReadOnlyList<Point3d> points, Action<int, int, double> callback)
        {
            ArgumentNullException.ThrowIfNull(callback);
            
            if (_primitives.Count == 0) return;
            
            if (_nodes.Count == 0) Build();
            
            for (int i = 0; i < points.Count; i++)
            {
                double bestDistance = double.MaxValue;
                int bestPrimitive = -1;
                
                if (_nodes.Count > 0)
                    FindNearestRecursive(0, points[i], ref bestDistance, ref bestPrimitive);
                
                callback(i, bestPrimitive, bestDistance);
            }
        }

        /// <summary>
        /// 通用查询接口（标志位控制行为）
        /// </summary>
        /// <param name="flags">查询标志</param>
        /// <param name="box">包围盒（用于Overlap和Nearest查询）</param>
        /// <param name="ray">射线（用于Raycast查询）</param>
        /// <param name="callback">回调函数，参数为(图元ID, 距离)</param>
        public void Query(QueryFlags flags, BoundingBox? box, Ray3d? ray, Action<int, double> callback)
        {
            ArgumentNullException.ThrowIfNull(callback);
            
            if (_nodes.Count == 0 && _primitives.Count > 0) Build();
            
            if (flags.HasFlag(QueryFlags.Overlap) && box.HasValue)
            {
                var results = Search(box.Value);
                foreach (var id in results)
                    callback(id, 0);
            }
            
            if (flags.HasFlag(QueryFlags.Nearest) && box.HasValue)
            {
                var (id, dist) = ClosestPoint(box.Value.Center);
                callback(id, dist);
            }
            
            if (flags.HasFlag(QueryFlags.Raycast) && ray.HasValue)
            {
                var results = Raycast(ray.Value);
                foreach (var id in results)
                    callback(id, 0);
            }
        }

        #endregion
    }
}
