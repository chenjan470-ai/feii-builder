using Feii.Shared.Errors;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 几何运算加速服务接口
    /// 定义在基础层，供Mesh/PointCloud等基础类型依赖
    /// 实现由Advanced层的GeometryAccelerationService提供
    /// </summary>
    public interface IGeometryAcceleration
    {
        /// <summary>顶点变换加速是否可用</summary>
        bool IsVertexTransformAvailable { get; }

        /// <summary>距离矩阵加速是否可用</summary>
        bool IsDistanceMatrixAvailable { get; }

        /// <summary>启用GPU加速的最小数据量阈值</summary>
        int VertexTransformThreshold { get; set; }

        /// <summary>启用距离矩阵加速的最小数据量阈值</summary>
        int DistanceMatrixThreshold { get; set; }

        /// <summary>
        /// 批量变换顶点
        /// 数据量达到阈值时使用GPU加速，否则返回null由调用方自行CPU处理
        /// </summary>
        Result<Point3d[]>? TryTransformVertices(Point3d[] vertices, Transform xform);

        /// <summary>
        /// 计算两组点之间的距离矩阵
        /// 数据量达到阈值时使用GPU加速，否则返回null由调用方自行CPU处理
        /// </summary>
        Result<double[]>? TryComputeDistanceMatrix(Point3d[] pointsA, Point3d[] pointsB);

        /// <summary>
        /// 计算单组点内部的距离矩阵（自身对自身）
        /// </summary>
        Result<double[]>? TryComputeDistanceMatrix(Point3d[] points);
    }

    /// <summary>
    /// 几何加速服务全局访问点
    /// 基础层类型通过此类访问加速服务，避免直接依赖Advanced层
    /// </summary>
    public static class GeometryAcceleration
    {
        private static IGeometryAcceleration? _current;

        /// <summary>当前加速服务实例（默认为无加速的空实现）</summary>
        public static IGeometryAcceleration Current => _current ?? DefaultAcceleration.Instance;

        /// <summary>
        /// 注册加速服务实例（由Advanced层的GeometryAccelerationService在初始化时调用）
        /// </summary>
        public static void Register(IGeometryAcceleration acceleration) => _current = acceleration;
    }

    /// <summary>
    /// 默认无加速实现（CPU保底）
    /// </summary>
    internal sealed class DefaultAcceleration : IGeometryAcceleration
    {
        internal static readonly DefaultAcceleration Instance = new();
        public bool IsVertexTransformAvailable => false;
        public bool IsDistanceMatrixAvailable => false;
        public int VertexTransformThreshold { get; set; } = int.MaxValue;
        public int DistanceMatrixThreshold { get; set; } = int.MaxValue;
        public Result<Point3d[]>? TryTransformVertices(Point3d[] vertices, Transform xform) => null;
        public Result<double[]>? TryComputeDistanceMatrix(Point3d[] pointsA, Point3d[] pointsB) => null;
        public Result<double[]>? TryComputeDistanceMatrix(Point3d[] points) => null;
    }
}
