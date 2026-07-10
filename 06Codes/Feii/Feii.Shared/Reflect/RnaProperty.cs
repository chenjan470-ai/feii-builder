namespace Feii.Shared.Reflect
{
    /// <summary>
    /// RNA 属性元数据
    /// <para>借鉴 Blender RNA 系统的属性描述机制，用于反射式 UI 生成和属性编辑。</para>
    /// <para>描述一个属性的名称、类型、默认值、取值范围等元信息，供属性面板、命令参数等场景使用。</para>
    /// </summary>
    public sealed class RnaProperty
    {
        /// <summary>属性程序名称（用于代码访问，使用 PascalCase）</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>属性显示名称（用于 UI 展示，本地化文本）</summary>
        public string DisplayName { get; init; } = string.Empty;

        /// <summary>属性描述说明（用于 UI 工具提示，本地化文本）</summary>
        public string Description { get; init; } = string.Empty;

        /// <summary>属性运行时类型</summary>
        public required Type PropertyType { get; init; }

        /// <summary>属性默认值（null 表示无默认值）</summary>
        public object? DefaultValue { get; init; }

        /// <summary>最小值约束（null 表示无下界，仅数值类型有效）</summary>
        public double? MinValue { get; init; }

        /// <summary>最大值约束（null 表示无上界，仅数值类型有效）</summary>
        public double? MaxValue { get; init; }

        /// <summary>属性分类名称（用于属性面板分组，null 表示不分组）</summary>
        public string? Category { get; init; }

        /// <summary>
        /// 是否在 UI 中可见
        /// <para>默认为 true。设为 false 时属性面板隐藏此属性。</para>
        /// <para>使用可变 setter 以支持运行时动态控制可见性。</para>
        /// </summary>
        public bool IsVisible { get; set; } = true;
    }
}
