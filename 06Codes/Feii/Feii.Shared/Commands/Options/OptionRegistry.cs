namespace Feii.Shared.Commands.Options
{
    public class OptionRegistry
    {
        private readonly Dictionary<string, CommandOption> _options = new();
        private readonly Dictionary<char, CommandOption> _shortNameIndex = new();

        public void Register<T>(string key, string displayName, string shortName,
            T defaultValue, Action<T>? onChanged = null)
        {
            var option = new CommandOption<T>(key, displayName, shortName, defaultValue)
            {
                OnChanged = onChanged
            };
            _options[key] = option;
            if (shortName.Length > 0)
            {
                _shortNameIndex[char.ToLowerInvariant(shortName[0])] = option;
            }
        }

        public CommandOption? GetOption(string key)
        {
            return _options.TryGetValue(key, out var opt) ? opt : null;
        }

        public CommandOption<T>? GetOption<T>(string key)
        {
            return _options.TryGetValue(key, out var opt) ? opt as CommandOption<T> : null;
        }

        public CommandOption? GetOptionByShortName(char shortName)
        {
            return _shortNameIndex.TryGetValue(char.ToLowerInvariant(shortName), out var opt) ? opt : null;
        }

        public T GetValue<T>(string key)
        {
            var option = GetOption<T>(key);
            return option != null ? option.TypedValue : default!;
        }

        public void SetValue<T>(string key, T value)
        {
            var option = GetOption<T>(key);
            option?.SetValue(value);
        }

        public IEnumerable<CommandOption> VisibleOptions => _options.Values.Where(o => o.IsVisible);

        /// <summary>
        /// 设置选项的可见性
        /// <para>参考 Rhino 命令选项动态显示机制：根据当前步骤显示/隐藏选项</para>
        /// </summary>
        /// <param name="key">选项键名</param>
        /// <param name="isVisible">是否可见</param>
        public void SetVisible(string key, bool isVisible)
        {
            if (_options.TryGetValue(key, out var opt))
            {
                opt.IsVisible = isVisible;
            }
        }

        public string BuildPromptSuffix()
        {
            var parts = VisibleOptions.Select(o => o.PromptText);
            return string.Join("  ", parts);
        }

        public void ResetAll()
        {
            foreach (var option in _options.Values)
            {
                option.CurrentValue = option.DefaultValue;
            }
        }
    }
}
