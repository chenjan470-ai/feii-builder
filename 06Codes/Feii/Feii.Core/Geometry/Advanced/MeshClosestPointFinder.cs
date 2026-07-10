using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 网格最近点搜索算法
    /// 几何逻辑权威实现，位于Feii.Core.Geometry层
    /// GPU层通过GpuGeometryKernel委托调用此类
    /// </summary>
    public static class MeshClosestPointFinder
    {
        /// <summary>
        /// 查找网格中距离给定点最近的顶点
        /// </summary>
        public static Result<int> FindClosestVertex(Point3d point, Mesh mesh)
        {
            if (mesh == null || mesh.VertexCount == 0)
                return Result<int>.Failure(Error.Create(ErrorCodes.Geom.InvalidInput, "网格无效"));

            try
            {
                int closestIndex = 0;
                double minDistSq = double.MaxValue;

                for (int i = 0; i < mesh.VertexCount; i++)
                {
                    var dx = mesh.Vertices[i].X - point.X;
                    var dy = mesh.Vertices[i].Y - point.Y;
                    var dz = mesh.Vertices[i].Z - point.Z;
                    var distSq = dx * dx + dy * dy + dz * dz;

                    if (distSq < minDistSq)
                    {
                        minDistSq = distSq;
                        closestIndex = i;
                    }
                }

                return Result<int>.Success(closestIndex);
            }
            catch (Exception ex)
            {
                return Result<int>.Failure(Error.Create(ErrorCodes.Geom.ComputeFailed, $"最近点搜索失败: {ex.Message}"));
            }
        }
    }
}
