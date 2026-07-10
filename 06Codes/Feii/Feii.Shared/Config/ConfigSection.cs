namespace Feii.Shared.Config
{

    /// <summary>
    /// 配置分区实现类，线程安全
    /// </summary>
    public class ConfigSection : IConfigSection
    {
        private readonly Dictionary<string, object> _values = new();
        private readonly object _lock = new();

        public string SectionName { get; }

        public event EventHandler<ConfigValueChangedEventArgs>? ValueChanged;

        public ConfigSection(string sectionName)
        {
            SectionName = sectionName;
        }

        public T? GetValue<T>(string key)
        {
            lock (_lock)
            {
                if (_values.TryGetValue(key, out var value))
                {
                    // 尝试直接转换
                    if (value is T typedValue)
                    {
                        return typedValue;
                    }

                    // 处理数值类型转换（int -> double, long -> double等）
                    var targetType = typeof(T);
                    if (targetType == typeof(double) || targetType == typeof(double?))
                    {
                        if (value is int intValue)
                        {
                            return (T)(object)(double)intValue;
                        }
                        if (value is long longValue)
                        {
                            return (T)(object)(double)longValue;
                        }
                        if (value is float floatValue)
                        {
                            return (T)(object)(double)floatValue;
                        }
                    }
                    else if (targetType == typeof(float) || targetType == typeof(float?))
                    {
                        if (value is int intValue)
                        {
                            return (T)(object)(float)intValue;
                        }
                        if (value is long longValue)
                        {
                            return (T)(object)(float)longValue;
                        }
                        if (value is double doubleValue)
                        {
                            return (T)(object)(float)doubleValue;
                        }
                    }
                    else if (targetType == typeof(int) || targetType == typeof(int?))
                    {
                        if (value is long longValue)
                        {
                            return (T)(object)(int)longValue;
                        }
                        if (value is double doubleValue)
                        {
                            return (T)(object)(int)doubleValue;
                        }
                    }

                    // 尝试使用Convert进行转换
                    try
                    {
                        return (T)Convert.ChangeType(value, targetType);
                    }
                    catch
                    {
                        return default;
                    }
                }
                return default;
            }
        }

        public void SetValue<T>(string key, T value)
        {
            object? oldValue;
            lock (_lock)
            {
                _values.TryGetValue(key, out var existing);
                oldValue = existing;
                _values[key] = value!;
            }
            ValueChanged?.Invoke(this, new ConfigValueChangedEventArgs(SectionName, key, oldValue, value));
        }

        public bool HasKey(string key)
        {
            lock (_lock)
            {
                return _values.ContainsKey(key);
            }
        }

        public bool RemoveKey(string key)
        {
            object? oldValue;
            bool removed;
            lock (_lock)
            {
                _values.TryGetValue(key, out var existing);
                oldValue = existing;
                removed = _values.Remove(key);
            }
            if (removed)
            {
                ValueChanged?.Invoke(this, new ConfigValueChangedEventArgs(SectionName, key, oldValue, null));
            }
            return removed;
        }

        public IEnumerable<string> GetKeys()
        {
            lock (_lock)
            {
                return _values.Keys.ToList();
            }
        }

        public IReadOnlyDictionary<string, object> GetAllValues()
        {
            lock (_lock)
            {
                return new Dictionary<string, object>(_values);
            }
        }

        internal Dictionary<string, object> GetRawValues()
        {
            lock (_lock)
            {
                return new Dictionary<string, object>(_values);
            }
        }

        internal void LoadValues(Dictionary<string, object> values)
        {
            lock (_lock)
            {
                _values.Clear();
                foreach (var kvp in values)
                {
                    _values[kvp.Key] = kvp.Value;
                }
            }
        }
    }

}
