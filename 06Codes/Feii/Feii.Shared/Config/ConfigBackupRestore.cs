namespace Feii.Shared.Config
{

    /// <summary>
    /// 备份创建事件参数
    /// </summary>
    public class BackupCreatedEventArgs : EventArgs
    {
        /// <summary>原始配置文件路径</summary>
        public string ConfigPath { get; }

        /// <summary>备份文件路径</summary>
        public string BackupPath { get; }

        /// <summary>备份创建时间</summary>
        public DateTime CreatedAt { get; }

        public BackupCreatedEventArgs(string configPath, string backupPath, DateTime createdAt)
        {
            ConfigPath = configPath;
            BackupPath = backupPath;
            CreatedAt = createdAt;
        }
    }

    /// <summary>
    /// 备份恢复事件参数
    /// </summary>
    public class BackupRestoredEventArgs : EventArgs
    {
        /// <summary>备份文件路径</summary>
        public string BackupPath { get; }

        /// <summary>恢复目标配置文件路径</summary>
        public string ConfigPath { get; }

        /// <summary>恢复时间</summary>
        public DateTime RestoredAt { get; }

        public BackupRestoredEventArgs(string backupPath, string configPath, DateTime restoredAt)
        {
            BackupPath = backupPath;
            ConfigPath = configPath;
            RestoredAt = restoredAt;
        }
    }

    /// <summary>
    /// 备份信息记录
    /// </summary>
    public class BackupInfo
    {
        /// <summary>备份文件路径</summary>
        public string FilePath { get; init; }

        /// <summary>备份创建时间</summary>
        public DateTime CreatedAt { get; init; }

        /// <summary>备份文件大小（字节）</summary>
        public long FileSize { get; init; }

        public BackupInfo(string filePath, DateTime createdAt, long fileSize)
        {
            FilePath = filePath;
            CreatedAt = createdAt;
            FileSize = fileSize;
        }
    }

    /// <summary>
    /// 配置备份与恢复管理器，提供带时间戳的配置文件备份、恢复和自动备份功能
    /// <para>
    /// 设计参考 Rhino 的配置备份/恢复机制：
    /// 每次备份创建带时间戳的副本，支持自动定期备份和旧备份清理
    /// </para>
    /// </summary>
    public class ConfigBackupRestore : IDisposable
    {
        /// <summary>备份文件名时间戳格式</summary>
        private const string BackupTimestampFormat = "yyyyMMdd_HHmmss";

        /// <summary>备份文件扩展名</summary>
        private const string BackupExtension = ".bak";

        private readonly Lock _lock = new();
        private Timer? _autoBackupTimer;
        private string? _autoBackupConfigPath;

        /// <summary>
        /// 备份创建事件，当配置文件备份成功时触发
        /// </summary>
        public event EventHandler<BackupCreatedEventArgs>? BackupCreated;

        /// <summary>
        /// 备份恢复事件，当配置从备份恢复成功时触发
        /// </summary>
        public event EventHandler<BackupRestoredEventArgs>? BackupRestored;

        /// <summary>
        /// 创建配置文件的时间戳备份
        /// </summary>
        /// <param name="configPath">待备份的配置文件路径</param>
        /// <returns>备份文件路径</returns>
        /// <exception cref="ArgumentNullException">configPath 为 null</exception>
        /// <exception cref="FileNotFoundException">配置文件不存在</exception>
        /// <exception cref="IOException">备份创建失败</exception>
        public string CreateBackup(string configPath)
        {
            ArgumentNullException.ThrowIfNull(configPath);

            if (!File.Exists(configPath))
            {
                throw new FileNotFoundException($"配置文件不存在：{configPath}", configPath);
            }

            lock (_lock)
            {
                var backupDir = GetBackupDirectory(configPath);
                if (!Directory.Exists(backupDir))
                {
                    Directory.CreateDirectory(backupDir);
                }

                var timestamp = DateTime.Now.ToString(BackupTimestampFormat);
                var configFileName = Path.GetFileNameWithoutExtension(configPath);
                var backupFileName = $"{configFileName}_{timestamp}{BackupExtension}";
                var backupPath = Path.Combine(backupDir, backupFileName);

                // 处理同一秒内多次备份的冲突
                var counter = 1;
                while (File.Exists(backupPath))
                {
                    backupFileName = $"{configFileName}_{timestamp}_{counter}{BackupExtension}";
                    backupPath = Path.Combine(backupDir, backupFileName);
                    counter++;
                }

                File.Copy(configPath, backupPath);

                var now = DateTime.Now;
                BackupCreated?.Invoke(this, new BackupCreatedEventArgs(configPath, backupPath, now));

                return backupPath;
            }
        }

        /// <summary>
        /// 从备份文件恢复配置
        /// </summary>
        /// <param name="backupPath">备份文件路径</param>
        /// <param name="configPath">恢复目标配置文件路径</param>
        /// <exception cref="ArgumentNullException">backupPath 或 configPath 为 null</exception>
        /// <exception cref="FileNotFoundException">备份文件不存在</exception>
        /// <exception cref="IOException">恢复失败</exception>
        public void RestoreBackup(string backupPath, string configPath)
        {
            ArgumentNullException.ThrowIfNull(backupPath);
            ArgumentNullException.ThrowIfNull(configPath);

            if (!File.Exists(backupPath))
            {
                throw new FileNotFoundException($"备份文件不存在：{backupPath}", backupPath);
            }

            lock (_lock)
            {
                // 如果目标配置文件存在，先创建当前状态的备份
                if (File.Exists(configPath))
                {
                    var preRestoreBackupDir = GetBackupDirectory(configPath);
                    if (!Directory.Exists(preRestoreBackupDir))
                    {
                        Directory.CreateDirectory(preRestoreBackupDir);
                    }

                    var preRestoreBackup = Path.Combine(
                        preRestoreBackupDir,
                        $"{Path.GetFileNameWithoutExtension(configPath)}_pre_restore_{DateTime.Now:BackupTimestampFormat}{BackupExtension}");

                    File.Copy(configPath, preRestoreBackup);
                }

                var configDir = Path.GetDirectoryName(configPath);
                if (!string.IsNullOrEmpty(configDir) && !Directory.Exists(configDir))
                {
                    Directory.CreateDirectory(configDir);
                }

                File.Copy(backupPath, configPath, overwrite: true);

                var now = DateTime.Now;
                BackupRestored?.Invoke(this, new BackupRestoredEventArgs(backupPath, configPath, now));
            }
        }

        /// <summary>
        /// 获取指定配置文件的所有可用备份列表，按创建时间降序排列
        /// </summary>
        /// <param name="configPath">配置文件路径</param>
        /// <returns>备份信息列表，最新的排在前面</returns>
        /// <exception cref="ArgumentNullException">configPath 为 null</exception>
        public IReadOnlyList<BackupInfo> GetBackups(string configPath)
        {
            ArgumentNullException.ThrowIfNull(configPath);

            var backupDir = GetBackupDirectory(configPath);
            if (!Directory.Exists(backupDir))
            {
                return [];
            }

            var configFileName = Path.GetFileNameWithoutExtension(configPath);
            var searchPattern = $"{configFileName}_*{BackupExtension}";

            lock (_lock)
            {
                var backupFiles = Directory.GetFiles(backupDir, searchPattern);
                var backups = new List<BackupInfo>();

                foreach (var file in backupFiles)
                {
                    var fileInfo = new FileInfo(file);
                    // 从文件名中提取时间戳
                    var timestamp = ExtractTimestampFromBackupName(Path.GetFileName(file));
                    backups.Add(new BackupInfo(file, timestamp ?? fileInfo.CreationTime, fileInfo.Length));
                }

                // 按创建时间降序排列
                backups.Sort((a, b) => b.CreatedAt.CompareTo(a.CreatedAt));
                return backups;
            }
        }

        /// <summary>
        /// 启用自动定期备份
        /// </summary>
        /// <param name="configPath">需要自动备份的配置文件路径</param>
        /// <param name="interval">备份间隔</param>
        /// <exception cref="ArgumentNullException">configPath 为 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">interval 小于或等于零</exception>
        public void AutoBackup(string configPath, TimeSpan interval)
        {
            ArgumentNullException.ThrowIfNull(configPath);

            if (interval <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(interval), "备份间隔必须大于零");
            }

            StopAutoBackup();

            _autoBackupConfigPath = configPath;
            _autoBackupTimer = new Timer(OnAutoBackupTick, null, interval, interval);
        }

        /// <summary>
        /// 停止自动备份
        /// </summary>
        public void StopAutoBackup()
        {
            lock (_lock)
            {
                if (_autoBackupTimer is not null)
                {
                    _autoBackupTimer.Dispose();
                    _autoBackupTimer = null;
                }
                _autoBackupConfigPath = null;
            }
        }

        /// <summary>
        /// 清理旧备份，保留最近指定数量的备份
        /// </summary>
        /// <param name="configPath">配置文件路径</param>
        /// <param name="maxCount">最大保留备份数量</param>
        /// <returns>被删除的备份文件路径列表</returns>
        /// <exception cref="ArgumentNullException">configPath 为 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">maxCount 小于 1</exception>
        public IReadOnlyList<string> CleanupOldBackups(string configPath, int maxCount)
        {
            ArgumentNullException.ThrowIfNull(configPath);

            if (maxCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCount), "最大保留数量必须大于 0");
            }

            var backups = GetBackups(configPath);
            if (backups.Count <= maxCount)
            {
                return [];
            }

            var deleted = new List<string>();
            lock (_lock)
            {
                // backups 已按时间降序排列，跳过前 maxCount 个，删除其余
                for (var i = maxCount; i < backups.Count; i++)
                {
                    try
                    {
                        File.Delete(backups[i].FilePath);
                        deleted.Add(backups[i].FilePath);
                    }
                    catch (IOException)
                    {
                        // 忽略无法删除的文件，继续处理其余
                    }
                }
            }

            return deleted;
        }

        /// <summary>
        /// 获取备份目录路径，位于配置文件同级目录下的 Backups 子目录
        /// </summary>
        /// <param name="configPath">配置文件路径</param>
        /// <returns>备份目录路径</returns>
        private static string GetBackupDirectory(string configPath)
        {
            var configDir = Path.GetDirectoryName(configPath);
            if (string.IsNullOrEmpty(configDir))
            {
                configDir = Directory.GetCurrentDirectory();
            }

            var configFileName = Path.GetFileNameWithoutExtension(configPath);
            return Path.Combine(configDir, "Backups", configFileName);
        }

        /// <summary>
        /// 从备份文件名中提取时间戳
        /// </summary>
        /// <param name="backupFileName">备份文件名</param>
        /// <returns>解析成功返回时间戳；否则返回 null</returns>
        private static DateTime? ExtractTimestampFromBackupName(string backupFileName)
        {
            // 格式：{configName}_{yyyyMMdd_HHmmss}.bak 或 {configName}_{yyyyMMdd_HHmmss}_{counter}.bak
            var withoutExt = Path.GetFileNameWithoutExtension(backupFileName);
            var firstUnderscore = withoutExt.IndexOf('_');
            if (firstUnderscore < 0 || firstUnderscore + 1 >= withoutExt.Length)
            {
                return null;
            }

            var afterFirstUnderscore = withoutExt[(firstUnderscore + 1)..];

            // 尝试提取时间戳部分（可能在第二个下划线之前）
            var secondUnderscore = afterFirstUnderscore.IndexOf('_');
            string timestampPart;
            if (secondUnderscore > 0)
            {
                // 检查第二个下划线后是否为计数器（纯数字）
                var afterSecondUnderscore = afterFirstUnderscore[(secondUnderscore + 1)..];
                if (int.TryParse(afterSecondUnderscore, out _))
                {
                    timestampPart = afterFirstUnderscore[..secondUnderscore];
                }
                else
                {
                    timestampPart = afterFirstUnderscore;
                }
            }
            else
            {
                timestampPart = afterFirstUnderscore;
            }

            if (DateTime.TryParseExact(timestampPart, BackupTimestampFormat, null, System.Globalization.DateTimeStyles.None, out var timestamp))
            {
                return timestamp;
            }

            return null;
        }

        /// <summary>
        /// 自动备份定时器回调
        /// </summary>
        private void OnAutoBackupTick(object? state)
        {
            var configPath = _autoBackupConfigPath;
            if (configPath is null)
            {
                return;
            }

            try
            {
                if (File.Exists(configPath))
                {
                    CreateBackup(configPath);
                }
            }
            catch
            {
                // 自动备份失败时静默处理，避免定时器异常影响主流程
            }
        }

        /// <summary>
        /// 释放资源，停止自动备份
        /// </summary>
        public void Dispose()
        {
            StopAutoBackup();
            GC.SuppressFinalize(this);
        }
    }

}
