using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Spatial
{
    /// <summary>
    /// BVH节点结构
    /// </summary>
    internal struct BVHNode
    {
        public BoundingBox Bounds;
        public int LeftChild;
        public int RightChild;
        public int PrimitiveIndex;
        public int Depth;
        public bool IsSpatialSplit;
        public readonly bool IsLeaf => LeftChild == -1 && RightChild == -1;
    }

    /// <summary>
    /// BVH（层次包围体）
    /// 对标通用BVH实现，用于光线投射和碰撞检测
    /// 采用SAH（Surface Area Heuristic）算法构建，支持并行构建
    /// </summary>
    public class BVH : IDisposable
    {
        /// <summary>
        /// Binning SAH 的 bin 数量
        /// </summary>
        private const int BinCount = 32;

        /// <summary>
        /// 并行构建的最大深度，超过此深度回退到串行构建以避免线程池饥饿
        /// </summary>
        private const int MaxParallelDepth = 4;

        /// <summary>
        /// 并行构建的最小图元数量，低于此数量串行构建更高效
        /// </summary>
        private const int MinParallelCount = 1000;

        /// <summary>
        /// 触发重建的最大Refit次数：超过此值时无论SAH退化程度都触发重建
        /// 参照 Embree的refit退化策略，16次refit后BVH质量通常显著下降
        /// </summary>
        private const int MaxRefitsBeforeRebuild = 16;

        /// <summary>
        /// SAH代价退化因子：当前SAH代价超过构建时SAH代价的此倍数时触发重建
        /// 参照 OptiX 的动态重建阈值，2.0倍是质量与性能的平衡点
        /// </summary>
        private const double SahCostDegradationFactor = 2.0;

        /// <summary>
        /// Binning SAH 的 bin 信息
        /// </summary>
        private struct BinInfo
        {
            public BoundingBox Bounds;
            public int Count;
        }

        private BVHNode[] _nodes = Array.Empty<BVHNode>();
        private int _nodeCount;
        private readonly List<BoundingBox> _primitiveBounds = new();
        private readonly List<(BoundingBox Bbox, int Id)> _primitives = new();
        private bool _disposed;
        private int _maxDepth;
        private double _spatialSplitAlpha;
        private long _version;
        private double _buildSahCost;
        private int _refitCount;

        /// <summary>索引中的几何对象数量</summary>
        public int Count => _primitives.Count;

        /// <summary>树的最大深度</summary>
        public int MaxDepth => _maxDepth;

        /// <summary>空间索引版本号，每次结构变更时递增，用于外部缓存失效检测</summary>
        public long Version => _version;

        /// <summary>构建时的SAH代价，作为重建阈值的基准</summary>
        public double BuildSahCost => _buildSahCost;

        /// <summary>自上次构建以来的Refit次数</summary>
        public int RefitCount => _refitCount;

        /// <summary>叶节点包围盒膨胀量，默认 50 * GeometryMath.Epsilon，用于防止浮点误差导致的漏检</summary>
        public double BoundingBoxExpansion { get; set; } = 50 * GeometryMath.Epsilon;

        /// <summary>
        /// 检查缓存的版本号是否过期，用于外部判断空间索引是否需要重新查询
        /// </summary>
        /// <param name="cachedVersion">之前缓存的版本号</param>
        /// <returns>版本号不一致则返回 true，表示索引已变更</returns>
        public bool IsStale(long cachedVersion) => _version != cachedVersion;

        /// <summary>
        /// 插入几何对象到BVH
        /// </summary>
        /// <param name="bbox">几何对象的包围盒</param>
        /// <param name="id">几何对象ID</param>
        /// <returns>操作结果</returns>
        public VoidResult Insert(BoundingBox bbox, int id)
        {
            if (!bbox.IsValid)
                return VoidResult.Failure("BVH.InvalidBBox", "包围盒无效", "BVH");

            _primitives.Add((bbox, id));
            _primitiveBounds.Add(bbox);
            _version++;
            return VoidResult.Success();
        }

        /// <summary>
        /// 构建BVH树结构
        /// </summary>
        /// <param name="parallelBuild">是否使用并行构建</param>
        /// <param name="useSpatialSplit">是否使用空间分割（减少AABB重叠，构建更慢但查询更快）</param>
        public void Build(bool parallelBuild = true, bool useSpatialSplit = false)
        {
            if (_primitives.Count == 0) return;

            // 预分配节点数组：BVH的节点数最多为 2*n-1（n为图元数）
            int maxNodes = 2 * _primitives.Count - 1;
            _nodes = new BVHNode[maxNodes];
            _nodeCount = 0;
            _maxDepth = 0;
            _version++;
            _refitCount = 0;

            if (useSpatialSplit)
            {
                var references = new List<int>();
                for (int i = 0; i < _primitives.Count; i++)
                    references.Add(i);

                _spatialSplitAlpha = 1e-5;
                BuildNodeSpatial(references, 0, parallelBuild);
            }
            else
            {
                List<int> indices = new();
                for (int i = 0; i < _primitives.Count; i++)
                    indices.Add(i);
                BuildNode(indices, 0, parallelBuild);
            }

            // 记录构建时的SAH代价，作为自适应重建阈值的基准
            _buildSahCost = ComputeSahCost();
        }

        /// <summary>
        /// 光线相交查询
        /// </summary>
        /// <param name="ray">射线</param>
        /// <returns>相交的几何对象ID列表</returns>
        public List<int> Intersect(Ray3d ray)
        {
            var results = new List<int>();

            if (_nodeCount == 0)
            {
                foreach (var prim in _primitives)
                {
                    if (RayBoxIntersect(ray, prim.Bbox))
                        results.Add(prim.Id);
                }
                return results;
            }

            QueryNodeRay(0, ray, results);
            return results;
        }

        /// <summary>
        /// 查找距离射线最近命中点
        /// </summary>
        /// <param name="ray">射线</param>
        /// <returns>命中结果（ID和距离）</returns>
        public (int Id, double Distance) ClosestIntersection(Ray3d ray)
        {
            if (_primitives.Count == 0 || _nodeCount == 0)
                return (-1, double.MaxValue);

            double bestT = double.MaxValue;
            int bestPrimitive = -1;

            RayNearestHitRecursive(0, ray, ref bestT, ref bestPrimitive);
            return (bestPrimitive, bestT);
        }

        /// <summary>
        /// 获取整个BVH的包围盒
        /// </summary>
        /// <returns>包围盒</returns>
        public BoundingBox GetBoundingBox()
        {
            if (_nodeCount == 0)
            {
                if (_primitives.Count == 0) return BoundingBox.Empty;
                BoundingBox bounds = BoundingBox.Empty;
                foreach (var prim in _primitives)
                    bounds = bounds.Union(prim.Bbox);
                return bounds;
            }

            return _nodes[0].Bounds;
        }

        /// <summary>
        /// 增量更新BVH（重建受影响的部分）
        /// 当少量几何对象移动时，比完全重建更高效
        /// 每次Refit会递增计数器，用于自适应重建阈值判断
        /// </summary>
        public void Refit()
        {
            if (_nodeCount == 0) return;
            _version++;
            _refitCount++;
            RefitNode(0);
        }

        /// <summary>
        /// 动态更新指定几何对象的包围盒
        /// </summary>
        /// <param name="id">几何对象ID</param>
        /// <param name="newBounds">新的包围盒</param>
        public void UpdatePrimitiveBounds(int id, BoundingBox newBounds)
        {
            for (int i = 0; i < _primitives.Count; i++)
            {
                if (_primitives[i].Id == id)
                {
                    _primitiveBounds[i] = newBounds;
                    _primitives[i] = (newBounds, id);
                    _version++;
                    break;
                }
            }
        }

        /// <summary>
        /// 范围查询：查找与指定包围盒相交的所有几何对象
        /// 用于空间索引的粗筛阶段（过滤-精炼模式）
        /// </summary>
        /// <param name="queryBox">查询包围盒</param>
        /// <returns>相交的几何对象ID列表</returns>
        public List<int> QueryRange(BoundingBox queryBox)
        {
            var results = new List<int>();

            if (_nodeCount == 0)
            {
                foreach (var prim in _primitives)
                {
                    if (queryBox.Intersects(prim.Bbox))
                        results.Add(prim.Id);
                }
                return results;
            }

            QueryNodeRange(0, queryBox, results);
            return results;
        }

        /// <summary>
        /// 检查BVH树是否需要重建，采用自适应阈值策略
        /// 综合考虑三个条件：
        /// 1. Refit次数超过上限（防止累积退化）
        /// 2. 当前SAH代价相对构建时退化超过因子阈值（检测质量下降）
        /// 3. 树深度超过 log2(n)*2（防止极端不平衡）
        /// 任一条件满足即触发重建
        /// 参照 Embree 的refit退化策略和 OptiX 的动态重建阈值
        /// </summary>
        public void RebalanceIfNeeded()
        {
            if (_primitives.Count <= 3 || _nodeCount == 0) return;

            // 条件1：Refit次数超限，累积退化必然需要重建
            if (_refitCount >= MaxRefitsBeforeRebuild)
            {
                Build(true);
                return;
            }

            // 条件2：SAH代价退化检测
            double currentCost = ComputeSahCost();
            if (_buildSahCost > 0 && currentCost > _buildSahCost * SahCostDegradationFactor)
            {
                Build(true);
                return;
            }

            // 条件3：深度异常（兜底检查）
            int expectedMaxDepth = (int)Math.Ceiling(Math.Log2(_primitives.Count)) * 2;
            if (_maxDepth > expectedMaxDepth)
            {
                Build(true);
            }
        }

        /// <summary>
        /// 计算当前BVH的SAH代价
        /// 代价公式：C = sum over all nodes of (SA(node) / SA(root))
        /// 此值越小表示树质量越好；Refit后节点膨胀会导致此值增大
        /// </summary>
        /// <returns>SAH代价；空树返回double.MaxValue</returns>
        public double ComputeSahCost()
        {
            if (_nodeCount == 0) return double.MaxValue;

            double rootArea = _nodes[0].Bounds.Area;
            if (rootArea <= 0) return double.MaxValue;

            double cost = 0;
            for (int i = 0; i < _nodeCount; i++)
            {
                double nodeArea = _nodes[i].Bounds.Area;
                if (nodeArea > 0)
                    cost += nodeArea / rootArea;
            }
            return cost;
        }

        /// <summary>
        /// 清空BVH
        /// </summary>
        public void Clear()
        {
            _nodes = Array.Empty<BVHNode>();
            _nodeCount = 0;
            _primitives.Clear();
            _primitiveBounds.Clear();
            _maxDepth = 0;
            _buildSahCost = 0;
            _refitCount = 0;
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
        /// 线程安全地分配一个节点槽位，返回分配到的索引
        /// 如果预分配数组不足则自动扩容
        /// </summary>
        private int AllocateNodeSlot()
        {
            int index = Interlocked.Increment(ref _nodeCount) - 1;
            // 如果索引超出当前数组容量，需要扩容（极少发生，仅空间分割时可能）
            if (index >= _nodes.Length)
            {
                // 注意：多个线程可能同时触发扩容，取最大者
                int newSize = Math.Max(_nodes.Length * 2, index + 1);
                var newArray = new BVHNode[newSize];
                Array.Copy(_nodes, newArray, _nodes.Length);
                Interlocked.Exchange(ref _nodes, newArray);
            }
            return index;
        }

        /// <summary>
        /// 对叶节点包围盒进行膨胀，防止浮点误差导致的漏检
        /// </summary>
        private void ExpandLeafBounds(ref BoundingBox bounds)
        {
            double expansion = BoundingBoxExpansion;
            bounds.Min = new Point3d(bounds.Min.X - expansion, bounds.Min.Y - expansion, bounds.Min.Z - expansion);
            bounds.Max = new Point3d(bounds.Max.X + expansion, bounds.Max.Y + expansion, bounds.Max.Z + expansion);
        }

        private int BuildNode(List<int> indices, int depth, bool parallelBuild)
        {
            _maxDepth = Math.Max(_maxDepth, depth);

            BoundingBox bounds = BoundingBox.Empty;
            foreach (int idx in indices)
                bounds = bounds.Union(_primitiveBounds[idx]);

            BVHNode node = new() { Depth = depth, Bounds = bounds };

            if (indices.Count == 1)
            {
                node.PrimitiveIndex = indices[0];
                ExpandLeafBounds(ref bounds);
                node.Bounds = bounds;
                int nodeIndex = AllocateNodeSlot();
                _nodes[nodeIndex] = node;
                return nodeIndex;
            }

            // 先分配父节点槽位，确保父节点索引小于子节点（缓存友好）
            int nodeIndex2 = AllocateNodeSlot();
            _nodes[nodeIndex2] = node;

            FindBestSplit(indices, out int splitAxis, out int splitIndex);

            // FindBestSplit 已完成分区，无需排序
            List<int> leftIndices = indices.GetRange(0, splitIndex);
            List<int> rightIndices = indices.GetRange(splitIndex, indices.Count - splitIndex);

            int leftChild = -1;
            int rightChild = -1;

            if (parallelBuild && depth < MaxParallelDepth && leftIndices.Count > MinParallelCount && rightIndices.Count > MinParallelCount)
            {
                var leftTask = Task.Factory.StartNew<int>(() => BuildNode(leftIndices, depth + 1, parallelBuild), CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
                var rightTask = Task.Factory.StartNew<int>(() => BuildNode(rightIndices, depth + 1, parallelBuild), CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
                try
                {
                    // Task.WaitAll 完成后任务已结束，GetAwaiter().GetResult() 立即返回不会阻塞
                    Task.WaitAll(leftTask, rightTask);
                    leftChild = leftTask.GetAwaiter().GetResult();
                    rightChild = rightTask.GetAwaiter().GetResult();
                }
                catch (AggregateException)
                {
                    // 并行构建失败时回退到串行
                    leftChild = BuildNode(leftIndices, depth + 1, false);
                    rightChild = BuildNode(rightIndices, depth + 1, false);
                }
            }
            else
            {
                leftChild = BuildNode(leftIndices, depth + 1, false);
                rightChild = BuildNode(rightIndices, depth + 1, false);
            }

            // 更新子节点索引
            node.LeftChild = leftChild;
            node.RightChild = rightChild;
            _nodes[nodeIndex2] = node;

            return nodeIndex2;
        }

        /// <summary>
        /// 使用 Binning SAH 算法查找最佳分割轴和分割位置
        /// 参考 OCCT BVH_BinnedBuilder，将图元中心映射到 32 个 bin 中，
        /// 扫描 bin 计算 SAH，单轴评估 O(n)，总构建复杂度 O(n log n)
        /// </summary>
        private void FindBestSplit(List<int> indices, out int splitAxis, out int splitIndex)
        {
            double bestCost = double.MaxValue;
            int bestAxis = 0;
            int bestSplitBin = BinCount / 2;

            // 计算整体包围盒的中心范围
            BoundingBox centroidBounds = BoundingBox.Empty;
            foreach (int idx in indices)
            {
                var center = GetCenterPoint(_primitiveBounds[idx]);
                centroidBounds = centroidBounds.Union(new BoundingBox(center, center));
            }

            // 在循环外分配栈内存，避免循环内重复 stackalloc
            Span<BinInfo> bins = stackalloc BinInfo[BinCount];
            Span<BoundingBox> leftAccum = stackalloc BoundingBox[BinCount];
            Span<int> leftCount = stackalloc int[BinCount];

            for (int axis = 0; axis < 3; axis++)
            {
                double centroidMin = GetAxisValue(centroidBounds.Min, axis);
                double centroidMax = GetAxisValue(centroidBounds.Max, axis);

                if (Math.Abs(centroidMax - centroidMin) < 1e-10)
                    continue;

                double invExtent = BinCount / (centroidMax - centroidMin);

                // 初始化 bin
                for (int i = 0; i < BinCount; i++)
                {
                    bins[i] = new BinInfo { Bounds = BoundingBox.Empty, Count = 0 };
                }

                // 将图元分配到 bin 中
                foreach (int idx in indices)
                {
                    double center = GetCenter(_primitiveBounds[idx], axis);
                    int binIdx = Math.Clamp((int)((center - centroidMin) * invExtent), 0, BinCount - 1);
                    bins[binIdx].Bounds = bins[binIdx].Bounds.IsValid
                        ? bins[binIdx].Bounds.Union(_primitiveBounds[idx])
                        : _primitiveBounds[idx];
                    bins[binIdx].Count++;
                }

                // 从左到右扫描计算累积包围盒和计数
                BoundingBox leftBox = BoundingBox.Empty;
                int leftN = 0;
                for (int i = 0; i < BinCount - 1; i++)
                {
                    if (bins[i].Count > 0)
                    {
                        leftBox = leftBox.IsValid ? leftBox.Union(bins[i].Bounds) : bins[i].Bounds;
                    }
                    leftN += bins[i].Count;
                    leftAccum[i] = leftBox;
                    leftCount[i] = leftN;
                }

                // 从右到左扫描计算 SAH
                BoundingBox rightBox = BoundingBox.Empty;
                int rightN = 0;
                for (int i = BinCount - 1; i >= 1; i--)
                {
                    if (bins[i].Count > 0)
                    {
                        rightBox = rightBox.IsValid ? rightBox.Union(bins[i].Bounds) : bins[i].Bounds;
                    }
                    rightN += bins[i].Count;

                    if (leftCount[i - 1] == 0 || rightN == 0) continue;

                    double leftArea = leftAccum[i - 1].Area;
                    double rightArea = rightBox.Area;
                    double totalArea = leftArea + rightArea;
                    if (totalArea <= 0) continue;

                    double cost = 0.125 + (leftArea / totalArea) * leftCount[i - 1] + (rightArea / totalArea) * rightN;
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        bestAxis = axis;
                        bestSplitBin = i;
                    }
                }
            }

            splitAxis = bestAxis;

            // 根据 bestSplitBin 对 indices 进行分区（不排序，直接分区）
            double splitCentroidMin = GetAxisValue(centroidBounds.Min, bestAxis);
            double splitCentroidMax = GetAxisValue(centroidBounds.Max, bestAxis);
            double invExtent2 = BinCount / (splitCentroidMax - splitCentroidMin);

            int left = 0, right = indices.Count - 1;
            while (left <= right)
            {
                double center = GetCenter(_primitiveBounds[indices[left]], bestAxis);
                int binIdx = Math.Clamp((int)((center - splitCentroidMin) * invExtent2), 0, BinCount - 1);
                if (binIdx < bestSplitBin)
                {
                    left++;
                }
                else
                {
                    (indices[left], indices[right]) = (indices[right], indices[left]);
                    right--;
                }
            }

            splitIndex = left;
            if (splitIndex == 0 || splitIndex == indices.Count)
                splitIndex = indices.Count / 2;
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

        private static double GetAxisValue(Point3d point, int axis)
        {
            return axis switch
            {
                0 => point.X,
                1 => point.Y,
                2 => point.Z,
                _ => 0
            };
        }

        private static Point3d GetCenterPoint(BoundingBox bounds)
        {
            return new Point3d(
                (bounds.Min.X + bounds.Max.X) * 0.5,
                (bounds.Min.Y + bounds.Max.Y) * 0.5,
                (bounds.Min.Z + bounds.Max.Z) * 0.5
            );
        }

        private void QueryNodeRay(int nodeIndex, Ray3d ray, List<int> results)
        {
            if (nodeIndex >= _nodeCount) return;

            BVHNode node = _nodes[nodeIndex];

            if (!RayBoxIntersect(ray, node.Bounds)) return;

            if (node.IsLeaf)
            {
                results.Add(_primitives[node.PrimitiveIndex].Id);
                return;
            }

            if (node.LeftChild != -1) QueryNodeRay(node.LeftChild, ray, results);
            if (node.RightChild != -1) QueryNodeRay(node.RightChild, ray, results);
        }

        private void RayNearestHitRecursive(int nodeIndex, Ray3d ray, ref double bestT, ref int bestPrimitive)
        {
            if (nodeIndex >= _nodeCount) return;

            BVHNode node = _nodes[nodeIndex];

            if (!RayBoxIntersectWithT(ray, node.Bounds, out double tMin, out double tMax)) return;
            if (tMin > bestT) return;

            if (node.IsLeaf)
            {
                if (tMin < bestT)
                {
                    bestT = tMin;
                    bestPrimitive = _primitives[node.PrimitiveIndex].Id;
                }
                return;
            }

            if (node.LeftChild >= 0) RayNearestHitRecursive(node.LeftChild, ray, ref bestT, ref bestPrimitive);
            if (node.RightChild >= 0) RayNearestHitRecursive(node.RightChild, ray, ref bestT, ref bestPrimitive);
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

        private static bool RayBoxIntersectWithT(Ray3d ray, BoundingBox box, out double tMin, out double tMax)
        {
            tMin = double.NegativeInfinity;
            tMax = double.PositiveInfinity;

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
                    tMin = Math.Max(tMin, t1);
                    tMax = Math.Min(tMax, t2);
                    if (tMax < tMin) return false;
                }
            }

            return tMax >= 0;
        }

        private void RefitNode(int nodeIndex)
        {
            BVHNode node = _nodes[nodeIndex];

            if (node.IsLeaf)
            {
                node.Bounds = _primitiveBounds[node.PrimitiveIndex];
                _nodes[nodeIndex] = node;
                return;
            }

            if (node.LeftChild >= 0) RefitNode(node.LeftChild);
            if (node.RightChild >= 0) RefitNode(node.RightChild);

            BoundingBox bounds = BoundingBox.Empty;
            if (node.LeftChild >= 0) bounds = bounds.Union(_nodes[node.LeftChild].Bounds);
            if (node.RightChild >= 0) bounds = bounds.Union(_nodes[node.RightChild].Bounds);

            node.Bounds = bounds;
            _nodes[nodeIndex] = node;
        }

        private int BuildNodeSpatial(List<int> indices, int depth, bool parallelBuild)
        {
            _maxDepth = Math.Max(_maxDepth, depth);

            BoundingBox bounds = BoundingBox.Empty;
            foreach (int idx in indices)
                bounds = bounds.Union(_primitiveBounds[idx]);

            BVHNode node = new() { Depth = depth, Bounds = bounds };

            if (indices.Count <= 2)
            {
                if (indices.Count == 1)
                {
                    node.PrimitiveIndex = indices[0];
                    ExpandLeafBounds(ref bounds);
                    node.Bounds = bounds;
                }

                // 先分配父节点槽位，确保父节点索引小于子节点（缓存友好）
                int nodeIdx = AllocateNodeSlot();
                _nodes[nodeIdx] = node;

                if (indices.Count == 2)
                {
                    BoundingBox leftBBox = _primitiveBounds[indices[0]];
                    ExpandLeafBounds(ref leftBBox);
                    BVHNode left = new() { Depth = depth + 1, PrimitiveIndex = indices[0] };
                    left.Bounds = leftBBox;
                    int leftIdx = AllocateNodeSlot();
                    _nodes[leftIdx] = left;

                    BoundingBox rightBBox = _primitiveBounds[indices[1]];
                    ExpandLeafBounds(ref rightBBox);
                    BVHNode right = new() { Depth = depth + 1, PrimitiveIndex = indices[1] };
                    right.Bounds = rightBBox;
                    int rightIdx = AllocateNodeSlot();
                    _nodes[rightIdx] = right;

                    node.LeftChild = leftIdx;
                    node.RightChild = rightIdx;
                    _nodes[nodeIdx] = node;
                }

                return nodeIdx;
            }

            // 先分配父节点槽位，确保父节点索引小于子节点（缓存友好）
            int nodeIndex = AllocateNodeSlot();
            _nodes[nodeIndex] = node;

            FindBestSplit(indices, out int splitAxis, out int splitIndex);

            // FindBestSplit 已完成分区，无需排序
            BoundingBox leftBounds = BoundingBox.Empty;
            for (int i = 0; i < splitIndex; i++)
                leftBounds = leftBounds.Union(_primitiveBounds[indices[i]]);

            BoundingBox rightBounds = BoundingBox.Empty;
            for (int i = splitIndex; i < indices.Count; i++)
                rightBounds = rightBounds.Union(_primitiveBounds[indices[i]]);

            BoundingBox overlap = IntersectBounds(leftBounds, rightBounds);
            double overlapArea = overlap.IsValid ? overlap.Area : 0;
            double boundsArea = bounds.Area;

            bool doSpatialSplit = overlapArea > _spatialSplitAlpha * boundsArea && depth < 20;

            List<int> leftIndices, rightIndices;

            if (doSpatialSplit)
            {
                double splitPos = overlap.IsValid
                    ? GetCenter(overlap, splitAxis)
                    : GetCenter(bounds, splitAxis);

                leftIndices = new List<int>();
                rightIndices = new List<int>();

                foreach (int idx in indices)
                {
                    var primBounds = _primitiveBounds[idx];
                    double primMin = splitAxis == 0 ? primBounds.Min.X : (splitAxis == 1 ? primBounds.Min.Y : primBounds.Min.Z);
                    double primMax = splitAxis == 0 ? primBounds.Max.X : (splitAxis == 1 ? primBounds.Max.Y : primBounds.Max.Z);

                    if (primMax <= splitPos)
                        leftIndices.Add(idx);
                    else if (primMin >= splitPos)
                        rightIndices.Add(idx);
                    else
                    {
                        leftIndices.Add(idx);
                        rightIndices.Add(idx);
                    }
                }

                node.IsSpatialSplit = true;
            }
            else
            {
                leftIndices = indices.GetRange(0, splitIndex);
                rightIndices = indices.GetRange(splitIndex, indices.Count - splitIndex);
            }

            int leftChild, rightChild;

            if (parallelBuild && depth < MaxParallelDepth && leftIndices.Count > MinParallelCount && rightIndices.Count > MinParallelCount)
            {
                var leftTask = Task.Factory.StartNew<int>(() => BuildNodeSpatial(leftIndices, depth + 1, parallelBuild), CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
                var rightTask = Task.Factory.StartNew<int>(() => BuildNodeSpatial(rightIndices, depth + 1, parallelBuild), CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
                try
                {
                    // Task.WaitAll 完成后任务已结束，GetAwaiter().GetResult() 立即返回不会阻塞
                    Task.WaitAll(leftTask, rightTask);
                    leftChild = leftTask.GetAwaiter().GetResult();
                    rightChild = rightTask.GetAwaiter().GetResult();
                }
                catch (AggregateException)
                {
                    // 并行构建失败时回退到串行
                    leftChild = BuildNodeSpatial(leftIndices, depth + 1, false);
                    rightChild = BuildNodeSpatial(rightIndices, depth + 1, false);
                }
            }
            else
            {
                leftChild = BuildNodeSpatial(leftIndices, depth + 1, false);
                rightChild = BuildNodeSpatial(rightIndices, depth + 1, false);
            }

            // 更新子节点索引
            node.LeftChild = leftChild;
            node.RightChild = rightChild;
            _nodes[nodeIndex] = node;

            return nodeIndex;
        }

        private void QueryNodeRange(int nodeIndex, BoundingBox queryBox, List<int> results)
        {
            if (nodeIndex >= _nodeCount) return;

            BVHNode node = _nodes[nodeIndex];

            if (!queryBox.Intersects(node.Bounds)) return;

            if (node.IsLeaf)
            {
                results.Add(_primitives[node.PrimitiveIndex].Id);
                return;
            }

            if (node.LeftChild >= 0) QueryNodeRange(node.LeftChild, queryBox, results);
            if (node.RightChild >= 0) QueryNodeRange(node.RightChild, queryBox, results);
        }

        private static BoundingBox IntersectBounds(BoundingBox a, BoundingBox b)
        {
            if (!a.IsValid || !b.IsValid) return BoundingBox.Empty;

            double minX = Math.Max(a.Min.X, b.Min.X);
            double minY = Math.Max(a.Min.Y, b.Min.Y);
            double minZ = Math.Max(a.Min.Z, b.Min.Z);
            double maxX = Math.Min(a.Max.X, b.Max.X);
            double maxY = Math.Min(a.Max.Y, b.Max.Y);
            double maxZ = Math.Min(a.Max.Z, b.Max.Z);

            if (minX > maxX || minY > maxY || minZ > maxZ)
                return BoundingBox.Empty;

            return new BoundingBox(new Point3d(minX, minY, minZ), new Point3d(maxX, maxY, maxZ));
        }

        #endregion
    }
}
