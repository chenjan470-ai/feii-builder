namespace Feii.Core.Geometry.Parametric.Modifiers
{
    /// <summary>
    /// 修改器注册表，管理可用修改器类型的注册和创建
    /// 对标 Blender MOD_types 和 Rhino ModifierFactory
    /// </summary>
    public static class ModifierRegistry
    {
        /// <summary>
        /// 修改器类型描述信息
        /// </summary>
        public sealed class ModifierTypeInfo
        {
            /// <summary>类型标识</summary>
            public string TypeName { get; }

            /// <summary>显示名称</summary>
            public string DisplayName { get; }

            /// <summary>分类</summary>
            public string Category { get; }

            /// <summary>描述说明</summary>
            public string Description { get; }

            /// <summary>创建实例的工厂函数</summary>
            public Func<IModifier> Factory { get; }

            /// <summary>
            /// 创建修改器类型信息
            /// </summary>
            public ModifierTypeInfo(string typeName, string displayName, string category, string description, Func<IModifier> factory)
            {
                TypeName = typeName ?? throw new ArgumentNullException(nameof(typeName));
                DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
                Category = category ?? throw new ArgumentNullException(nameof(category));
                Description = description ?? throw new ArgumentNullException(nameof(description));
                Factory = factory ?? throw new ArgumentNullException(nameof(factory));
            }
        }

        private static readonly List<ModifierTypeInfo> _registeredTypes = [];
        private static readonly Dictionary<string, ModifierTypeInfo> _typeLookup = new(StringComparer.Ordinal);
        private static bool _initialized;

        /// <summary>
        /// 获取所有已注册的修改器类型信息
        /// </summary>
        /// <returns>类型信息只读列表</returns>
        public static IReadOnlyList<ModifierTypeInfo> GetRegisteredTypes()
        {
            EnsureInitialized();
            return _registeredTypes;
        }

        /// <summary>
        /// 按类型名称创建修改器实例
        /// </summary>
        /// <param name="typeName">类型标识</param>
        /// <returns>修改器实例，未找到返回null</returns>
        public static IModifier? CreateModifier(string typeName)
        {
            EnsureInitialized();
            return _typeLookup.TryGetValue(typeName, out var info) ? info.Factory() : null;
        }

        /// <summary>
        /// 注册修改器类型
        /// </summary>
        /// <param name="info">类型信息</param>
        public static void RegisterType(ModifierTypeInfo info)
        {
            ArgumentNullException.ThrowIfNull(info);
            if (_typeLookup.ContainsKey(info.TypeName)) return;

            _registeredTypes.Add(info);
            _typeLookup[info.TypeName] = info;
        }

        /// <summary>
        /// 按分类获取修改器类型
        /// </summary>
        /// <param name="category">分类名称</param>
        /// <returns>该分类下的所有类型信息</returns>
        public static IReadOnlyList<ModifierTypeInfo> GetTypesByCategory(string category)
        {
            EnsureInitialized();
            var result = new List<ModifierTypeInfo>();
            foreach (var info in _registeredTypes)
            {
                if (info.Category == category)
                    result.Add(info);
            }
            return result;
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            RegisterType(new ModifierTypeInfo(
                "Array", "线性阵列", "生成", "沿指定方向以固定间距复制几何体",
                () => new ArrayModifier()));

            RegisterType(new ModifierTypeInfo(
                "Mirror", "镜像", "生成", "沿指定平面镜像复制几何体",
                () => new MirrorModifier()));

            RegisterType(new ModifierTypeInfo(
                "Subdivision", "细分曲面", "平滑", "Catmull-Clark 或 Loop 细分曲面",
                () => new SubdivisionModifier()));

            RegisterType(new ModifierTypeInfo(
                "Offset", "偏移", "生成", "对曲面或曲线执行偏移操作",
                () => new OffsetModifier()));
        }
    }
}
