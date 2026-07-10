using Feii.Core.Geometry.Advanced;
using Feii.Core.Geometry.Spatial;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 点云
    /// 对标 Rhino.Geometry.PointCloud
    /// </summary>
    public class PointCloud : GeometryBase
    {
        private readonly List<Point3d> _points = [];
        private readonly List<Vector3d> _normals = [];
        private readonly List<System.Drawing.Color> _colors = [];
        private readonly List<double> _values = [];

        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.PointSet;

        /// <summary>点数量</summary>
        public int Count => _points.Count;

        /// <summary>点集合</summary>
        public IReadOnlyList<Point3d> Points => _points;

        /// <summary>法向量集合</summary>
        public IReadOnlyList<Vector3d> Normals => _normals;

        /// <summary>颜色集合</summary>
        public IReadOnlyList<System.Drawing.Color> Colors => _colors;

        /// <summary>标量值集合</summary>
        public IReadOnlyList<double> Values => _values;

        /// <summary>是否包含法向量</summary>
        public bool HasNormals => _normals.Count == _points.Count && _normals.Count > 0;

        /// <summary>是否包含颜色</summary>
        public bool HasColors => _colors.Count == _points.Count && _colors.Count > 0;

        /// <summary>是否包含标量值</summary>
        public bool HasValues => _values.Count == _points.Count && _values.Count > 0;

        /// <summary>按索引访问点云项</summary>
        public PointCloudItem Item(int index) => new(this, index);

        /// <summary>获取指定索引的点</summary>
        public Point3d GetPoint(int index) => _points[index];

        public PointCloud() { }

        public PointCloud(IEnumerable<Point3d> points) { _points.AddRange(points); }

        /// <summary>
        /// 添加点
        /// </summary>
        /// <param name="point">点位置</param>
        /// <returns>点索引</returns>
        public int Add(Point3d point) { _points.Add(point); return _points.Count - 1; }

        /// <summary>
        /// 添加带法向量的点
        /// </summary>
        public int Add(Point3d point, Vector3d normal)
        {
            _points.Add(point);
            _normals.Add(normal);
            return _points.Count - 1;
        }

        /// <summary>
        /// 添加带颜色的点
        /// </summary>
        public int Add(Point3d point, System.Drawing.Color color)
        {
            _points.Add(point);
            _colors.Add(color);
            return _points.Count - 1;
        }

        /// <summary>
        /// 添加带法向量和颜色的点
        /// </summary>
        public int Add(Point3d point, Vector3d normal, System.Drawing.Color color)
        {
            _points.Add(point);
            _normals.Add(normal);
            _colors.Add(color);
            return _points.Count - 1;
        }

        /// <summary>
        /// 批量添加点
        /// </summary>
        public int AddRange(IEnumerable<Point3d> points) { _points.AddRange(points); return _points.Count; }

        /// <summary>
        /// 移除指定索引的点
        /// </summary>
        public void RemoveAt(int index)
        {
            if (index < 0 || index >= _points.Count) return;
            _points.RemoveAt(index);
            if (_normals.Count == _points.Count + 1) _normals.RemoveAt(index);
            if (_colors.Count == _points.Count + 1) _colors.RemoveAt(index);
            if (_values.Count == _points.Count + 1) _values.RemoveAt(index);
        }

        /// <summary>
        /// 查找距离给定点最近的点
        /// </summary>
        /// <param name="testPoint">测试点</param>
        /// <returns>最近点索引，-1表示未找到</returns>
        public int ClosestPoint(Point3d testPoint)
        {
            if (_points.Count == 0) return -1;
            int closest = -1;
            double minDist = double.MaxValue;
            for (int i = 0; i < _points.Count; i++)
            {
                double dist = _points[i].DistanceToSquared(testPoint);
                if (dist < minDist) { minDist = dist; closest = i; }
            }
            return closest;
        }

        /// <summary>
        /// 查找距离给定点最近的N个点
        /// </summary>
        /// <param name="testPoint">测试点</param>
        /// <param name="count">查找数量</param>
        /// <returns>按距离排序的索引数组</returns>
        public int[] ClosestPoints(Point3d testPoint, int count)
        {
            if (_points.Count == 0) return [];
            count = Math.Min(count, _points.Count);
            var distances = new (int index, double dist)[_points.Count];
            for (int i = 0; i < _points.Count; i++)
                distances[i] = (i, _points[i].DistanceToSquared(testPoint));
            Array.Sort(distances, (a, b) => a.dist.CompareTo(b.dist));
            var result = new int[count];
            for (int i = 0; i < count; i++) result[i] = distances[i].index;
            return result;
        }

        internal void SetPoint(int index, Point3d value)
        {
            if (index >= 0 && index < _points.Count) _points[index] = value;
        }

        internal void SetNormal(int index, Vector3d value)
        {
            if (index >= 0 && index < _points.Count)
            {
                while (_normals.Count < _points.Count) _normals.Add(Vector3d.Unset);
                if (index < _normals.Count) _normals[index] = value;
            }
        }

        internal void SetColor(int index, System.Drawing.Color value)
        {
            if (index >= 0 && index < _points.Count)
            {
                while (_colors.Count < _points.Count) _colors.Add(System.Drawing.Color.White);
                if (index < _colors.Count) _colors[index] = value;
            }
        }

        internal void SetValue(int index, double value)
        {
            if (index >= 0 && index < _points.Count)
            {
                while (_values.Count < _points.Count) _values.Add(0.0);
                if (index < _values.Count) _values[index] = value;
            }
        }

        public override bool Transform(Transform xform)
        {
            // 大规模点云使用GPU加速顶点变换
            if (GeometryAccelerationService.Instance.IsVertexTransformAvailable && _points.Count >= 1000)
            {
                var points = new Point3d[_points.Count];
                for (int i = 0; i < _points.Count; i++) points[i] = _points[i];

                var result = GeometryAccelerationService.Instance.TryTransformVertices(points, xform);
                if (result != null && !result.IsFailed && result.Value != null)
                {
                    var transformed = result.Value;
                    for (int i = 0; i < _points.Count; i++) _points[i] = transformed[i];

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
            for (int i = 0; i < _points.Count; i++) { var p = _points[i]; p.Transform(xform); _points[i] = p; }
            for (int i = 0; i < _normals.Count; i++) { var n = _normals[i]; n.Transform(xform); _normals[i] = n; }
            return true;
        }

        public override BoundingBox GetBoundingBox(bool accurate) =>
            _points.Count > 0 ? new BoundingBox(_points.ToArray().AsSpan()) : BoundingBox.Unset;

        public override GeometryBase Duplicate()
        {
            var pc = new PointCloud();
            pc.AddRange(_points);
            return pc;
        }

        /// <summary>
        /// 体素下采样
        /// 将空间划分为体素网格，每个体素内的点取质心作为代表点
        /// 同时保留法线（取平均后归一化）、颜色（取平均）和标量值（取平均）
        /// 参考Open3D VoxelDownSample：使用体素网格哈希实现O(n)复杂度
        /// </summary>
        /// <param name="voxelSize">体素边长</param>
        /// <returns>下采样后的点云</returns>
        public PointCloud VoxelDownSample(double voxelSize)
        {
            if (voxelSize <= 0)
                throw new ArgumentOutOfRangeException(nameof(voxelSize), "体素大小必须 > 0");

            var voxelMap = new Dictionary<(int, int, int), List<int>>();
            for (int i = 0; i < _points.Count; i++)
            {
                var p = _points[i];
                var key = ((int)Math.Floor(p.X / voxelSize), (int)Math.Floor(p.Y / voxelSize), (int)Math.Floor(p.Z / voxelSize));
                if (!voxelMap.TryGetValue(key, out var indices))
                {
                    indices = [];
                    voxelMap[key] = indices;
                }
                indices.Add(i);
            }

            bool hasNormals = _normals.Count > 0;
            bool hasColors = _colors.Count > 0;
            bool hasValues = _values.Count > 0;

            var result = new PointCloud();
            foreach (var kvp in voxelMap)
            {
                int count = kvp.Value.Count;
                double sumX = 0, sumY = 0, sumZ = 0;
                foreach (var idx in kvp.Value)
                {
                    sumX += _points[idx].X;
                    sumY += _points[idx].Y;
                    sumZ += _points[idx].Z;
                }
                var centroid = new Point3d(sumX / count, sumY / count, sumZ / count);

                // 法线：取平均后归一化
                Vector3d? normal = null;
                if (hasNormals)
                {
                    double nx = 0, ny = 0, nz = 0;
                    foreach (var idx in kvp.Value)
                    {
                        nx += _normals[idx].X;
                        ny += _normals[idx].Y;
                        nz += _normals[idx].Z;
                    }
                    var len = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    if (len > 1e-10)
                        normal = new Vector3d(nx / len, ny / len, nz / len);
                }

                // 颜色：取平均
                System.Drawing.Color? color = null;
                if (hasColors)
                {
                    double r = 0, g = 0, b = 0;
                    foreach (var idx in kvp.Value)
                    {
                        r += _colors[idx].R;
                        g += _colors[idx].G;
                        b += _colors[idx].B;
                    }
                    color = System.Drawing.Color.FromArgb(
                        (int)(r / count), (int)(g / count), (int)(b / count));
                }

                // 标量值：取平均
                double? value = null;
                if (hasValues)
                {
                    double sum = 0;
                    foreach (var idx in kvp.Value)
                        sum += _values[idx];
                    value = sum / count;
                }

                // 添加点（根据可用属性选择合适的重载）
                if (normal.HasValue && color.HasValue)
                    result.Add(centroid, normal.Value, color.Value);
                else if (normal.HasValue)
                    result.Add(centroid, normal.Value);
                else
                    result.Add(centroid);

                // 设置标量值
                if (value.HasValue)
                {
                    var lastIdx = result.Count - 1;
                    while (result._values.Count <= lastIdx)
                        result._values.Add(0);
                    result._values[lastIdx] = value.Value;
                }
            }

            return result;
        }

        public PointCloud UniformDownSample(int everyKPoints)
        {
            if (everyKPoints < 1)
                throw new ArgumentOutOfRangeException(nameof(everyKPoints), "采样间隔必须 >= 1");

            var result = new PointCloud();
            for (int i = 0; i < _points.Count; i += everyKPoints)
            {
                if (_normals.Count > i && _colors.Count > i)
                    result.Add(_points[i], _normals[i], _colors[i]);
                else if (_normals.Count > i)
                    result.Add(_points[i], _normals[i]);
                else
                    result.Add(_points[i]);
            }

            return result;
        }

        public PointCloud RemoveRadiusOutliers(int minNeighbors, double radius)
        {
            if (minNeighbors < 1)
                throw new ArgumentOutOfRangeException(nameof(minNeighbors), "最小邻居数必须 >= 1");
            if (radius <= 0)
                throw new ArgumentOutOfRangeException(nameof(radius), "半径必须 > 0");

            var keepIndices = new List<int>();

            // 大规模点云使用GPU距离矩阵加速
            if (GeometryAccelerationService.Instance.IsDistanceMatrixAvailable && _points.Count >= 500)
            {
                var pointsArray = _points.ToArray();
                var distResult = GeometryAccelerationService.Instance.TryComputeDistanceMatrix(pointsArray);
                if (distResult != null && !distResult.IsFailed && distResult.Value != null)
                {
                    var distMatrix = distResult.Value;
                    int n = _points.Count;
                    for (int i = 0; i < n; i++)
                    {
                        int neighborCount = 0;
                        int baseIdx = i * n;
                        for (int j = 0; j < n; j++)
                        {
                            if (i == j) continue;
                            if (distMatrix[baseIdx + j] <= radius)
                            {
                                neighborCount++;
                                if (neighborCount >= minNeighbors) break;
                            }
                        }
                        if (neighborCount >= minNeighbors)
                            keepIndices.Add(i);
                    }
                    return FilterByIndices(keepIndices);
                }
            }

            // CPU路径：使用KDTree空间索引加速，O(n log n)替代O(n²)暴力搜索
            // 参考Open3D的RadiusSearch实现思路
            using (var kdtree = new KDTree())
            {
                for (int i = 0; i < _points.Count; i++)
                    kdtree.Insert(_points[i], i);
                kdtree.Build();

                for (int i = 0; i < _points.Count; i++)
                {
                    var neighbors = kdtree.RangeSearch(_points[i], radius);
                    if (neighbors.Count - 1 >= minNeighbors) // 减1排除自身
                        keepIndices.Add(i);
                }
            }

            return FilterByIndices(keepIndices);
        }

        public PointCloud RemoveStatisticalOutliers(int minNeighbors, double stdRatio)
        {
            if (minNeighbors < 1)
                throw new ArgumentOutOfRangeException(nameof(minNeighbors), "最小邻居数必须 >= 1");
            if (stdRatio <= 0)
                throw new ArgumentOutOfRangeException(nameof(stdRatio), "标准差比率必须 > 0");

            int k = Math.Min(minNeighbors, _points.Count - 1);
            var avgDistances = new double[_points.Count];

            // 大规模点云使用GPU距离矩阵加速
            if (GeometryAccelerationService.Instance.IsDistanceMatrixAvailable && _points.Count >= 500)
            {
                var pointsArray = _points.ToArray();
                var distResult = GeometryAccelerationService.Instance.TryComputeDistanceMatrix(pointsArray);
                if (distResult != null && !distResult.IsFailed && distResult.Value != null)
                {
                    var distMatrix = distResult.Value;
                    int n = _points.Count;

                    for (int i = 0; i < n; i++)
                    {
                        var row = new double[n];
                        int baseIdx = i * n;
                        for (int j = 0; j < n; j++)
                            row[j] = distMatrix[baseIdx + j];

                        Array.Sort(row);
                        double sum = 0;
                        for (int m = 1; m <= k && m < n; m++)
                            sum += row[m];
                        avgDistances[i] = sum / k;
                    }

                    double globalMean = 0;
                    foreach (var d in avgDistances) globalMean += d;
                    globalMean /= n;

                    double variance = 0;
                    foreach (var d in avgDistances) variance += (d - globalMean) * (d - globalMean);
                    variance /= n;
                    double stdDev = Math.Sqrt(variance);

                    double threshold = globalMean + stdRatio * stdDev;
                    var keepIndices = new List<int>();
                    for (int i = 0; i < n; i++)
                    {
                        if (avgDistances[i] <= threshold)
                            keepIndices.Add(i);
                    }
                    return FilterByIndices(keepIndices);
                }
            }

            // CPU路径：使用KDTree空间索引加速KNN查询，O(n k log n)替代O(n²)暴力搜索
            // 参考Open3D的StatisticalOutlierRemoval实现思路
            using (var kdtree = new KDTree())
            {
                for (int i = 0; i < _points.Count; i++)
                    kdtree.Insert(_points[i], i);
                kdtree.Build();

                for (int i = 0; i < _points.Count; i++)
                {
                    var knnIds = kdtree.KNearest(_points[i], k + 1); // +1包含自身
                    double sum = 0;
                    int count = 0;
                    for (int m = 0; m < knnIds.Count; m++)
                    {
                        if (knnIds[m] != i) // 排除自身
                        {
                            var dx = _points[i].X - _points[knnIds[m]].X;
                            var dy = _points[i].Y - _points[knnIds[m]].Y;
                            var dz = _points[i].Z - _points[knnIds[m]].Z;
                            sum += Math.Sqrt(dx * dx + dy * dy + dz * dz);
                            count++;
                        }
                        if (count >= k) break;
                    }
                    avgDistances[i] = count > 0 ? sum / count : 0;
                }
            }

            // 统计阈值计算
            {
                double globalMean = 0;
                foreach (var d in avgDistances) globalMean += d;
                globalMean /= _points.Count;

                double variance = 0;
                foreach (var d in avgDistances) variance += (d - globalMean) * (d - globalMean);
                variance /= _points.Count;
                double stdDev = Math.Sqrt(variance);

                double threshold = globalMean + stdRatio * stdDev;
                var keepIndices = new List<int>();
                for (int i = 0; i < _points.Count; i++)
                {
                    if (avgDistances[i] <= threshold)
                        keepIndices.Add(i);
                }

                return FilterByIndices(keepIndices);
            }
        }

        private PointCloud FilterByIndices(List<int> indices)
        {
            var result = new PointCloud();
            foreach (var i in indices)
            {
                var p = _points[i];
                var n = _normals.Count > i ? _normals[i] : (Vector3d?)null;
                var c = _colors.Count > i ? _colors[i] : (System.Drawing.Color?)null;

                if (n.HasValue && c.HasValue)
                    result.Add(p, n.Value, c.Value);
                else if (n.HasValue)
                    result.Add(p, n.Value);
                else
                    result.Add(p);
            }
            return result;
        }
    }
}
