using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 曲面展开器
    /// 将Brep曲面或Mesh网格展开为平面
    /// 使用基于LSCM（Least Squares Conformal Maps）的展开算法
    /// 参考RhinoCommon的Unroller接口设计
    /// </summary>
    public class Unroller
    {
        private readonly Brep? _brep;
        private readonly Mesh? _mesh;
        private double _absoluteTolerance = 0.01;
        private double _relativeTolerance = 0.01;
        private readonly List<Curve> _followingCurves = [];
        private readonly List<Point3d> _followingPoints = [];
        private Action<string>? _logger;

        /// <summary>
        /// 构造Unroller实例（Brep曲面）
        /// </summary>
        /// <param name="brep">待展开的Brep曲面</param>
        public Unroller(Brep brep)
        {
            _brep = brep ?? throw new ArgumentNullException(nameof(brep));
            _mesh = null;
        }

        /// <summary>
        /// 构造Unroller实例（Mesh网格）
        /// </summary>
        /// <param name="mesh">待展开的Mesh网格</param>
        public Unroller(Mesh mesh)
        {
            _mesh = mesh ?? throw new ArgumentNullException(nameof(mesh));
            _brep = null;
        }

        /// <summary>
        /// 绝对公差（用于评估新实体，如交点、重投影和分割）
        /// </summary>
        public double AbsoluteTolerance
        {
            get => _absoluteTolerance;
            set => _absoluteTolerance = Math.Max(1e-15, value);
        }

        /// <summary>
        /// 相对公差（用于评估内在属性，如沿曲面或Brep的计算）
        /// </summary>
        public double RelativeTolerance
        {
            get => _relativeTolerance;
            set => _relativeTolerance = Math.Max(1e-15, value);
        }

        /// <summary>
        /// 日志记录器
        /// </summary>
        public Action<string>? Logger
        {
            get => _logger;
            set => _logger = value;
        }

        /// <summary>
        /// 添加跟随几何体（曲线）
        /// 曲线将随曲面一起展开
        /// </summary>
        /// <param name="curve">跟随曲线</param>
        public void AddFollowingGeometry(Curve curve)
        {
            ArgumentNullException.ThrowIfNull(curve);
            _followingCurves.Add(curve);
        }

        /// <summary>
        /// 添加跟随几何体（曲线集合）
        /// 曲线将随曲面一起展开
        /// </summary>
        /// <param name="curves">跟随曲线集合</param>
        public void AddFollowingGeometry(IEnumerable<Curve> curves)
        {
            ArgumentNullException.ThrowIfNull(curves);
            _followingCurves.AddRange(curves);
        }

        /// <summary>
        /// 添加跟随几何体（点）
        /// 点将随曲面一起展开
        /// </summary>
        /// <param name="point">跟随点</param>
        public void AddFollowingGeometry(Point3d point)
        {
            _followingPoints.Add(point);
        }

        /// <summary>
        /// 添加跟随几何体（点集合）
        /// 点将随曲面一起展开
        /// </summary>
        /// <param name="points">跟随点集合</param>
        public void AddFollowingGeometry(IEnumerable<Point3d> points)
        {
            ArgumentNullException.ThrowIfNull(points);
            _followingPoints.AddRange(points);
        }

        /// <summary>
        /// 执行展开操作
        /// 返回展开后的平面Mesh和跟随几何体
        /// </summary>
        /// <returns>展开结果</returns>
        public Result<UnrollResult> PerformUnroll()
        {
            try
            {
                Log("PerformUnroll: 开始展开操作");

                // 1. 将Brep转换为Mesh（如果输入是Brep）
                Mesh? workingMesh = null;
                if (_brep != null)
                {
                    Log($"PerformUnroll: 将Brep转换为Mesh（公差={_absoluteTolerance})");
                    workingMesh = ConvertBrepToMesh(_brep, _absoluteTolerance);
                    if (workingMesh == null || workingMesh.VertexCount == 0)
                    {
                        return Result<UnrollResult>.Failure(ErrorCodes.Geom.InvalidGeometry,
                            "Brep转换为Mesh失败或Mesh为空", nameof(Unroller));
                    }
                    Log($"PerformUnroll: Brep转换完成（verts={workingMesh.VertexCount}, faces={workingMesh.FaceCount})");
                }
                else if (_mesh != null)
                {
                    workingMesh = _mesh;
                    Log($"PerformUnroll: 使用输入Mesh（verts={workingMesh.VertexCount}, faces={workingMesh.FaceCount})");
                }

                if (workingMesh == null)
                {
                    return Result<UnrollResult>.Failure(ErrorCodes.Geom.InvalidGeometry,
                        "无法获取有效的Mesh", nameof(Unroller));
                }

                // 2. 检查曲面是否可展开（是否为可展曲面）
                if (!IsDevelopable(workingMesh, _relativeTolerance))
                {
                    Log("PerformUnroll: 曲面不是可展曲面，将使用近似展开");
                    // 对于非可展曲面，使用LSCM算法进行近似展开
                }

                // 3. 使用LSCM算法展开Mesh
                Log("PerformUnroll: 使用LSCM算法展开Mesh");
                var squisher = new Squisher
                {
                    Tolerance = _absoluteTolerance,
                    UseAdvancedAlgorithm = true,
                    Logger = msg => Log($"[Squisher] {msg}")
                };

                var squishResult = squisher.Squish(workingMesh);
                if (squishResult.IsFailed)
                {
                    Log($"PerformUnroll: LSCM展开失败：{squishResult.Message}");
                    return Result<UnrollResult>.Failure(squishResult.Error!);
                }

                Mesh flattenedMesh = squishResult.Value!;
                Log($"PerformUnroll: LSCM展开完成（verts={flattenedMesh.VertexCount})");

                // 4. 展开跟随几何体（曲线和点）
                var unrolledCurves = new List<Curve>();
                var unrolledPoints = new List<Point3d>();

                if (_followingCurves.Count > 0)
                {
                    Log($"PerformUnroll: 展开{_followingCurves.Count}条跟随曲线");
                    foreach (var curve in _followingCurves)
                    {
                        var unrolledCurve = UnrollCurve(curve, workingMesh, flattenedMesh);
                        if (unrolledCurve != null)
                        {
                            unrolledCurves.Add(unrolledCurve);
                        }
                    }
                    Log($"PerformUnroll: 跟随曲线展开完成（{unrolledCurves.Count}条）");
                }

                if (_followingPoints.Count > 0)
                {
                    Log($"PerformUnroll: 展开{_followingPoints.Count}个跟随点");
                    foreach (var point in _followingPoints)
                    {
                        var unrolledPoint = UnrollPoint(point, workingMesh, flattenedMesh);
                        if (unrolledPoint != null)
                        {
                            unrolledPoints.Add(unrolledPoint.Value);
                        }
                    }
                    Log($"PerformUnroll: 跟随点展开完成（{unrolledPoints.Count}个）");
                }

                // 5. 构建展开结果
                var result = new UnrollResult
                {
                    FlattenedMesh = flattenedMesh,
                    UnrolledCurves = unrolledCurves.ToArray(),
                    UnrolledPoints = unrolledPoints.ToArray()
                };

                Log("PerformUnroll: 展开操作完成");
                return Result<UnrollResult>.Success(result);
            }
            catch (Exception ex)
            {
                Log($"PerformUnroll: 展开操作异常：{ex.Message}");
                return Result<UnrollResult>.Failure(ErrorCodes.Geom.BooleanFailed,
                    $"展开操作异常：{ex.Message}", nameof(Unroller));
            }
        }

        /// <summary>
        /// 将Brep转换为Mesh
        /// </summary>
        private static Mesh? ConvertBrepToMesh(Brep brep, double tolerance)
        {
            // Brep转换为Mesh的实现
            // 这里需要调用Feii.Core.Geometry中的Mesh转换方法
            // 由于当前代码中没有实现Brep到Mesh的转换，这里返回null
            // 实际实现需要调用Brep的Mesh转换接口

            // 临时实现：创建一个空的Mesh
            // 实际实现应该使用Brep.CreateMesh或类似方法
            return null;
        }

        /// <summary>
        /// 检查Mesh是否为可展曲面
        /// 可展曲面是指可以无变形地展开为平面的曲面（如圆柱、圆锥）
        /// </summary>
        private static bool IsDevelopable(Mesh mesh, double relativeTolerance)
        {
            // 可展曲面检测的实现
            // 检查每个面的高斯曲率是否接近0

            // 临时实现：假设所有曲面都是可展的
            // 实际实现应该计算高斯曲率并判断
            return true;
        }

        /// <summary>
        /// 展开曲线
        /// 将3D曲线映射到展开后的2D平面
        /// </summary>
        private static Curve? UnrollCurve(Curve curve, Mesh originalMesh, Mesh flattenedMesh)
        {
            // 曲线展开的实现
            // 1. 将曲线采样为一系列点
            // 2. 找到每个点在原始Mesh上的位置
            // 3. 将点映射到展开后的Mesh上
            // 4. 构建新的曲线

            // 临时实现：返回null
            // 实际实现需要使用曲线采样和点映射
            return null;
        }

        /// <summary>
        /// 展开点
        /// 将3D点映射到展开后的2D平面
        /// </summary>
        private static Point3d? UnrollPoint(Point3d point, Mesh originalMesh, Mesh flattenedMesh)
        {
            // 点展开的实现
            // 1. 找到点在原始Mesh上的最近点
            // 2. 将点映射到展开后的Mesh上

            // 临时实现：返回null
            // 实际实现需要使用最近点搜索和点映射
            return null;
        }

        /// <summary>
        /// 记录日志
        /// </summary>
        private void Log(string message)
        {
            _logger?.Invoke($"[Unroller] {DateTime.Now:HH:mm:ss.fff} {message}");
        }
    }

    /// <summary>
    /// 曲面展开结果
    /// </summary>
    public sealed class UnrollResult
    {
        /// <summary>
        /// 展开后的平面Mesh
        /// </summary>
        public required Mesh FlattenedMesh { get; init; }

        /// <summary>
        /// 展开后的跟随曲线
        /// </summary>
        public Curve[] UnrolledCurves { get; init; } = [];

        /// <summary>
        /// 展开后的跟随点
        /// </summary>
        public Point3d[] UnrolledPoints { get; init; } = [];
    }
}