namespace Feii.Core.Geometry.Parametric
{
    /// <summary>
    /// 参数定义，支持多类型、表达式驱动、范围限制、约束验证
    /// </summary>
    public class Parameter<T>
    {
        private T _value;
        private readonly T _defaultValue;
        private readonly List<ParameterConstraint> _constraints = [];

        public string Name { get; }
        public T Value
        {
            get => _value;
            set
            {
                if (!_value?.Equals(value) ?? value is not null)
                {
                    var old = _value;
                    _value = value;
                    ValueChanged?.Invoke(this, new ParameterChangedEventArgs<T>(old, value));
                }
            }
        }
        public T? MinValue { get; set; }
        public T? MaxValue { get; set; }
        public string? Expression { get; set; }
        public bool IsExpressionDriven => !string.IsNullOrEmpty(Expression);

        /// <summary>参数约束列表</summary>
        public IReadOnlyList<ParameterConstraint> Constraints => _constraints;

        public event EventHandler<ParameterChangedEventArgs<T>>? ValueChanged;

        public Parameter(string name, T value)
        {
            Name = name;
            _value = value;
            _defaultValue = value;
        }

        /// <summary>
        /// 验证当前值是否满足所有约束
        /// </summary>
        /// <returns>是否通过验证</returns>
        public bool Validate()
        {
            foreach (var constraint in _constraints)
            {
                if (!constraint.IsSatisfied(_value))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// 添加约束
        /// </summary>
        /// <param name="constraint">参数约束</param>
        public void AddConstraint(ParameterConstraint constraint)
        {
            ArgumentNullException.ThrowIfNull(constraint);
            _constraints.Add(constraint);
        }

        /// <summary>
        /// 重置为默认值
        /// </summary>
        public void Reset()
        {
            Value = _defaultValue;
        }
    }

    /// <summary>参数变更事件参数</summary>
    public class ParameterChangedEventArgs<T> : EventArgs
    {
        public T? OldValue { get; }
        public T? NewValue { get; }
        public ParameterChangedEventArgs(T? oldValue, T? newValue) { OldValue = oldValue; NewValue = newValue; }
    }
}
