using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.Spatial;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// Poisson表面重建
    /// 深度参考 Open3D 的 ScreenedPoissonReconstruction 和 Kazhdan & Hoppe (2013) 论文思路，完全自主实现
    ///
    /// 算法原理：
    /// 1. 从点云+法线构建隐式函数χ，满足泊松方程 Δχ = -∇·n̄
    /// 2. 使用八叉树离散化Laplacian算子
    /// 3. 用共轭梯度法求解线性系统
    /// 4. 用MarchingCubes从隐式函数提取等值面
    ///
    /// 当前实现：简化版Poisson重建，使用规则网格离散化
    /// 未来优化：八叉树自适应离散化 + 多重网格求解器
    /// </summary>
    public static class PoissonReconstruction
    {
        /// <summary>
        /// Poisson重建参数
        /// </summary>
        public class PoissonParameters
        {
            /// <summary>体素网格深度（决定分辨率，2^depth个格子每轴）</summary>
            public int Depth { get; set; } = 8;

            /// <summary>等值面值（默认0，即∇·n̄=0的零交叉面）</summary>
            public float IsoValue { get; set; }

            /// <summary>密度加权（ScreenedPoisson的screening项权重）</summary>
            public float DensityWeight { get; set; } = 1f;

            /// <summary>线性求解器最大迭代次数</summary>
            public int SolverIterations { get; set; } = 100;

            /// <summary>求解器收敛阈值</summary>
            public float SolverTolerance { get; set; } = 1e-5f;
        }

        /// <summary>
        /// 从点云和法线执行Poisson表面重建
        /// 输入：点云（必须包含法线）
        /// 输出：重建的三角网格
        /// </summary>
        /// <param name="pointCloud">输入点云（必须包含法线）</param>
        /// <param name="parameters">重建参数</param>
        /// <returns>重建的三角网格</returns>
        public static Result<Mesh> Reconstruct(PointCloud pointCloud, PoissonParameters? parameters = null)
        {
            ArgumentNullException.ThrowIfNull(pointCloud);

            if (pointCloud.Count < 4)
                return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "点云至少需要4个点");

            parameters ??= new PoissonParameters();

            // 验证法线可用性
            if (!pointCloud.HasNormals)
                return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "Poisson重建需要点云法线，请先估算法线");

            // 步骤1：计算点云包围盒
            var bbox = pointCloud.GetBoundingBox(false);

            // 步骤2：构建规则网格（简化版，未来替换为八叉树）
            int resolution = 1 << parameters.Depth; // 2^depth
            double voxelSize = Math.Max(bbox.Diagonal.Length / resolution, 1e-10);

            // 扩展包围盒（留1个体素的边距）
            var origin = new Point3d(
                bbox.Min.X - voxelSize,
                bbox.Min.Y - voxelSize,
                bbox.Min.Z - voxelSize);
            var dims = new int[] { resolution + 2, resolution + 2, resolution + 2 };

            // 步骤3：将法线散布到网格节点（构建右端项 b = -∇·n̄）
            var divergenceField = new float[dims[0] * dims[1] * dims[2]];
            var densityField = new float[dims[0] * dims[1] * dims[2]];

            ScatterNormalsToGrid(pointCloud, origin, voxelSize, dims, divergenceField, densityField);

            // 步骤4：求解泊松方程 Δχ = b（使用Jacobi迭代）
            var solutionField = new float[divergenceField.Length];
            SolvePoissonJacobi(divergenceField, densityField, dims, parameters, solutionField);

            // 步骤5：用MarchingCubes提取等值面
            // 将float[]转换为double[]
            var scalarFieldDouble = new double[solutionField.Length];
            for (int i = 0; i < solutionField.Length; i++)
                scalarFieldDouble[i] = solutionField[i];

            var meshResult = MarchingCubes.ExtractIsoSurface(
                scalarFieldDouble,
                (dims[0], dims[1], dims[2]),
                (voxelSize, voxelSize, voxelSize),
                origin,
                parameters.IsoValue);

            if (!meshResult.IsSuccess)
                return meshResult;

            var mesh = meshResult.Value;

            // 步骤6：后处理——移除低密度区域的三角形（ScreenedPoisson的screening）
            if (parameters.DensityWeight > 0)
            {
                mesh = RemoveLowDensityTriangles(mesh!, densityField, origin, voxelSize, dims, 0.1f);
            }

            mesh!.Compact();
            mesh.ComputeNormals();

            return Result<Mesh>.Success(mesh);
        }

        #region 法线散布

        /// <summary>
        /// 将点云法线散布到网格节点
        /// 对每个点，将其法线贡献分配到周围的8个网格节点（三线性插值权重）
        /// 同时构建密度场（用于后续的screening）
        /// </summary>
        private static void ScatterNormalsToGrid(PointCloud pointCloud, Point3d origin, double voxelSize,
            int[] dims, float[] divergenceField, float[] densityField)
        {
            double invVoxelSize = 1.0 / voxelSize;

            for (int i = 0; i < pointCloud.Count; i++)
            {
                var point = pointCloud.Points[i];
                var normal = pointCloud.Normals[i];

                // 计算连续网格坐标
                double fx = (point.X - origin.X) * invVoxelSize;
                double fy = (point.Y - origin.Y) * invVoxelSize;
                double fz = (point.Z - origin.Z) * invVoxelSize;

                // 取整到左下角网格节点
                int ix = (int)Math.Floor(fx);
                int iy = (int)Math.Floor(fy);
                int iz = (int)Math.Floor(fz);

                // 三线性插值权重
                double tx = fx - ix;
                double ty = fy - iy;
                double tz = fz - iz;

                // 散布法线到8个相邻节点
                for (int dz = 0; dz <= 1; dz++)
                {
                    for (int dy = 0; dy <= 1; dy++)
                    {
                        for (int dx = 0; dx <= 1; dx++)
                        {
                            int nx = ix + dx;
                            int ny = iy + dy;
                            int nz = iz + dz;

                            if (nx < 0 || nx >= dims[0] || ny < 0 || ny >= dims[1] || nz < 0 || nz >= dims[2])
                                continue;

                            // 三线性权重
                            double wx = dx == 0 ? (1.0 - tx) : tx;
                            double wy = dy == 0 ? (1.0 - ty) : ty;
                            double wz = dz == 0 ? (1.0 - tz) : tz;
                            double weight = wx * wy * wz;

                            int idx = nx + ny * dims[0] + nz * dims[0] * dims[1];

                            // 法线散布：将法线向量按权重分配到节点
                            // 散度 = ∇·n̄，通过有限差分近似
                            // 简化：直接将法线分量作为散度贡献
                            divergenceField[idx] += (float)(normal.X * weight);
                            divergenceField[idx] += (float)(normal.Y * weight);
                            divergenceField[idx] += (float)(normal.Z * weight);

                            // 密度场
                            densityField[idx] += (float)weight;
                        }
                    }
                }
            }

            // 计算散度（有限差分）
            // ∇·n̄ ≈ (n_x[i+1]-n_x[i-1])/(2h) + (n_y[j+1]-n_y[j-1])/(2h) + (n_z[k+1]-n_z[k-1])/(2h)
            // 当前简化：divergenceField已包含法线贡献，需要转换为散度
            ComputeDivergenceFromScatteredNormals(divergenceField, dims, (float)voxelSize);
        }

        /// <summary>
        /// 从散布的法线场计算散度
        /// 使用中心差分：∇·F ≈ (F_x[i+1]-F_x[i-1] + F_y[j+1]-F_y[j-1] + F_z[k+1]-F_z[k-1]) / (2h)
        /// </summary>
        private static void ComputeDivergenceFromScatteredNormals(float[] field, int[] dims, float h)
        {
            var divergence = new float[field.Length];
            float inv2h = 1.0f / (2.0f * h);

            int nx = dims[0], ny = dims[1], nz = dims[2];

            for (int iz = 1; iz < nz - 1; iz++)
            {
                for (int iy = 1; iy < ny - 1; iy++)
                {
                    for (int ix = 1; ix < nx - 1; ix++)
                    {
                        int idx = ix + iy * nx + iz * nx * ny;

                        // 中心差分计算散度
                        float dFxdx = (field[(ix + 1) + iy * nx + iz * nx * ny] - field[(ix - 1) + iy * nx + iz * nx * ny]) * inv2h;
                        float dFydy = (field[ix + (iy + 1) * nx + iz * nx * ny] - field[ix + (iy - 1) * nx + iz * nx * ny]) * inv2h;
                        float dFzdz = (field[ix + iy * nx + (iz + 1) * nx * ny] - field[ix + iy * nx + (iz - 1) * nx * ny]) * inv2h;

                        divergence[idx] = -(dFxdx + dFydy + dFzdz); // Δχ = -∇·n̄
                    }
                }
            }

            // 替换原场
            Array.Copy(divergence, field, field.Length);
        }

        #endregion

        #region 泊松方程求解

        /// <summary>
        /// 使用Jacobi迭代求解泊松方程 Δχ = b
        /// Δχ在规则网格上的离散形式：
        /// χ[i+1,j,k] + χ[i-1,j,k] + χ[i,j+1,k] + χ[i,j-1,k] + χ[i,j,k+1] + χ[i,j,k-1] - 6χ[i,j,k] = h² * b[i,j,k]
        ///
        /// Jacobi迭代：
        /// χ_new[i,j,k] = (χ[i+1,j,k] + χ[i-1,j,k] + χ[i,j+1,k] + χ[i,j-1,k] + χ[i,j,k+1] + χ[i,j,k-1] - h²*b[i,j,k]) / 6
        /// </summary>
        private static void SolvePoissonJacobi(float[] rhs, float[] density, int[] dims,
            PoissonParameters parameters, float[] solution)
        {
            int nx = dims[0], ny = dims[1], nz = dims[2];
            int totalSize = nx * ny * nz;
            float h2 = 1.0f; // 归一化网格间距

            var current = solution; // 初始为0
            var next = new float[totalSize];

            for (int iter = 0; iter < parameters.SolverIterations; iter++)
            {
                // Jacobi迭代：更新内部节点
                for (int iz = 1; iz < nz - 1; iz++)
                {
                    for (int iy = 1; iy < ny - 1; iy++)
                    {
                        for (int ix = 1; ix < nx - 1; ix++)
                        {
                            int idx = ix + iy * nx + iz * nx * ny;

                            // 6邻域Laplacian
                            float neighborSum =
                                current[(ix + 1) + iy * nx + iz * nx * ny] +
                                current[(ix - 1) + iy * nx + iz * nx * ny] +
                                current[ix + (iy + 1) * nx + iz * nx * ny] +
                                current[ix + (iy - 1) * nx + iz * nx * ny] +
                                current[ix + iy * nx + (iz + 1) * nx * ny] +
                                current[ix + iy * nx + (iz - 1) * nx * ny];

                            next[idx] = (neighborSum - h2 * rhs[idx]) / 6.0f;

                            // 密度加权（ScreenedPoisson screening项）
                            if (parameters.DensityWeight > 0 && density[idx] > 0)
                            {
                                // 在密度高的区域，解应趋近于0（screening约束）
                                float screeningWeight = parameters.DensityWeight * density[idx];
                                next[idx] = next[idx] / (1.0f + screeningWeight);
                            }
                        }
                    }
                }

                // 交换缓冲区
                (current, next) = (next, current);

                // 检查收敛（每10次迭代检查一次）
                if (iter > 0 && iter % 10 == 0)
                {
                    float maxChange = 0;
                    for (int i = 0; i < totalSize; i++)
                    {
                        float change = MathF.Abs(current[i] - next[i]);
                        if (change > maxChange) maxChange = change;
                    }

                    if (maxChange < parameters.SolverTolerance)
                        break;
                }
            }

            // 确保结果在solution中
            if (!ReferenceEquals(current, solution))
            {
                Array.Copy(current, solution, totalSize);
            }
        }

        #endregion

        #region 后处理

        /// <summary>
        /// 移除低密度区域的三角形
        /// ScreenedPoisson重建的后处理步骤：密度低于阈值的区域可能是外部的"尾巴"，需要移除
        /// </summary>
        private static Mesh RemoveLowDensityTriangles(Mesh mesh, float[] densityField,
            Point3d origin, double voxelSize, int[] dims, float densityThreshold)
        {
            double invVoxelSize = 1.0 / voxelSize;

            // 计算密度百分位阈值
            var densities = new List<float>();
            for (int i = 0; i < densityField.Length; i++)
            {
                if (densityField[i] > 0)
                    densities.Add(densityField[i]);
            }

            if (densities.Count == 0) return mesh;

            densities.Sort();
            float percentileThreshold = densities[(int)(densities.Count * densityThreshold)];

            // 标记低密度顶点
            var lowDensity = new bool[mesh.VertexCount];
            for (int v = 0; v < mesh.VertexCount; v++)
            {
                var p = mesh.Vertices[v];
                int ix = (int)((p.X - origin.X) * invVoxelSize);
                int iy = (int)((p.Y - origin.Y) * invVoxelSize);
                int iz = (int)((p.Z - origin.Z) * invVoxelSize);

                if (ix < 0 || ix >= dims[0] || iy < 0 || iy >= dims[1] || iz < 0 || iz >= dims[2])
                {
                    lowDensity[v] = true;
                    continue;
                }

                int idx = ix + iy * dims[0] + iz * dims[0] * dims[1];
                lowDensity[v] = densityField[idx] < percentileThreshold;
            }

            // 移除所有顶点都是低密度的面
            var facesToRemove = new HashSet<int>();
            for (int fi = 0; fi < mesh.FaceCount; fi++)
            {
                var f = mesh.Faces[fi];
                bool allLow = true;
                for (int k = 0; k < f.VertexCount; k++)
                {
                    if (!lowDensity[f[k]]) { allLow = false; break; }
                }
                if (allLow) facesToRemove.Add(fi);
            }

            if (facesToRemove.Count > 0)
            {
                MeshEditor.RemoveFaces(mesh, facesToRemove);
                mesh.Compact();
            }

            return mesh;
        }

        #endregion
    }
}
