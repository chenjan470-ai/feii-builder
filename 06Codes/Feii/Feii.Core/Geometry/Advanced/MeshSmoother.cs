using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.Numerics;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 网格平滑算法
    /// 几何逻辑权威实现，位于Feii.Core.Geometry层
    /// GPU层通过GpuGeometryKernel委托调用此类
    ///
    /// 支持：
    /// - Laplacian平滑（反距离加权）
    /// - Taubin平滑（低通滤波，避免收缩）
    /// - HC平滑（保留原始位置影响）
    /// </summary>
    public static class MeshSmoother
    {
        /// <summary>
        /// Laplacian平滑（反距离加权）
        /// 使用FeiiParallel并行加速大规模顶点计算
        /// 参考 Open3D FilterSmoothLaplacian 实现
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="iterations">迭代次数</param>
        /// <param name="lambda">平滑系数，默认0.5</param>
        public static Result<Mesh> Smooth(Mesh mesh, int iterations, double lambda = 0.5)
        {
            if (mesh == null || mesh.VertexCount == 0)
                return Result<Mesh>.Failure(Error.Create(ErrorCodes.Geom.InvalidInput, "网格无效"));

            try
            {
                var result = (Mesh)mesh.Duplicate();

                // 预构建邻接表，避免每次迭代重复构建
                var adjacency = result.BuildVertexAdjacency();

                for (int iter = 0; iter < iterations; iter++)
                {
                    var newVertices = new Point3d[result.VertexCount];

                    // 使用FeiiParallel并行计算顶点平滑
                    FeiiParallel.BlockStartEndWithLocal(
                        result.VertexCount,
                        () => new Point3d[result.VertexCount],
                        (start, end, local) =>
                        {
                            for (int i = start; i < end; i++)
                            {
                                newVertices[i] = ComputeSmoothedVertexInverseDistance(result, i, lambda, adjacency);
                            }
                        },
                        blockSize: 0);

                    for (int i = 0; i < result.VertexCount; i++)
                        result.Vertices[i] = newVertices[i];
                }

                result.ComputeNormals();
                return Result<Mesh>.Success(result);
            }
            catch (Exception ex)
            {
                return Result<Mesh>.Failure(Error.Create(ErrorCodes.Geom.ComputeFailed, $"网格平滑失败: {ex.Message}"));
            }
        }

        /// <summary>
        /// Taubin平滑（低通滤波）
        /// 交替使用正lambda和负mu做平滑，避免网格收缩
        /// 参考：Taubin, "A Signal Processing Approach to Fair Surface Design" (SIGGRAPH 1995)
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="iterations">迭代次数（每次迭代包含lambda步和mu步）</param>
        /// <param name="lambda">正平滑系数，默认0.5</param>
        /// <param name="mu">负平滑系数，默认-0.53（|mu|应略大于lambda）</param>
        public static Result<Mesh> SmoothTaubin(Mesh mesh, int iterations, double lambda = 0.5, double mu = -0.53)
        {
            if (mesh == null || mesh.VertexCount == 0)
                return Result<Mesh>.Failure(Error.Create(ErrorCodes.Geom.InvalidInput, "网格无效"));

            if (lambda <= 0)
                return Result<Mesh>.Failure(Error.Create(ErrorCodes.Geom.InvalidInput, "lambda必须大于0"));
            if (mu >= 0)
                return Result<Mesh>.Failure(Error.Create(ErrorCodes.Geom.InvalidInput, "mu必须小于0"));

            try
            {
                var result = (Mesh)mesh.Duplicate();

                // 预构建邻接表
                var adjacency = result.BuildVertexAdjacency();

                for (int iter = 0; iter < iterations; iter++)
                {
                    // 第一步：lambda平滑（收缩步）
                    var newVertices = new Point3d[result.VertexCount];
                    FeiiParallel.BlockStartEndWithLocal(
                        result.VertexCount,
                        () => new Point3d[result.VertexCount],
                        (start, end, local) =>
                        {
                            for (int i = start; i < end; i++)
                            {
                                newVertices[i] = ComputeSmoothedVertexInverseDistance(result, i, lambda, adjacency);
                            }
                        },
                        blockSize: 0);

                    for (int i = 0; i < result.VertexCount; i++)
                        result.Vertices[i] = newVertices[i];

                    // 第二步：mu平滑（膨胀步）
                    FeiiParallel.BlockStartEndWithLocal(
                        result.VertexCount,
                        () => new Point3d[result.VertexCount],
                        (start, end, local) =>
                        {
                            for (int i = start; i < end; i++)
                            {
                                newVertices[i] = ComputeSmoothedVertexInverseDistance(result, i, mu, adjacency);
                            }
                        },
                        blockSize: 0);

                    for (int i = 0; i < result.VertexCount; i++)
                        result.Vertices[i] = newVertices[i];
                }

                result.ComputeNormals();
                return Result<Mesh>.Success(result);
            }
            catch (Exception ex)
            {
                return Result<Mesh>.Failure(Error.Create(ErrorCodes.Geom.ComputeFailed, $"Taubin平滑失败: {ex.Message}"));
            }
        }

        /// <summary>
        /// HC平滑（Humphrey's Classes）
        /// 保留原始顶点位置的影响，防止过度收缩
        /// 公式：b = (1-beta)*original + beta*laplacian; v' = v + alpha*(b - v)
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="iterations">迭代次数</param>
        /// <param name="alpha">平滑强度，默认0.1</param>
        /// <param name="beta">原始位置保留比例，默认0.5</param>
        public static Result<Mesh> SmoothHC(Mesh mesh, int iterations, double alpha = 0.1, double beta = 0.5)
        {
            if (mesh == null || mesh.VertexCount == 0)
                return Result<Mesh>.Failure(Error.Create(ErrorCodes.Geom.InvalidInput, "网格无效"));

            try
            {
                var result = (Mesh)mesh.Duplicate();

                // 保存原始顶点位置
                var originalVertices = new Point3d[result.VertexCount];
                for (int i = 0; i < result.VertexCount; i++)
                    originalVertices[i] = result.Vertices[i];

                // 预构建邻接表
                var adjacency = result.BuildVertexAdjacency();

                for (int iter = 0; iter < iterations; iter++)
                {
                    var newVertices = new Point3d[result.VertexCount];

                    FeiiParallel.BlockStartEndWithLocal(
                        result.VertexCount,
                        () => new Point3d[result.VertexCount],
                        (start, end, local) =>
                        {
                            for (int i = start; i < end; i++)
                            {
                                newVertices[i] = ComputeHCVertex(result, i, originalVertices, alpha, beta, adjacency);
                            }
                        },
                        blockSize: 0);

                    for (int i = 0; i < result.VertexCount; i++)
                        result.Vertices[i] = newVertices[i];
                }

                result.ComputeNormals();
                return Result<Mesh>.Success(result);
            }
            catch (Exception ex)
            {
                return Result<Mesh>.Failure(Error.Create(ErrorCodes.Geom.ComputeFailed, $"HC平滑失败: {ex.Message}"));
            }
        }

        /// <summary>
        /// 反距离加权Laplacian平滑单顶点计算
        /// 参考 Open3D FilterSmoothLaplacianHelper：weight = 1.0 / (distance + 1e-12)
        /// </summary>
        private static Point3d ComputeSmoothedVertexInverseDistance(
            Mesh mesh, int vertexIndex, double lambda, Dictionary<int, List<int>> adjacency)
        {
            if (!adjacency.TryGetValue(vertexIndex, out var neighbors) || neighbors.Count == 0)
                return mesh.Vertices[vertexIndex];

            var vertex = mesh.Vertices[vertexIndex];
            double cx = 0, cy = 0, cz = 0;
            double totalWeight = 0;

            for (int ni = 0; ni < neighbors.Count; ni++)
            {
                int nbIdx = neighbors[ni];
                var nbVertex = mesh.Vertices[nbIdx];

                // 反距离加权：距离越近权重越大
                double dist = vertex.DistanceTo(nbVertex);
                double weight = 1.0 / (dist + 1e-12);
                totalWeight += weight;

                cx += weight * nbVertex.X;
                cy += weight * nbVertex.Y;
                cz += weight * nbVertex.Z;
            }

            if (totalWeight > 0)
            {
                double avgX = cx / totalWeight;
                double avgY = cy / totalWeight;
                double avgZ = cz / totalWeight;
                return new Point3d(
                    vertex.X + lambda * (avgX - vertex.X),
                    vertex.Y + lambda * (avgY - vertex.Y),
                    vertex.Z + lambda * (avgZ - vertex.Z));
            }

            return vertex;
        }

        /// <summary>
        /// HC平滑单顶点计算
        /// b = (1-beta)*original + beta*laplacian
        /// v' = v + alpha*(b - v)
        /// </summary>
        private static Point3d ComputeHCVertex(
            Mesh mesh, int vertexIndex, Point3d[] originalVertices,
            double alpha, double beta, Dictionary<int, List<int>> adjacency)
        {
            if (!adjacency.TryGetValue(vertexIndex, out var neighbors) || neighbors.Count == 0)
                return mesh.Vertices[vertexIndex];

            var vertex = mesh.Vertices[vertexIndex];
            var original = originalVertices[vertexIndex];

            // 计算反距离加权Laplacian
            double cx = 0, cy = 0, cz = 0;
            double totalWeight = 0;

            for (int ni = 0; ni < neighbors.Count; ni++)
            {
                int nbIdx = neighbors[ni];
                var nbVertex = mesh.Vertices[nbIdx];

                double dist = vertex.DistanceTo(nbVertex);
                double weight = 1.0 / (dist + 1e-12);
                totalWeight += weight;

                cx += weight * nbVertex.X;
                cy += weight * nbVertex.Y;
                cz += weight * nbVertex.Z;
            }

            if (totalWeight > 0)
            {
                // 加权平均邻域位置
                double avgX = cx / totalWeight;
                double avgY = cy / totalWeight;
                double avgZ = cz / totalWeight;

                // b = (1-beta)*original + beta*laplacian
                double bx = (1 - beta) * original.X + beta * avgX;
                double by = (1 - beta) * original.Y + beta * avgY;
                double bz = (1 - beta) * original.Z + beta * avgZ;

                // v' = v + alpha*(b - v)
                return new Point3d(
                    vertex.X + alpha * (bx - vertex.X),
                    vertex.Y + alpha * (by - vertex.Y),
                    vertex.Z + alpha * (bz - vertex.Z));
            }

            return vertex;
        }
    }
}
