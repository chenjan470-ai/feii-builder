namespace Feii.Shared.Commands.Parameters
{
    /// <summary>
    /// 命令参数类型
    /// <para>参考Blender IDProperty类型系统（IDP_INT/IDP_FLOAT/IDP_STRING/IDP_ARRAY）</para>
    /// </summary>
    public enum CommandParameterType
    {
        /// <summary>整数类型</summary>
        Integer,
        /// <summary>浮点类型</summary>
        Float,
        /// <summary>字符串类型</summary>
        String,
        /// <summary>布尔类型</summary>
        Boolean,
        /// <summary>枚举类型</summary>
        Enum,
        /// <summary>颜色类型</summary>
        Color,
        /// <summary>向量类型（Point3D/Vector3D）</summary>
        Vector3D,
        /// <summary>对象引用类型（Guid）</summary>
        ObjectReference
    }

    /// <summary>
    /// 命令参数定义，描述单个参数的元数据
    /// <para>参考Blender IDProperty系统，定义参数类型、名称、默认值、范围等</para>
    /// </summary>
    public sealed class CommandParameterDefinition
    {
        /// <summary>参数名称（唯一标识）</summary>
        public string Name { get; }

        /// <summary>参数显示名称（UI显示）</summary>
        public string DisplayName { get; }

        /// <summary>参数类型</summary>
        public CommandParameterType Type { get; }

        /// <summary>参数默认值</summary>
        public object? DefaultValue { get; }

        /// <summary>最小值（用于Integer/Float类型）</summary>
        public double? MinValue { get; }

        /// <summary>最大值（用于Integer/Float类型）</summary>
        public double? MaxValue { get; }

        /// <summary>枚举选项（用于Enum类型）</summary>
        public IReadOnlyList<string>? EnumOptions { get; }

        /// <summary>参数描述（工具提示）</summary>
        public string? Description { get; }

        /// <summary>是否为必填参数</summary>
        public bool IsRequired { get; }

        /// <summary>参数分组名称（用于UI分组）</summary>
        public string? GroupName { get; }

        /// <summary>
        /// 创建命令参数定义
        /// </summary>
        public CommandParameterDefinition(
            string name,
            string displayName,
            CommandParameterType type,
            object? defaultValue = null,
            double? minValue = null,
            double? maxValue = null,
            IReadOnlyList<string>? enumOptions = null,
            string? description = null,
            bool isRequired = false,
            string? groupName = null)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            DisplayName = displayName ?? name;
            Type = type;
            DefaultValue = defaultValue;
            MinValue = minValue;
            MaxValue = maxValue;
            EnumOptions = enumOptions;
            Description = description;
            IsRequired = isRequired;
            GroupName = groupName;
        }

        /// <summary>
        /// 验证参数值是否有效
        /// </summary>
        public bool ValidateValue(object? value)
        {
            if (value is null)
                return !IsRequired;

            switch (Type)
            {
                case CommandParameterType.Integer:
                    if (value is not int intValue) return false;
                    if (MinValue.HasValue && intValue < MinValue.Value) return false;
                    if (MaxValue.HasValue && intValue > MaxValue.Value) return false;
                    return true;

                case CommandParameterType.Float:
                    if (value is not double floatValue) return false;
                    if (MinValue.HasValue && floatValue < MinValue.Value) return false;
                    if (MaxValue.HasValue && floatValue > MaxValue.Value) return false;
                    return true;

                case CommandParameterType.String:
                    return value is string;

                case CommandParameterType.Boolean:
                    return value is bool;

                case CommandParameterType.Enum:
                    if (value is not string enumValue) return false;
                    return EnumOptions?.Contains(enumValue) ?? false;

                case CommandParameterType.Color:
                    return value is Shared.Types.Color;

                case CommandParameterType.Vector3D:
                    return value is double[] arr && arr.Length == 3;

                case CommandParameterType.ObjectReference:
                    return value is Guid;

                default:
                    return false;
            }
        }
    }
}