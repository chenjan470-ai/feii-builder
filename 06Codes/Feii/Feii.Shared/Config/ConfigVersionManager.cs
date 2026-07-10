namespace Feii.Shared.Config
{

    /// <summary>
    /// 配置迁移器接口，定义从一个版本到另一个版本的配置数据迁移逻辑
    /// </summary>
    public interface IConfigMigrator
    {
        /// <summary>源版本号</summary>
        int FromVersion { get; }

        /// <summary>目标版本号</summary>
        int ToVersion { get; }

        /// <summary>
        /// 执行配置数据迁移
        /// </summary>
        /// <param name="configData">待迁移的配置数据字典</param>
        /// <returns>迁移步骤结果</returns>
        ConfigMigrationStepResult Migrate(Dictionary<string, object> configData);
    }

    /// <summary>
    /// 配置版本信息接口，提供当前版本号和迁移历史查询
    /// </summary>
    public interface IConfigVersionInfo
    {
        /// <summary>当前配置格式版本号</summary>
        int Version { get; }

        /// <summary>迁移历史记录</summary>
        IReadOnlyList<ConfigMigrationRecord> MigrationHistory { get; }
    }

    /// <summary>
    /// 配置迁移步骤结果
    /// </summary>
    public class ConfigMigrationStepResult
    {
        /// <summary>是否成功</summary>
        public bool Success { get; init; }

        /// <summary>错误信息</summary>
        public string? ErrorMessage { get; init; }

        /// <summary>警告信息列表</summary>
        public List<string> Warnings { get; init; } = [];
    }

    /// <summary>
    /// 配置迁移记录，记录一次迁移的详细信息
    /// </summary>
    public class ConfigMigrationRecord
    {
        /// <summary>源版本号</summary>
        public int FromVersion { get; init; }

        /// <summary>目标版本号</summary>
        public int ToVersion { get; init; }

        /// <summary>迁移时间</summary>
        public DateTime MigratedAt { get; init; }

        /// <summary>是否成功</summary>
        public bool Success { get; init; }

        /// <summary>错误信息</summary>
        public string? ErrorMessage { get; init; }
    }

    /// <summary>
    /// 配置版本信息实现类
    /// </summary>
    public class ConfigVersionInfo : IConfigVersionInfo
    {
        /// <inheritdoc/>
        public int Version { get; }

        /// <inheritdoc/>
        public IReadOnlyList<ConfigMigrationRecord> MigrationHistory { get; }

        public ConfigVersionInfo(int version, IReadOnlyList<ConfigMigrationRecord> migrationHistory)
        {
            Version = version;
            MigrationHistory = migrationHistory;
        }
    }

    /// <summary>
    /// 配置版本管理器，管理配置格式版本和迁移链
    /// <para>
    /// 设计参考 Godot FORMAT_VERSION 机制：每次破坏性配置格式变更递增版本号，
    /// 通过注册迁移器实现从旧版本到新版本的自动升级
    /// </para>
    /// </summary>
    public class ConfigVersionManager
    {
        /// <summary>当前配置格式版本号</summary>
        public const int CurrentConfigVersion = 1;

        /// <summary>支持读取的最低配置格式版本</summary>
        public const int MinSupportedVersion = 1;

        private readonly Dictionary<(int From, int To), IConfigMigrator> _migrators = [];
        private readonly List<ConfigMigrationRecord> _migrationHistory = [];
        private readonly object _lock = new();

        public ConfigVersionManager()
        {
            RegisterMigrator(new IdentityConfigMigrator());
        }

        /// <summary>
        /// 注册配置迁移器
        /// </summary>
        /// <param name="migrator">迁移器实例</param>
        /// <exception cref="ArgumentNullException">migrator 为 null</exception>
        public void RegisterMigrator(IConfigMigrator migrator)
        {
            ArgumentNullException.ThrowIfNull(migrator);
            lock (_lock)
            {
                _migrators[(migrator.FromVersion, migrator.ToVersion)] = migrator;
            }
        }

        /// <summary>
        /// 执行配置数据迁移，将数据从指定版本升级到当前版本
        /// </summary>
        /// <param name="configData">待迁移的配置数据字典</param>
        /// <param name="fromVersion">源版本号</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>迁移是否成功</returns>
        /// <exception cref="ArgumentNullException">configData 为 null</exception>
        public Task<bool> MigrateAsync(Dictionary<string, object> configData, int fromVersion, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(configData);

            if (fromVersion == CurrentConfigVersion)
            {
                return Task.FromResult(true);
            }

            if (fromVersion > CurrentConfigVersion)
            {
                RecordMigration(fromVersion, CurrentConfigVersion, false, $"配置格式版本 {fromVersion} 高于当前支持版本 {CurrentConfigVersion}，请升级软件");
                return Task.FromResult(false);
            }

            if (fromVersion < MinSupportedVersion)
            {
                RecordMigration(fromVersion, CurrentConfigVersion, false, $"配置格式版本 {fromVersion} 低于最低支持版本 {MinSupportedVersion}");
                return Task.FromResult(false);
            }

            var currentVersion = fromVersion;
            var warnings = new List<string>();

            while (currentVersion < CurrentConfigVersion)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var nextVersion = currentVersion + 1;
                IConfigMigrator? migrator;
                lock (_lock)
                {
                    _migrators.TryGetValue((currentVersion, nextVersion), out migrator);
                }

                if (migrator is not null)
                {
                    var result = migrator.Migrate(configData);
                    if (!result.Success)
                    {
                        RecordMigration(fromVersion, currentVersion, false, result.ErrorMessage ?? "迁移失败");
                        return Task.FromResult(false);
                    }
                    if (result.Warnings is not null && result.Warnings.Count > 0)
                    {
                        warnings.AddRange(result.Warnings);
                    }
                }

                currentVersion = nextVersion;
            }

            RecordMigration(fromVersion, CurrentConfigVersion, true, null);
            return Task.FromResult(true);
        }

        /// <summary>
        /// 获取配置版本信息
        /// </summary>
        /// <returns>配置版本信息实例</returns>
        public IConfigVersionInfo GetVersionInfo()
        {
            lock (_lock)
            {
                return new ConfigVersionInfo(CurrentConfigVersion, [.. _migrationHistory]);
            }
        }

        /// <summary>
        /// 记录迁移历史
        /// </summary>
        private void RecordMigration(int fromVersion, int toVersion, bool success, string? errorMessage)
        {
            lock (_lock)
            {
                _migrationHistory.Add(new ConfigMigrationRecord
                {
                    FromVersion = fromVersion,
                    ToVersion = toVersion,
                    MigratedAt = DateTime.UtcNow,
                    Success = success,
                    ErrorMessage = errorMessage
                });
            }
        }

        /// <summary>
        /// 同版本标识迁移器（V1→V1，无操作），确保迁移链的完整性
        /// </summary>
        private sealed class IdentityConfigMigrator : IConfigMigrator
        {
            public int FromVersion => 1;
            public int ToVersion => 1;

            public ConfigMigrationStepResult Migrate(Dictionary<string, object> configData)
            {
                return new ConfigMigrationStepResult { Success = true };
            }
        }
    }

}
