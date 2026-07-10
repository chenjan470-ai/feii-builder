using Feii.Core.Geometry;

namespace Feii.Core.Geometry.Attributes
{
    /// <summary>
    /// 场操作节点基类
    /// 执行数学运算或数据处理
    /// 对标 Blender的FieldOperation
    /// </summary>
    /// <typeparam name="TInput">输入数据类型</typeparam>
    /// <typeparam name="TOutput">输出数据类型</typeparam>
    public abstract class FieldOperation<TInput, TOutput> : Field<TOutput>
    {
        private readonly Field<TInput> _input;

        /// <summary>输入场</summary>
        public Field<TInput> Input => _input;

        /// <summary>操作类型名称</summary>
        public abstract string OperationTypeName { get; }

        /// <summary>
        /// 构造场操作
        /// </summary>
        /// <param name="input">输入场</param>
        protected FieldOperation(Field<TInput> input)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
        }

        /// <summary>对单个值执行操作</summary>
        protected abstract TOutput Operate(TInput inputValue);
    }

    /// <summary>
    /// 数学运算场操作（加、减、乘、除等）
    /// </summary>
    public sealed class MathFieldOperation : FieldOperation<double, double>
    {
        private readonly MathOperationKind _operation;
        private readonly Field<double>? _secondInput;

        /// <summary>操作类型名称</summary>
        public override string OperationTypeName => _operation.ToString();

        /// <summary>
        /// 构造数学运算场操作
        /// </summary>
        /// <param name="input">第一输入场</param>
        /// <param name="operation">运算种类</param>
        /// <param name="secondInput">第二输入场（可选，用于双输入运算）</param>
        public MathFieldOperation(Field<double> input, MathOperationKind operation, Field<double>? secondInput = null)
            : base(input)
        {
            _operation = operation;
            _secondInput = secondInput;
        }

        /// <summary>对单个值执行操作</summary>
        protected override double Operate(double inputValue)
        {
            // 单输入运算
            return _operation switch
            {
                MathOperationKind.Abs => Math.Abs(inputValue),
                MathOperationKind.Sqrt => inputValue >= 0 ? Math.Sqrt(inputValue) : 0,
                MathOperationKind.Sin => Math.Sin(inputValue),
                MathOperationKind.Cos => Math.Cos(inputValue),
                MathOperationKind.Tan => Math.Tan(inputValue),
                MathOperationKind.Log => inputValue > 0 ? Math.Log(inputValue) : 0,
                MathOperationKind.Exp => Math.Exp(inputValue),
                MathOperationKind.Floor => Math.Floor(inputValue),
                MathOperationKind.Ceil => Math.Ceiling(inputValue),
                MathOperationKind.Round => Math.Round(inputValue),
                MathOperationKind.Negate => -inputValue,
                MathOperationKind.Invert => inputValue != 0 ? 1 / inputValue : 0,
                _ => inputValue
            };
        }

        /// <summary>
        /// 评估场
        /// </summary>
        /// <param name="context">场上下文</param>
        /// <returns>评估结果</returns>
        public override GVArray<double> Evaluate(FieldContext context)
        {
            var inputArray = Input.Evaluate(context);
            var secondArray = _secondInput?.Evaluate(context);

            return new GVArray<double>(context.ElementCount, i =>
            {
                var a = inputArray.Get(i);
                var b = secondArray?.Get(i) ?? 0;

                // 双输入运算
                return _operation switch
                {
                    MathOperationKind.Add => a + b,
                    MathOperationKind.Subtract => a - b,
                    MathOperationKind.Multiply => a * b,
                    MathOperationKind.Divide => b != 0 ? a / b : 0,
                    MathOperationKind.Modulo => b != 0 ? a % b : 0,
                    MathOperationKind.Power => Math.Pow(a, b),
                    MathOperationKind.Max => Math.Max(a, b),
                    MathOperationKind.Min => Math.Min(a, b),
                    _ => Operate(a)
                };
            });
        }
    }

    /// <summary>
    /// 数学运算种类枚举
    /// </summary>
    public enum MathOperationKind
    {
        /// <summary>加法</summary>
        Add,

        /// <summary>减法</summary>
        Subtract,

        /// <summary>乘法</summary>
        Multiply,

        /// <summary>除法</summary>
        Divide,

        /// <summary>取模</summary>
        Modulo,

        /// <summary>幂运算</summary>
        Power,

        /// <summary>绝对值</summary>
        Abs,

        /// <summary>平方根</summary>
        Sqrt,

        /// <summary>正弦</summary>
        Sin,

        /// <summary>余弦</summary>
        Cos,

        /// <summary>正切</summary>
        Tan,

        /// <summary>自然对数</summary>
        Log,

        /// <summary>指数</summary>
        Exp,

        /// <summary>向下取整</summary>
        Floor,

        /// <summary>向上取整</summary>
        Ceil,

        /// <summary>四舍五入</summary>
        Round,

        /// <summary>取负</summary>
        Negate,

        /// <summary>取反</summary>
        Invert,

        /// <summary>最大值</summary>
        Max,

        /// <summary>最小值</summary>
        Min
    }

    /// <summary>
    /// 向量运算场操作
    /// </summary>
    public sealed class VectorFieldOperation : FieldOperation<Vector3d, Vector3d>
    {
        private readonly VectorOperationKind _operation;
        private readonly Field<Vector3d>? _secondInput;
        private readonly Field<double>? _scalarInput;

        /// <summary>操作类型名称</summary>
        public override string OperationTypeName => _operation.ToString();

        /// <summary>
        /// 构造向量运算场操作
        /// </summary>
        /// <param name="input">第一输入场</param>
        /// <param name="operation">运算种类</param>
        /// <param name="secondInput">第二输入场（可选）</param>
        /// <param name="scalarInput">标量输入场（可选）</param>
        public VectorFieldOperation(Field<Vector3d> input, VectorOperationKind operation,
            Field<Vector3d>? secondInput = null, Field<double>? scalarInput = null)
            : base(input)
        {
            _operation = operation;
            _secondInput = secondInput;
            _scalarInput = scalarInput;
        }

        /// <summary>对单个值执行操作</summary>
        protected override Vector3d Operate(Vector3d inputValue) => inputValue;

        /// <summary>
        /// 评估场
        /// </summary>
        /// <param name="context">场上下文</param>
        /// <returns>评估结果</returns>
        public override GVArray<Vector3d> Evaluate(FieldContext context)
        {
            var inputArray = Input.Evaluate(context);
            var secondArray = _secondInput?.Evaluate(context);
            var scalarArray = _scalarInput?.Evaluate(context);

            return new GVArray<Vector3d>(context.ElementCount, i =>
            {
                var a = inputArray.Get(i);
                var b = secondArray?.Get(i) ?? Vector3d.Zero;
                var s = scalarArray?.Get(i) ?? 1.0;

                return _operation switch
                {
                    VectorOperationKind.Add => a + b,
                    VectorOperationKind.Subtract => a - b,
                    VectorOperationKind.Scale => a * s,
                    VectorOperationKind.Normalize => a.Normalized,
                    VectorOperationKind.Cross => Vector3d.CrossProduct(a, b),
                    VectorOperationKind.Dot => new Vector3d(Vector3d.DotProduct(a, b), 0, 0),
                    VectorOperationKind.Lerp => Vector3d.Lerp(a, b, s),
                    VectorOperationKind.Reflect => Vector3d.Reflect(a, b.Normalized),
                    _ => a
                };
            });
        }
    }

    /// <summary>
    /// 向量运算种类枚举
    /// </summary>
    public enum VectorOperationKind
    {
        /// <summary>向量加法</summary>
        Add,

        /// <summary>向量减法</summary>
        Subtract,

        /// <summary>向量缩放</summary>
        Scale,

        /// <summary>向量归一化</summary>
        Normalize,

        /// <summary>向量叉积</summary>
        Cross,

        /// <summary>向量点积</summary>
        Dot,

        /// <summary>向量线性插值</summary>
        Lerp,

        /// <summary>向量反射</summary>
        Reflect
    }

    /// <summary>
    /// 类型转换场操作
    /// </summary>
    /// <typeparam name="TInput">输入数据类型</typeparam>
    /// <typeparam name="TOutput">输出数据类型</typeparam>
    public sealed class CastFieldOperation<TInput, TOutput> : FieldOperation<TInput, TOutput>
    {
        private readonly Func<TInput, TOutput> _castFunc;

        /// <summary>操作类型名称</summary>
        public override string OperationTypeName => $"Cast<{typeof(TInput).Name}→{typeof(TOutput).Name}>";

        /// <summary>
        /// 构造类型转换场操作
        /// </summary>
        /// <param name="input">输入场</param>
        /// <param name="castFunc">转换函数</param>
        public CastFieldOperation(Field<TInput> input, Func<TInput, TOutput> castFunc) : base(input)
        {
            _castFunc = castFunc ?? throw new ArgumentNullException(nameof(castFunc));
        }

        /// <summary>对单个值执行操作</summary>
        protected override TOutput Operate(TInput inputValue) => _castFunc(inputValue);

        /// <summary>
        /// 评估场
        /// </summary>
        /// <param name="context">场上下文</param>
        /// <returns>评估结果</returns>
        public override GVArray<TOutput> Evaluate(FieldContext context)
        {
            var inputArray = Input.Evaluate(context);
            return new GVArray<TOutput>(context.ElementCount, i => _castFunc(inputArray.Get(i)));
        }
    }
}