namespace Feii.Shared.Config
{

    /// <summary>
    /// 配置管理器接口，提供配置分区的增删查改、持久化和热重载能力
    /// </summary>
    public interface IConfigManager
    {
        IConfigSection GetSection(string sectionName);
        bool HasSection(string sectionName);
        void RemoveSection(string sectionName);

        T? GetValue<T>(string sectionName, string key);
        void SetValue<T>(string sectionName, string key, T value);

        void Save();
        Task SaveAsync(CancellationToken cancellationToken = default);
        void Load();
        Task LoadAsync(CancellationToken cancellationToken = default);
        void Reload();

        void EnableHotReload();
        void DisableHotReload();

        /// <summary>
        /// 全局配置变更事件，当任意配置分区的值发生变化时触发
        /// </summary>
        event EventHandler<ConfigValueChangedEventArgs>? ConfigChanged;

        event EventHandler<ConfigSectionEventArgs>? SectionAdded;
        event EventHandler<ConfigSectionEventArgs>? SectionRemoved;

        /// <summary>
        /// 获取配置版本信息
        /// </summary>
        /// <returns>配置版本信息实例</returns>
        IConfigVersionInfo GetVersionInfo();
    }

    /// <summary>
    /// 配置分区事件参数
    /// </summary>
    public class ConfigSectionEventArgs : EventArgs
    {
        public string SectionName { get; }

        public ConfigSectionEventArgs(string sectionName)
        {
            SectionName = sectionName;
        }
    }

}
