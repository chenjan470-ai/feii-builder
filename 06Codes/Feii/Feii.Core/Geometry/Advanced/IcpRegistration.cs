using Feii.Core.Geometry.Numerics;
using Feii.Core.Geometry.Spatial;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// ICP收敛条件
    /// </summary>
    public class IcpConvergenceCriteria
    {
        /// <summary>fitness相对变化阈值</summary>
        public double RelativeFitness { get; set; } = 1e-6;

        /// <summary>RMSE相对变化阈值</summary>
        public double RelativeRmse { get; set; } = 1e-6;

        /// <summary>最大迭代次数</summary>
        public int MaxIteration { get; set; } = 30;
    }

    /// <summary>
    /// ICP配准结果
    /// </summary>
    public class IcpRegistrationResult
    {
        /// <summary>配准变换矩阵</summary>
        public Transform Transformation { get; set; } = Transform.Identity;

        /// <summary>内点比例（匹配点数/源点云总点数）</summary>
        public double Fitness { get; set; }

        /// <summary>内点均方根误差</summary>
        public double InlierRmse { get; set; }

        /// <summary>对应点对列表（源点索引，目标点索引）</summary>
        public List<(int Source, int Target)> Correspondences { get; set; } = new();
    }

    /// <summary>
    /// 变换估计策略接口
    /// </summary>
    public interface ITransformationEstimator
    {
        /// <summary>
        /// 根据对应点对估计变换矩阵
        /// </summary>
        /// <param name="source">源点云</param>
        /// <param name="target">目标点云</param>
        /// <param name="sourceNormals">源点云法线（点对面ICP需要）</param>
        /// <param name="targetNormals">目标点云法线（点对面ICP需要）</param>
        /// <param name="correspondences">对应点对</param>
        /// <returns>估计的变换矩阵</returns>
        Transform EstimateTransform(
            Point3d[] source, Point3d[] target,
            Vector3d[]? sourceNormals, Vector3d[]? targetNormals,
            List<(int SourceIdx, int TargetIdx)> correspondences);
    }

    /// <summary>
    /// 点对点ICP变换估计
    /// 使用SVD分解求解最优刚体变换（Arun et al. 1987）
    /// </summary>
    public class PointToPointEstimator : ITransformationEstimator
    {
        /// <summary>
        /// 使用SVD求解点对点最优刚体变换
        /// 算法步骤：
        /// 1. 计算对应点集质心
        /// 2. 去质心坐标
        /// 3. 构建协方差矩阵 H = Σ(p_i * q_i^T)
        /// 4. SVD分解 H = UΣV^T
        /// 5. R = VU^T, t = q_centroid - R * p_centroid
        /// </summary>
        public Transform EstimateTransform(
            Point3d[] source, Point3d[] target,
            Vector3d[]? sourceNormals, Vector3d[]? targetNormals,
            List<(int SourceIdx, int TargetIdx)> correspondences)
        {
            if (correspondences.Count == 0)
                return Transform.Identity;

            int n = correspondences.Count;

            // 1. 计算质心
            double srcCx = 0, srcCy = 0, srcCz = 0;
            double tgtCx = 0, tgtCy = 0, tgtCz = 0;

            for (int i = 0; i < n; i++)
            {
                var sp = source[correspondences[i].SourceIdx];
                var tp = target[correspondences[i].TargetIdx];
                srcCx += sp.X; srcCy += sp.Y; srcCz += sp.Z;
                tgtCx += tp.X; tgtCy += tp.Y; tgtCz += tp.Z;
            }

            double invN = 1.0 / n;
            srcCx *= invN; srcCy *= invN; srcCz *= invN;
            tgtCx *= invN; tgtCy *= invN; tgtCz *= invN;

            // 2. 构建去质心后的协方差矩阵 H (3x3)
            // H = Σ(p_i - p_centroid) * (q_i - q_centroid)^T
            double h00 = 0, h01 = 0, h02 = 0;
            double h10 = 0, h11 = 0, h12 = 0;
            double h20 = 0, h21 = 0, h22 = 0;

            for (int i = 0; i < n; i++)
            {
                var sp = source[correspondences[i].SourceIdx];
                var tp = target[correspondences[i].TargetIdx];

                double px = sp.X - srcCx;
                double py = sp.Y - srcCy;
                double pz = sp.Z - srcCz;

                double qx = tp.X - tgtCx;
                double qy = tp.Y - tgtCy;
                double qz = tp.Z - tgtCz;

                h00 += px * qx; h01 += px * qy; h02 += px * qz;
                h10 += py * qx; h11 += py * qy; h12 += py * qz;
                h20 += pz * qx; h21 += pz * qy; h22 += pz * qz;
            }

            // 3. SVD分解 H = UΣV^T
            var H = new DenseMatrix(3, 3);
            H[0, 0] = h00; H[0, 1] = h01; H[0, 2] = h02;
            H[1, 0] = h10; H[1, 1] = h11; H[1, 2] = h12;
            H[2, 0] = h20; H[2, 1] = h21; H[2, 2] = h22;

            var svd = new SingularValueDecomposition(H);
            var U = svd.U;
            var V = svd.V;

            // 4. 计算旋转矩阵 R = V * U^T
            // 检查行列式确保为正（刚体变换，非反射）
            var R = new DenseMatrix(3, 3);
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    double sum = 0;
                    for (int k = 0; k < 3; k++)
                        sum += V[i, k] * U[j, k]; // V * U^T
                    R[i, j] = sum;
                }

            // 检查行列式：若为负则修正（反射情况）
            double det = R[0, 0] * (R[1, 1] * R[2, 2] - R[1, 2] * R[2, 1])
                       - R[0, 1] * (R[1, 0] * R[2, 2] - R[1, 2] * R[2, 0])
                       + R[0, 2] * (R[1, 0] * R[2, 1] - R[1, 1] * R[2, 0]);

            if (det < 0)
            {
                // 修正：将V的最后一列取反
                for (int i = 0; i < 3; i++)
                    V[i, 2] = -V[i, 2];

                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        double sum = 0;
                        for (int k = 0; k < 3; k++)
                            sum += V[i, k] * U[j, k];
                        R[i, j] = sum;
                    }
            }

            // 5. 计算平移 t = q_centroid - R * p_centroid
            double tx = tgtCx - (R[0, 0] * srcCx + R[0, 1] * srcCy + R[0, 2] * srcCz);
            double ty = tgtCy - (R[1, 0] * srcCx + R[1, 1] * srcCy + R[1, 2] * srcCz);
            double tz = tgtCz - (R[2, 0] * srcCx + R[2, 1] * srcCy + R[2, 2] * srcCz);

            // 构建4x4变换矩阵
            var transform = Transform.Identity;
            transform[0, 0] = R[0, 0]; transform[0, 1] = R[0, 1]; transform[0, 2] = R[0, 2]; transform[0, 3] = tx;
            transform[1, 0] = R[1, 0]; transform[1, 1] = R[1, 1]; transform[1, 2] = R[1, 2]; transform[1, 3] = ty;
            transform[2, 0] = R[2, 0]; transform[2, 1] = R[2, 1]; transform[2, 2] = R[2, 2]; transform[2, 3] = tz;

            return transform;
        }
    }

    /// <summary>
    /// 点对面ICP变换估计
    /// 构建线性方程组求解（6x6系统）
    /// 每个对应点贡献一个方程：n_i · (R*p_i + t - q_i) = 0
    /// 对旋转做线性近似，求解6参数（3旋转+3平移）
    /// </summary>
    public class PointToPlaneEstimator : ITransformationEstimator
    {
        /// <summary>
        /// 使用点对面策略估计变换
        /// 构建Jacobian法方程 J^T * J * x = -J^T * r 求解
        /// </summary>
        public Transform EstimateTransform(
            Point3d[] source, Point3d[] target,
            Vector3d[]? sourceNormals, Vector3d[]? targetNormals,
            List<(int SourceIdx, int TargetIdx)> correspondences)
        {
            if (correspondences.Count == 0 || targetNormals == null)
                return Transform.Identity;

            // 构建6x6法方程系统
            // 未知量 x = [α, β, γ, tx, ty, tz]^T
            // 其中 α,β,γ 为旋转角度的线性近似，tx,ty,tz 为平移分量
            double[,] JTJ = new double[6, 6];
            double[] JTr = new double[6];

            for (int i = 0; i < correspondences.Count; i++)
            {
                var sp = source[correspondences[i].SourceIdx];
                var tp = target[correspondences[i].TargetIdx];
                var tn = targetNormals[correspondences[i].TargetIdx];

                // 残差 r = n · (s - t)
                double r = tn.X * (sp.X - tp.X) + tn.Y * (sp.Y - tp.Y) + tn.Z * (sp.Z - tp.Z);

                // Jacobian行向量 J_i = [s × n; n]
                // 即 [s.y*n.z - s.z*n.y, s.z*n.x - s.x*n.z, s.x*n.y - s.y*n.x, n.x, n.y, n.z]
                double j0 = sp.Y * tn.Z - sp.Z * tn.Y;
                double j1 = sp.Z * tn.X - sp.X * tn.Z;
                double j2 = sp.X * tn.Y - sp.Y * tn.X;
                double j3 = tn.X;
                double j4 = tn.Y;
                double j5 = tn.Z;

                // J^T * J 累加
                double[] j = { j0, j1, j2, j3, j4, j5 };
                for (int a = 0; a < 6; a++)
                {
                    for (int b = 0; b < 6; b++)
                        JTJ[a, b] += j[a] * j[b];
                    JTr[a] += j[a] * r;
                }
            }

            // 求解 JTJ * x = -JTr
            double[]? x = SolveLinearSystem6x6(JTJ, JTr);
            if (x == null)
                return Transform.Identity;

            // 将6参数转换为4x4变换矩阵
            // 旋转近似：R ≈ I + [α]_×（小角度近似）
            // 完整做法：使用Rodrigues公式从旋转向量构建旋转矩阵
            double alpha = x[0], beta = x[1], gamma = x[2];

            // 旋转向量的模
            double angle = Math.Sqrt(alpha * alpha + beta * beta + gamma * gamma);

            var transform = Transform.Identity;

            if (angle > 1e-10)
            {
                // Rodrigues旋转公式
                double nx = alpha / angle;
                double ny = beta / angle;
                double nz = gamma / angle;
                double c = Math.Cos(angle);
                double s = Math.Sin(angle);
                double t = 1.0 - c;

                transform[0, 0] = t * nx * nx + c;
                transform[0, 1] = t * nx * ny - s * nz;
                transform[0, 2] = t * nx * nz + s * ny;

                transform[1, 0] = t * nx * ny + s * nz;
                transform[1, 1] = t * ny * ny + c;
                transform[1, 2] = t * ny * nz - s * nx;

                transform[2, 0] = t * nx * nz - s * ny;
                transform[2, 1] = t * ny * nz + s * nx;
                transform[2, 2] = t * nz * nz + c;
            }

            // 平移分量
            transform[0, 3] = x[3];
            transform[1, 3] = x[4];
            transform[2, 3] = x[5];

            return transform;
        }

        /// <summary>
        /// 求解6x6线性方程组 A*x = -b（使用高斯消元法）
        /// </summary>
        private static double[]? SolveLinearSystem6x6(double[,] A, double[] b)
        {
            const int n = 6;
            // 构建增广矩阵
            double[,] aug = new double[n, n + 1];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                    aug[i, j] = A[i, j];
                aug[i, n] = -b[i]; // 右侧为 -b
            }

            // 列主元高斯消元
            for (int col = 0; col < n; col++)
            {
                // 寻找主元
                int maxRow = col;
                double maxVal = Math.Abs(aug[col, col]);
                for (int row = col + 1; row < n; row++)
                {
                    if (Math.Abs(aug[row, col]) > maxVal)
                    {
                        maxVal = Math.Abs(aug[row, col]);
                        maxRow = row;
                    }
                }

                if (maxVal < 1e-15)
                    return null; // 奇异矩阵

                // 交换行
                if (maxRow != col)
                {
                    for (int j = col; j <= n; j++)
                        (aug[col, j], aug[maxRow, j]) = (aug[maxRow, j], aug[col, j]);
                }

                // 消元
                double pivot = aug[col, col];
                for (int row = col + 1; row < n; row++)
                {
                    double factor = aug[row, col] / pivot;
                    aug[row, col] = 0;
                    for (int j = col + 1; j <= n; j++)
                        aug[row, j] -= factor * aug[col, j];
                }
            }

            // 回代
            double[] x = new double[n];
            for (int i = n - 1; i >= 0; i--)
            {
                double sum = aug[i, n];
                for (int j = i + 1; j < n; j++)
                    sum -= aug[i, j] * x[j];
                x[i] = sum / aug[i, i];
            }

            return x;
        }
    }

    /// <summary>
    /// ICP点云配准
    /// 参考Open3D实现，支持点对点和点对面两种策略
    /// 使用KDTree加速最近点搜索
    /// </summary>
    public static class IcpRegistration
    {
        /// <summary>
        /// 执行ICP配准
        /// </summary>
        /// <param name="source">源点云点集</param>
        /// <param name="target">目标点云点集</param>
        /// <param name="initialTransform">初始变换矩阵</param>
        /// <param name="maxCorrespondenceDistance">最大对应距离阈值</param>
        /// <param name="criteria">收敛条件</param>
        /// <param name="estimator">变换估计策略</param>
        /// <param name="sourceNormals">源点云法线（点对面ICP需要，点对点可传null）</param>
        /// <param name="targetNormals">目标点云法线（点对面ICP需要，点对点可传null）</param>
        /// <returns>配准结果</returns>
        public static IcpRegistrationResult Register(
            Point3d[] source, Point3d[] target,
            Transform initialTransform,
            double maxCorrespondenceDistance,
            IcpConvergenceCriteria criteria,
            ITransformationEstimator estimator,
            Vector3d[]? sourceNormals = null,
            Vector3d[]? targetNormals = null)
        {
            if (source == null || source.Length == 0)
                return new IcpRegistrationResult();
            if (target == null || target.Length == 0)
                return new IcpRegistrationResult();
            if (maxCorrespondenceDistance <= 0.0)
                throw new ArgumentException("最大对应距离必须大于0", nameof(maxCorrespondenceDistance));

            // 构建目标点云的KDTree
            var targetKdTree = new KDTree();
            for (int i = 0; i < target.Length; i++)
                targetKdTree.Insert(target[i], i);
            targetKdTree.Build();

            // 将初始变换应用到源点云
            var transformedSource = new Point3d[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                transformedSource[i] = initialTransform * source[i];
            }

            Transform transformation = initialTransform;

            // 计算初始对应关系和误差
            var result = ComputeRegistrationResult(
                transformedSource, target, targetKdTree,
                maxCorrespondenceDistance, transformation);

            // ICP迭代
            for (int iter = 0; iter < criteria.MaxIteration; iter++)
            {
                if (result.Correspondences.Count == 0)
                    break;

                // 估计变换增量
                Transform update = estimator.EstimateTransform(
                    transformedSource, target,
                    sourceNormals, targetNormals,
                    result.Correspondences);

                // 累积变换：T_new = update * T_old
                transformation = update * transformation;

                // 更新变换后的源点云
                for (int i = 0; i < source.Length; i++)
                    transformedSource[i] = update * transformedSource[i];

                // 保存上一次结果用于收敛判断
                var previousFitness = result.Fitness;
                var previousRmse = result.InlierRmse;

                // 重新计算对应关系和误差
                result = ComputeRegistrationResult(
                    transformedSource, target, targetKdTree,
                    maxCorrespondenceDistance, transformation);

                // 收敛判断：fitness和RMSE变化量均小于阈值
                if (Math.Abs(previousFitness - result.Fitness) < criteria.RelativeFitness &&
                    Math.Abs(previousRmse - result.InlierRmse) < criteria.RelativeRmse)
                    break;
            }

            return result;
        }

        /// <summary>
        /// 使用PointCloud对象执行ICP配准（便捷方法）
        /// </summary>
        /// <param name="sourceCloud">源点云</param>
        /// <param name="targetCloud">目标点云</param>
        /// <param name="initialTransform">初始变换矩阵</param>
        /// <param name="maxCorrespondenceDistance">最大对应距离阈值</param>
        /// <param name="criteria">收敛条件</param>
        /// <param name="estimator">变换估计策略</param>
        /// <returns>配准结果</returns>
        public static IcpRegistrationResult Register(
            PointCloud sourceCloud, PointCloud targetCloud,
            Transform initialTransform,
            double maxCorrespondenceDistance,
            IcpConvergenceCriteria criteria,
            ITransformationEstimator estimator)
        {
            if (sourceCloud == null || sourceCloud.Count == 0)
                return new IcpRegistrationResult();
            if (targetCloud == null || targetCloud.Count == 0)
                return new IcpRegistrationResult();

            var sourcePoints = new Point3d[sourceCloud.Count];
            for (int i = 0; i < sourceCloud.Count; i++)
                sourcePoints[i] = sourceCloud.GetPoint(i);

            var targetPoints = new Point3d[targetCloud.Count];
            for (int i = 0; i < targetCloud.Count; i++)
                targetPoints[i] = targetCloud.GetPoint(i);

            // 提取法线（如果点云包含法线）
            Vector3d[]? sourceNormals = null;
            Vector3d[]? targetNormals = null;

            if (sourceCloud.HasNormals)
            {
                sourceNormals = new Vector3d[sourceCloud.Count];
                for (int i = 0; i < sourceCloud.Count; i++)
                    sourceNormals[i] = sourceCloud.Normals[i];
            }

            if (targetCloud.HasNormals)
            {
                targetNormals = new Vector3d[targetCloud.Count];
                for (int i = 0; i < targetCloud.Count; i++)
                    targetNormals[i] = targetCloud.Normals[i];
            }

            return Register(sourcePoints, targetPoints,
                initialTransform, maxCorrespondenceDistance,
                criteria, estimator, sourceNormals, targetNormals);
        }

        /// <summary>
        /// 评估配准质量（不执行迭代优化）
        /// </summary>
        /// <param name="source">源点云点集</param>
        /// <param name="target">目标点云点集</param>
        /// <param name="transformation">待评估的变换矩阵</param>
        /// <param name="maxCorrespondenceDistance">最大对应距离阈值</param>
        /// <returns>配准评估结果</returns>
        public static IcpRegistrationResult Evaluate(
            Point3d[] source, Point3d[] target,
            Transform transformation,
            double maxCorrespondenceDistance)
        {
            if (source == null || source.Length == 0 ||
                target == null || target.Length == 0 ||
                maxCorrespondenceDistance <= 0.0)
                return new IcpRegistrationResult();

            var targetKdTree = new KDTree();
            for (int i = 0; i < target.Length; i++)
                targetKdTree.Insert(target[i], i);
            targetKdTree.Build();

            // 变换源点云
            var transformedSource = new Point3d[source.Length];
            for (int i = 0; i < source.Length; i++)
                transformedSource[i] = transformation * source[i];

            return ComputeRegistrationResult(
                transformedSource, target, targetKdTree,
                maxCorrespondenceDistance, transformation);
        }

        /// <summary>
        /// 计算配准结果：对应关系、fitness和RMSE
        /// </summary>
        private static IcpRegistrationResult ComputeRegistrationResult(
            Point3d[] transformedSource, Point3d[] target,
            KDTree targetKdTree,
            double maxCorrespondenceDistance,
            Transform transformation)
        {
            var result = new IcpRegistrationResult
            {
                Transformation = transformation,
                Correspondences = new List<(int Source, int Target)>()
            };

            double maxDistSq = maxCorrespondenceDistance * maxCorrespondenceDistance;
            double error2 = 0.0;

            for (int i = 0; i < transformedSource.Length; i++)
            {
                // 使用KDTree查找最近邻
                var (targetId, distance) = targetKdTree.Nearest(transformedSource[i]);

                if (targetId >= 0 && distance <= maxCorrespondenceDistance)
                {
                    result.Correspondences.Add((i, targetId));
                    error2 += distance * distance;
                }
            }

            if (result.Correspondences.Count == 0)
            {
                result.Fitness = 0.0;
                result.InlierRmse = 0.0;
            }
            else
            {
                int corresCount = result.Correspondences.Count;
                result.Fitness = (double)corresCount / transformedSource.Length;
                result.InlierRmse = Math.Sqrt(error2 / corresCount);
            }

            return result;
        }
    }
}
