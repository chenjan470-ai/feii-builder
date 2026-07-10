namespace Feii.Shared.Commands.Options
{
    public class CommandOption
    {
        public string Key { get; }
        public string DisplayName { get; }
        public string ShortName { get; }
        public object DefaultValue { get; }
        public object CurrentValue { get; set; }
        public OptionType Type { get; }
        public bool IsVisible { get; set; } = true;

        public string PromptText => $"{DisplayName}({ShortName})={FormatValue(CurrentValue)}";

        public static string FormatValue(object value)
        {
            return value switch
            {
                bool b => b ? "Yes" : "No",
                double d => d.ToString("F2", CultureInfo.InvariantCulture),
                Enum e => e.ToString(),
                _ => value?.ToString() ?? "—"
            };
        }

        protected CommandOption(string key, string displayName, string shortName,
            object defaultValue, OptionType type)
        {
            Key = key;
            DisplayName = displayName;
            ShortName = shortName;
            DefaultValue = defaultValue;
            CurrentValue = defaultValue;
            Type = type;
        }
    }
}
