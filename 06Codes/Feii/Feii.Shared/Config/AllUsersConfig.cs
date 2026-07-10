using System.Text.Json;

namespace Feii.Shared.Config
{

    /// <summary>
    /// 配置作用域枚举，区分全局配置和当前用户配置
    /// </summary>
    public enum ConfigScope
    {
        /// <summary>全局配置，所有用户共享</summary>
        AllUsers,

        /// <summary>当前用户配置，仅对当前用户生效</summary>
        CurrentUser
    }

    /// <summary>
    /// 配置分层变更事件参数
    /// </summary>
    public class ConfigLayerChangedEventArgs : EventArgs
    {
        /// <summary>变更的配置键</summary>
        public string Key { get; }

        /// <summary>配置作用域</summary>
        public ConfigScope Scope { get; }

        /// <summary>变更前的值</summary>
        public object? OldValue { get; }

        /// <summary>变更后的值</summary>
        public object? NewValue { get; }

        public ConfigLayerChangedEventArgs(string key, ConfigScope scope, object? oldValue, object? newValue)
        {
            Key = key;
            Scope = scope;
            OldValue = oldValue;
            NewValue = newValue;
        }
    }

    /// <summary>
    /// 全局与用户配置分层管理器，实现 AllUsers 和 CurrentUser 两层配置的叠加读取
    /// <para>
    /// 设计参考 Rhino 的 AllUsers / CurrentUser 设置机制：
    /// AllUsers 配置作为全局默认值，CurrentUser 配置覆盖 AllUsers 中的同名键，
    /// GetEffectiveValue 返回叠加后的最终生效值
    /// </para>
    /// </summary>
    public class AllUsersConfig : IDisposable
    {
        private static readonly JsonSerializerOptions s_jsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly string _allUsersConfigPath;
        private readonly string _currentUserConfigPath;
        private readonly Dictionary<string, object> _allUsersValues = [];
        private readonly Dictionary<string, object> _currentUserValues = [];
        private readonly Lock _lock = new();
        private FileSystemWatcher? _allUsersWatcher;
        private FileSystemWatcher? _currentUserWatcher;

        /// <summary>
        /// 配置分层变更事件，当任意作用域的配置值发生变化时触发
        /// </summary>
        public event EventHandler<ConfigLayerChangedEventArgs>? ConfigLayerChanged;

        /// <summary>
        /// 初始化全局与用户配置分层管理器
        /// </summary>
        /// <param name="allUsersConfigPath">全局配置文件路径，默认为 {AppData}/Feii/config.json</param>
        /// <param name="currentUserConfigPath">当前用户配置文件路径，默认为 {UserProfile}/Feii/config.json</param>
        public AllUsersConfig(string? allUsersConfigPath = null, string? currentUserConfigPath = null)
        {
            _allUsersConfigPath = allUsersConfigPath
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Feii", "config.json");
            _currentUserConfigPath = currentUserConfigPath
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Feii", "config.json");

            LoadAllUsers();
            LoadCurrentUser();
        }

        /// <summary>
        /// 获取配置的最终生效值，CurrentUser 层覆盖 AllUsers 层
        /// </summary>
        /// <typeparam name="T">配置值类型</typeparam>
        /// <param name="key">配置键</param>
        /// <returns>最终生效的配置值；两层均不存在则返回 default</returns>
        public T? GetEffectiveValue<T>(string key)
        {
            ArgumentNullException.ThrowIfNull(key);

            lock (_lock)
            {
                // CurrentUser 层优先
                if (_currentUserValues.TryGetValue(key, out var userValue))
                {
                    return ConvertValue<T>(userValue);
                }

                // 回退到 AllUsers 层
                if (_allUsersValues.TryGetValue(key, out var allUsersValue))
                {
                    return ConvertValue<T>(allUsersValue);
                }

                return default;
            }
        }

        /// <summary>
        /// 在指定作用域设置配置值
        /// </summary>
        /// <typeparam name="T">配置值类型</typeparam>
        /// <param name="key">配置键</param>
        /// <param name="value">配置值</param>
        /// <param name="scope">配置作用域</param>
        /// <exception cref="ArgumentNullException">key 为 null</exception>
        public void SetScopedValue<T>(string key, T value, ConfigScope scope)
        {
            ArgumentNullException.ThrowIfNull(key);

            object? oldValue;
            lock (_lock)
            {
                var targetDict = scope == ConfigScope.AllUsers ? _allUsersValues : _currentUserValues;
                targetDict.TryGetValue(key, out var existing);
                oldValue = existing;
                targetDict[key] = value!;
            }

            SaveScope(scope);
            ConfigLayerChanged?.Invoke(this, new ConfigLayerChangedEventArgs(key, scope, oldValue, value));
        }

        /// <summary>
        /// 获取 AllUsers 层的配置值
        /// </summary>
        /// <typeparam name="T">配置值类型</typeparam>
        /// <param name="key">配置键</param>
        /// <returns>AllUsers 层的配置值；不存在则返回 default</returns>
        /// <exception cref="ArgumentNullException">key 为 null</exception>
        public T? GetAllUsersValue<T>(string key)
        {
            ArgumentNullException.ThrowIfNull(key);

            lock (_lock)
            {
                if (_allUsersValues.TryGetValue(key, out var value))
                {
                    return ConvertValue<T>(value);
                }
                return default;
            }
        }

        /// <summary>
        /// 获取 CurrentUser 层的配置值
        /// </summary>
        /// <typeparam name="T">配置值类型</typeparam>
        /// <param name="key">配置键</param>
        /// <returns>CurrentUser 层的配置值；不存在则返回 default</returns>
        /// <exception cref="ArgumentNullException">key 为 null</exception>
        public T? GetCurrentUserValue<T>(string key)
        {
            ArgumentNullException.ThrowIfNull(key);

            lock (_lock)
            {
                if (_currentUserValues.TryGetValue(key, out var value))
                {
                    return ConvertValue<T>(value);
                }
                return default;
            }
        }

        /// <summary>
        /// 移除指定作用域的配置键
        /// </summary>
        /// <param name="key">配置键</param>
        /// <param name="scope">配置作用域</param>
        /// <returns>成功移除返回 true；键不存在返回 false</returns>
        /// <exception cref="ArgumentNullException">key 为 null</exception>
        public bool RemoveScopedValue(string key, ConfigScope scope)
        {
            ArgumentNullException.ThrowIfNull(key);

            object? oldValue;
            bool removed;
            lock (_lock)
            {
                var targetDict = scope == ConfigScope.AllUsers ? _allUsersValues : _currentUserValues;
                targetDict.TryGetValue(key, out var existing);
                oldValue = existing;
                removed = targetDict.Remove(key);
            }

            if (removed)
            {
                SaveScope(scope);
                ConfigLayerChanged?.Invoke(this, new ConfigLayerChangedEventArgs(key, scope, oldValue, null));
            }

            return removed;
        }

        /// <summary>
        /// 获取指定作用域的所有配置键
        /// </summary>
        /// <param name="scope">配置作用域</param>
        /// <returns>配置键列表</returns>
        public IReadOnlyList<string> GetKeys(ConfigScope scope)
        {
            lock (_lock)
            {
                var source = scope == ConfigScope.AllUsers ? _allUsersValues : _currentUserValues;
                return [.. source.Keys];
            }
        }

        /// <summary>
        /// 启用文件监视，当配置文件外部变更时自动重新加载
        /// </summary>
        public void EnableFileWatch()
        {
            DisableFileWatch();

            var allUsersDir = Path.GetDirectoryName(_allUsersConfigPath);
            if (allUsersDir is not null && Directory.Exists(allUsersDir))
            {
                _allUsersWatcher = new FileSystemWatcher(allUsersDir, Path.GetFileName(_allUsersConfigPath))
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };
                _allUsersWatcher.Changed += OnAllUsersFileChanged;
            }

            var currentUserDir = Path.GetDirectoryName(_currentUserConfigPath);
            if (currentUserDir is not null && Directory.Exists(currentUserDir))
            {
                _currentUserWatcher = new FileSystemWatcher(currentUserDir, Path.GetFileName(_currentUserConfigPath))
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };
                _currentUserWatcher.Changed += OnCurrentUserFileChanged;
            }
        }

        /// <summary>
        /// 禁用文件监视
        /// </summary>
        public void DisableFileWatch()
        {
            if (_allUsersWatcher is not null)
            {
                _allUsersWatcher.Changed -= OnAllUsersFileChanged;
                _allUsersWatcher.EnableRaisingEvents = false;
                _allUsersWatcher.Dispose();
                _allUsersWatcher = null;
            }

            if (_currentUserWatcher is not null)
            {
                _currentUserWatcher.Changed -= OnCurrentUserFileChanged;
                _currentUserWatcher.EnableRaisingEvents = false;
                _currentUserWatcher.Dispose();
                _currentUserWatcher = null;
            }
        }

        /// <summary>
        /// 重新加载所有作用域的配置
        /// </summary>
        public void Reload()
        {
            LoadAllUsers();
            LoadCurrentUser();
        }

        /// <summary>
        /// 加载 AllUsers 层配置
        /// </summary>
        private void LoadAllUsers()
        {
            var loaded = LoadFromFile(_allUsersConfigPath);
            lock (_lock)
            {
                _allUsersValues.Clear();
                foreach (var kvp in loaded)
                {
                    _allUsersValues[kvp.Key] = kvp.Value;
                }
            }
        }

        /// <summary>
        /// 加载 CurrentUser 层配置
        /// </summary>
        private void LoadCurrentUser()
        {
            var loaded = LoadFromFile(_currentUserConfigPath);
            lock (_lock)
            {
                _currentUserValues.Clear();
                foreach (var kvp in loaded)
                {
                    _currentUserValues[kvp.Key] = kvp.Value;
                }
            }
        }

        /// <summary>
        /// 从 JSON 文件加载配置数据
        /// </summary>
        /// <param name="filePath">配置文件路径</param>
        /// <returns>配置数据字典</returns>
        private static Dictionary<string, object> LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return [];
            }

            try
            {
                var json = File.ReadAllText(filePath);
                var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json, s_jsonOptions);
                if (data is null)
                {
                    return [];
                }

                var result = new Dictionary<string, object>();
                foreach (var kvp in data)
                {
                    result[kvp.Key] = ConvertJsonElement(kvp.Value);
                }
                return result;
            }
            catch (IOException)
            {
                return [];
            }
            catch (JsonException)
            {
                return [];
            }
        }

        /// <summary>
        /// 将 JsonElement 转换为运行时对象
        /// </summary>
        /// <param name="element">JSON 元素</param>
        /// <returns>转换后的对象</returns>
        private static object ConvertJsonElement(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString()!,
                JsonValueKind.Number => element.TryGetInt64(out var l) ? l : element.GetDouble(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null!,
                _ => element.GetRawText()
            };
        }

        /// <summary>
        /// 将指定作用域的配置保存到文件
        /// </summary>
        /// <param name="scope">配置作用域</param>
        private void SaveScope(ConfigScope scope)
        {
            var filePath = scope == ConfigScope.AllUsers ? _allUsersConfigPath : _currentUserConfigPath;

            lock (_lock)
            {
                var source = scope == ConfigScope.AllUsers ? _allUsersValues : _currentUserValues;
                var dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var json = JsonSerializer.Serialize(source, s_jsonOptions);
                File.WriteAllText(filePath, json);
            }
        }

        /// <summary>
        /// 将存储的值转换为目标类型
        /// </summary>
        /// <typeparam name="T">目标类型</typeparam>
        /// <param name="value">存储的值</param>
        /// <returns>转换后的值</returns>
        private static T? ConvertValue<T>(object value)
        {
            if (value is T typedValue)
            {
                return typedValue;
            }

            try
            {
                return (T)Convert.ChangeType(value, typeof(T));
            }
            catch
            {
                return default;
            }
        }

        /// <summary>
        /// AllUsers 配置文件变更回调
        /// </summary>
        private void OnAllUsersFileChanged(object sender, FileSystemEventArgs e)
        {
            try
            {
                LoadAllUsers();
            }
            catch
            {
            }
        }

        /// <summary>
        /// CurrentUser 配置文件变更回调
        /// </summary>
        private void OnCurrentUserFileChanged(object sender, FileSystemEventArgs e)
        {
            try
            {
                LoadCurrentUser();
            }
            catch
            {
            }
        }

        /// <summary>
        /// 释放资源，禁用文件监视
        /// </summary>
        public void Dispose()
        {
            DisableFileWatch();
            GC.SuppressFinalize(this);
        }
    }

}
