
namespace Feii.Shared.Config
{

    /// <summary>
    /// 配置目录管理器，管理配置文件的目录结构
    /// </summary>
    public class ConfigDirectoryManager(string? baseDirectory = null)
    {
        private readonly string _baseDirectory = baseDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Feii", "Configs");
        private readonly Lock _lock = new();

        public string BaseDirectory => _baseDirectory;

        public string GetConfigFilePath(string configName)
        {
            if (!configName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                configName += ".json";
            }
            return Path.Combine(_baseDirectory, configName);
        }

        public void EnsureDirectoryExists()
        {
            lock (_lock)
            {
                if (!Directory.Exists(_baseDirectory))
                {
                    Directory.CreateDirectory(_baseDirectory);
                }
            }
        }

        public IReadOnlyList<string> GetConfigFiles()
        {
            lock (_lock)
            {
                if (!Directory.Exists(_baseDirectory))
                {
                    return [];
                }

                return [.. Directory.GetFiles(_baseDirectory, "*.json")
                    .Select(Path.GetFileName!)
                    .Where(f => f != null)
                    .Cast<string>()
                    .OrderBy(f => f)];
            }
        }
    }

}
