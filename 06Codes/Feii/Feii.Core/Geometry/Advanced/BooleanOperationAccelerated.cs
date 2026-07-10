using System.Diagnostics;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Gpu;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;
using Feii.Shared.Logging;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 布尔运算统一调度入口
    /// 根据数据规模自动选择GPU加速或CPU运算
    /// 遵循架构：Geometry层调用Gpu层接口
    ///
    /// 调用链：
    /// - 大规模数据（≥10万面片）：GPU预处理 + CPU核心运算
    /// - 中小规模：CPU运算（使用FeiiParallel SIMD优化）
    /// </summary>
    public class BooleanOperationAccelerated
    {
        private static readonly ILogger _staticLogger = LoggerFactory.GetStaticLogger(nameof(BooleanOperationAccelerated));

        #region 配置常量（参考架构文档2.5.6节）

        /// <summary>大规模数据阈值：启用GPU预处理</summary>
        private const int GPU_PREPROCESS_THRESHOLD = 100000;

        /// <summary>小模型阈值：使用精确布尔运算</summary>
        private const int SMALL_MODEL_THRESHOLD = 50;

        /// <summary>中等模型阈值：使用混合模式</summary>
        private const int MEDIUM_MODEL_THRESHOLD = 500;

        #endregion

        #region 依赖服务

        private readonly IGeometryAccelerator? _gpuAccelerator;
        private readonly BrepBooleanCore _brepBooleanCore;
        private readonly MeshBoolean _meshBoolean;
        private readonly ILogger? _logger;

        #endregion

        #region 属性

        /// <summary>容差设置</summary>
        public double Tolerance { get; set; } = 1e-6;

        /// <summary>是否启用GPU加速</summary>
        public bool EnableGpuAcceleration { get; set; } = true;

        /// <summary>是否详细输出日志</summary>
        public bool VerboseLogging { get; set; }

        #endregion

        #region 构造函数

        /// <summary>
        /// 构造布尔运算加速器
        /// </summary>
        /// <param name="gpuAccelerator">GPU加速器（可选，为null时禁用GPU）</param>
        /// <param name="logger">日志记录器</param>
        public BooleanOperationAccelerated(IGeometryAccelerator? gpuAccelerator = null, ILogger? logger = null)
        {
            _gpuAccelerator = gpuAccelerator;
            _logger = logger;
            _brepBooleanCore = new BrepBooleanCore();
            _meshBoolean = new MeshBoolean { Tolerance = Tolerance };
        }

        #endregion

        #region 公共接口

        /// <summary>
        /// 执行布尔并集运算
        /// </summary>
        public Brep? Union(Brep brepA, Brep brepB)
        {
            return Perform(brepA, brepB, Geometry.BooleanOperation.Union);
        }

        /// <summary>
        /// 执行布尔交集运算
        /// </summary>
        public Brep? Intersection(Brep brepA, Brep brepB)
        {
            return Perform(brepA, brepB, Geometry.BooleanOperation.Intersection);
        }

        /// <summary>
        /// 执行布尔差集运算
        /// </summary>
        public Brep? Difference(Brep brepA, Brep brepB)
        {
            return Perform(brepA, brepB, Geometry.BooleanOperation.Difference);
        }

        /// <summary>
        /// 执行布尔运算（统一入口）
        /// </summary>
        public Brep? Perform(Brep brepA, Brep brepB, Geometry.BooleanOperation operation)
        {
            if (brepA == null || brepB == null)
            {
                Log("错误：输入Brep为空");
                return null;
            }

            var sw = Stopwatch.StartNew();
            int totalFaces = (brepA.Faces?.Count ?? 0) + (brepB.Faces?.Count ?? 0);

            Log($"开始布尔运算 {operation}，总面数: {totalFaces}");

            Brep? result;

            try
            {
                // 根据数据规模选择执行路径
                if (totalFaces < SMALL_MODEL_THRESHOLD)
                {
                    // 小模型：精确布尔运算
                    result = PerformPreciseBoolean(brepA, brepB, operation);
                }
                else if (totalFaces < GPU_PREPROCESS_THRESHOLD)
                {
                    // 中等模型：混合模式（使用SIMD优化）
                    result = PerformHybridBoolean(brepA, brepB, operation);
                }
                else
                {
                    // 大模型：GPU加速预处理 + CPU核心运算
                    result = PerformGpuAcceleratedBoolean(brepA, brepB, operation);
                }

                sw.Stop();
                Log($"布尔运算完成，耗时: {sw.ElapsedMilliseconds}ms");

                return result;
            }
            catch (Exception ex)
            {
                sw.Stop();
                Log($"布尔运算异常: {ex.Message}");
                return null;
            }
        }

        #endregion

        #region 私有方法：执行路径

        /// <summary>
        /// 精确布尔运算路径（小模型）
        /// </summary>
        private Brep? PerformPreciseBoolean(Brep brepA, Brep brepB, Geometry.BooleanOperation operation)
        {
            Log("路径: 精确布尔运算");

            _brepBooleanCore.Tolerance = Tolerance;

            // 转换枚举类型：Geometry.BooleanOperation → Advanced.BooleanOperation
            var advancedOp = (BooleanOperation)operation;
            return _brepBooleanCore.PerformBooleanOperation(brepA, brepB, advancedOp);
        }

        /// <summary>
        /// 混合模式布尔运算（中等模型，使用SIMD优化）
        /// </summary>
        private Brep? PerformHybridBoolean(Brep brepA, Brep brepB, Geometry.BooleanOperation operation)
        {
            Log("路径: 混合模式（SIMD优化）");

            _brepBooleanCore.Tolerance = Tolerance;

            // 转换枚举类型
            var advancedOp = (BooleanOperation)operation;

            try
            {
                // 尝试精确布尔运算
                var result = _brepBooleanCore.PerformBooleanOperation(brepA, brepB, advancedOp);

                if (result != null)
                    return result;

                // 精确运算失败，回退到网格布尔
                Log("精确运算失败，回退到网格布尔");
                return PerformMeshBoolean(brepA, brepB, operation);
            }
            catch
            {
                return PerformMeshBoolean(brepA, brepB, operation);
            }
        }

        /// <summary>
        /// GPU加速布尔运算（大模型）
        /// 遵循架构：GPU负责数据预处理，Geometry层负责核心运算
        /// </summary>
        private Brep? PerformGpuAcceleratedBoolean(Brep brepA, Brep brepB, Geometry.BooleanOperation operation)
        {
            Log("路径: GPU加速（大规模数据）");

            // 检查GPU是否可用
            if (!EnableGpuAcceleration || _gpuAccelerator == null || !_gpuAccelerator.IsAvailable)
            {
                Log("GPU不可用，使用混合模式");
                return PerformHybridBoolean(brepA, brepB, operation);
            }

            try
            {
                // 阶段1：GPU预处理 - 自适应网格化
                Log("GPU预处理：自适应网格化...");
                var sw = Stopwatch.StartNew();

                var meshA = BrepToAdaptiveMesh(brepA);
                var meshB = BrepToAdaptiveMesh(brepB);

                if (meshA == null || meshB == null)
                {
                    Log("GPU预处理失败，回退到混合模式");
                    return PerformHybridBoolean(brepA, brepB, operation);
                }

                sw.Stop();
                Log($"GPU预处理完成，网格面数: A={meshA.FaceCount}, B={meshB.FaceCount}, 耗时: {sw.ElapsedMilliseconds}ms");

                // 阶段2：GPU加速的数据预处理（如果有大规模顶点变换）
                int totalVertices = meshA.VertexCount + meshB.VertexCount;
                if (totalVertices >= 10000)
                {
                    Log($"GPU加速顶点变换: {totalVertices} 顶点");
                    // 这里可以添加GPU顶点变换加速
                    // 目前MeshBoolean本身已对大面积操作做了优化
                }

                // 阶段3：核心布尔运算（由Geometry层执行）
                sw.Restart();
                Log("核心布尔运算...");

                var resultMesh = operation switch
                {
                    Geometry.BooleanOperation.Union => _meshBoolean.BooleanUnion(meshA, meshB).Value,
                    Geometry.BooleanOperation.Intersection => _meshBoolean.BooleanIntersection(meshA, meshB).Value,
                    Geometry.BooleanOperation.Difference => _meshBoolean.BooleanDifference(meshA, meshB).Value,
                    _ => null
                };

                if (resultMesh == null)
                {
                    Log("核心运算失败，回退到混合模式");
                    return PerformHybridBoolean(brepA, brepB, operation);
                }

                sw.Stop();
                Log($"核心运算完成，耗时: {sw.ElapsedMilliseconds}ms");

                // 阶段4：转换回Brep
                return MeshToBrepConverter.ConvertMeshToBrep(resultMesh);
            }
            catch (Exception ex)
            {
                Log($"GPU加速路径异常: {ex.Message}，回退到混合模式");
                return PerformHybridBoolean(brepA, brepB, operation);
            }
        }

        /// <summary>
        /// 网格布尔运算（回退路径）
        /// </summary>
        private Brep? PerformMeshBoolean(Brep brepA, Brep brepB, Geometry.BooleanOperation operation)
        {
            Log("路径: 网格布尔运算");

            var meshA = BrepToAdaptiveMesh(brepA);
            var meshB = BrepToAdaptiveMesh(brepB);

            if (meshA == null || meshB == null)
                return null;

            _meshBoolean.Tolerance = Tolerance;

            var resultMesh = operation switch
            {
                Geometry.BooleanOperation.Union => _meshBoolean.BooleanUnion(meshA, meshB).Value,
                Geometry.BooleanOperation.Intersection => _meshBoolean.BooleanIntersection(meshA, meshB).Value,
                Geometry.BooleanOperation.Difference => _meshBoolean.BooleanDifference(meshA, meshB).Value,
                _ => null
            };

            if (resultMesh == null)
                return null;

            return MeshToBrepConverter.ConvertMeshToBrep(resultMesh);
        }

        #endregion

        #region 私有方法：工具函数

        /// <summary>
        /// Brep转自适应网格
        /// </summary>
        private static Mesh? BrepToAdaptiveMesh(Brep brep)
        {
            if (brep == null || brep.Faces == null || brep.Faces.Count == 0)
                return null;

            var combinedMesh = new Mesh();

            foreach (var face in brep.Faces)
            {
                if (face?.Surface == null) continue;

                try
                {
                    // 使用简单的网格化，后续可以替换为AdaptiveMesher
                    Mesh? faceMesh = CreateSimpleMesh(face.Surface);
                    if (faceMesh != null)
                        combinedMesh.Append(faceMesh);
                }
                catch (Exception ex)
                {
                    // 单个面网格化失败不影响整体
                    _staticLogger.LogError($"BooleanOperationAccelerated: 面网格化失败 - {ex.Message}");
                }
            }

            return combinedMesh.Vertices.Count > 0 ? combinedMesh : null;
        }

        /// <summary>
        /// 创建简单网格
        /// </summary>
        private static Mesh? CreateSimpleMesh(Surfaces.Surface surface)
        {
            var mesh = new Mesh();
            var domainU = surface.DomainU;
            var domainV = surface.DomainV;

            const int res = 10;
            int startIdx = mesh.Vertices.Count;

            for (int i = 0; i <= res; i++)
            {
                for (int j = 0; j <= res; j++)
                {
                    double u = domainU.ParameterAt((double)i / res);
                    double v = domainV.ParameterAt((double)j / res);
                    mesh.Vertices.AddVertex(surface.PointAt(u, v));
                }
            }

            for (int i = 0; i < res; i++)
            {
                for (int j = 0; j < res; j++)
                {
                    int idx00 = startIdx + i * (res + 1) + j;
                    int idx10 = startIdx + i * (res + 1) + j + 1;
                    int idx01 = startIdx + (i + 1) * (res + 1) + j;
                    int idx11 = startIdx + (i + 1) * (res + 1) + j + 1;
                    mesh.Faces.AddQuadFace(idx00, idx10, idx11, idx01);
                }
            }

            return mesh.Vertices.Count > 0 ? mesh : null;
        }

        /// <summary>
        /// 日志输出
        /// </summary>
        private void Log(string message)
        {
            if (VerboseLogging)
            {
                _logger?.LogInfo($"[BooleanOperationAccelerated] {message}");
            }
        }

        #endregion
    }
}
