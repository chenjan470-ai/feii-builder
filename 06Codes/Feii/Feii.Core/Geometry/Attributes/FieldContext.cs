namespace Feii.Core.Geometry.Attributes
{
    /// <summary>
    /// 场上下文
    /// 提供场评估所需的数据环境
    /// 对标 Blender的FieldContext
    /// </summary>
    public class FieldContext
    {
        private readonly AttributeAccessor _accessor;
        private readonly AttributeDomain _domain;
        private readonly int _elementCount;

        /// <summary>属性访问器</summary>
        public AttributeAccessor Attributes => _accessor;

        /// <summary>当前域</summary>
        public AttributeDomain Domain => _domain;

        /// <summary>元素数量</summary>
        public int ElementCount => _elementCount;

        /// <summary>
        /// 构造场上下文
        /// </summary>
        /// <param name="accessor">属性访问器</param>
        /// <param name="domain">属性域</param>
        /// <param name="elementCount">元素数量</param>
        public FieldContext(AttributeAccessor accessor, AttributeDomain domain, int elementCount)
        {
            _accessor = accessor ?? throw new ArgumentNullException(nameof(accessor));
            _domain = domain;
            _elementCount = elementCount;
        }

        /// <summary>
        /// 获取内置属性
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="kind">内置属性种类</param>
        /// <returns>属性数据（GVArray）</returns>
        public GVArray<T> GetBuiltInAttribute<T>(BuiltInAttributeKind kind)
        {
            // 内置属性映射
            var name = kind switch
            {
                BuiltInAttributeKind.Position => "position",
                BuiltInAttributeKind.Normal => "normal",
                BuiltInAttributeKind.Index => "index",
                BuiltInAttributeKind.Id => "id",
                BuiltInAttributeKind.Selection => "selection",
                BuiltInAttributeKind.MaterialIndex => "material_index",
                BuiltInAttributeKind.ShadeSmooth => "shade_smooth",
                BuiltInAttributeKind.CurveRadius => "radius",
                BuiltInAttributeKind.CurveTilt => "tilt",
                _ => throw new ArgumentException($"未知的内置属性: {kind}")
            };

            return _accessor.GetAttribute<T>(name);
        }
    }

    /// <summary>
    /// 内置属性种类枚举
    /// </summary>
    public enum BuiltInAttributeKind
    {
        /// <summary>位置属性</summary>
        Position,

        /// <summary>法向量属性</summary>
        Normal,

        /// <summary>索引属性</summary>
        Index,

        /// <summary>标识属性</summary>
        Id,

        /// <summary>选择状态属性</summary>
        Selection,

        /// <summary>材质索引属性</summary>
        MaterialIndex,

        /// <summary>平滑着色属性</summary>
        ShadeSmooth,

        /// <summary>曲线半径属性</summary>
        CurveRadius,

        /// <summary>曲线倾斜属性</summary>
        CurveTilt
    }
}