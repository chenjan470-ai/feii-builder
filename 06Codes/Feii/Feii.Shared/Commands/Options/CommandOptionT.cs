namespace Feii.Shared.Commands.Options
{
    public class CommandOption<T> : CommandOption
    {
        public T TypedValue
        {
            get => (T)CurrentValue;
            set => CurrentValue = value!;
        }

        public Action<T>? OnChanged { get; set; }

        public CommandOption(string key, string displayName, string shortName, T defaultValue)
            : base(key, displayName, shortName, defaultValue!, InferOptionType(typeof(T)))
        {
        }

        public void SetValue(T newValue)
        {
            CurrentValue = newValue!;
            OnChanged?.Invoke(newValue);
        }

        private static OptionType InferOptionType(Type type)
        {
            if (type == typeof(bool)) return OptionType.Toggle;
            if (type == typeof(double) || type == typeof(int) || type == typeof(float)) return OptionType.Number;
            if (type.IsEnum) return OptionType.Enum;
            if (type == typeof(string)) return OptionType.String;
            return OptionType.String;
        }
    }
}
