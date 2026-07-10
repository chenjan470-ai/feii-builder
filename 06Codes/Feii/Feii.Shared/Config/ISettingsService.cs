namespace Feii.Shared.Config
{

    /// <summary>
    /// 设置服务接口，提供类型安全的设置管理和变更通知
    /// </summary>
    public interface ISettingsService
    {
        /// <summary>
        /// 获取或创建指定名称的设置分类
        /// </summary>
        /// <param name="name">分类名称</param>
        /// <returns>对应的设置分类实例</returns>
        SettingsCategory GetCategory(string name);

        /// <summary>
        /// 获取所有已注册的设置分类
        /// </summary>
        /// <returns>设置分类的只读列表</returns>
        IReadOnlyList<SettingsCategory> GetAllCategories();

        /// <summary>
        /// 注册设置变更监听器
        /// </summary>
        /// <param name="listener">要注册的监听器</param>
        void AddChangeListener(ISettingsChangeListener listener);

        /// <summary>
        /// 移除设置变更监听器
        /// </summary>
        /// <param name="listener">要移除的监听器</param>
        void RemoveChangeListener(ISettingsChangeListener listener);

        /// <summary>
        /// 保存所有设置到持久化存储
        /// </summary>
        void SaveAll();

        /// <summary>
        /// 从持久化存储加载所有设置
        /// </summary>
        void LoadAll();

        /// <summary>
        /// 重置指定分类的所有设置到默认值
        /// </summary>
        /// <param name="categoryName">要重置的分类名称</param>
        void ResetCategory(string categoryName);

        /// <summary>
        /// 重置所有设置到默认值
        /// </summary>
        void ResetAll();
    }

}
