using Feii.Core.Geometry.Gpu;
using Feii.Shared.Errors;
using Feii.Shared.Logging;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 几何运算GPU加速服务
    /// 位于Feii.Core.Geometry层，作为Geometry层调用GPU加速的统一入口
    ///
    /// 架构职责：
    /// - Geometry层通过此类访问GPU加速能力
    /// - 此类持有IGeometryAccelerator引用，委托给AdaptiveAccelerator执行
    /// - 不实现任何几何算法，仅做加速调度和数据搬运
    ///
    /// 降级链：CUDA/HIP → Vulkan Compute → CPU-SIMD → CPU-Scalar（由IGeometryAccelerator内部保证）
    ///
    /// 使用方式：
    /// - DI注入：通过构造函数注入（推荐，由FeiiServiceCollectionExtensions注册）
    /// - 单例访问：通过Instance属性（适用于Mesh/PointCloud等无法DI注入的类）
    /// </summary>
    public class GeometryAccelerationService
    {
        private static readonly Lazy<GeometryAccelerationService> _defaultInstance = new(() => new());
        private static GeometryAccelerationService? _instance;

        private readonly IGeometryAccelerator? _accelerator;
        private readonly ILogger? _logger;
        private volatile bool _degraded;

        /// <summary>上次降级检查时间戳，用于定期恢复检查</summary>
        private DateTime _lastDegradedCheck = DateTime.MinValue;

        /// <summary>恢复检查间隔（秒）</summary>
        private const int RecoveryCheckIntervalSeconds = 60;

        /// <summary>
        /// 全局实例（由DI容器初始化，或使用默认无加速实例）
        /// Mesh/PointCloud等无法DI注入的类通过此属性访问加速服务
        /// </summary>
        public static GeometryAccelerationService Instance => _instance ?? _defaultInstance.Value;

        /// <summary>GPU加速是否可用</summary>
        public bool IsAvailable => _accelerator != null && _accelerator.IsAvailable;

        /// <summary>顶点变换加速是否可用</summary>
        public bool IsVertexTransformAvailable => _accelerator != null && _accelerator.IsAvailable;

        /// <summary>距离矩阵加速是否可用</summary>
        public bool IsDistanceMatrixAvailable => _accelerator != null && _accelerator.IsAvailable;

        /// <summary>启用GPU加速的最小数据量阈值</summary>
        public int VertexTransformThreshold { get; set; } = 1000;

        /// <summary>启用距离矩阵加速的最小数据量阈值</summary>
        public int DistanceMatrixThreshold { get; set; } = 500;

        /// <summary>
        /// 默认构造（无加速，CPU保底）
        /// </summary>
        public GeometryAccelerationService() { }

        /// <summary>
        /// 带IGeometryAccelerator构造（DI注入，统一入口）
        /// </summary>
        public GeometryAccelerationService(
            IGeometryAccelerator? accelerator = null,
            ILogger? logger = null)
        {
            _accelerator = accelerator;
            _logger = logger;
        }

        /// <summary>
        /// 设置全局实例（由DI容器在应用启动时调用）
        /// </summary>
        public static void Initialize(GeometryAccelerationService instance)
        {
            _instance = instance ?? throw new ArgumentNullException(nameof(instance));
        }

        #region 顶点变换加速

        /// <summary>
        /// 批量变换顶点
        /// 数据量达到阈值时使用GPU加速，否则返回null由调用方自行CPU处理
        /// 使用double[]矩阵传递，避免float精度损失
        /// </summary>
        /// <param name="vertices">顶点数组</param>
        /// <param name="xform">变换矩阵</param>
        /// <returns>变换后的顶点数组，GPU不可用或数据量不足时返回null</returns>
        public Result<Point3d[]>? TryTransformVertices(Point3d[] vertices, Transform xform)
        {
            if (_degraded)
                TryRecover();

            if (_degraded || _accelerator == null || !_accelerator.IsAvailable || vertices.Length < VertexTransformThreshold)
                return null;

            try
            {
                var matrix = ConvertToDoubleArray4x4(xform);
                var result = _accelerator.TransformVertices(vertices, matrix);
                if (result.IsFailed)
                {
                    _logger?.LogWarn($"GPU顶点变换失败: {result.Error?.Message}，将使用CPU回退");
                    CheckAndSetDegraded();
                    return null;
                }
                return result;
            }
            catch (Exception ex)
            {
                _logger?.LogWarn($"GPU顶点变换异常: {ex.Message}，将使用CPU回退");
                CheckAndSetDegraded();
                return null;
            }
        }

        #endregion

        #region 距离矩阵加速

        /// <summary>
        /// 计算两组点之间的距离矩阵
        /// 数据量达到阈值时使用GPU加速，否则返回null由调用方自行CPU处理
        /// </summary>
        /// <param name="pointsA">点集A</param>
        /// <param name="pointsB">点集B</param>
        /// <returns>距离矩阵（行主序，pointsA.Length * pointsB.Length），GPU不可用时返回null</returns>
        public Result<double[]>? TryComputeDistanceMatrix(Point3d[] pointsA, Point3d[] pointsB)
        {
            if (_degraded)
                TryRecover();

            if (_degraded || _accelerator == null || !_accelerator.IsAvailable
                || pointsA.Length < DistanceMatrixThreshold || pointsB.Length < DistanceMatrixThreshold)
                return null;

            try
            {
                var result = _accelerator.ComputeDistanceMatrix(pointsA, pointsB);
                if (result.IsFailed)
                {
                    _logger?.LogWarn($"GPU距离矩阵计算失败: {result.Error?.Message}，将使用CPU回退");
                    CheckAndSetDegraded();
                    return null;
                }
                return result;
            }
            catch (Exception ex)
            {
                _logger?.LogWarn($"GPU距离矩阵计算异常: {ex.Message}，将使用CPU回退");
                CheckAndSetDegraded();
                return null;
            }
        }

        /// <summary>
        /// 计算单组点内部的距离矩阵（自身对自身）
        /// </summary>
        public Result<double[]>? TryComputeDistanceMatrix(Point3d[] points)
        {
            return TryComputeDistanceMatrix(points, points);
        }

        /// <summary>
        /// 构建空间索引
        /// 委托给IGeometryAccelerator.BuildSpatialIndex
        /// </summary>
        /// <param name="points">点集</param>
        /// <param name="radius">查询半径</param>
        /// <returns>空间索引结果，GPU不可用时返回null</returns>
        public Result<int[]>? TryBuildSpatialIndex(Point3d[] points, double radius)
        {
            if (_degraded)
                TryRecover();

            if (_degraded || _accelerator == null || !_accelerator.IsAvailable)
                return null;

            try
            {
                var result = _accelerator.BuildSpatialIndex(points, radius);
                if (result.IsFailed)
                {
                    _logger?.LogWarn($"GPU空间索引构建失败: {result.Error?.Message}，将使用CPU回退");
                    CheckAndSetDegraded();
                    return null;
                }
                return result;
            }
            catch (Exception ex)
            {
                _logger?.LogWarn($"GPU空间索引构建异常: {ex.Message}，将使用CPU回退");
                CheckAndSetDegraded();
                return null;
            }
        }

        /// <summary>
        /// 检查GPU健康状态，如果应降级则设置降级标志
        /// 不仅检查IsAvailable，还调用IsHealthy()做真实健康检查
        /// 包含恢复机制：每60秒重新检查一次，如果加速器恢复则清除降级标志
        /// </summary>
        private void CheckAndSetDegraded()
        {
            if (_accelerator == null)
            {
                _degraded = true;
                return;
            }

            if (!_accelerator.IsAvailable || !_accelerator.IsHealthy())
            {
                _degraded = true;
                _lastDegradedCheck = DateTime.UtcNow;
                _logger?.LogWarn("GPU降级链已触发，后续运算将使用CPU路径");
                return;
            }

            // 加速器仍然可用，不降级
        }

        /// <summary>
        /// 尝试恢复：如果已降级且距上次检查超过60秒，重新检查加速器健康状态
        /// 如果加速器恢复，清除降级标志
        /// </summary>
        private void TryRecover()
        {
            if (!_degraded || _accelerator == null)
                return;

            DateTime now = DateTime.UtcNow;
            if ((now - _lastDegradedCheck).TotalSeconds < RecoveryCheckIntervalSeconds)
                return;

            _lastDegradedCheck = now;

            try
            {
                if (_accelerator.IsAvailable && _accelerator.IsHealthy())
                {
                    _degraded = false;
                    _logger?.LogInfo("GPU加速已恢复，后续运算将使用GPU路径");
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarn($"GPU恢复检查异常: {ex.Message}");
            }
        }

        #endregion

        #region Transform到double[]矩阵转换

        /// <summary>
        /// 将Feii.Core.Geometry.Transform转换为double[]（16元素4x4行优先数组）
        /// 保持double精度，避免float精度损失
        /// Transform使用行主序存储，输出数组也为行主序
        /// </summary>
        private static double[] ConvertToDoubleArray4x4(Transform transform)
        {
            return
            [
                transform[0, 0], transform[0, 1], transform[0, 2], transform[0, 3],
                transform[1, 0], transform[1, 1], transform[1, 2], transform[1, 3],
                transform[2, 0], transform[2, 1], transform[2, 2], transform[2, 3],
                transform[3, 0], transform[3, 1], transform[3, 2], transform[3, 3]
            ];
        }

        #endregion
    }
}
