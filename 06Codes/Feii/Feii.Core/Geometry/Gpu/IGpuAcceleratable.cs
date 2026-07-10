using Feii.Shared.Errors;
using System.Numerics;

namespace Feii.Core.Geometry.Gpu
{
    /// <summary>
    /// GPU加速器基础接口
    /// 由 Feii.Core.GPU 提供实现
    /// 仅包含加速器元信息，不包含具体操作方法
    /// 具体操作方法由 IGeometryAccelerator 等子接口定义
    /// </summary>
    public interface IGpuAccelerator
    {
        /// <summary>加速器名称</summary>
        string Name { get; }

        /// <summary>是否可用</summary>
        bool IsAvailable { get; }

        /// <summary>GPU显存大小（字节），0表示未知</summary>
        long VideoMemoryBytes { get; }

        /// <summary>最大工作组大小</summary>
        int MaxWorkGroupSize { get; }
    }

    /// <summary>
    /// 几何加速器接口
    /// 继承IGpuAccelerator，扩展几何计算专用方法
    /// 定义在 Feii.Core.Geometry层，由 Feii.Core.Gpu 层实现
    /// </summary>
    public interface IGeometryAccelerator : IGpuAccelerator
    {
        /// <summary>当前加速器类型名称</summary>
        string CurrentTypeName { get; }

        /// <summary>
        /// 初始化加速器
        /// </summary>
        Result<VoidResult> Initialize();

        /// <summary>
        /// 关闭加速器
        /// </summary>
        Result<VoidResult> Shutdown();

        /// <summary>
        /// 批量变换顶点（统一入口，替代原IGpuAccelerator.TransformVertices）
        /// </summary>
        Result<Point3d[]> TransformVertices(Point3d[] vertices, Matrix4x4 matrix);

        /// <summary>
        /// 批量变换顶点（double精度矩阵版本，避免float精度损失）
        /// matrix4x4RowMajor: 16元素4x4行优先double数组
        /// </summary>
        Result<Point3d[]> TransformVertices(Point3d[] vertices, double[] matrix4x4RowMajor);

        /// <summary>
        /// 构建空间索引
        /// </summary>
        Result<int[]> BuildSpatialIndex(Point3d[] points, double radius);

        /// <summary>
        /// 计算距离矩阵
        /// </summary>
        Result<double[]> ComputeDistanceMatrix(Point3d[] pointsA, Point3d[] pointsB);

        /// <summary>
        /// 健康检查：验证加速器是否真正可用
        /// 不同于IsAvailable仅检查状态标志，此方法执行实际测试验证
        /// </summary>
        bool IsHealthy();
    }

    /// <summary>
    /// GPU加速空间索引接口
    /// 定义在 Feii.Core，由 Feii.Core.GPU 实现
    /// </summary>
    public interface IGpuSpatialIndex
    {
        /// <summary>
        /// 查询指定半径内的点索引
        /// </summary>
        Result<int[]> Query(Point3d point, double radius);
    }

    /// <summary>
    /// GPU顶点变换接口
    /// 定义在 Feii.Core，由 Feii.Core.GPU 实现
    /// </summary>
    public interface IGpuVertexTransform
    {
        /// <summary>
        /// 批量变换顶点
        /// </summary>
        Result<Point3d[]> TransformAsync(Point3d[] vertices, Transform matrix);
    }

    /// <summary>
    /// GPU距离矩阵接口
    /// 定义在 Feii.Core，由 Feii.Core.GPU 实现
    /// </summary>
    public interface IGpuDistanceMatrix
    {
        /// <summary>
        /// 计算两组点之间的距离矩阵
        /// </summary>
        Result<double[]> Compute(Point3d[] pointsA, Point3d[] pointsB);
    }

    /// <summary>
    /// GPU健康检查接口
    /// 定义在 Feii.Core.Geometry层，由 Feii.Core.Gpu 层实现
    /// 用于降级链自动触发机制
    /// </summary>
    public interface IGpuHealthCheckable
    {
        /// <summary>是否应该降级到CPU</summary>
        bool ShouldDegrade();
    }
}
