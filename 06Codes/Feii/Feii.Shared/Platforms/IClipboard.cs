namespace Feii.Shared.Platforms
{
    /// <summary>
    /// 剪贴板抽象接口，参考 Avalonia IClipboard 设计
    /// 全异步设计：剪贴板是跨进程共享资源，必须异步访问
    /// 
    /// 资源所有权规则：
    /// - SetDataAsync 传入的数据调用者不可 Dispose（剪贴板拥有）
    /// - GetDataAsync 返回的数据调用者必须 Dispose
    /// </summary>
    public interface IClipboard : IAsyncDisposable
    {
        /// <summary>
        /// 清空剪贴板内容
        /// </summary>
        Task ClearAsync();

        /// <summary>
        /// 设置文本数据到剪贴板
        /// </summary>
        /// <param name="text">文本内容</param>
        Task SetTextAsync(string? text);

        /// <summary>
        /// 从剪贴板获取文本数据
        /// </summary>
        /// <returns>文本内容，剪贴板无文本时返回 null</returns>
        Task<string?> GetTextAsync();

        /// <summary>
        /// 设置二进制数据到剪贴板
        /// </summary>
        /// <param name="format">数据格式标识（如 "PNG", "PDF" 等）</param>
        /// <param name="data">二进制数据</param>
        Task SetDataAsync(string format, ReadOnlyMemory<byte> data);

        /// <summary>
        /// 从剪贴板获取二进制数据
        /// </summary>
        /// <param name="format">数据格式标识</param>
        /// <returns>二进制数据，格式不存在时返回 null</returns>
        Task<ReadOnlyMemory<byte>?> GetDataAsync(string format);

        /// <summary>
        /// 检查剪贴板是否包含指定格式的数据
        /// </summary>
        /// <param name="format">数据格式标识</param>
        Task<bool> ContainsFormatAsync(string format);

        /// <summary>
        /// 获取剪贴板中所有可用的数据格式
        /// </summary>
        Task<IReadOnlyList<string>> GetFormatsAsync();

        /// <summary>
        /// 刷新剪贴板，确保所有待写入数据已提交
        /// </summary>
        Task FlushAsync();
    }
}
