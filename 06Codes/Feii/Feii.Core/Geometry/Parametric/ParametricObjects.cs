namespace Feii.Core.Geometry.Parametric
{
#pragma warning disable CS8603 // 可能返回null引用 - 参数化对象允许null值
#pragma warning disable CS8604 // 可能传入null引用 - 参数化对象允许null值

    public interface IParameter
    {
        string Name { get; }
        object Value { get; set; }
        Type ParameterType { get; }
        bool IsValid { get; }
        event EventHandler<ParameterChangedEventArgs> ValueChanged;
    }

    public class ParameterChangedEventArgs : EventArgs
    {
        public string ParameterName { get; }
        public object OldValue { get; }
        public object NewValue { get; }

        public ParameterChangedEventArgs(string name, object oldValue, object newValue)
        {
            ParameterName = name;
            OldValue = oldValue;
            NewValue = newValue;
        }
    }

    public interface IParametricObject
    {
        string Name { get; }
        IReadOnlyDictionary<string, IParameter> Parameters { get; }
        IParameter GetParameter(string name);
        void SetParameterValue<T>(string name, T value);
        T GetParameterValue<T>(string name);
        bool Recalculate();
    }

    public abstract class ParametricObject : IParametricObject
    {
        private readonly Dictionary<string, IParameter> _parameters = new();
        private bool _isDirty = true;

        public string Name { get; }
        public IReadOnlyDictionary<string, IParameter> Parameters => _parameters;
        public bool IsDirty => _isDirty;

        protected ParametricObject(string name) { Name = name; }

        protected void RegisterParameter<T>(string name, T defaultValue)
        {
            var param = new Parameter<T>(name, defaultValue);
            param.ValueChanged += (s, e) => _isDirty = true;
            _parameters[name] = new ParameterAdapter<T>(param);
        }

        public IParameter GetParameter(string name)
        {
            return _parameters.TryGetValue(name, out var param) ? param : null;
        }

        public void SetParameterValue<T>(string name, T value)
        {
            if (_parameters.TryGetValue(name, out var param) && param is ParameterAdapter<T> typedParam)
                typedParam.SetValue(value);
        }

        public T GetParameterValue<T>(string name)
        {
            if (_parameters.TryGetValue(name, out var param) && param is ParameterAdapter<T> typedParam)
                return typedParam.GetValue();
            return default;
        }

        public bool Recalculate()
        {
            if (!_isDirty) return true;
            bool success = OnRecalculate();
            if (success) _isDirty = false;
            return success;
        }

        protected abstract bool OnRecalculate();

        private class ParameterAdapter<T> : IParameter
        {
            private readonly Parameter<T> _inner;
            public string Name => _inner.Name;
            public Type ParameterType => typeof(T);
            public bool IsValid => _inner.Validate();

            public object Value
            {
                get => _inner.Value;
                set { if (value is T t) _inner.Value = t; }
            }

            public event EventHandler<ParameterChangedEventArgs> ValueChanged
            {
                add { _inner.ValueChanged += (s, e) => value?.Invoke(this, new ParameterChangedEventArgs(_inner.Name, e.OldValue, e.NewValue)); }
                remove { }
            }

            public ParameterAdapter(Parameter<T> inner) { _inner = inner; }
            public void SetValue(T value) { _inner.Value = value; }
            public T GetValue() => _inner.Value;
        }
    }
}
