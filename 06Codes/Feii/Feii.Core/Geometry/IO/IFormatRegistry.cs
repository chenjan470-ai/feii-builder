using System.Collections.Generic;

namespace Feii.Core.Geometry.IO
{
    /// <summary>
    /// 格式注册表接口
    /// 对标架构文档4.7节几何IO规范
    /// 管理所有已注册的格式读取器和写入器
    /// </summary>
    public interface IFormatRegistry
    {
        /// <summary>
        /// 注册格式读取器
        /// </summary>
        /// <param name="reader">格式读取器</param>
        void RegisterReader(IFormatReader reader);

        /// <summary>
        /// 注册格式写入器
        /// </summary>
        /// <param name="writer">格式写入器</param>
        void RegisterWriter(IFormatWriter writer);

        /// <summary>
        /// 根据扩展名获取格式读取器
        /// </summary>
        /// <param name="extension">文件扩展名（含点号，如 ".stl"）</param>
        /// <returns>格式读取器，未找到返回null</returns>
        IFormatReader? GetReader(string extension);

        /// <summary>
        /// 根据扩展名获取格式写入器
        /// </summary>
        /// <param name="extension">文件扩展名（含点号，如 ".stl"）</param>
        /// <returns>格式写入器，未找到返回null</returns>
        IFormatWriter? GetWriter(string extension);

        /// <summary>
        /// 获取所有支持的格式扩展名列表
        /// </summary>
        /// <returns>格式扩展名列表</returns>
        IReadOnlyList<string> GetSupportedFormats();
    }
}
