namespace Feii.Shared.Config
{

    /// <summary>
    /// 设置分类，包含一组相关的类型安全设置项
    /// </summary>
    public sealed class SettingsCategory
    {
        private readonly Dictionary<string, object> _entries = [];

        /// <summary>
        /// 分类名称，作为唯一标识
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// 分类显示名称，未指定时与 Name 相同
        /// </summary>
        public string? DisplayName { get; }

        /// <summary>
        /// 分类描述信息
        /// </summary>
        public string? Description { get; }

        /// <summary>
        /// 父分类名称，用于构建分类层级
        /// </summary>
        public string? ParentCategory { get; }

        /// <summary>
        /// 排序权重，值越小越靠前
        /// </summary>
        public int SortOrder { get; }

        /// <summary>
        /// 创建设置分类
        /// </summary>
        /// <param name="name">分类名称，作为唯一标识</param>
        /// <param name="displayName">分类显示名称，未指定时使用 name</param>
        /// <param name="description">分类描述信息</param>
        /// <param name="parentCategory">父分类名称，用于构建分类层级</param>
        /// <param name="sortOrder">排序权重，值越小越靠前</param>
        public SettingsCategory(string name, string? displayName = null, string? description = null,
            string? parentCategory = null, int sortOrder = 0)
        {
            Name = name;
            DisplayName = displayName ?? name;
            Description = description;
            ParentCategory = parentCategory;
            SortOrder = sortOrder;
        }

        /// <summary>
        /// 注册一个新的类型安全设置项到当前分类
        /// </summary>
        /// <typeparam name="T">设置值的类型</typeparam>
        /// <param name="key">设置项键名，在分类内唯一</param>
        /// <param name="defaultValue">设置项默认值</param>
        /// <param name="validator">可选的值验证函数，返回 false 表示验证失败</param>
        /// <returns>新创建的类型安全设置项</returns>
        public SettingsEntry<T> Register<T>(string key, T defaultValue, Func<T, bool>? validator = null)
        {
            var entry = new SettingsEntry<T>(key, defaultValue, validator);
            _entries[key] = entry;
            return entry;
        }

        /// <summary>
        /// 获取指定键名的类型安全设置项
        /// </summary>
        /// <typeparam name="T">设置值的类型</typeparam>
        /// <param name="key">设置项键名</param>
        /// <returns>对应的设置项；未找到或类型不匹配时返回 null</returns>
        public SettingsEntry<T>? GetEntry<T>(string key)
        {
            if (_entries.TryGetValue(key, out var entry) && entry is SettingsEntry<T> typed)
                return typed;
            return null;
        }

        /// <summary>
        /// 获取当前分类下所有设置项的只读字典
        /// </summary>
        /// <returns>键名为设置项名称、值为设置项对象的只读字典</returns>
        public IReadOnlyDictionary<string, object> GetAllEntries() => _entries;
    }

}
