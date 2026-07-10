namespace Feii.Shared.Platforms
{
    /// <summary>
    /// 文件系统存储提供者接口，参考 Avalonia IStorageProvider 设计
    /// 提供文件打开/保存对话框、文件夹选择、书签等能力
    /// 使用能力探测模式：先检查 CanOpen/CanSave/CanPickFolder 再调用
    /// </summary>
    public interface IStorageProvider : IAsyncDisposable
    {
        /// <summary>是否支持打开文件对话框</summary>
        bool CanOpen { get; }

        /// <summary>是否支持保存文件对话框</summary>
        bool CanSave { get; }

        /// <summary>是否支持文件夹选择对话框</summary>
        bool CanPickFolder { get; }

        /// <summary>
        /// 打开文件选择对话框
        /// </summary>
        /// <param name="title">对话框标题</param>
        /// <param name="allowMultiple">是否允许多选</param>
        /// <param name="fileTypes">文件类型过滤器</param>
        /// <returns>选中的文件列表</returns>
        Task<IReadOnlyList<IStorageFile>> OpenFilePickerAsync(
            string title,
            bool allowMultiple = false,
            IReadOnlyList<FileTypeFilter>? fileTypes = null);

        /// <summary>
        /// 打开保存文件对话框
        /// </summary>
        /// <param name="title">对话框标题</param>
        /// <param name="defaultFileName">默认文件名</param>
        /// <param name="fileTypes">文件类型过滤器</param>
        /// <returns>选中的保存路径，用户取消时返回 null</returns>
        Task<IStorageFile?> SaveFilePickerAsync(
            string title,
            string? defaultFileName = null,
            IReadOnlyList<FileTypeFilter>? fileTypes = null);

        /// <summary>
        /// 打开文件夹选择对话框
        /// </summary>
        /// <param name="title">对话框标题</param>
        /// <returns>选中的文件夹，用户取消时返回 null</returns>
        Task<IStorageFolder?> OpenFolderPickerAsync(string title);

        /// <summary>
        /// 通过路径获取文件对象
        /// </summary>
        /// <param name="path">文件路径</param>
        /// <returns>文件对象，路径无效时返回 null</returns>
        Task<IStorageFile?> TryGetFileFromPathAsync(string path);

        /// <summary>
        /// 通过路径获取文件夹对象
        /// </summary>
        /// <param name="path">文件夹路径</param>
        /// <returns>文件夹对象，路径无效时返回 null</returns>
        Task<IStorageFolder?> TryGetFolderFromPathAsync(string path);

        /// <summary>
        /// 获取系统已知目录（如桌面、文档等）
        /// </summary>
        /// <param name="folder">已知目录类型</param>
        /// <returns>文件夹对象，不支持时返回 null</returns>
        Task<IStorageFolder?> TryGetWellKnownFolderAsync(WellKnownFolder folder);
    }

    /// <summary>
    /// 存储项基接口，表示文件或文件夹
    /// </summary>
    public interface IStorageItem
    {
        /// <summary>路径（URI 形式，兼容不同平台）</summary>
        Uri Path { get; }

        /// <summary>名称（含扩展名）</summary>
        string Name { get; }

        /// <summary>是否存在</summary>
        bool Exists { get; }

        /// <summary>获取属性（创建时间、修改时间、大小等）</summary>
        Task<IStorageItemProperties?> GetPropertiesAsync();
    }

    /// <summary>
    /// 文件接口
    /// </summary>
    public interface IStorageFile : IStorageItem
    {
        /// <summary>
        /// 打开文件读取流
        /// </summary>
        Task<Stream> OpenReadAsync();

        /// <summary>
        /// 打开文件写入流
        /// </summary>
        Task<Stream> OpenWriteAsync();

        /// <summary>
        /// 获取文件内容的 MIME 类型
        /// </summary>
        string? ContentType { get; }
    }

    /// <summary>
    /// 文件夹接口
    /// </summary>
    public interface IStorageFolder : IStorageItem
    {
        /// <summary>
        /// 获取文件夹内的条目
        /// </summary>
        Task<IReadOnlyList<IStorageItem>> GetItemsAsync();
    }

    /// <summary>
    /// 存储项属性
    /// </summary>
    public interface IStorageItemProperties
    {
        /// <summary>创建时间（UTC）</summary>
        DateTimeOffset? DateCreated { get; }

        /// <summary>修改时间（UTC）</summary>
        DateTimeOffset? DateModified { get; }

        /// <summary>文件大小（字节）</summary>
        long? Size { get; }
    }

    /// <summary>
    /// 文件类型过滤器
    /// </summary>
    public sealed class FileTypeFilter
    {
        /// <summary>类型显示名称（如 "图像文件"）</summary>
        public string Name { get; }

        /// <summary>文件扩展名列表（如 [".png", ".jpg", ".bmp"]）</summary>
        public IReadOnlyList<string> Extensions { get; }

        /// <summary>MIME 类型列表（可选，用于平台兼容）</summary>
        public IReadOnlyList<string>? MimeTypes { get; }

        public FileTypeFilter(string name, IReadOnlyList<string> extensions, IReadOnlyList<string>? mimeTypes = null)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(extensions);

            Name = name;
            Extensions = extensions;
            MimeTypes = mimeTypes;
        }
    }

    /// <summary>
    /// 系统已知目录枚举
    /// </summary>
    public enum WellKnownFolder
    {
        /// <summary>桌面</summary>
        Desktop,
        /// <summary>文档</summary>
        Documents,
        /// <summary>下载</summary>
        Downloads,
        /// <summary>图片</summary>
        Pictures,
        /// <summary>音乐</summary>
        Music,
        /// <summary>视频</summary>
        Videos,
        /// <summary>应用本地数据</summary>
        AppLocalData,
        /// <summary>应用漫游数据</summary>
        AppRoamingData
    }
}
