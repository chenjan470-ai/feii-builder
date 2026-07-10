namespace Feii.Core.Geometry.Attributes
{
    /// <summary>
    /// 场（Field）
    /// 场是一个函数，将输入数据转换为输出数据
    /// 场不存储值，而是存储操作指令，在评估时才计算实际值
    /// 对标 Blender的Field系统
    /// </summary>
    /// <typeparam name="T">场的数据类型</typeparam>
    public abstract class Field<T>
    {
        /// <summary>场的数据类型</summary>
        public Type DataType => typeof(T);

        /// <summary>
        /// 在指定上下文中评估场
        /// </summary>
        /// <param name="context">场上下文</param>
        /// <returns>评估结果（GVArray）</returns>
        public abstract GVArray<T> Evaluate(FieldContext context);

        /// <summary>
        /// 在指定上下文中评估单个元素
        /// </summary>
        /// <param name="context">场上下文</param>
        /// <param name="index">元素索引</param>
        /// <returns>单个元素的值</returns>
        public T EvaluateSingle(FieldContext context, int index)
        {
            var array = Evaluate(context);
            return array.Get(index);
        }

        /// <summary>
        /// 创建常量场（所有元素返回相同值）
        /// </summary>
        /// <param name="value">常量值</param>
        /// <returns>常量场实例</returns>
        public static Field<T> Constant(T value) => new ConstantField<T>(value);

        /// <summary>
        /// 创建属性输入场（从几何体属性读取）
        /// </summary>
        /// <param name="attributeName">属性名称</param>
        /// <returns>属性场实例</returns>
        public static Field<T> Attribute(string attributeName) => new AttributeField<T>(attributeName);

        /// <summary>
        /// 创建内置属性输入场
        /// </summary>
        /// <param name="kind">内置属性种类</param>
        /// <returns>内置属性场实例</returns>
        public static Field<T> BuiltIn(BuiltInAttributeKind kind) => new BuiltInField<T>(kind);
    }
}