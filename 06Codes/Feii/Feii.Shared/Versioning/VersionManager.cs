namespace Feii.Shared.Versioning
{
    /// <summary>
    /// 版本管理器，提供版本比较、兼容性检查和版本迁移
    /// 参考 Godot FORMAT_VERSION 机制：每个破坏性变更递增格式版本号，保留旧版加载路径
    /// </summary>
    public static class VersionManager
    {
        /// <summary>当前软件版本</summary>
        public static VersionInfo CurrentVersion { get; } = new(0, 1, 0, "alpha");

        /// <summary>当前文件格式版本（每次破坏性格式变更递增）</summary>
        public const int FormatVersion = 1;

        /// <summary>支持读取的最低格式版本</summary>
        public const int MinSupportedFormatVersion = 1;

        /// <summary>版本迁移器注册表</summary>
        private static readonly Dictionary<(int From, int To), IVersionMigrator> _migrators = [];

        static VersionManager()
        {
            RegisterMigrator(new DefaultVersionMigrator());
        }

        /// <summary>
        /// 检查版本兼容性
        /// </summary>
        public static bool IsCompatible(VersionInfo required)
        {
            return CurrentVersion.Major == required.Major && CurrentVersion >= required;
        }

        /// <summary>
        /// 检查文件格式版本是否可读取
        /// </summary>
        public static bool IsFormatReadable(int formatVersion)
        {
            return formatVersion >= MinSupportedFormatVersion && formatVersion <= FormatVersion;
        }

        /// <summary>
        /// 尝试将数据从旧版本迁移到当前版本
        /// </summary>
        /// <param name="data">待迁移的数据字典</param>
        /// <param name="fromVersion">源格式版本</param>
        /// <param name="migrationResult">迁移结果信息</param>
        /// <returns>迁移是否成功</returns>
        public static bool TryUpgrade(Dictionary<string, object> data, int fromVersion, out VersionMigrationResult migrationResult)
        {
            ArgumentNullException.ThrowIfNull(data);

            if (fromVersion == FormatVersion)
            {
                migrationResult = new VersionMigrationResult
                {
                    Success = true,
                    OriginalVersion = fromVersion,
                    TargetVersion = FormatVersion
                };
                return true;
            }

            if (fromVersion > FormatVersion)
            {
                migrationResult = new VersionMigrationResult
                {
                    Success = false,
                    OriginalVersion = fromVersion,
                    TargetVersion = FormatVersion,
                    ErrorMessage = $"文件格式版本 {fromVersion} 高于当前支持版本 {FormatVersion}，请升级软件"
                };
                return false;
            }

            if (fromVersion < MinSupportedFormatVersion)
            {
                migrationResult = new VersionMigrationResult
                {
                    Success = false,
                    OriginalVersion = fromVersion,
                    TargetVersion = FormatVersion,
                    ErrorMessage = $"文件格式版本 {fromVersion} 低于最低支持版本 {MinSupportedFormatVersion}"
                };
                return false;
            }

            var currentVersion = fromVersion;
            var warnings = new List<string>();

            while (currentVersion < FormatVersion)
            {
                var nextVersion = currentVersion + 1;
                var key = (currentVersion, nextVersion);

                if (_migrators.TryGetValue(key, out var migrator))
                {
                    var result = migrator.Migrate(data);
                    if (!result.Success)
                    {
                        migrationResult = new VersionMigrationResult
                        {
                            Success = false,
                            OriginalVersion = fromVersion,
                            TargetVersion = currentVersion,
                            ErrorMessage = result.ErrorMessage ?? "迁移失败",
                            Warnings = warnings
                        };
                        return false;
                    }
                    if (result.Warnings is not null && result.Warnings.Count > 0)
                        warnings.AddRange(result.Warnings);
                }

                currentVersion = nextVersion;
            }

            migrationResult = new VersionMigrationResult
            {
                Success = true,
                OriginalVersion = fromVersion,
                TargetVersion = FormatVersion,
                Warnings = warnings
            };
            return true;
        }

        /// <summary>
        /// 注册版本迁移器
        /// </summary>
        public static void RegisterMigrator(IVersionMigrator migrator)
        {
            ArgumentNullException.ThrowIfNull(migrator);
            _migrators[(migrator.FromVersion, migrator.ToVersion)] = migrator;
        }
    }

    /// <summary>
    /// 版本迁移器接口
    /// 定义从一个版本到另一个版本的数据迁移逻辑
    /// </summary>
    public interface IVersionMigrator
    {
        /// <summary>源版本号</summary>
        int FromVersion { get; }

        /// <summary>目标版本号</summary>
        int ToVersion { get; }

        /// <summary>执行迁移</summary>
        MigrationStepResult Migrate(Dictionary<string, object> data);
    }

    /// <summary>
    /// 默认版本迁移器（V1→V1，无操作）
    /// </summary>
    public class DefaultVersionMigrator : IVersionMigrator
    {
        public int FromVersion => 1;
        public int ToVersion => 1;

        public MigrationStepResult Migrate(Dictionary<string, object> data)
        {
            return new MigrationStepResult { Success = true };
        }
    }

    /// <summary>
    /// 迁移步骤结果
    /// </summary>
    public class MigrationStepResult
    {
        /// <summary>是否成功</summary>
        public bool Success { get; set; }

        /// <summary>错误信息</summary>
        public string? ErrorMessage { get; set; }

        /// <summary>警告信息列表</summary>
        public List<string>? Warnings { get; set; }
    }

    /// <summary>
    /// 版本迁移结果
    /// </summary>
    public class VersionMigrationResult
    {
        /// <summary>是否成功</summary>
        public bool Success { get; set; }

        /// <summary>原始版本号</summary>
        public int OriginalVersion { get; set; }

        /// <summary>目标版本号</summary>
        public int TargetVersion { get; set; }

        /// <summary>错误信息</summary>
        public string? ErrorMessage { get; set; }

        /// <summary>警告信息列表</summary>
        public List<string> Warnings { get; set; } = [];
    }
}
