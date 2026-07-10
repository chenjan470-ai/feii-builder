namespace Feii.Shared.Logging
{

    /// <summary>
    /// 控制台日志写入器，根据日志级别着色输出
    /// </summary>
    public sealed class ConsoleLogWriter : ILogWriter
    {
        private readonly object _lock = new();
        private static readonly Dictionary<LogLevel, ConsoleColor> LevelColors = new()
        {
            { LogLevel.Trace, ConsoleColor.Gray },
            { LogLevel.Debug, ConsoleColor.Cyan },
            { LogLevel.Info, ConsoleColor.White },
            { LogLevel.Warn, ConsoleColor.Yellow },
            { LogLevel.Error, ConsoleColor.Red },
            { LogLevel.Fatal, ConsoleColor.DarkRed }
        };

        public string Name => "Console";
        public LogLevel MinimumLevel { get; set; } = LogLevel.Debug;

        public void Write(LogLevel level, string message, Exception? exception = null)
        {
            if (level < MinimumLevel) return;

            lock (_lock)
            {
                var originalColor = Console.ForegroundColor;
                try
                {
                    Console.ForegroundColor = LevelColors.GetValueOrDefault(level, ConsoleColor.White);
                    var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
                    var levelStr = level.ToString().ToUpperInvariant();
                    Console.WriteLine($"[{timestamp}] [{levelStr}] {message}");
                    if (exception != null)
                    {
                        Console.ForegroundColor = ConsoleColor.DarkRed;
                        Console.WriteLine($"  异常: {exception}");
                    }
                }
                finally
                {
                    Console.ForegroundColor = originalColor;
                }
            }
        }

        public void Flush()
        {
            Console.Out.Flush();
            Console.Error.Flush();
        }

        public void Dispose()
        {
            Flush();
        }
    }

}
