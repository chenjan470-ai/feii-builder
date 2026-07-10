using Feii.Shared.Logging;
using Feii.Shared.Config;

namespace Feii.Core.Geometry
{
    public static class GeometryModule
    {
        private static ILogger? _logger;
        private static IConfigManager? _configManager;

        public const string ModuleName = "Geometry";

        public static ILogger Logger => _logger ?? NullLogger.Instance;

        public static IConfigManager Config => _configManager ?? NullConfigManager.Instance;

        public static void Initialize(ILogger? logger, IConfigManager? configManager)
        {
            _logger = logger;
            _configManager = configManager;
            Logger.LogInfo("Geometry module initialized");
        }

        public static T GetConfigValue<T>(string key, T defaultValue)
        {
            if (_configManager == null)
                return defaultValue;

            try
            {
                var value = _configManager.GetValue<T>(ModuleName, key);
                return value == null ? defaultValue : value;
            }
            catch
            {
                return defaultValue;
            }
        }

        public static double DistanceTolerance => GetConfigValue("DistanceTolerance", GeometryMath.DefaultDistanceTolerance);

        public static double AngleTolerance => GetConfigValue("AngleTolerance", GeometryMath.DefaultAngleTolerance);

        public static int CurveSampleCount => GetConfigValue("CurveSampleCount", 50);

        public static int SurfaceSampleResolution => GetConfigValue("SurfaceSampleResolution", 20);

        private class NullConfigManager : IConfigManager
        {
            public static readonly NullConfigManager Instance = new();
            public IConfigSection GetSection(string sectionName) => new NullConfigSection();
            public bool HasSection(string sectionName) => false;
            public void RemoveSection(string sectionName) { }
            public T? GetValue<T>(string sectionName, string key) => default;
            public void SetValue<T>(string sectionName, string key, T value) { }
            public void Save() { }
            public Task SaveAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public void Load() { }
            public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public void Reload() { }
            public void EnableHotReload() { }
            public void DisableHotReload() { }
            public event EventHandler<ConfigValueChangedEventArgs>? ConfigChanged { add { } remove { } }
            public event EventHandler<ConfigSectionEventArgs>? SectionAdded { add { } remove { } }
            public event EventHandler<ConfigSectionEventArgs>? SectionRemoved { add { } remove { } }
            public IConfigVersionInfo GetVersionInfo() => new ConfigVersionInfo(1, []);
        }

        private class NullConfigSection : IConfigSection
        {
            public string SectionName => "Null";
            public T? GetValue<T>(string key) => default;
            public void SetValue<T>(string key, T value) { }
            public bool HasKey(string key) => false;
            public bool RemoveKey(string key) => false;
            public IReadOnlyDictionary<string, object> GetAllValues() => new Dictionary<string, object>();
            public IEnumerable<string> GetKeys() => Enumerable.Empty<string>();
            public event EventHandler<ConfigValueChangedEventArgs>? ValueChanged { add { } remove { } }
        }
    }
}
