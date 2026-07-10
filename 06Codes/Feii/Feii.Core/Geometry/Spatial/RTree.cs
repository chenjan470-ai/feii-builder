using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Spatial
{
    /// <summary>
    /// R树节点
    /// </summary>
    internal class RTreeNode
    {
        public BoundingBox MBR;
        public List<(BoundingBox Bbox, int Id)> Entries = new();
        public List<RTreeNode> Children = new();
        public bool IsLeaf => Children.Count == 0;

        public void Dispose()
        {
            foreach (var child in Children)
                child?.Dispose();
        }
    }

    /// <summary>
    /// R树空间索引
    /// 对标 Rhino.Geometry.RTree
    /// 基于R-Tree (Guttman, 1984) 实现，用于高效的范围查询和空间索引
    /// </summary>
    public class RTree : IDisposable
    {
        private RTreeNode? _root;
        private readonly List<(BoundingBox Bbox, int Id)> _allEntries = new();
        private bool _disposed;
        private readonly int _maxEntries;
        private readonly int _minEntries;

        /// <summary>索引中的条目数量</summary>
        public int Count => _allEntries.Count;

        /// <summary>默认最大条目数</summary>
        public const int DefaultMaxEntries = 16;

        /// <summary>默认最小条目数</summary>
        public const int DefaultMinEntries = 4;

        public RTree(int maxEntries = DefaultMaxEntries, int minEntries = DefaultMinEntries)
        {
            _maxEntries = maxEntries;
            _minEntries = Math.Max(1, minEntries);
        }

        /// <summary>
        /// 插入包围盒和关联ID
        /// </summary>
        /// <param name="bbox">包围盒</param>
        /// <param name="id">关联ID</param>
        /// <returns>操作结果</returns>
        public VoidResult Insert(BoundingBox bbox, int id)
        {
            if (!bbox.IsValid)
                return VoidResult.Failure("RTree.InvalidBBox", "包围盒无效", "RTree");

            var entry = (bbox, id);
            _allEntries.Add(entry);

            if (_root == null)
                _root = new RTreeNode();

            var newNode = InsertIntoNode(_root, entry);

            if (newNode != null)
            {
                var newRoot = new RTreeNode();
                newRoot.Children.Add(_root);
                newRoot.Children.Add(newNode);
                newRoot.MBR = _root.MBR.Union(newNode.MBR);
                _root = newRoot;
            }

            UpdateMBR(_root);
            return VoidResult.Success();
        }

        /// <summary>
        /// 删除指定ID的条目
        /// 使用标准R-Tree删除算法，包含下溢处理和节点合并
        /// </summary>
        /// <param name="id">要删除的条目ID</param>
        /// <returns>是否成功删除</returns>
        public bool Remove(int id)
        {
            // 先找到条目的包围盒（在删除前保存）
            BoundingBox? targetBbox = null;
            int foundIndex = -1;
            for (int i = _allEntries.Count - 1; i >= 0; i--)
            {
                if (_allEntries[i].Id == id)
                {
                    targetBbox = _allEntries[i].Bbox;
                    foundIndex = i;
                    break;
                }
            }

            if (foundIndex < 0) return false;

            // 从全局列表中移除
            _allEntries.RemoveAt(foundIndex);

            if (_root == null) return true;

            // 使用标准R-Tree删除算法
            var orphanedEntries = new List<(BoundingBox Bbox, int Id)>();
            bool removed = RemoveFromTree(_root, id, targetBbox, orphanedEntries);

            if (!removed)
            {
                // 如果树中没找到，需要重建（保守处理）
                Rebuild();
                return true;
            }

            // 处理孤儿节点中的条目：重新插入
            foreach (var entry in orphanedEntries)
            {
                Insert(entry.Bbox, entry.Id);
            }

            // 如果根节点只有一个子节点，使该子节点成为新根
            if (_root != null && !_root.IsLeaf && _root.Children.Count == 1)
            {
                var oldRoot = _root;
                _root = _root.Children[0];
                oldRoot.Dispose();
            }

            // 如果根节点为空，清空树
            if (_root != null && _root.IsLeaf && _root.Entries.Count == 0)
            {
                _root.Dispose();
                _root = null;
            }

            return true;
        }

        /// <summary>
        /// 从树中删除指定ID的条目（递归）
        /// </summary>
        /// <param name="node">当前节点</param>
        /// <param name="id">要删除的ID</param>
        /// <param name="targetBbox">目标条目的包围盒（用于路径搜索）</param>
        /// <param name="orphanedEntries">下溢节点中被移除的条目列表</param>
        /// <returns>是否找到并删除</returns>
        private bool RemoveFromTree(RTreeNode node, int id, BoundingBox? targetBbox, List<(BoundingBox Bbox, int Id)> orphanedEntries)
        {
            if (node.IsLeaf)
            {
                // 在叶节点中查找并删除
                for (int i = 0; i < node.Entries.Count; i++)
                {
                    if (node.Entries[i].Id == id)
                    {
                        node.Entries.RemoveAt(i);
                        node.MBR = ComputeMBR(node.Entries);
                        return true;
                    }
                }
                return false;
            }

            // 在子节点中递归查找
            for (int i = 0; i < node.Children.Count; i++)
            {
                var child = node.Children[i];

                // 检查子节点的MBR是否可能包含目标条目
                bool shouldCheck = targetBbox == null || Intersects(child.MBR, targetBbox.Value);

                if (shouldCheck)
                {
                    bool removed = RemoveFromTree(child, id, targetBbox, orphanedEntries);

                    if (removed)
                    {
                        // 处理子节点下溢
                        if (child.IsLeaf && child.Entries.Count < _minEntries)
                        {
                            // 将叶节点的条目移到孤儿列表
                            orphanedEntries.AddRange(child.Entries);
                            node.Children.RemoveAt(i);
                        }
                        else if (!child.IsLeaf && child.Children.Count < _minEntries)
                        {
                            // 将内部节点的所有条目递归收集到孤儿列表
                            CollectEntriesFromNode(child, orphanedEntries);
                            node.Children.RemoveAt(i);
                        }

                        // 更新当前节点的MBR
                        node.MBR = ComputeMBR(node.Children);
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 从节点及其子节点收集所有条目
        /// </summary>
        private void CollectEntriesFromNode(RTreeNode node, List<(BoundingBox Bbox, int Id)> entries)
        {
            if (node.IsLeaf)
            {
                entries.AddRange(node.Entries);
            }
            else
            {
                foreach (var child in node.Children)
                {
                    CollectEntriesFromNode(child, entries);
                }
            }
            node.Dispose();
        }

        /// <summary>
        /// 按包围盒搜索
        /// </summary>
        /// <param name="bbox">查询包围盒</param>
        /// <returns>相交的ID列表</returns>
        public List<int> Search(BoundingBox bbox)
        {
            var results = new List<int>();

            if (_root == null || _allEntries.Count == 0)
            {
                foreach (var entry in _allEntries)
                {
                    if (Intersects(entry.Bbox, bbox))
                        results.Add(entry.Id);
                }
                return results;
            }

            SearchNode(_root, bbox, results);
            return results;
        }

        /// <summary>
        /// 搜索与指定包围盒重叠的所有条目
        /// </summary>
        /// <param name="bbox">查询包围盒</param>
        /// <returns>重叠的ID列表</returns>
        public List<int> SearchOverlaps(BoundingBox bbox) => Search(bbox);

        /// <summary>
        /// 搜索距离指定点最近的条目
        /// 使用R-Tree结构进行剪枝的最近邻搜索，基于优先队列（按MBR到查询点的最小距离排序）
        /// </summary>
        /// <param name="point">查询点</param>
        /// <param name="maxDistance">最大搜索距离</param>
        /// <returns>最近的ID列表（按距离排序）</returns>
        public List<int> SearchNearest(Point3d point, double maxDistance = double.MaxValue)
        {
            var results = new List<(double Dist, int Id)>();
            double maxDist2 = maxDistance * maxDistance;

            if (_root == null || _allEntries.Count == 0)
                return results.Select(r => r.Id).ToList();

            // 使用优先队列（最小堆），按节点MBR到查询点的最小距离排序
            var pq = new PriorityQueue<RTreeNode, double>();
            double rootDist2 = DistancePointToBoxSquared(point, _root.MBR);
            if (rootDist2 > maxDist2)
                return results.Select(r => r.Id).ToList();

            pq.Enqueue(_root, rootDist2);

            while (pq.Count > 0)
            {
                var node = pq.Dequeue();

                if (node.IsLeaf)
                {
                    foreach (var entry in node.Entries)
                    {
                        double dist2 = DistancePointToBoxSquared(point, entry.Bbox);
                        if (dist2 <= maxDist2)
                            results.Add((dist2, entry.Id));
                    }
                }
                else
                {
                    foreach (var child in node.Children)
                    {
                        double childDist2 = DistancePointToBoxSquared(point, child.MBR);
                        // 剪枝：如果子节点MBR的最小距离已经超过当前最大允许距离，跳过
                        if (childDist2 <= maxDist2)
                            pq.Enqueue(child, childDist2);
                    }
                }
            }

            results.Sort((a, b) => a.Dist.CompareTo(b.Dist));
            return results.Select(r => r.Id).ToList();
        }

        /// <summary>
        /// 射线查询：返回所有与射线相交的包围盒条目ID
        /// 使用射线-AABB相交测试进行剪枝，递归遍历R-Tree节点
        /// </summary>
        /// <param name="ray">查询射线</param>
        /// <param name="maxDistance">射线最大有效距离，默认无限制</param>
        /// <returns>与射线相交的条目ID列表</returns>
        public List<int> Raycast(Ray3d ray, double maxDistance = double.MaxValue)
        {
            var results = new List<int>();

            if (_root == null || _allEntries.Count == 0)
                return results;

            RaycastNode(_root, ray, maxDistance, results);
            return results;
        }

        /// <summary>
        /// 查找距离射线最近的条目
        /// 使用优先队列按射线到MBR的最近距离排序，首个叶节点命中即为最近
        /// </summary>
        /// <param name="ray">查询射线</param>
        /// <param name="maxDistance">射线最大有效距离，默认无限制</param>
        /// <returns>命中结果（ID和沿射线距离）；未命中返回(-1, double.MaxValue)</returns>
        public (int Id, double Distance) ClosestRayIntersection(Ray3d ray, double maxDistance = double.MaxValue)
        {
            if (_root == null || _allEntries.Count == 0)
                return (-1, double.MaxValue);

            // 使用优先队列按射线到MBR的最近距离排序
            var pq = new PriorityQueue<RTreeNode, double>();
            if (!RayBoxIntersect(ray, _root.MBR, maxDistance, out double rootT))
                return (-1, double.MaxValue);

            pq.Enqueue(_root, rootT);

            while (pq.Count > 0)
            {
                var node = pq.Dequeue();

                if (node.IsLeaf)
                {
                    // 叶节点：检查每个条目，返回第一个命中的（优先队列保证最近性）
                    double bestT = double.MaxValue;
                    int bestId = -1;
                    foreach (var entry in node.Entries)
                    {
                        if (RayBoxIntersect(ray, entry.Bbox, maxDistance, out double entryT) && entryT < bestT)
                        {
                            bestT = entryT;
                            bestId = entry.Id;
                        }
                    }
                    if (bestId >= 0)
                        return (bestId, bestT);
                }
                else
                {
                    foreach (var child in node.Children)
                    {
                        if (RayBoxIntersect(ray, child.MBR, maxDistance, out double childT))
                            pq.Enqueue(child, childT);
                    }
                }
            }

            return (-1, double.MaxValue);
        }

        /// <summary>
        /// 清空R树
        /// </summary>
        public void Clear()
        {
            _root?.Dispose();
            _root = null;
            _allEntries.Clear();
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

        private RTreeNode? InsertIntoNode(RTreeNode node, (BoundingBox Bbox, int Id) entry)
        {
            if (node.IsLeaf)
            {
                node.Entries.Add(entry);
                node.MBR = node.MBR.Union(entry.Bbox);

                if (node.Entries.Count > _maxEntries)
                    return SplitNode(node);

                return null;
            }

            int bestChild = ChooseSubtree(node, entry.Bbox);
            var newNode = InsertIntoNode(node.Children[bestChild], entry);

            node.MBR = node.MBR.Union(entry.Bbox);

            if (newNode != null)
            {
                node.Children.Add(newNode);
                node.MBR = node.MBR.Union(newNode.MBR);

                if (node.Children.Count > _maxEntries)
                    return SplitNode(node);
            }

            return null;
        }

        private static int ChooseSubtree(RTreeNode node, BoundingBox bbox)
        {
            if (node.IsLeaf) return 0;

            double minEnlargement = double.MaxValue;
            int bestChild = 0;

            for (int i = 0; i < node.Children.Count; i++)
            {
                var child = node.Children[i];
                double enlargement = ComputeEnlargement(child.MBR, bbox) - ComputeArea(child.MBR);
                if (enlargement < minEnlargement)
                {
                    minEnlargement = enlargement;
                    bestChild = i;
                }
            }

            return bestChild;
        }

        private static double ComputeEnlargement(BoundingBox existing, BoundingBox newBox)
        {
            var union = existing.Union(newBox);
            return union.Area - ComputeArea(existing);
        }

        private static double ComputeArea(BoundingBox box)
        {
            double x = box.Max.X - box.Min.X;
            double y = box.Max.Y - box.Min.Y;
            double z = box.Max.Z - box.Min.Z;
            if (x <= 0 || y <= 0 || z <= 0) return 0;
            return 2 * (x * y + y * z + z * x);
        }

        private RTreeNode? SplitNode(RTreeNode node)
        {
            return node.IsLeaf ? SplitLeafNode(node) : SplitInternalNode(node);
        }

        /// <summary>
        /// R*-Tree风格的叶节点分裂算法
        /// 对每个轴（X, Y, Z）尝试分裂，选择最小重叠或最小总面积的方案
        /// </summary>
        private RTreeNode? SplitLeafNode(RTreeNode node)
        {
            int m = node.Entries.Count;
            var originalEntries = new List<(BoundingBox Bbox, int Id)>(node.Entries);

            // 记录最佳分裂方案
            double bestOverlap = double.MaxValue;
            double bestArea = double.MaxValue;
            int bestAxis = 0;
            int bestSplitIdx = (m + 1) / 2;

            // 对每个轴（X=0, Y=1, Z=2）尝试分裂
            for (int axis = 0; axis < 3; axis++)
            {
                // 按当前轴的中心点排序
                var sortedEntries = new List<(BoundingBox Bbox, int Id)>(originalEntries);
                sortedEntries.Sort((a, b) =>
                {
                    double centerA = GetCenterByAxis(a.Bbox, axis);
                    double centerB = GetCenterByAxis(b.Bbox, axis);
                    return centerA.CompareTo(centerB);
                });

                // 尝试所有可能的分裂位置
                for (int i = _minEntries; i <= m - _minEntries; i++)
                {
                    var group1 = sortedEntries.GetRange(0, i);
                    var group2 = sortedEntries.GetRange(i, m - i);

                    var mbr1 = ComputeMBR(group1);
                    var mbr2 = ComputeMBR(group2);

                    double overlap = ComputeOverlap(mbr1, mbr2);
                    double area = ComputeArea(mbr1) + ComputeArea(mbr2);

                    // 选择最小重叠，如果重叠相等则选择最小总面积
                    if (overlap < bestOverlap || (overlap == bestOverlap && area < bestArea))
                    {
                        bestOverlap = overlap;
                        bestArea = area;
                        bestAxis = axis;
                        bestSplitIdx = i;
                    }
                }
            }

            // 使用最佳方案进行分裂
            node.Entries.Sort((a, b) =>
            {
                double centerA = GetCenterByAxis(a.Bbox, bestAxis);
                double centerB = GetCenterByAxis(b.Bbox, bestAxis);
                return centerA.CompareTo(centerB);
            });

            var newNode = new RTreeNode();
            newNode.Entries = node.Entries.GetRange(bestSplitIdx, m - bestSplitIdx);
            node.Entries = node.Entries.GetRange(0, bestSplitIdx);
            node.MBR = ComputeMBR(node.Entries);
            newNode.MBR = ComputeMBR(newNode.Entries);

            return newNode;
        }

        /// <summary>
        /// R*-Tree风格的内部节点分裂算法
        /// 对每个轴（X, Y, Z）尝试分裂，选择最小重叠或最小总面积的方案
        /// </summary>
        private RTreeNode? SplitInternalNode(RTreeNode node)
        {
            int m = node.Children.Count;
            var originalChildren = new List<RTreeNode>(node.Children);

            // 记录最佳分裂方案
            double bestOverlap = double.MaxValue;
            double bestArea = double.MaxValue;
            int bestAxis = 0;
            int bestSplitIdx = (m + 1) / 2;

            // 对每个轴（X=0, Y=1, Z=2）尝试分裂
            for (int axis = 0; axis < 3; axis++)
            {
                // 按当前轴的中心点排序
                var sortedChildren = new List<RTreeNode>(originalChildren);
                sortedChildren.Sort((a, b) =>
                {
                    double centerA = GetCenterByAxis(a.MBR, axis);
                    double centerB = GetCenterByAxis(b.MBR, axis);
                    return centerA.CompareTo(centerB);
                });

                // 尝试所有可能的分裂位置
                for (int i = _minEntries; i <= m - _minEntries; i++)
                {
                    var group1 = sortedChildren.GetRange(0, i);
                    var group2 = sortedChildren.GetRange(i, m - i);

                    var mbr1 = ComputeMBR(group1);
                    var mbr2 = ComputeMBR(group2);

                    double overlap = ComputeOverlap(mbr1, mbr2);
                    double area = ComputeArea(mbr1) + ComputeArea(mbr2);

                    // 选择最小重叠，如果重叠相等则选择最小总面积
                    if (overlap < bestOverlap || (overlap == bestOverlap && area < bestArea))
                    {
                        bestOverlap = overlap;
                        bestArea = area;
                        bestAxis = axis;
                        bestSplitIdx = i;
                    }
                }
            }

            // 使用最佳方案进行分裂
            node.Children.Sort((a, b) =>
            {
                double centerA = GetCenterByAxis(a.MBR, bestAxis);
                double centerB = GetCenterByAxis(b.MBR, bestAxis);
                return centerA.CompareTo(centerB);
            });

            var newNode = new RTreeNode();
            newNode.Children = node.Children.GetRange(bestSplitIdx, m - bestSplitIdx);
            node.Children = node.Children.GetRange(0, bestSplitIdx);
            node.MBR = ComputeMBR(node.Children);
            newNode.MBR = ComputeMBR(newNode.Children);

            return newNode;
        }

        /// <summary>
        /// 根据轴索引获取包围盒中心点坐标
        /// </summary>
        private static double GetCenterByAxis(BoundingBox bbox, int axis)
        {
            return axis == 0 ? (bbox.Min.X + bbox.Max.X) / 2
                 : axis == 1 ? (bbox.Min.Y + bbox.Max.Y) / 2
                 : (bbox.Min.Z + bbox.Max.Z) / 2;
        }

        /// <summary>
        /// 计算两个包围盒的重叠面积（3D）
        /// </summary>
        private static double ComputeOverlap(BoundingBox a, BoundingBox b)
        {
            double overlapX = Math.Max(0, Math.Min(a.Max.X, b.Max.X) - Math.Max(a.Min.X, b.Min.X));
            double overlapY = Math.Max(0, Math.Min(a.Max.Y, b.Max.Y) - Math.Max(a.Min.Y, b.Min.Y));
            double overlapZ = Math.Max(0, Math.Min(a.Max.Z, b.Max.Z) - Math.Max(a.Min.Z, b.Min.Z));

            if (overlapX <= 0 || overlapY <= 0 || overlapZ <= 0) return 0;
            return overlapX * overlapY * overlapZ;
        }

        private static BoundingBox ComputeMBR(List<(BoundingBox Bbox, int Id)> entries)
        {
            if (entries.Count == 0) return BoundingBox.Empty;
            BoundingBox mbr = entries[0].Bbox;
            for (int i = 1; i < entries.Count; i++)
                mbr = mbr.Union(entries[i].Bbox);
            return mbr;
        }

        private static BoundingBox ComputeMBR(List<RTreeNode> nodes)
        {
            if (nodes.Count == 0) return BoundingBox.Empty;
            BoundingBox mbr = nodes[0].MBR;
            for (int i = 1; i < nodes.Count; i++)
                mbr = mbr.Union(nodes[i].MBR);
            return mbr;
        }

        private static void UpdateMBR(RTreeNode node)
        {
            node.MBR = node.IsLeaf ? ComputeMBR(node.Entries) : ComputeMBR(node.Children);
        }

        private static void SearchNode(RTreeNode node, BoundingBox bbox, List<int> results)
        {
            if (!Intersects(node.MBR, bbox)) return;

            if (node.IsLeaf)
            {
                foreach (var entry in node.Entries)
                {
                    if (Intersects(entry.Bbox, bbox))
                        results.Add(entry.Id);
                }
            }
            else
            {
                foreach (var child in node.Children)
                    SearchNode(child, bbox, results);
            }
        }

        private static bool Intersects(BoundingBox a, BoundingBox b)
        {
            return a.Min.X <= b.Max.X && a.Max.X >= b.Min.X &&
                   a.Min.Y <= b.Max.Y && a.Max.Y >= b.Min.Y &&
                   a.Min.Z <= b.Max.Z && a.Max.Z >= b.Min.Z;
        }

        private void Rebuild()
        {
            _root?.Dispose();
            _root = null;

            var entries = new List<(BoundingBox Bbox, int Id)>(_allEntries);
            _allEntries.Clear();

            foreach (var entry in entries)
                Insert(entry.Bbox, entry.Id);
        }

        private static double DistancePointToBoxSquared(Point3d point, BoundingBox box)
        {
            double dx = Math.Max(0, Math.Max(box.Min.X - point.X, point.X - box.Max.X));
            double dy = Math.Max(0, Math.Max(box.Min.Y - point.Y, point.Y - box.Max.Y));
            double dz = Math.Max(0, Math.Max(box.Min.Z - point.Z, point.Z - box.Max.Z));
            return dx * dx + dy * dy + dz * dz;
        }

        /// <summary>
        /// 递归射线遍历：收集所有与射线相交的条目
        /// </summary>
        private void RaycastNode(RTreeNode node, Ray3d ray, double maxDistance, List<int> results)
        {
            // 射线-AABB剪枝：跳过不相交的节点
            if (!RayBoxIntersect(ray, node.MBR, maxDistance, out _))
                return;

            if (node.IsLeaf)
            {
                foreach (var entry in node.Entries)
                {
                    if (RayBoxIntersect(ray, entry.Bbox, maxDistance, out _))
                        results.Add(entry.Id);
                }
            }
            else
            {
                foreach (var child in node.Children)
                    RaycastNode(child, ray, maxDistance, results);
            }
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

            return tMin <= maxDistance;
        }

        #endregion
    }
}
