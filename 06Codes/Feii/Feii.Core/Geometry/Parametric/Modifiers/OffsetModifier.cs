using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Parametric.Modifiers
{
    /// <summary>
    /// 偏移修改器，对曲面或曲线执行偏移操作
    /// 对标 Blender Solidify Modifier 和 Rhino Offset 命令
    /// </summary>
    public sealed class OffsetModifier : ModifierBase
    {
        private readonly FloatParameter _distanceParam;
        private readonly FloatParameter _toleranceParam;

        /// <summary>修改器名称</summary>
        public override string Name => "偏移";

        /// <summary>修改器类型名称</summary>
        public override string TypeName => "Offset";

        /// <summary>参数只读列表</summary>
        public override IReadOnlyList<ModifierParameter> Parameters { get; }

        /// <summary>
        /// 创建偏移修改器实例
        /// </summary>
        public OffsetModifier()
        {
            _distanceParam = new FloatParameter("Distance", "偏移距离", "偏移的距离值，正值沿法线正方向", 1.0)
            {
                MinValue = -10000.0,
                MaxValue = 10000.0
            };
            _toleranceParam = new FloatParameter("Tolerance", "容差", "几何运算精度", 1e-6)
            {
                MinValue = 1e-12,
                MaxValue = 1e-2
            };

            Parameters = [_distanceParam, _toleranceParam];
        }

        /// <summary>
        /// 对输入几何体应用偏移变换
        /// </summary>
        /// <param name="input">输入几何体</param>
        /// <param name="context">执行上下文</param>
        /// <returns>变换后的几何体，失败返回null</returns>
        public override GeometryBase? Apply(GeometryBase? input, ModifierContext context)
        {
            if (input is null) return null;

            double distance = _distanceParam.Value;
            double tolerance = _toleranceParam.Value;

            if (Math.Abs(distance) < GeometryMath.Epsilon)
            {
                return input.Duplicate();
            }

            return input switch
            {
                Surface surface => ApplyToSurface(surface, distance, tolerance, context),
                Curve curve => ApplyToCurve(curve, distance, tolerance, context),
                _ => ApplyToUnsupported(input, context)
            };
        }

        /// <summary>
        /// 深度克隆修改器
        /// </summary>
        /// <returns>克隆实例</returns>
        public override IModifier Clone()
        {
            var clone = new OffsetModifier();
            clone._distanceParam.Value = _distanceParam.Value;
            clone._toleranceParam.Value = _toleranceParam.Value;
            clone.IsEnabled = IsEnabled;
            return clone;
        }

        /// <summary>
        /// 对曲面执行偏移
        /// </summary>
        private static Surface? ApplyToSurface(Surface surface, double distance, double tolerance, ModifierContext context)
        {
            var result = surface.Offset(distance, tolerance);
            if (result is null)
            {
                context.LogCallback?.Invoke($"曲面偏移失败，距离={distance}，容差={tolerance}");
            }
            return result;
        }

        /// <summary>
        /// 对曲线执行偏移（使用世界XY平面）
        /// </summary>
        private static Curve? ApplyToCurve(Curve curve, double distance, double tolerance, ModifierContext context)
        {
            var result = curve.Offset(distance, Plane.WorldXY, tolerance);
            if (result is null)
            {
                context.LogCallback?.Invoke($"曲线偏移失败，距离={distance}，容差={tolerance}");
            }
            return result;
        }

        /// <summary>
        /// 处理不支持的几何类型
        /// </summary>
        private static GeometryBase ApplyToUnsupported(GeometryBase geometry, ModifierContext context)
        {
            context.LogCallback?.Invoke($"不支持的几何类型: {geometry.GetType().Name}，无法偏移，返回原始几何体");
            return geometry.Duplicate();
        }
    }
}
