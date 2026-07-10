namespace Feii.Core.Geometry.Attributes
{
    /// <summary>
    /// 场输入节点基类
    /// 提供场评估的数据源
    /// 对标 Blender的FieldInput
    /// </summary>
    /// <typeparam name="T">数据类型</typeparam>
    public abstract class FieldInput<T> : Field<T>
    {
        /// <summary>输入类型名称（用于调试和显示）</summary>
        public abstract string InputTypeName { get; }

        /// <summary>是否为内置属性</summary>
        public virtual bool IsBuiltIn => false;
    }

    /// <summary>
    /// 常量场输入（返回固定值）
    /// </summary>
    /// <typeparam name="T">数据类型</typeparam>
    public sealed class ConstantField<T> : FieldInput<T>
    {
        private readonly T _value;

        /// <summary>常量值</summary>
        public T Value => _value;

        /// <summary>输入类型名称</summary>
        public override string InputTypeName => "Constant";

        /// <summary>
        /// 构造常量场
        /// </summary>
        /// <param name="value">常量值</param>
        public ConstantField(T value) { _value = value; }

        /// <summary>
        /// 评估场
        /// </summary>
        /// <param name="context">场上下文</param>
        /// <returns>评估结果</returns>
        public override GVArray<T> Evaluate(FieldContext context)
        {
            return new GVArray<T>(context.ElementCount, _ => _value);
        }
    }

    /// <summary>
    /// 属性场输入（从几何体属性读取）
    /// </summary>
    /// <typeparam name="T">数据类型</typeparam>
    public sealed class AttributeField<T> : FieldInput<T>
    {
        private readonly string _attributeName;

        /// <summary>属性名称</summary>
        public string AttributeName => _attributeName;

        /// <summary>输入类型名称</summary>
        public override string InputTypeName => "Attribute";

        /// <summary>
        /// 构造属性场
        /// </summary>
        /// <param name="attributeName">属性名称</param>
        public AttributeField(string attributeName)
        {
            _attributeName = attributeName ?? throw new ArgumentNullException(nameof(attributeName));
        }

        /// <summary>
        /// 评估场
        /// </summary>
        /// <param name="context">场上下文</param>
        /// <returns>评估结果</returns>
        public override GVArray<T> Evaluate(FieldContext context)
        {
            return context.Attributes.GetAttribute<T>(_attributeName);
        }
    }

    /// <summary>
    /// 内置属性场输入
    /// </summary>
    /// <typeparam name="T">数据类型</typeparam>
    public sealed class BuiltInField<T> : FieldInput<T>
    {
        private readonly BuiltInAttributeKind _kind;

        /// <summary>内置属性种类</summary>
        public BuiltInAttributeKind Kind => _kind;

        /// <summary>输入类型名称</summary>
        public override string InputTypeName => _kind.ToString();

        /// <summary>是否为内置属性</summary>
        public override bool IsBuiltIn => true;

        /// <summary>
        /// 构造内置属性场
        /// </summary>
        /// <param name="kind">内置属性种类</param>
        public BuiltInField(BuiltInAttributeKind kind) { _kind = kind; }

        /// <summary>
        /// 评估场
        /// </summary>
        /// <param name="context">场上下文</param>
        /// <returns>评估结果</returns>
        public override GVArray<T> Evaluate(FieldContext context)
        {
            return context.GetBuiltInAttribute<T>(_kind);
        }
    }

    /// <summary>
    /// 索引场输入（返回元素索引）
    /// </summary>
    public sealed class IndexField : FieldInput<int>
    {
        /// <summary>输入类型名称</summary>
        public override string InputTypeName => "Index";

        /// <summary>是否为内置属性</summary>
        public override bool IsBuiltIn => true;

        /// <summary>
        /// 评估场
        /// </summary>
        /// <param name="context">场上下文</param>
        /// <returns>评估结果</returns>
        public override GVArray<int> Evaluate(FieldContext context)
        {
            return new GVArray<int>(context.ElementCount, i => i);
        }
    }
}