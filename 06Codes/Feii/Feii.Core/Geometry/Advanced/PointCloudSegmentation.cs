using Feii.Core.Geometry.Spatial;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// RANSAC平面拟合结果
    /// 包含拟合平面、内点索引、拟合度和内点均方根误差
    /// </summary>
    public sealed class RansacPlaneResult
    {
        /// <summary>拟合的平面</summary>
        public Plane Plane { get; }

        /// <summary>内点索引列表</summary>
        public List<int> InlierIndices { get; }

        /// <summary>拟合度（内点数/总点数）</summary>
        public double Fitness { get; }

        /// <summary>内点均方根误差</summary>
        public double InlierRmse { get; }

        /// <summary>
        /// 构造RANSAC平面拟合结果
        /// </summary>
        /// <param name="plane">拟合的平面</param>
        /// <param name="inlierIndices">内点索引列表</param>
        /// <param name="fitness">拟合度</param>
        /// <param name="inlierRmse">内点均方根误差</param>
        public RansacPlaneResult(Plane plane, List<int> inlierIndices, double fitness, double inlierRmse)
        {
            Plane = plane;
            InlierIndices = inlierIndices;
            Fitness = fitness;
            InlierRmse = inlierRmse;
        }
    }

    /// <summary>
    /// 点云分割算法集合
    /// 提供RANSAC平面拟合、DBSCAN聚类、多平面分割和法向量估计算法
    /// 参考Open3D的PointCloudSegmentation和PointCloudCluster实现
    /// </summary>
    public static class PointCloudSegmentation
    {
        /// <summary>
        /// RANSAC平面拟合
        /// 从点云中随机采样点拟合平面，通过迭代优化找到最佳拟合平面
        /// 参考Open3D PointCloud::SegmentPlane实现
        /// </summary>
        /// <param name="points">输入点集</param>
        /// <param name="distanceThreshold">内点距离阈值，点到平面距离小于此值为内点</param>
        /// <param name="ransacN">每次RANSAC采样的点数（通常为3）</param>
        /// <param name="numIterations">最大迭代次数</param>
        /// <param name="probability">期望的采样正确概率，用于提前终止判断</param>
        /// <returns>RANSAC平面拟合结果</returns>
        public static RansacPlaneResult SegmentPlane(
            IReadOnlyList<Point3d> points,
            double distanceThreshold = 0.01,
            int ransacN = 3,
            int numIterations = 100,
            double probability = 0.99999999)
        {
            ArgumentNullException.ThrowIfNull(points);

            int n = points.Count;
            if (n < ransacN)
                return new RansacPlaneResult(Plane.Unset, [], 0.0, 0.0);

            Plane bestPlane = Plane.Unset;
            List<int> bestInliers = [];
            int bestInlierCount = 0;

            // 概率模型：当前最佳内点比例
            double bestInlierRatio = 0.0;

            // 预分配采样缓冲区（避免循环内stackalloc导致栈溢出）
            var sampleBuffer = new int[ransacN];

            for (int iter = 0; iter < numIterations; iter++)
            {
                // 1. 随机采样ransacN个不重复的点
                SampleWithoutReplacement(n, ransacN, sampleBuffer);

                // 2. 从采样点拟合平面
                Plane candidatePlane;
                if (ransacN == 3)
                {
                    candidatePlane = FitPlaneFromThreePoints(
                        points[sampleBuffer[0]],
                        points[sampleBuffer[1]],
                        points[sampleBuffer[2]]);
                }
                else
                {
                    var sampleIndicesList = new List<int>(ransacN);
                    for (int s = 0; s < ransacN; s++)
                        sampleIndicesList.Add(sampleBuffer[s]);
                    candidatePlane = FitPlaneFromPoints(points, sampleIndicesList);
                }

                if (!candidatePlane.IsValid)
                    continue;

                // 3. 计算所有点到平面的距离，统计内点
                var inliers = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    double dist = PointToPlaneDistance(points[i], candidatePlane);
                    if (dist <= distanceThreshold)
                        inliers.Add(i);
                }

                // 4. 评估拟合度，保留最佳结果
                if (inliers.Count > bestInlierCount)
                {
                    bestInlierCount = inliers.Count;
                    bestInliers = inliers;
                    bestPlane = candidatePlane;
                    bestInlierRatio = (double)bestInlierCount / n;
                }

                // 5. 使用概率模型提前终止
                // 公式：k = log(1-p) / log(1-w^n)，其中w=内点比例，n=ransacN
                if (bestInlierRatio > 0.0)
                {
                    double denom = 1.0 - Math.Pow(bestInlierRatio, ransacN);
                    if (denom < 1e-15)
                        break; // 内点比例接近1，已找到最优解
                    double expectedIterations = Math.Log(1.0 - probability) / Math.Log(denom);
                    if (iter >= (int)expectedIterations)
                        break;
                }
            }

            // 6. 用所有内点重新拟合平面，提高精度
            if (bestInlierCount >= 3)
            {
                Plane refinedPlane = FitPlaneFromPoints(points, bestInliers);
                if (refinedPlane.IsValid)
                {
                    bestPlane = refinedPlane;

                    // 重新计算内点（因为平面已更新，部分点可能不再满足阈值）
                    var refinedInliers = new List<int>();
                    for (int i = 0; i < n; i++)
                    {
                        double dist = PointToPlaneDistance(points[i], bestPlane);
                        if (dist <= distanceThreshold)
                            refinedInliers.Add(i);
                    }
                    bestInliers = refinedInliers;
                    bestInlierCount = bestInliers.Count;
                }
            }

            // 计算拟合度和RMSE
            double fitness = n > 0 ? (double)bestInlierCount / n : 0.0;
            double rmse = ComputeInlierRmse(points, bestInliers, bestPlane);

            return new RansacPlaneResult(bestPlane, bestInliers, fitness, rmse);
        }

        /// <summary>
        /// DBSCAN聚类算法
        /// 基于密度的空间聚类，能够发现任意形状的簇并识别噪声点
        /// 参考Open3D PointCloud::ClusterDBSCAN实现
        /// </summary>
        /// <param name="points">输入点集</param>
        /// <param name="eps">邻域半径，两个点距离小于此值视为邻居</param>
        /// <param name="minPoints">核心点的最小邻居数（含自身）</param>
        /// <returns>每个点的聚类标签数组（-1=噪声，0,1,2...=聚类ID）</returns>
        public static int[] ClusterDBSCAN(IReadOnlyList<Point3d> points, double eps, int minPoints)
        {
            ArgumentNullException.ThrowIfNull(points);

            int n = points.Count;
            if (n == 0)
                return [];

            // 标签定义：-2=未定义，-1=噪声，>=0=聚类ID
            const int undefined = -2;
            const int noise = -1;

            var labels = new int[n];
            for (int i = 0; i < n; i++)
                labels[i] = undefined;

            // 1. 预计算所有点的eps半径邻居
            var neighborsList = new List<int>[n];
            var epsSq = eps * eps;

            // 使用KDTree加速邻居搜索
            var kdtree = new KDTree();
            for (int i = 0; i < n; i++)
            {
                kdtree.Insert(points[i], i);
            }
            kdtree.Build();

            for (int i = 0; i < n; i++)
            {
                neighborsList[i] = kdtree.RangeSearch(points[i], eps);
            }

            // 2. DBSCAN主循环
            int clusterId = 0;

            for (int i = 0; i < n; i++)
            {
                if (labels[i] != undefined)
                    continue;

                var neighbors = neighborsList[i];

                // 邻居数 < minPoints，标记为噪声
                if (neighbors.Count < minPoints)
                {
                    labels[i] = noise;
                    continue;
                }

                // 创建新聚类
                labels[i] = clusterId;

                // 3. BFS扩展聚类
                var seedQueue = new Queue<int>();
                foreach (var neighborIdx in neighbors)
                {
                    if (neighborIdx == i)
                        continue;
                    seedQueue.Enqueue(neighborIdx);
                }

                // 已处理的种子集合，避免重复入队
                var processedSeeds = new HashSet<int> { i };

                while (seedQueue.Count > 0)
                {
                    int current = seedQueue.Dequeue();

                    if (labels[current] == noise)
                    {
                        // 噪声点被重新吸收到当前聚类
                        labels[current] = clusterId;
                    }

                    if (labels[current] != undefined)
                        continue;

                    labels[current] = clusterId;

                    // 4. 如果邻居数 >= minPoints，将其邻居加入待处理集合
                    var currentNeighbors = neighborsList[current];
                    if (currentNeighbors.Count >= minPoints)
                    {
                        foreach (var neighborIdx in currentNeighbors)
                        {
                            if (processedSeeds.Add(neighborIdx)) // Add返回true表示新增成功
                            {
                                seedQueue.Enqueue(neighborIdx);
                            }
                        }
                    }
                }

                clusterId++;
            }

            return labels;
        }

        /// <summary>
        /// 多平面分割（迭代RANSAC）
        /// 反复执行RANSAC平面拟合，每次移除内点后继续，直到内点比例低于阈值或达到最大平面数
        /// </summary>
        /// <param name="points">输入点集</param>
        /// <param name="distanceThreshold">内点距离阈值</param>
        /// <param name="ransacN">每次RANSAC采样的点数</param>
        /// <param name="numIterations">每次RANSAC的最大迭代次数</param>
        /// <param name="minInlierRatio">最小内点比例阈值，低于此值停止迭代</param>
        /// <param name="maxPlanes">最大检测平面数</param>
        /// <returns>检测到的所有平面结果列表</returns>
        public static List<RansacPlaneResult> SegmentPlanes(
            IReadOnlyList<Point3d> points,
            double distanceThreshold = 0.01,
            int ransacN = 3,
            int numIterations = 100,
            double minInlierRatio = 0.05,
            int maxPlanes = 10)
        {
            ArgumentNullException.ThrowIfNull(points);

            var results = new List<RansacPlaneResult>();

            if (points.Count < ransacN)
                return results;

            // 维护剩余点的索引集合
            var remainingIndices = new List<int>(points.Count);
            for (int i = 0; i < points.Count; i++)
                remainingIndices.Add(i);

            for (int planeIdx = 0; planeIdx < maxPlanes; planeIdx++)
            {
                if (remainingIndices.Count < ransacN)
                    break;

                // 从剩余点构建子集
                var remainingPoints = new List<Point3d>(remainingIndices.Count);
                for (int i = 0; i < remainingIndices.Count; i++)
                    remainingPoints.Add(points[remainingIndices[i]]);

                // 执行RANSAC平面拟合
                var result = SegmentPlane(remainingPoints, distanceThreshold, ransacN, numIterations);

                // 检查内点比例是否低于阈值
                if (result.Fitness < minInlierRatio)
                    break;

                // 将子集内点索引映射回原始点集索引
                var originalInlierIndices = new List<int>(result.InlierIndices.Count);
                for (int i = 0; i < result.InlierIndices.Count; i++)
                    originalInlierIndices.Add(remainingIndices[result.InlierIndices[i]]);

                // 重新用原始索引的内点拟合平面，确保平面精度
                Plane refinedPlane = FitPlaneFromPoints(points, originalInlierIndices);
                if (refinedPlane.IsValid)
                {
                    // 重新计算内点和RMSE
                    var finalInliers = new List<int>();
                    for (int i = 0; i < originalInlierIndices.Count; i++)
                    {
                        double dist = PointToPlaneDistance(points[originalInlierIndices[i]], refinedPlane);
                        if (dist <= distanceThreshold)
                            finalInliers.Add(originalInlierIndices[i]);
                    }

                    double fitness = (double)finalInliers.Count / points.Count;
                    double rmse = ComputeInlierRmse(points, finalInliers, refinedPlane);

                    results.Add(new RansacPlaneResult(refinedPlane, finalInliers, fitness, rmse));
                }
                else
                {
                    results.Add(new RansacPlaneResult(
                        result.Plane,
                        originalInlierIndices,
                        (double)originalInlierIndices.Count / points.Count,
                        result.InlierRmse));
                }

                // 从剩余点中移除内点
                var inlierSet = new HashSet<int>();
                for (int i = 0; i < result.InlierIndices.Count; i++)
                    inlierSet.Add(result.InlierIndices[i]);

                var newRemaining = new List<int>(remainingIndices.Count - result.InlierIndices.Count);
                for (int i = 0; i < remainingIndices.Count; i++)
                {
                    if (!inlierSet.Contains(i))
                        newRemaining.Add(remainingIndices[i]);
                }
                remainingIndices = newRemaining;
            }

            return results;
        }

        /// <summary>
        /// 法向量估计（使用协方差矩阵+PCA）
        /// 对每个点找K近邻，计算协方差矩阵，取最小特征值对应的特征向量作为法向量
        /// </summary>
        /// <param name="points">输入点集</param>
        /// <param name="kNeighbors">K近邻数量</param>
        /// <returns>每个点的法向量数组</returns>
        public static Vector3d[] EstimateNormals(IReadOnlyList<Point3d> points, int kNeighbors = 30)
        {
            ArgumentNullException.ThrowIfNull(points);

            int n = points.Count;
            if (n == 0)
                return [];

            var normals = new Vector3d[n];
            int actualK = Math.Max(3, Math.Min(kNeighbors, n - 1));

            // 构建KDTree加速K近邻搜索
            var kdtree = new KDTree();
            for (int i = 0; i < n; i++)
                kdtree.Insert(points[i], i);
            kdtree.Build();

            for (int i = 0; i < n; i++)
            {
                // 查找K近邻
                var neighborIndices = kdtree.KNearest(points[i], actualK + 1); // +1包含自身

                // 计算邻域质心
                double cx = 0, cy = 0, cz = 0;
                int neighborCount = neighborIndices.Count;
                for (int j = 0; j < neighborCount; j++)
                {
                    var p = points[neighborIndices[j]];
                    cx += p.X;
                    cy += p.Y;
                    cz += p.Z;
                }
                double invCount = 1.0 / neighborCount;
                cx *= invCount;
                cy *= invCount;
                cz *= invCount;

                // 计算协方差矩阵
                double c00 = 0, c01 = 0, c02 = 0;
                double c11 = 0, c12 = 0;
                double c22 = 0;

                for (int j = 0; j < neighborCount; j++)
                {
                    var p = points[neighborIndices[j]];
                    double dx = p.X - cx;
                    double dy = p.Y - cy;
                    double dz = p.Z - cz;

                    c00 += dx * dx;
                    c01 += dx * dy;
                    c02 += dx * dz;
                    c11 += dy * dy;
                    c12 += dy * dz;
                    c22 += dz * dz;
                }

                // 协方差矩阵对称：c10=c01, c20=c02, c21=c12
                normals[i] = ComputeMinEigenvector(c00, c01, c02, c11, c12, c22);
            }

            return normals;
        }

        #region 辅助方法

        /// <summary>
        /// 三点拟合平面
        /// 利用叉积计算法向量，三点确定唯一平面
        /// </summary>
        /// <param name="p0">第一个点</param>
        /// <param name="p1">第二个点</param>
        /// <param name="p2">第三个点</param>
        /// <returns>拟合的平面；三点共线时返回Unset</returns>
        private static Plane FitPlaneFromThreePoints(Point3d p0, Point3d p1, Point3d p2)
        {
            Vector3d v1 = p1 - p0;
            Vector3d v2 = p2 - p0;
            Vector3d normal = Vector3d.CrossProduct(v1, v2);

            double len = normal.Length;
            if (len < 1e-15)
                return Plane.Unset; // 三点共线，无法确定平面

            normal = normal * (1.0 / len); // 归一化
            return new Plane(p0, normal);
        }

        /// <summary>
        /// 多点拟合平面（协方差矩阵法/PCA）
        /// 计算点集的协方差矩阵，取最小特征值对应的特征向量作为平面法向量
        /// 平面过点集质心
        /// </summary>
        /// <param name="points">输入点集</param>
        /// <param name="indices">参与拟合的点索引列表</param>
        /// <returns>拟合的平面</returns>
        private static Plane FitPlaneFromPoints(IReadOnlyList<Point3d> points, List<int> indices)
        {
            int count = indices.Count;
            if (count < 3)
                return Plane.Unset;

            // 计算质心
            double cx = 0, cy = 0, cz = 0;
            for (int i = 0; i < count; i++)
            {
                var p = points[indices[i]];
                cx += p.X;
                cy += p.Y;
                cz += p.Z;
            }
            double invCount = 1.0 / count;
            cx *= invCount;
            cy *= invCount;
            cz *= invCount;

            // 计算协方差矩阵（对称矩阵，只需6个独立元素）
            double c00 = 0, c01 = 0, c02 = 0;
            double c11 = 0, c12 = 0;
            double c22 = 0;

            for (int i = 0; i < count; i++)
            {
                var p = points[indices[i]];
                double dx = p.X - cx;
                double dy = p.Y - cy;
                double dz = p.Z - cz;

                c00 += dx * dx;
                c01 += dx * dy;
                c02 += dx * dz;
                c11 += dy * dy;
                c12 += dy * dz;
                c22 += dz * dz;
            }

            Vector3d normal = ComputeMinEigenvector(c00, c01, c02, c11, c12, c22);

            if (!normal.IsValid)
                return Plane.Unset;

            return new Plane(new Point3d(cx, cy, cz), normal);
        }

        /// <summary>
        /// 点到平面距离
        /// 使用平面方程计算有符号距离的绝对值
        /// </summary>
        /// <param name="point">空间点</param>
        /// <param name="plane">平面</param>
        /// <returns>点到平面的距离</returns>
        private static double PointToPlaneDistance(Point3d point, Plane plane)
        {
            return Math.Abs(Vector3d.DotProduct(point - plane.Origin, plane.ZAxis));
        }

        /// <summary>
        /// 半径搜索邻居
        /// 查找指定半径范围内的所有点索引
        /// </summary>
        /// <param name="points">输入点集</param>
        /// <param name="centerIndex">中心点索引</param>
        /// <param name="radius">搜索半径</param>
        /// <returns>半径范围内的点索引列表</returns>
        private static List<int> FindRadiusNeighbors(IReadOnlyList<Point3d> points, int centerIndex, double radius)
        {
            var neighbors = new List<int>();
            double radiusSq = radius * radius;
            var center = points[centerIndex];

            for (int i = 0; i < points.Count; i++)
            {
                if (i == centerIndex)
                {
                    neighbors.Add(i); // 自身也加入邻居列表
                    continue;
                }

                double distSq = center.DistanceToSquared(points[i]);
                if (distSq <= radiusSq)
                    neighbors.Add(i);
            }

            return neighbors;
        }

        /// <summary>
        /// 无放回随机采样
        /// 使用Fisher-Yates洗牌算法从[0, n)中采样k个不重复的整数
        /// </summary>
        /// <param name="n">采样范围上界</param>
        /// <param name="k">采样数量</param>
        /// <param name="result">采样结果（调用方提供长度为k的数组）</param>
        private static void SampleWithoutReplacement(int n, int k, int[] result)
        {
            if (n <= k * 2)
            {
                // n较小时，使用部分Fisher-Yates洗牌
                var pool = new int[n];
                for (int i = 0; i < n; i++)
                    pool[i] = i;

                for (int i = 0; i < k; i++)
                {
                    int j = System.Random.Shared.Next(i, n);
                    (pool[i], pool[j]) = (pool[j], pool[i]);
                    result[i] = pool[i];
                }
            }
            else
            {
                // n较大时，使用拒绝采样避免重复
                var used = new HashSet<int>();
                for (int i = 0; i < k; i++)
                {
                    int candidate;
                    do
                    {
                        candidate = System.Random.Shared.Next(n);
                    } while (!used.Add(candidate)); // Add返回false表示已存在
                    result[i] = candidate;
                }
            }
        }

        /// <summary>
        /// 计算3x3对称协方差矩阵的最小特征向量
        /// 使用伴随矩阵法（adjugate matrix method）近似计算
        /// 最小特征向量对应协方差矩阵最小特征值，即数据方差最小的方向（法向量方向）
        /// </summary>
        /// <param name="c00">协方差矩阵[0,0]</param>
        /// <param name="c01">协方差矩阵[0,1]</param>
        /// <param name="c02">协方差矩阵[0,2]</param>
        /// <param name="c11">协方差矩阵[1,1]</param>
        /// <param name="c12">协方差矩阵[1,2]</param>
        /// <param name="c22">协方差矩阵[2,2]</param>
        /// <returns>归一化的最小特征向量</returns>
        private static Vector3d ComputeMinEigenvector(double c00, double c01, double c02, double c11, double c12, double c22)
        {
            // 对称矩阵：c10=c01, c20=c02, c21=c12
            double det = c00 * (c11 * c22 - c12 * c12)
                       - c01 * (c01 * c22 - c02 * c12)
                       + c02 * (c01 * c12 - c02 * c11);

            Vector3d normal;

            if (Math.Abs(det) < 1e-10)
            {
                // 退化情况：选择对角线最小元素对应的坐标轴
                if (Math.Abs(c00) <= Math.Abs(c11) && Math.Abs(c00) <= Math.Abs(c22))
                    normal = new Vector3d(1, 0, 0);
                else if (Math.Abs(c11) <= Math.Abs(c22))
                    normal = new Vector3d(0, 1, 0);
                else
                    normal = new Vector3d(0, 0, 1);
            }
            else
            {
                // 伴随矩阵法：最小特征向量近似为 (C - λ_avg·I) 的行向量
                double trace = c00 + c11 + c22;
                double avg = trace / 3.0;

                // 取 (C - avg·I) 的第一行叉积作为最小特征向量近似
                double a00 = c00 - avg;
                double a01 = c01;
                double a02 = c02;
                double a11 = c11 - avg;
                double a12 = c12;
                double a22 = c22 - avg;

                // 伴随矩阵第一行（最小特征向量的近似）
                normal = new Vector3d(
                    a11 * a22 - a12 * a12,
                    a02 * a12 - a01 * a22,
                    a01 * a12 - a02 * a11
                );
            }

            // 归一化
            double len = Math.Sqrt(normal.X * normal.X + normal.Y * normal.Y + normal.Z * normal.Z);
            if (len > 1e-15)
                return new Vector3d(normal.X / len, normal.Y / len, normal.Z / len);

            // 归一化失败，返回Z轴作为默认法向量
            return Vector3d.ZAxis;
        }

        /// <summary>
        /// 计算内点的均方根误差（RMSE）
        /// RMSE = sqrt(Σ(d_i²) / N)，其中d_i为内点到平面的距离，N为内点数
        /// </summary>
        /// <param name="points">输入点集</param>
        /// <param name="inlierIndices">内点索引列表</param>
        /// <param name="plane">拟合平面</param>
        /// <returns>内点均方根误差</returns>
        private static double ComputeInlierRmse(IReadOnlyList<Point3d> points, List<int> inlierIndices, Plane plane)
        {
            if (inlierIndices.Count == 0)
                return 0.0;

            double sumSq = 0.0;
            for (int i = 0; i < inlierIndices.Count; i++)
            {
                double dist = PointToPlaneDistance(points[inlierIndices[i]], plane);
                sumSq += dist * dist;
            }

            return Math.Sqrt(sumSq / inlierIndices.Count);
        }

        #endregion
    }
}
