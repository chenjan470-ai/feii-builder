namespace Feii.Shared.Config
{

    /// <summary>
    /// 插件配置变更事件参数
    /// </summary>
    public class PluginConfigChangedEventArgs : EventArgs
    {
        /// <summary>插件标识符</summary>
        public string PluginId { get; }

        /// <summary>变更的配置键</summary>
        public string Key { get; }

        /// <summary>变更前的值</summary>
        public object? OldValue { get; }

        /// <summary>变更后的值</summary>
        public object? NewValue { get; }

        public PluginConfigChangedEventArgs(string pluginId, string key, object? oldValue, object? newValue)
        {
            PluginId = pluginId;
            Key = key;
            OldValue = oldValue;
            NewValue = newValue;
        }
    }

    /// <summary>
    /// 插件配置管理器，为每个插件提供独立的配置分区
    /// <para>
    /// 通过 IConfigManager 的 section 机制实现配置隔离，
    /// 每个插件的 section 名为 "Plugin_{pluginId}"，避免配置键冲突
    /// </para>
    /// </summary>
    public class PluginConfigManager
    {
        private readonly IConfigManager _configManager;
        private readonly Dictionary<string, IConfigSection> _pluginSections = new();
        private readonly object _lock = new();

        /// <summary>
        /// 插件配置变更事件，当任意插件的配置值发生变化时触发
        /// </summary>
        public event EventHandler<PluginConfigChangedEventArgs>? PluginConfigChanged;

        public PluginConfigManager(IConfigManager configManager)
        {
            ArgumentNullException.ThrowIfNull(configManager);
            _configManager = configManager;
            _configManager.ConfigChanged += OnConfigChanged;
        }

        /// <summary>
        /// 获取指定插件的配置分区
        /// </summary>
        /// <param name="pluginId">插件标识符</param>
        /// <returns>插件对应的配置分区</returns>
        /// <exception cref="ArgumentNullException">pluginId 为 null</exception>
        public IConfigSection GetPluginConfig(string pluginId)
        {
            ArgumentNullException.ThrowIfNull(pluginId);

            var sectionName = GetPluginSectionName(pluginId);
            lock (_lock)
            {
                if (_pluginSections.TryGetValue(pluginId, out var section))
                {
                    return section;
                }

                section = _configManager.GetSection(sectionName);
                section.ValueChanged += OnSectionValueChanged;
                _pluginSections[pluginId] = section;
                return section;
            }
        }

        /// <summary>
        /// 设置指定插件的配置值
        /// </summary>
        /// <typeparam name="T">配置值类型</typeparam>
        /// <param name="pluginId">插件标识符</param>
        /// <param name="key">配置键</param>
        /// <param name="value">配置值</param>
        /// <exception cref="ArgumentNullException">pluginId 为 null</exception>
        public void SetPluginConfig<T>(string pluginId, string key, T value)
        {
            ArgumentNullException.ThrowIfNull(pluginId);

            var section = GetPluginConfig(pluginId);
            section.SetValue(key, value);
        }

        /// <summary>
        /// 检查指定插件是否有配置分区
        /// </summary>
        /// <param name="pluginId">插件标识符</param>
        /// <returns>是否存在该插件的配置分区</returns>
        /// <exception cref="ArgumentNullException">pluginId 为 null</exception>
        public bool HasPluginConfig(string pluginId)
        {
            ArgumentNullException.ThrowIfNull(pluginId);
            var sectionName = GetPluginSectionName(pluginId);
            return _configManager.HasSection(sectionName);
        }

        /// <summary>
        /// 移除指定插件的配置分区
        /// </summary>
        /// <param name="pluginId">插件标识符</param>
        /// <exception cref="ArgumentNullException">pluginId 为 null</exception>
        public void RemovePluginConfig(string pluginId)
        {
            ArgumentNullException.ThrowIfNull(pluginId);

            var sectionName = GetPluginSectionName(pluginId);
            lock (_lock)
            {
                if (_pluginSections.TryGetValue(pluginId, out var section))
                {
                    section.ValueChanged -= OnSectionValueChanged;
                    _pluginSections.Remove(pluginId);
                }
            }
            _configManager.RemoveSection(sectionName);
        }

        /// <summary>
        /// 获取所有已注册的插件标识符
        /// </summary>
        /// <returns>插件标识符列表</returns>
        public IReadOnlyList<string> GetRegisteredPluginIds()
        {
            lock (_lock)
            {
                return [.. _pluginSections.Keys];
            }
        }

        /// <summary>
        /// 生成插件配置分区名称
        /// </summary>
        /// <param name="pluginId">插件标识符</param>
        /// <returns>格式为 "Plugin_{pluginId}" 的分区名称</returns>
        private static string GetPluginSectionName(string pluginId)
        {
            return $"Plugin_{pluginId}";
        }

        /// <summary>
        /// 从插件配置分区的名称中提取插件标识符
        /// </summary>
        /// <param name="sectionName">配置分区名称</param>
        /// <returns>插件标识符；如果不是插件分区则返回 null</returns>
        private static string? ExtractPluginId(string sectionName)
        {
            const string prefix = "Plugin_";
            if (sectionName.StartsWith(prefix, StringComparison.Ordinal) && sectionName.Length > prefix.Length)
            {
                return sectionName[prefix.Length..];
            }
            return null;
        }

        /// <summary>
        /// 监听全局 ConfigChanged 事件，筛选插件配置变更并转发为 PluginConfigChanged 事件
        /// </summary>
        private void OnConfigChanged(object? sender, ConfigValueChangedEventArgs e)
        {
            var pluginId = ExtractPluginId(e.SectionName);
            if (pluginId is not null)
            {
                PluginConfigChanged?.Invoke(this, new PluginConfigChangedEventArgs(pluginId, e.Key, e.OldValue, e.NewValue));
            }
        }

        /// <summary>
        /// 监听插件配置分区的值变更事件，转发为 PluginConfigChanged 事件
        /// </summary>
        private void OnSectionValueChanged(object? sender, ConfigValueChangedEventArgs e)
        {
            var pluginId = ExtractPluginId(e.SectionName);
            if (pluginId is not null)
            {
                PluginConfigChanged?.Invoke(this, new PluginConfigChangedEventArgs(pluginId, e.Key, e.OldValue, e.NewValue));
            }
        }
    }

}
