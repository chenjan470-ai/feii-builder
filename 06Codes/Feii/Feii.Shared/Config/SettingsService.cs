using System.Reflection;
using Feii.Shared.Logging;

namespace Feii.Shared.Config
{

    /// <summary>
    /// 设置服务实现，基于 IConfigManager 提供类型安全的设置管理
    /// </summary>
    public sealed class SettingsService : ISettingsService
    {
        private readonly IConfigManager _configManager;
        private readonly ILogger _logger;
        private readonly Dictionary<string, SettingsCategory> _categories = [];
        private readonly List<ISettingsChangeListener> _listeners = [];

        /// <summary>
        /// 创建设置服务实例
        /// </summary>
        /// <param name="configManager">底层配置管理器，用于持久化读写</param>
        /// <param name="logger">日志记录器</param>
        public SettingsService(IConfigManager configManager, ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(configManager);
            ArgumentNullException.ThrowIfNull(logger);
            _configManager = configManager;
            _logger = logger;
        }

        /// <inheritdoc/>
        public SettingsCategory GetCategory(string name)
        {
            if (_categories.TryGetValue(name, out var category))
                return category;
            category = new SettingsCategory(name);
            _categories[name] = category;
            return category;
        }

        /// <inheritdoc/>
        public IReadOnlyList<SettingsCategory> GetAllCategories() => [.. _categories.Values];

        /// <inheritdoc/>
        public void AddChangeListener(ISettingsChangeListener listener)
        {
            ArgumentNullException.ThrowIfNull(listener);
            _listeners.Add(listener);
            _logger.LogInfo($"设置变更监听器已注册: {listener.Category}");
        }

        /// <inheritdoc/>
        public void RemoveChangeListener(ISettingsChangeListener listener)
        {
            ArgumentNullException.ThrowIfNull(listener);
            _listeners.Remove(listener);
        }

        /// <inheritdoc/>
        public void SaveAll()
        {
            foreach (var category in _categories.Values)
            {
                var section = _configManager.GetSection(category.Name);
                foreach (var (key, entry) in category.GetAllEntries())
                {
                    var valueProperty = entry.GetType().GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
                    if (valueProperty is not null)
                        section.SetValue(key, valueProperty.GetValue(entry));
                }
            }
            _configManager.Save();
            _logger.LogInfo("所有设置已保存");
        }

        /// <inheritdoc/>
        public void LoadAll()
        {
            foreach (var category in _categories.Values)
            {
                var section = _configManager.GetSection(category.Name);
                foreach (var (key, entry) in category.GetAllEntries())
                {
                    var valueProperty = entry.GetType().GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
                    if (valueProperty is null) continue;
                    var valueType = valueProperty.PropertyType;
                    var getValueMethod = typeof(IConfigSection).GetMethod("GetValue", [typeof(string)]);
                    if (getValueMethod is null) continue;
                    var genericMethod = getValueMethod.MakeGenericMethod(valueType);
                    var loadedValue = genericMethod.Invoke(section, [key]);
                    if (loadedValue is not null)
                        valueProperty.SetValue(entry, loadedValue);
                }
            }
            _logger.LogInfo("所有设置已加载");
        }

        /// <inheritdoc/>
        public void ResetCategory(string categoryName)
        {
            if (!_categories.TryGetValue(categoryName, out var category)) return;
            foreach (var (key, entry) in category.GetAllEntries())
            {
                var resetMethod = entry.GetType().GetMethod("ResetToDefault", BindingFlags.Public | BindingFlags.Instance);
                resetMethod?.Invoke(entry, null);
            }
            _logger.LogInfo($"设置分类已重置: {categoryName}");
        }

        /// <inheritdoc/>
        public void ResetAll()
        {
            foreach (var category in _categories.Values)
                ResetCategory(category.Name);
        }
    }

}
