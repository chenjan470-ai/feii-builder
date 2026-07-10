namespace Feii.Shared.Config
{

    /// <summary>
    /// 设置变更监听接口，用于订阅特定设置分类的变更通知
    /// </summary>
    public interface ISettingsChangeListener
    {
        /// <summary>
        /// 监听的设置分类名称
        /// </summary>
        string Category { get; }

        /// <summary>
        /// 设置变更时的回调
        /// </summary>
        /// <param name="key">发生变更的设置项键名</param>
        /// <param name="oldValue">变更前的旧值，可能为 null</param>
        /// <param name="newValue">变更后的新值，可能为 null</param>
        void OnSettingChanged(string key, object? oldValue, object? newValue);
    }

}
