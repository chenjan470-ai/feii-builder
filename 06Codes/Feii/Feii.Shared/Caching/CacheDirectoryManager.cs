namespace Feii.Shared.Caching
{

    /// <summary>
    /// 缓存目录管理器，管理缓存文件的目录结构
    /// </summary>
    public sealed class CacheDirectoryManager
    {
        private readonly string _baseDirectory;
        private readonly object _lock = new();

        private static readonly string[] SubDirectories = ["Part", "Geometry", "Render", "Thumbnail"];

        public CacheDirectoryManager(string? baseDirectory = null)
        {
            _baseDirectory = baseDirectory
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Feii", "Cache");
        }

        /// <summary>基础缓存目录</summary>
        public string BaseDirectory => _baseDirectory;

        /// <summary>
        /// 获取指定子目录的完整路径
        /// </summary>
        /// <param name="subDirectory">子目录名称（如 Part, Geometry, Render, Thumbnail）</param>
        public string GetCacheDirectory(string subDirectory)
        {
            return Path.Combine(_baseDirectory, subDirectory);
        }

        /// <summary>
        /// 确保缓存目录及所有子目录存在
        /// </summary>
        public void EnsureDirectoryExists()
        {
            lock (_lock)
            {
                if (!Directory.Exists(_baseDirectory))
                {
                    Directory.CreateDirectory(_baseDirectory);
                }

                foreach (var subDir in SubDirectories)
                {
                    var path = Path.Combine(_baseDirectory, subDir);
                    if (!Directory.Exists(path))
                    {
                        Directory.CreateDirectory(path);
                    }
                }
            }
        }

        /// <summary>
        /// 清理超过指定天数的过期缓存文件
        /// </summary>
        /// <param name="maxAgeDays">最大保留天数，默认 30 天</param>
        public void CleanupExpiredFiles(int maxAgeDays = 30)
        {
            if (!Directory.Exists(_baseDirectory))
                return;

            var cutoff = DateTime.Now.AddDays(-maxAgeDays);

            try
            {
                foreach (var file in Directory.GetFiles(_baseDirectory, "*.cache", SearchOption.AllDirectories))
                {
                    try
                    {
                        var info = new FileInfo(file);
                        if (info.LastWriteTime < cutoff)
                        {
                            File.Delete(file);
                        }
                    }
                    catch
                    {
                    }
                }

                foreach (var dir in Directory.GetDirectories(_baseDirectory))
                {
                    try
                    {
                        if (!Directory.EnumerateFileSystemEntries(dir).Any())
                        {
                            Directory.Delete(dir);
                        }
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// 获取缓存目录的总大小（字节）
        /// </summary>
        public long GetCacheSize()
        {
            if (!Directory.Exists(_baseDirectory))
                return 0;

            try
            {
                return Directory.GetFiles(_baseDirectory, "*.*", SearchOption.AllDirectories)
                    .Sum(f =>
                    {
                        try
                        {
                            return new FileInfo(f).Length;
                        }
                        catch
                        {
                            return 0L;
                        }
                    });
            }
            catch
            {
                return 0;
            }
        }
    }

}
