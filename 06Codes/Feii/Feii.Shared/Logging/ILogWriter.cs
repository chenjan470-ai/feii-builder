namespace Feii.Shared.Logging
{

    /// <summary>
    /// 日志写入器接口，负责将日志内容输出到具体目标
    /// </summary>
    public interface ILogWriter : IDisposable
    {
        /// <summary>
        /// 写入器名称
        /// </summary>
        string Name { get; }

        /// <summary>
        /// 最低日志级别，低于此级别的日志将被忽略
        /// </summary>
        LogLevel MinimumLevel { get; set; }

        /// <summary>
        /// 写入一条日志
        /// </summary>
        void Write(LogLevel level, string message, Exception? exception = null);

        /// <summary>
        /// 刷新缓冲区
        /// </summary>
        void Flush();
    }

}
