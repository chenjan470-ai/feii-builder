namespace Feii.Core.Geometry.Parametric
{
    /// <summary>参数约束基类</summary>
    public abstract class ParameterConstraint
    {
        public string Name { get; }
        protected ParameterConstraint(string name) { Name = name; }
        public abstract bool IsSatisfied<T>(T value);
    }

    /// <summary>范围约束</summary>
    public class RangeConstraint<T> : ParameterConstraint where T : IComparable<T>
    {
        public T Min { get; }
        public T Max { get; }
        public RangeConstraint(T min, T max) : base("Range") { Min = min; Max = max; }
        public override bool IsSatisfied<TV>(TV value)
        {
            if (value is T typed) return typed.CompareTo(Min) >= 0 && typed.CompareTo(Max) <= 0;
            return false;
        }
    }

    /// <summary>枚举约束</summary>
    public class EnumConstraint<T> : ParameterConstraint where T : struct, Enum
    {
        public HashSet<T> AllowedValues { get; }
        public EnumConstraint(params T[] allowed) : base("Enum") { AllowedValues = [.. allowed]; }
        public override bool IsSatisfied<TV>(TV value) => value is T typed && AllowedValues.Contains(typed);
    }

    /// <summary>
    /// 列表约束：值必须在指定列表中
    /// </summary>
    /// <typeparam name="T">值类型</typeparam>
    public class ListConstraint<T> : ParameterConstraint where T : IEquatable<T>
    {
        /// <summary>允许的值列表</summary>
        public HashSet<T> AllowedValues { get; }

        public ListConstraint(IEnumerable<T> allowed) : base("List")
        {
            AllowedValues = new HashSet<T>(allowed);
        }

        public ListConstraint(params T[] allowed) : base("List")
        {
            AllowedValues = new HashSet<T>(allowed);
        }

        public override bool IsSatisfied<TV>(TV value)
        {
            if (value is T typed)
                return AllowedValues.Contains(typed);
            return false;
        }
    }

    /// <summary>
    /// 自定义约束：接受谓词函数判断值是否满足约束
    /// </summary>
    /// <typeparam name="T">值类型</typeparam>
    public class CustomConstraint<T> : ParameterConstraint
    {
        private readonly Func<T, bool> _predicate;

        /// <summary>约束描述</summary>
        public string Description { get; }

        public CustomConstraint(Func<T, bool> predicate, string description = "Custom") : base("Custom")
        {
            ArgumentNullException.ThrowIfNull(predicate);
            _predicate = predicate;
            Description = description;
        }

        public override bool IsSatisfied<TV>(TV value)
        {
            if (value is T typed)
                return _predicate(typed);
            return false;
        }
    }

    /// <summary>
    /// 软限制约束：值允许超出软限制范围，但会被钳位到软限制范围内
    /// 对标Blender的SoftMin/SoftMax机制，UI滑块默认显示软限制范围
    /// </summary>
    public class SoftLimitConstraint<T> : ParameterConstraint where T : IComparable<T>
    {
        /// <summary>软下限</summary>
        public T SoftMin { get; }

        /// <summary>软上限</summary>
        public T SoftMax { get; }

        /// <summary>是否将超出软限制的值钳位</summary>
        public bool ClampOnValidate { get; }

        public SoftLimitConstraint(T softMin, T softMax, bool clampOnValidate = false) : base("SoftLimit")
        {
            SoftMin = softMin;
            SoftMax = softMax;
            ClampOnValidate = clampOnValidate;
        }

        public override bool IsSatisfied<TV>(TV value)
        {
            if (value is T typed)
                return typed.CompareTo(SoftMin) >= 0 && typed.CompareTo(SoftMax) <= 0;
            return false;
        }

        /// <summary>将值钳位到软限制范围内</summary>
        public T Clamp(T value)
        {
            if (value.CompareTo(SoftMin) < 0) return SoftMin;
            if (value.CompareTo(SoftMax) > 0) return SoftMax;
            return value;
        }
    }

    /// <summary>
    /// 步进约束：值必须为步进值的整数倍（或偏移量+步进值整数倍）
    /// 对标Blender的Step属性，UI滑块按步进值递增/递减
    /// </summary>
    public class StepConstraint<T> : ParameterConstraint where T : IComparable<T>
    {
        /// <summary>步进值</summary>
        public T Step { get; }

        /// <summary>偏移量（值 = Offset + N * Step）</summary>
        public T Offset { get; }

        /// <summary>容差（浮点数比较精度）</summary>
        public double Tolerance { get; }

        public StepConstraint(T step, T? offset = default, double tolerance = 1e-6) : base("Step")
        {
            Step = step;
            Offset = offset ?? default!;
            Tolerance = tolerance;
        }

        public override bool IsSatisfied<TV>(TV value)
        {
            if (value is T typed)
            {
                // 检查 (value - Offset) / Step 是否接近整数
                double stepDouble = Convert.ToDouble(Step);
                double offsetDouble = Convert.ToDouble(Offset);
                double valueDouble = Convert.ToDouble(typed);
                if (Math.Abs(stepDouble) < Tolerance) return true;
                double remainder = (valueDouble - offsetDouble) / stepDouble;
                double nearestInt = Math.Round(remainder);
                return Math.Abs(remainder - nearestInt) < Tolerance;
            }
            return false;
        }

        /// <summary>将值对齐到最近的步进值</summary>
        public T SnapToStep(T value)
        {
            double stepDouble = Convert.ToDouble(Step);
            double offsetDouble = Convert.ToDouble(Offset);
            double valueDouble = Convert.ToDouble(value);
            if (Math.Abs(stepDouble) < Tolerance) return value;
            double remainder = (valueDouble - offsetDouble) / stepDouble;
            double snapped = offsetDouble + Math.Round(remainder) * stepDouble;
            return (T)Convert.ChangeType(snapped, typeof(T));
        }
    }
}
