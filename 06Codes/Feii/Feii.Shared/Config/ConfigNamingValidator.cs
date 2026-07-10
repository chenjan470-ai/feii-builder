using System.Text;

namespace Feii.Shared.Config
{

    /// <summary>
    /// 配置项命名验证结果
    /// </summary>
    public class ConfigNamingValidationResult
    {
        /// <summary>是否通过验证</summary>
        public bool IsValid { get; set; }

        /// <summary>配置键名</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>推断的配置类型</summary>
        public ConfigItemType InferredType { get; set; }

        /// <summary>验证警告列表</summary>
        public List<string> Warnings { get; set; } = [];

        /// <summary>验证错误列表</summary>
        public List<string> Errors { get; set; } = [];
    }

    /// <summary>
    /// 配置项类型枚举
    /// </summary>
    public enum ConfigItemType
    {
        /// <summary>布尔型（Enable/Disable + 功能名）</summary>
        Boolean,

        /// <summary>数值型（功能名 + 属性名）</summary>
        Numeric,

        /// <summary>字符串型（功能名 + Path/Name/File）</summary>
        String,

        /// <summary>枚举型（功能名 + Mode/Type）</summary>
        Enum,

        /// <summary>集合型（功能名 + List/Array）</summary>
        Collection,

        /// <summary>未知类型</summary>
        Unknown
    }

    /// <summary>
    /// 配置项命名规范验证器
    /// <para>
    /// 设计参考 Rhino 的配置项命名规范：
    /// - 布尔型：Enable/Disable + 功能名（如 EnableAutoSave, DisableFileLocking）
    /// - 数值型：功能名 + 属性名（如 AutoSaveInterval, MaxUndoSteps）
    /// - 字符串型：功能名 + Path/Name/File（如 TemplatePath, WorkingFolder）
    /// - 枚举型：功能名 + Mode/Type（如 MouseSelectMode, GraphicsBackend）
    /// - 集合型：功能名 + List/Array（如 SearchPathList, PluginList）
    /// </para>
    /// </summary>
    public static class ConfigNamingValidator
    {
        /// <summary>布尔型前缀</summary>
        private static readonly string[] BooleanPrefixes = ["Enable", "Disable", "Is", "Has", "Can", "Should", "Allow", "Support", "Show", "Hide", "Use"];

        /// <summary>布尔型后缀</summary>
        private static readonly string[] BooleanSuffixes = ["Enabled", "Disabled", "Visible", "Hidden", "Active", "Available"];

        /// <summary>字符串型后缀</summary>
        private static readonly string[] StringSuffixes = ["Path", "Name", "File", "Folder", "Directory", "Url", "Uri", "Text", "Message", "Title", "Description", "Label", "Code", "Id", "Key", "Value", "String"];

        /// <summary>数值型后缀</summary>
        private static readonly string[] NumericSuffixes = ["Count", "Size", "Length", "Width", "Height", "Interval", "Timeout", "Duration", "Delay", "Limit", "Max", "Min", "Threshold", "Factor", "Ratio", "Scale", "Offset", "Margin", "Padding", "Radius", "Angle", "Distance", "Steps", "Depth", "Level", "Index", "Number", "Port"];

        /// <summary>枚举型后缀</summary>
        private static readonly string[] EnumSuffixes = ["Mode", "Type", "Style", "Format", "Method", "Strategy", "Policy", "Option", "Kind", "Category", "Level", "State", "Status", "Action", "Behavior"];

        /// <summary>集合型后缀</summary>
        private static readonly string[] CollectionSuffixes = ["List", "Array", "Collection", "Set", "Items", "Entries", "Values", "Keys", "Names", "Paths", "Files"];

        /// <summary>
        /// 验证配置键名是否符合命名规范
        /// </summary>
        /// <param name="key">配置键名</param>
        /// <param name="value">配置值（可选，用于推断类型）</param>
        /// <returns>验证结果</returns>
        public static ConfigNamingValidationResult Validate(string key, object? value = null)
        {
            ArgumentNullException.ThrowIfNull(key);

            var result = new ConfigNamingValidationResult
            {
                Key = key,
                IsValid = true,
                InferredType = ConfigItemType.Unknown
            };

            // 1. 检查基本命名规范
            ValidateBasicNaming(key, result);

            // 2. 根据值类型推断配置类型并验证命名
            if (value is not null)
            {
                ValidateByValueType(key, value, result);
            }
            else
            {
                // 无值时根据命名推断类型
                InferTypeFromNaming(key, result);
            }

            // 3. 检查是否符合类型命名规范
            ValidateTypeNaming(key, result);

            return result;
        }

        /// <summary>
        /// 验证配置分区中的所有键名
        /// </summary>
        /// <param name="section">配置分区</param>
        /// <returns>验证结果列表</returns>
        public static List<ConfigNamingValidationResult> ValidateSection(IConfigSection section)
        {
            ArgumentNullException.ThrowIfNull(section);

            var results = new List<ConfigNamingValidationResult>();
            var keys = section.GetKeys();

            foreach (var key in keys)
            {
                var value = section.GetValue<object>(key);
                results.Add(Validate(key, value));
            }

            return results;
        }

        /// <summary>
        /// 验证基本命名规范（驼峰命名、无特殊字符等）
        /// </summary>
        private static void ValidateBasicNaming(string key, ConfigNamingValidationResult result)
        {
            // 检查是否为空
            if (string.IsNullOrWhiteSpace(key))
            {
                result.IsValid = false;
                result.Errors.Add("配置键名不能为空");
                return;
            }

            // 检查是否以字母开头
            if (!char.IsLetter(key[0]))
            {
                result.Warnings.Add($"配置键名 '{key}' 不以字母开头，建议使用 PascalCase 命名");
            }

            // 检查是否包含特殊字符
            foreach (var c in key)
            {
                if (!char.IsLetterOrDigit(c) && c != '_')
                {
                    result.Warnings.Add($"配置键名 '{key}' 包含特殊字符 '{c}'，建议仅使用字母、数字和下划线");
                    break;
                }
            }

            // 检查是否使用驼峰命名
            if (key.Contains('_'))
            {
                result.Warnings.Add($"配置键名 '{key}' 使用下划线分隔，建议使用 PascalCase 命名（如 {ConvertToPascalCase(key)}）");
            }

            // 检查是否全小写
            if (key.All(c => char.IsLower(c) || char.IsDigit(c) || c == '_'))
            {
                result.Warnings.Add($"配置键名 '{key}' 全小写，建议使用 PascalCase 命名");
            }
        }

        /// <summary>
        /// 根据值类型推断配置类型并验证命名
        /// </summary>
        private static void ValidateByValueType(string key, object value, ConfigNamingValidationResult result)
        {
            var valueType = value.GetType();

            // 布尔型
            if (valueType == typeof(bool) || valueType == typeof(bool?))
            {
                result.InferredType = ConfigItemType.Boolean;
                ValidateBooleanNaming(key, result);
            }
            // 数值型
            else if (valueType == typeof(int) || valueType == typeof(long) || valueType == typeof(float) ||
                     valueType == typeof(double) || valueType == typeof(decimal) ||
                     valueType == typeof(int?) || valueType == typeof(long?) || valueType == typeof(float?) ||
                     valueType == typeof(double?) || valueType == typeof(decimal?))
            {
                result.InferredType = ConfigItemType.Numeric;
                ValidateNumericNaming(key, result);
            }
            // 字符串型
            else if (valueType == typeof(string))
            {
                result.InferredType = ConfigItemType.String;
                ValidateStringNaming(key, result);
            }
            // 集合型
            else if (valueType.IsArray || (valueType.IsGenericType && valueType.GetGenericTypeDefinition() == typeof(List<>)) ||
                     (valueType.IsGenericType && valueType.GetGenericTypeDefinition() == typeof(IReadOnlyList<>)) ||
                     (valueType.IsGenericType && valueType.GetGenericTypeDefinition() == typeof(IEnumerable<>)))
            {
                result.InferredType = ConfigItemType.Collection;
                ValidateCollectionNaming(key, result);
            }
            // 枚举型
            else if (valueType.IsEnum || (valueType.IsGenericType && valueType.GetGenericTypeDefinition() == typeof(Enum)))
            {
                result.InferredType = ConfigItemType.Enum;
                ValidateEnumNaming(key, result);
            }
            // 其他类型
            else
            {
                result.InferredType = ConfigItemType.Unknown;
                result.Warnings.Add($"配置键名 '{key}' 的值类型 '{valueType.Name}' 未识别，无法验证命名规范");
            }
        }

        /// <summary>
        /// 根据命名推断配置类型（无值时）
        /// </summary>
        private static void InferTypeFromNaming(string key, ConfigNamingValidationResult result)
        {
            // 检查布尔型前缀
            foreach (var prefix in BooleanPrefixes)
            {
                if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    result.InferredType = ConfigItemType.Boolean;
                    return;
                }
            }

            // 检查布尔型后缀
            foreach (var suffix in BooleanSuffixes)
            {
                if (key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    result.InferredType = ConfigItemType.Boolean;
                    return;
                }
            }

            // 检查字符串型后缀
            foreach (var suffix in StringSuffixes)
            {
                if (key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    result.InferredType = ConfigItemType.String;
                    return;
                }
            }

            // 检查数值型后缀
            foreach (var suffix in NumericSuffixes)
            {
                if (key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    result.InferredType = ConfigItemType.Numeric;
                    return;
                }
            }

            // 检查枚举型后缀
            foreach (var suffix in EnumSuffixes)
            {
                if (key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    result.InferredType = ConfigItemType.Enum;
                    return;
                }
            }

            // 检查集合型后缀
            foreach (var suffix in CollectionSuffixes)
            {
                if (key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    result.InferredType = ConfigItemType.Collection;
                    return;
                }
            }

            result.InferredType = ConfigItemType.Unknown;
        }

        /// <summary>
        /// 验证类型命名规范
        /// </summary>
        private static void ValidateTypeNaming(string key, ConfigNamingValidationResult result)
        {
            if (result.InferredType == ConfigItemType.Unknown)
                return;

            // 根据推断类型验证命名
            switch (result.InferredType)
            {
                case ConfigItemType.Boolean:
                    ValidateBooleanNaming(key, result);
                    break;
                case ConfigItemType.Numeric:
                    ValidateNumericNaming(key, result);
                    break;
                case ConfigItemType.String:
                    ValidateStringNaming(key, result);
                    break;
                case ConfigItemType.Enum:
                    ValidateEnumNaming(key, result);
                    break;
                case ConfigItemType.Collection:
                    ValidateCollectionNaming(key, result);
                    break;
            }
        }

        /// <summary>
        /// 验证布尔型命名规范
        /// </summary>
        private static void ValidateBooleanNaming(string key, ConfigNamingValidationResult result)
        {
            var hasValidPrefix = BooleanPrefixes.Any(p => key.StartsWith(p, StringComparison.OrdinalIgnoreCase));
            var hasValidSuffix = BooleanSuffixes.Any(s => key.EndsWith(s, StringComparison.OrdinalIgnoreCase));

            if (!hasValidPrefix && !hasValidSuffix)
            {
                result.Warnings.Add($"布尔型配置键名 '{key}' 不符合命名规范，建议使用 Enable/Disable/Is/Has 等前缀或 Enabled/Visible 等后缀");
            }
        }

        /// <summary>
        /// 验证数值型命名规范
        /// </summary>
        private static void ValidateNumericNaming(string key, ConfigNamingValidationResult result)
        {
            var hasValidSuffix = NumericSuffixes.Any(s => key.EndsWith(s, StringComparison.OrdinalIgnoreCase));

            if (!hasValidSuffix)
            {
                result.Warnings.Add($"数值型配置键名 '{key}' 不符合命名规范，建议使用 Count/Size/Interval/Max 等后缀");
            }
        }

        /// <summary>
        /// 验证字符串型命名规范
        /// </summary>
        private static void ValidateStringNaming(string key, ConfigNamingValidationResult result)
        {
            var hasValidSuffix = StringSuffixes.Any(s => key.EndsWith(s, StringComparison.OrdinalIgnoreCase));

            if (!hasValidSuffix)
            {
                result.Warnings.Add($"字符串型配置键名 '{key}' 不符合命名规范，建议使用 Path/Name/File/Text 等后缀");
            }
        }

        /// <summary>
        /// 验证枚举型命名规范
        /// </summary>
        private static void ValidateEnumNaming(string key, ConfigNamingValidationResult result)
        {
            var hasValidSuffix = EnumSuffixes.Any(s => key.EndsWith(s, StringComparison.OrdinalIgnoreCase));

            if (!hasValidSuffix)
            {
                result.Warnings.Add($"枚举型配置键名 '{key}' 不符合命名规范，建议使用 Mode/Type/Style 等后缀");
            }
        }

        /// <summary>
        /// 验证集合型命名规范
        /// </summary>
        private static void ValidateCollectionNaming(string key, ConfigNamingValidationResult result)
        {
            var hasValidSuffix = CollectionSuffixes.Any(s => key.EndsWith(s, StringComparison.OrdinalIgnoreCase));

            if (!hasValidSuffix)
            {
                result.Warnings.Add($"集合型配置键名 '{key}' 不符合命名规范，建议使用 List/Array/Collection 等后缀");
            }
        }

        /// <summary>
        /// 将下划线命名转换为 PascalCase
        /// </summary>
        private static string ConvertToPascalCase(string key)
        {
            var parts = key.Split('_');
            var result = new StringBuilder();

            foreach (var part in parts)
            {
                if (part.Length > 0)
                {
                    result.Append(char.ToUpperInvariant(part[0]));
                    if (part.Length > 1)
                    {
                        result.Append(part[1..].ToLowerInvariant());
                    }
                }
            }

            return result.ToString();
        }
    }

}