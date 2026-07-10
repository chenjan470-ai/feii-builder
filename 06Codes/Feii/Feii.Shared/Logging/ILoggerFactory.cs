namespace Feii.Shared.Logging
{

    /// <summary>
    /// 日志记录器工厂接口，用于创建分类日志记录器
    /// </summary>
    public interface ILoggerFactory
    {
        /// <summary>
        /// 创建指定分类名称的日志记录器
        /// </summary>
        ILogger CreateLogger(string categoryName);
    }

}
