namespace Feii.Shared.Logging
{

    /// <summary>
    /// 文件日志写入器，支持按大小轮转和自动清理旧日志
    /// </summary>
    public sealed class FileLogWriter : ILogWriter
    {
        private readonly object _lock = new();
        private readonly List<ILogRotationPolicy> _rotationPolicies = [];
        private readonly int _maxFileCount;
        private StreamWriter? _writer;
        private string _filePath;
        private bool _disposed;
        private int _lineCount;

        public string Name => "File";
        public LogLevel MinimumLevel { get; set; } = LogLevel.Debug;

        public FileLogWriter(string filePath, int maxFileCount = 10, IEnumerable<ILogRotationPolicy>? rotationPolicies = null)
        {
            _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
            _maxFileCount = maxFileCount;
            if (rotationPolicies != null)
                _rotationPolicies.AddRange(rotationPolicies);

            EnsureDirectoryExists();
            OpenWriter();
        }

        public void Write(LogLevel level, string message, Exception? exception = null)
        {
            if (level < MinimumLevel) return;

            lock (_lock)
            {
                // ★ [2026-07-06修正] 单文件5000行硬上限（与DebugDocLogger一致），防止调试日志输出爆炸
                if (_lineCount >= 5000) return;

                CheckRotation();

                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
                var levelStr = level.ToString().ToUpperInvariant();
                _writer!.WriteLine($"[{timestamp}] [{levelStr}] {message}");
                _lineCount++;
                if (exception != null)
                {
                    _writer.WriteLine($"  异常: {exception}");
                    _lineCount++;
                }

                _writer.Flush();
            }
        }

        public void Flush()
        {
            lock (_lock)
            {
                _writer?.Flush();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            lock (_lock)
            {
                _writer?.Flush();
                _writer?.Dispose();
                _writer = null;
            }
        }

        private void EnsureDirectoryExists()
        {
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
        }

        private void OpenWriter()
        {
            _writer = new StreamWriter(_filePath, append: true, System.Text.Encoding.UTF8) { AutoFlush = false };
        }

        private void CheckRotation()
        {
            foreach (var policy in _rotationPolicies)
            {
                if (policy.ShouldRotate(_filePath))
                {
                    _writer?.Flush();
                    _writer?.Dispose();
                    policy.Rotate(_filePath);
                    CleanupOldFiles();
                    OpenWriter();
                    _lineCount = 0;  // ★ 轮转后重置行计数
                    return;
                }
            }
        }

        private void CleanupOldFiles()
        {
            if (_maxFileCount <= 0) return;

            var dir = Path.GetDirectoryName(_filePath);
            var baseName = Path.GetFileNameWithoutExtension(_filePath);
            var ext = Path.GetExtension(_filePath);

            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;

            var files = Directory.GetFiles(dir, $"{baseName}*{ext}")
                .OrderByDescending(f => f)
                .ToList();

            while (files.Count > _maxFileCount)
            {
                try
                {
                    File.Delete(files[^1]);
                    files.RemoveAt(files.Count - 1);
                }
                catch
                {
                    break;
                }
            }
        }
    }

}
