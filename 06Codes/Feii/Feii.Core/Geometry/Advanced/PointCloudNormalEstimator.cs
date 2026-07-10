using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 点云法线估计算法
    /// 几何逻辑权威实现，位于Feii.Core.Geometry层
    /// GPU层通过GpuGeometryKernel委托调用此类
    /// </summary>
    public static class PointCloudNormalEstimator
    {
        /// <summary>
        /// 使用PCA方法估算点云法线
        /// 对每个点找K近邻，计算协方差矩阵的最小特征向量
        /// 大规模点云（≥500点）使用GPU距离矩阵加速KNN搜索
        /// </summary>
        public static Result<Vector3d[]> Estimate(PointCloud pointCloud, int neighborCount)
        {
            if (pointCloud == null || pointCloud.Count == 0)
                return Result<Vector3d[]>.Failure(Error.Create(ErrorCodes.Geom.InvalidInput, "点云无效"));

            try
            {
                var normals = new Vector3d[pointCloud.Count];
                var actualNeighborCount = Math.Max(3, Math.Min(neighborCount, pointCloud.Count - 1));

                // 大规模点云使用GPU距离矩阵加速
                double[]? distMatrix = null;
                if (GeometryAccelerationService.Instance.IsDistanceMatrixAvailable && pointCloud.Count >= 500)
                {
                    var pointsArray = new Point3d[pointCloud.Count];
                    for (int i = 0; i < pointCloud.Count; i++)
                        pointsArray[i] = pointCloud.GetPoint(i);

                    var distResult = GeometryAccelerationService.Instance.TryComputeDistanceMatrix(pointsArray);
                    if (distResult != null && !distResult.IsFailed && distResult.Value != null)
                        distMatrix = distResult.Value;
                }

                for (int i = 0; i < pointCloud.Count; i++)
                {
                    var point = pointCloud.GetPoint(i);
                    List<(int Index, double Distance)> neighbors;

                    if (distMatrix != null)
                    {
                        // 使用GPU距离矩阵查找K近邻
                        int n = pointCloud.Count;
                        int baseIdx = i * n;
                        neighbors = new List<(int Index, double Distance)>(n - 1);
                        for (int j = 0; j < n; j++)
                        {
                            if (i == j) continue;
                            neighbors.Add((j, distMatrix[baseIdx + j]));
                        }
                    }
                    else
                    {
                        // CPU回退路径
                        neighbors = new List<(int Index, double Distance)>(pointCloud.Count - 1);
                        for (int j = 0; j < pointCloud.Count; j++)
                        {
                            if (i == j) continue;
                            var pj = pointCloud.GetPoint(j);
                            var dx = pj.X - point.X;
                            var dy = pj.Y - point.Y;
                            var dz = pj.Z - point.Z;
                            var dist = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                            neighbors.Add((j, dist));
                        }
                    }

                    var kNearest = neighbors.OrderBy(d => d.Distance).Take(actualNeighborCount).ToList();

                    // 计算邻域质心
                    var centroid = new Point3d(
                        kNearest.Average(n => pointCloud.GetPoint(n.Index).X),
                        kNearest.Average(n => pointCloud.GetPoint(n.Index).Y),
                        kNearest.Average(n => pointCloud.GetPoint(n.Index).Z)
                    );

                    // 计算协方差矩阵
                    var covariance = new double[3, 3];
                    foreach (var neighbor in kNearest)
                    {
                        var p = pointCloud.GetPoint(neighbor.Index);
                        var dx = p.X - centroid.X;
                        var dy = p.Y - centroid.Y;
                        var dz = p.Z - centroid.Z;

                        covariance[0, 0] += dx * dx;
                        covariance[0, 1] += dx * dy;
                        covariance[0, 2] += dx * dz;
                        covariance[1, 0] += dy * dx;
                        covariance[1, 1] += dy * dy;
                        covariance[1, 2] += dy * dz;
                        covariance[2, 0] += dz * dx;
                        covariance[2, 1] += dz * dy;
                        covariance[2, 2] += dz * dz;
                    }

                    normals[i] = ComputeMinEigenvector(covariance);
                }

                return Result<Vector3d[]>.Success(normals);
            }
            catch (Exception ex)
            {
                return Result<Vector3d[]>.Failure(Error.Create(ErrorCodes.Geom.ComputeFailed, $"点云法线估算失败: {ex.Message}"));
            }
        }

        /// <summary>
        /// 计算3x3协方差矩阵的最小特征向量
        /// 使用伴随矩阵法近似计算
        /// </summary>
        private static Vector3d ComputeMinEigenvector(double[,] covariance)
        {
            var a = covariance[0, 0];
            var b = covariance[0, 1];
            var c = covariance[0, 2];
            var d = covariance[1, 1];
            var e = covariance[1, 2];
            var f = covariance[2, 2];

            Vector3d normal;
            var det = a * (d * f - e * e) - b * (b * f - c * e) + c * (b * e - c * d);
            if (Math.Abs(det) < 1e-10)
            {
                // 退化情况：选择对角线最小元素对应的轴
                if (Math.Abs(a) < Math.Abs(d) && Math.Abs(a) < Math.Abs(f))
                    normal = new Vector3d(1, 0, 0);
                else if (Math.Abs(d) < Math.Abs(f))
                    normal = new Vector3d(0, 1, 0);
                else
                    normal = new Vector3d(0, 0, 1);
            }
            else
            {
                var trace = a + d + f;
                var avg = trace / 3.0;

                normal = new Vector3d(
                    (d - avg) * (f - avg) - e * e,
                    c * e - b * (f - avg),
                    b * e - c * (d - avg)
                );
            }

            double len = Math.Sqrt(normal.X * normal.X + normal.Y * normal.Y + normal.Z * normal.Z);
            if (len > 1e-10)
                normal = new Vector3d(normal.X / len, normal.Y / len, normal.Z / len);

            return normal;
        }
    }
}
