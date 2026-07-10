using System.Globalization;
using System.Text;

namespace Feii.Shared.Logging
{

    /// <summary>
    /// 调试文档日志记录器，将日志格式化为Markdown写入指定文件。
    /// 仅在DEBUG编译条件下启用，用于自动将调试控制台信息更新到文档。
    /// 
    /// ★ [2026-07-06新增] 5000行硬上限：超过5000行后停止所有日志输出，防止日志爆炸
    /// </summary>
    public sealed class DebugDocLogger : ILogger, IDisposable
    {
        private readonly string _filePath;
        private readonly LogLevel _minimumLevel;
        private readonly object _lock = new();
        private StreamWriter? _writer;
        private readonly StringBuilder _buffer = new();
        private readonly Timer _flushTimer;
        private bool _disposed;
        private int _lineCount;

        /// <summary>★ [2026-07-06新增] 全局总行数计数器（不受缓冲区刷新影响）</summary>
        private int _totalLineCount;

        /// <summary>★ [2026-07-06新增] 日志输出硬上限（5000行）</summary>
        private const int MaxLineLimit = 5000;

        /// <summary>
        /// 初始化调试文档日志记录器
        /// </summary>
        /// <param name="filePath">目标Markdown文件路径</param>
        /// <param name="minimumLevel">最低日志级别，默认Info</param>
        /// <param name="flushIntervalMs">缓冲区刷新间隔（毫秒），默认5000</param>
        public DebugDocLogger(string filePath, LogLevel minimumLevel = LogLevel.Info, int flushIntervalMs = 5000)
        {
            _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
            _minimumLevel = minimumLevel;

            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            // 初始化Timer，确保Dispose时不会出现NullReferenceException
            _flushTimer = new Timer(_ => FlushBuffer(), null, flushIntervalMs, flushIntervalMs);

            try
            {
                // 使用FileShare.ReadWrite允许多进程同时访问文件，避免文件锁定导致程序启动失败
                var fileStream = new FileStream(_filePath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
                _writer = new StreamWriter(fileStream, Encoding.UTF8) { AutoFlush = false };

                // 每次启动清空旧内容，写入会话头
                _writer.WriteLine($"# 调试日志");
                _writer.WriteLine();
                _writer.WriteLine($"**会话开始**：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                _writer.WriteLine();
                _writer.WriteLine("---");
                _writer.WriteLine();
                _writer.Flush();
                _lineCount = 0;
            }
            catch (IOException)
            {
                // 文件被独占锁定时，尝试创建备用日志文件（带进程ID和时间戳）
                try
                {
                    var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
                    var processId = Environment.ProcessId;
                    var backupPath = Path.Combine(
                        dir ?? "",
                        $"02调试日志_{timestamp}_PID{processId}.md");

                    var backupStream = new FileStream(backupPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
                    _writer = new StreamWriter(backupStream, Encoding.UTF8) { AutoFlush = false };
                    _filePath = backupPath; // 更新文件路径为备用路径

                    _writer.WriteLine($"# 调试日志（备用日志）");
                    _writer.WriteLine();
                    _writer.WriteLine($"**主日志文件被锁定，使用备用文件**");
                    _writer.WriteLine($"**会话开始**：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    _writer.WriteLine();
                    _writer.WriteLine("---");
                    _writer.WriteLine();
                    _writer.Flush();
                    _lineCount = 0;
                }
                catch
                {
                    // 连备用文件也无法创建时，完全禁用文件写入
                    _writer = null;
                }
            }
        }

        /// <summary>
        /// 记录指定级别的日志
        /// </summary>
        public void Log(LogLevel level, string message, Exception? exception = null)
        {
            if (_disposed) return;
            
            // ★ [2026-07-06新增] 5000行硬上限检查
            // 超过5000行后停止所有日志输出（包括Info/Warn/Error），防止日志爆炸
            if (_totalLineCount >= MaxLineLimit)
            {
                return;
            }

            if (level < _minimumLevel)
            {
                return;
            }

            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
            var levelStr = level switch
            {
                LogLevel.Trace => "TRACE",
                LogLevel.Debug => "DEBUG",
                LogLevel.Info => "INFO",
                LogLevel.Warn => "WARN",
                LogLevel.Error => "ERROR",
                LogLevel.Fatal => "FATAL",
                _ => level.ToString().ToUpperInvariant()
            };

            lock (_lock)
            {
                // ★ [2026-07-06新增] 再次检查硬上限（线程安全）
                if (_totalLineCount >= MaxLineLimit)
                {
                    // 输出最终标记并停止
                    if (_totalLineCount == MaxLineLimit)
                    {
                        _buffer.AppendLine($"[{timestamp}] [WARN] ★ 日志已达5000行上限，后续日志已停止输出");
                        _totalLineCount++;
                        FlushBufferCore();
                    }
                    return;
                }

                _buffer.AppendLine($"[{timestamp}] [{levelStr}] {message}");
                if (exception is not null)
                    _buffer.AppendLine($"  异常: {exception}");

                _totalLineCount++;
                _lineCount++;

                // 缓冲区超过100行时立即刷新
                if (_lineCount >= 100)
                    FlushBufferCore();
            }
        }

        public void LogTrace(string message) => Log(LogLevel.Trace, message);
        public void LogDebug(string message) => Log(LogLevel.Debug, message);
        public void LogInfo(string message) => Log(LogLevel.Info, message);
        public void LogWarn(string message) => Log(LogLevel.Warn, message);
        public void LogError(string message, Exception? exception = null) => Log(LogLevel.Error, message, exception);
        public void LogFatal(string message, Exception? exception = null) => Log(LogLevel.Fatal, message, exception);

        /// <summary>
        /// 手动刷新缓冲区到文件
        /// </summary>
        public void Flush()
        {
            lock (_lock)
            {
                FlushBufferCore();
            }
        }

        /// <summary>
        /// 写入会话结束标记并释放资源
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _flushTimer.Dispose();

            lock (_lock)
            {
                FlushBufferCore();

                if (_writer is not null)
                {
                    _writer.WriteLine();
                    _writer.WriteLine("---");
                    _writer.WriteLine();
                    _writer.WriteLine($"**会话结束**：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    _writer.Flush();
                    _writer.Dispose();
                    _writer = null;
                }
            }
        }

        private void FlushBuffer()
        {
            lock (_lock)
            {
                FlushBufferCore();
            }
        }

        private void FlushBufferCore()
        {
            if (_writer is null || _buffer.Length == 0) return;

            _writer.Write(_buffer.ToString());
            _writer.Flush();
            _buffer.Clear();
            _lineCount = 0;
        }
    }
}
