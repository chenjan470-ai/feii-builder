namespace Feii.Shared.Config
{

    /// <summary>
    /// 类型安全设置项，封装设置键、默认值、验证和变更通知
    /// </summary>
    /// <typeparam name="T">设置值的类型</typeparam>
    public sealed class SettingsEntry<T>
    {
        private T _value;
        private readonly Func<T, bool>? _validator;

        /// <summary>
        /// 设置项的键名，在所属分类内唯一
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// 设置项的默认值
        /// </summary>
        public T DefaultValue { get; }

        /// <summary>
        /// 设置项的当前值；赋值时若验证失败则抛出异常，值未变化时不触发变更事件
        /// </summary>
        /// <exception cref="ArgumentException">验证器存在且新值未通过验证时抛出</exception>
        public T Value
        {
            get => _value;
            set
            {
                if (_validator is not null && !_validator(value))
                    throw new ArgumentException($"设置值验证失败: {Key}", nameof(value));
                if (!EqualityComparer<T>.Default.Equals(_value, value))
                {
                    var oldValue = _value;
                    _value = value;
                    Changed?.Invoke(this, new SettingsEntryChangedEventArgs<T>(Key, oldValue, value));
                }
            }
        }

        /// <summary>
        /// 设置值变更事件，仅在值实际改变时触发
        /// </summary>
        public event EventHandler<SettingsEntryChangedEventArgs<T>>? Changed;

        /// <summary>
        /// 创建类型安全设置项
        /// </summary>
        /// <param name="key">设置项键名，在所属分类内唯一</param>
        /// <param name="defaultValue">设置项默认值</param>
        /// <param name="validator">可选的值验证函数，返回 false 表示验证失败</param>
        public SettingsEntry(string key, T defaultValue, Func<T, bool>? validator = null)
        {
            Key = key;
            DefaultValue = defaultValue;
            _value = defaultValue;
            _validator = validator;
        }

        /// <summary>
        /// 将设置值重置为默认值
        /// </summary>
        public void ResetToDefault() => Value = DefaultValue;
    }

    /// <summary>
    /// 设置项变更事件参数，包含键名、旧值和新值
    /// </summary>
    /// <typeparam name="T">设置值的类型</typeparam>
    public class SettingsEntryChangedEventArgs<T>(string key, T oldValue, T newValue) : EventArgs
    {
        /// <summary>
        /// 发生变更的设置项键名
        /// </summary>
        public string Key { get; } = key;

        /// <summary>
        /// 变更前的旧值
        /// </summary>
        public T OldValue { get; } = oldValue;

        /// <summary>
        /// 变更后的新值
        /// </summary>
        public T NewValue { get; } = newValue;
    }

}
