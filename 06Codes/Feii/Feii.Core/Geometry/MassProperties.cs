using Feii.Core.Geometry.Breps;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 质量属性计算入口
    /// 对标 Rhino.Geometry.AreaMassProperties / VolumeMassProperties / LengthMassProperties
    /// 提供统一的静态计算方法
    /// </summary>
    public static class MassProperties
    {
        /// <summary>
        /// 计算面积质量属性
        /// </summary>
        /// <param name="geometry">几何对象</param>
        /// <returns>面积质量属性结果</returns>
        public static Result<AreaMassProperties> ComputeAreaMassProperties(GeometryBase geometry)
        {
            if (geometry == null)
                return Result<AreaMassProperties>.Failure("GEOMETRY_NULL", "几何对象不能为null");

            return geometry switch
            {
                Brep brep => AreaMassProperties.Compute(brep),
                Meshes.Mesh mesh => AreaMassProperties.Compute(mesh),
                Surfaces.Surface surface => AreaMassProperties.Compute(surface),
                Curves.Curve curve when curve.IsClosed => AreaMassProperties.Compute(curve),
                _ => Result<AreaMassProperties>.Failure("GEOMETRY_UNSUPPORTED", $"不支持的几何类型: {geometry.GetType().Name}")
            };
        }

        /// <summary>
        /// 计算体积质量属性
        /// </summary>
        /// <param name="geometry">几何对象</param>
        /// <returns>体积质量属性结果</returns>
        public static Result<VolumeMassProperties> ComputeVolumeMassProperties(GeometryBase geometry)
        {
            if (geometry == null)
                return Result<VolumeMassProperties>.Failure("GEOMETRY_NULL", "几何对象不能为null");

            return geometry switch
            {
                Brep brep => VolumeMassProperties.Compute(brep),
                Meshes.Mesh mesh => VolumeMassProperties.Compute(mesh),
                _ => Result<VolumeMassProperties>.Failure("GEOMETRY_UNSUPPORTED", $"不支持的几何类型: {geometry.GetType().Name}")
            };
        }

        /// <summary>
        /// 计算长度质量属性
        /// </summary>
        /// <param name="curve">曲线对象</param>
        /// <returns>长度质量属性结果</returns>
        public static Result<LengthMassProperties> ComputeLengthMassProperties(Curves.Curve curve)
        {
            if (curve == null)
                return Result<LengthMassProperties>.Failure("GEOMETRY_NULL", "曲线不能为null");

            return LengthMassProperties.Compute(curve);
        }
    }
}
