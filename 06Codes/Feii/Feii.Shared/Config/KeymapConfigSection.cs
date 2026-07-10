namespace Feii.Shared.Config
{

    /// <summary>
    /// 快捷键配置段常量与用户设置
    /// </summary>
    public static class KeymapConfigSection
    {
        /// <summary>配置段名称</summary>
        public const string SectionName = "Keymap";

        /// <summary>默认配置方案名称</summary>
        public const string DefaultProfileName = "DefaultProfileName";

        /// <summary>当前使用的配置方案名称</summary>
        public const string CurrentProfileName = "CurrentProfileName";

        /// <summary>是否启用用户覆盖</summary>
        public const string UserDiffEnabled = "UserDiffEnabled";

        /// <summary>是否启用热更新</summary>
        public const string HotReloadEnabled = "HotReloadEnabled";

        /// <summary>冲突策略</summary>
        public const string ConflictPolicy = "ConflictPolicy";
    }

    /// <summary>
    /// 快捷键冲突策略配置
    /// </summary>
    public enum KeymapConflictPolicyConfig
    {
        /// <summary>冲突时弹出确认（默认）</summary>
        Prompt = 0,

        /// <summary>直接覆盖旧绑定</summary>
        Override = 1,

        /// <summary>拒绝新绑定，保留旧绑定</summary>
        Reject = 2
    }

    /// <summary>
    /// 快捷键用户设置
    /// </summary>
    public sealed class KeymapUserSettings
    {
        /// <summary>当前配置方案名称</summary>
        public string CurrentProfileName { get; set; } = "default";

        /// <summary>是否启用用户覆盖</summary>
        public bool UserDiffEnabled { get; set; } = true;

        /// <summary>是否启用热更新</summary>
        public bool HotReloadEnabled { get; set; } = true;

        /// <summary>冲突策略</summary>
        public KeymapConflictPolicyConfig ConflictPolicy { get; set; } = KeymapConflictPolicyConfig.Prompt;

        /// <summary>默认设置</summary>
        public static KeymapUserSettings Default => new();
    }

}
