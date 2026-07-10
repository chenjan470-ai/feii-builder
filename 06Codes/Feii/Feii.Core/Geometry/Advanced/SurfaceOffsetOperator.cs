using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 曲面偏移操作实现
    /// 实现 IOffsetOperator 接口
    /// 对标 OCCT BRepOffsetAPI_MakeOffsetShape 和 RhinoCommon Brep.Offset
    /// </summary>
    public class SurfaceOffsetOperator : IOffsetOperator
    {
        private double _distance;
        private double _tolerance = 1e-6;
        private bool _bothSides;
        private bool _createSolid;

        /// <summary>偏移距离</summary>
        public double Distance { get => _distance; set => _distance = value; }

        /// <summary>拟合容差</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = value; }

        /// <summary>是否双侧偏移</summary>
        public bool BothSides { get => _bothSides; set => _bothSides = value; }

        /// <summary>是否创建实体（偏移面与原面之间创建连接壁面）</summary>
        public bool CreateSolid { get => _createSolid; set => _createSolid = value; }

        /// <summary>
        /// 偏移曲面
        /// </summary>
        /// <param name="surface">原始曲面</param>
        /// <returns>偏移结果</returns>
        public Result<Surface> OffsetSurface(Surface surface, double distance, double tolerance)
        {
            if (surface is null)
                return Result<Surface>.Failure("GEOMETRY_NULL_INPUT", "输入曲面为null", "SurfaceOffsetOperator");

            var result = surface.Offset(distance, tolerance);
            if (result is null)
                return Result<Surface>.Failure("GEOMETRY_OFFSET_FAILED", "曲面偏移失败", "SurfaceOffsetOperator");

            return Result<Surface>.Success(result);
        }

        /// <summary>
        /// 偏移曲线
        /// </summary>
        /// <param name="curve">原始曲线</param>
        /// <param name="normal">偏移平面法向量</param>
        /// <param name="distance">偏移距离</param>
        /// <param name="tolerance">拟合容差</param>
        /// <returns>偏移结果</returns>
        public Result<Curve> OffsetCurve(Curve curve, Vector3d normal, double distance, double tolerance)
        {
            if (curve is null)
                return Result<Curve>.Failure("GEOMETRY_NULL_INPUT", "输入曲线为null", "SurfaceOffsetOperator");

            // 从法向量构造偏移平面
            var plane = new Plane(Point3d.Origin, normal);
            var result = curve.Offset(distance, plane, tolerance);
            if (result is null)
                return Result<Curve>.Failure("GEOMETRY_OFFSET_FAILED", "曲线偏移失败", "SurfaceOffsetOperator");

            return Result<Curve>.Success(result);
        }

        /// <summary>
        /// 双侧偏移曲面
        /// </summary>
        /// <param name="surface">原始曲面</param>
        /// <returns>两个偏移曲面（正方向和负方向）</returns>
        public (Surface? Positive, Surface? Negative) OffsetBothSides(Surface surface)
        {
            if (surface is null) return (null, null);
            var positive = surface.Offset(_distance, _tolerance);
            var negative = surface.Offset(-_distance, _tolerance);
            return (positive, negative);
        }
    }
}
