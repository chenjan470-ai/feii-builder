namespace Feii.Shared.Config
{

    public class ConfigManager : IConfigManager, IDisposable
    {
        private readonly Dictionary<string, ConfigSection> _sections = new();
        private readonly object _lock = new();
        private readonly IConfigPersistence _persistence;
        private readonly ConfigDirectoryManager _directoryManager;
        private readonly ConfigVersionManager _versionManager;
        private FileSystemWatcher? _watcher;

        public event EventHandler<ConfigValueChangedEventArgs>? ConfigChanged;
        public event EventHandler<ConfigSectionEventArgs>? SectionAdded;
        public event EventHandler<ConfigSectionEventArgs>? SectionRemoved;

        public ConfigManager(string? configDirectory = null)
            : this(new ConfigPersistence(), new ConfigDirectoryManager(configDirectory))
        {
        }

        public ConfigManager(IConfigPersistence persistence, ConfigDirectoryManager directoryManager)
        {
            _persistence = persistence;
            _directoryManager = directoryManager;
            _versionManager = new ConfigVersionManager();
        }

        /// <summary>
        /// 订阅配置分区的值变更事件，转发为全局 ConfigChanged 事件
        /// </summary>
        private void OnSectionValueChanged(object? sender, ConfigValueChangedEventArgs e)
        {
            ConfigChanged?.Invoke(this, e);
        }

        /// <summary>
        /// 订阅新创建的配置分区的 ValueChanged 事件
        /// </summary>
        private void SubscribeSectionEvents(ConfigSection section)
        {
            section.ValueChanged += OnSectionValueChanged;
        }

        public IConfigSection GetSection(string sectionName)
        {
            lock (_lock)
            {
                if (_sections.TryGetValue(sectionName, out var section))
                {
                    return section;
                }

                var newSection = new ConfigSection(sectionName);
                SubscribeSectionEvents(newSection);
                _sections[sectionName] = newSection;
                SectionAdded?.Invoke(this, new ConfigSectionEventArgs(sectionName));
                return newSection;
            }
        }

        public bool HasSection(string sectionName)
        {
            lock (_lock)
            {
                return _sections.ContainsKey(sectionName);
            }
        }

        public void RemoveSection(string sectionName)
        {
            lock (_lock)
            {
                if (_sections.TryGetValue(sectionName, out var section))
                {
                    section.ValueChanged -= OnSectionValueChanged;
                    _sections.Remove(sectionName);
                    SectionRemoved?.Invoke(this, new ConfigSectionEventArgs(sectionName));
                }
            }
        }

        public T? GetValue<T>(string sectionName, string key)
        {
            lock (_lock)
            {
                if (_sections.TryGetValue(sectionName, out var section))
                {
                    return section.GetValue<T>(key);
                }
                return default;
            }
        }

        public void SetValue<T>(string sectionName, string key, T value)
        {
            lock (_lock)
            {
                if (!_sections.TryGetValue(sectionName, out var section))
                {
                    section = new ConfigSection(sectionName);
                    SubscribeSectionEvents(section);
                    _sections[sectionName] = section;
                    SectionAdded?.Invoke(this, new ConfigSectionEventArgs(sectionName));
                }
                section.SetValue(key, value);
            }
        }

        public void Save()
        {
            lock (_lock)
            {
                _directoryManager.EnsureDirectoryExists();
                var filePath = _directoryManager.GetConfigFilePath("app");
                _persistence.Save(filePath, _sections);
            }
        }

        public async Task SaveAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyDictionary<string, ConfigSection> snapshot;
            string filePath;

            lock (_lock)
            {
                _directoryManager.EnsureDirectoryExists();
                filePath = _directoryManager.GetConfigFilePath("app");
                snapshot = new Dictionary<string, ConfigSection>(_sections);
            }

            await _persistence.SaveAsync(filePath, snapshot, cancellationToken).ConfigureAwait(false);
        }

        public void Load()
        {
            var filePath = _directoryManager.GetConfigFilePath("app");
            if (!File.Exists(filePath))
            {
                return;
            }

            var loaded = _persistence.Load(filePath);
            lock (_lock)
            {
                foreach (var kvp in loaded)
                {
                    if (_sections.TryGetValue(kvp.Key, out var existing))
                    {
                        existing.LoadValues(kvp.Value.GetRawValues());
                    }
                    else
                    {
                        SubscribeSectionEvents(kvp.Value);
                        _sections[kvp.Key] = kvp.Value;
                        SectionAdded?.Invoke(this, new ConfigSectionEventArgs(kvp.Key));
                    }
                }
            }
        }

        public async Task LoadAsync(CancellationToken cancellationToken = default)
        {
            var filePath = _directoryManager.GetConfigFilePath("app");
            if (!File.Exists(filePath))
            {
                return;
            }

            var loaded = await _persistence.LoadAsync(filePath, cancellationToken).ConfigureAwait(false);
            lock (_lock)
            {
                foreach (var kvp in loaded)
                {
                    if (_sections.TryGetValue(kvp.Key, out var existing))
                    {
                        existing.LoadValues(kvp.Value.GetRawValues());
                    }
                    else
                    {
                        SubscribeSectionEvents(kvp.Value);
                        _sections[kvp.Key] = kvp.Value;
                        SectionAdded?.Invoke(this, new ConfigSectionEventArgs(kvp.Key));
                    }
                }
            }
        }

        public void Reload()
        {
            lock (_lock)
            {
                foreach (var section in _sections.Values)
                {
                    section.ValueChanged -= OnSectionValueChanged;
                }
                _sections.Clear();
            }
            Load();
        }

        public void EnableHotReload()
        {
            if (_watcher != null) return;

            var dir = _directoryManager.BaseDirectory;
            if (!Directory.Exists(dir)) return;

            _watcher = new FileSystemWatcher(dir, "*.json")
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
                EnableRaisingEvents = true
            };
            _watcher.Changed += OnFileChanged;
        }

        public void DisableHotReload()
        {
            if (_watcher == null) return;
            _watcher.Changed -= OnFileChanged;
            _watcher.EnableRaisingEvents = false;
            _watcher.Dispose();
            _watcher = null;
        }

        private void OnFileChanged(object sender, FileSystemEventArgs e)
        {
            try
            {
                Load();
            }
            catch
            {
            }
        }

        public void Dispose()
        {
            DisableHotReload();
            lock (_lock)
            {
                foreach (var section in _sections.Values)
                {
                    section.ValueChanged -= OnSectionValueChanged;
                }
                _sections.Clear();
            }
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 获取配置版本信息
        /// </summary>
        /// <returns>配置版本信息实例</returns>
        public IConfigVersionInfo GetVersionInfo()
        {
            return _versionManager.GetVersionInfo();
        }
    }

}
