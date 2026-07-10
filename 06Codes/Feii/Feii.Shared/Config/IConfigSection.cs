namespace Feii.Shared.Config
{

    public interface IConfigSection
    {
        string SectionName { get; }

        T? GetValue<T>(string key);
        void SetValue<T>(string key, T value);
        bool HasKey(string key);
        bool RemoveKey(string key);
        IReadOnlyDictionary<string, object> GetAllValues();
        IEnumerable<string> GetKeys();

        event EventHandler<ConfigValueChangedEventArgs>? ValueChanged;
    }

    public class ConfigValueChangedEventArgs : EventArgs
    {
        public string SectionName { get; }
        public string Key { get; }
        public object? OldValue { get; }
        public object? NewValue { get; }

        public ConfigValueChangedEventArgs(string sectionName, string key, object? oldValue, object? newValue)
        {
            SectionName = sectionName;
            Key = key;
            OldValue = oldValue;
            NewValue = newValue;
        }
    }

}
