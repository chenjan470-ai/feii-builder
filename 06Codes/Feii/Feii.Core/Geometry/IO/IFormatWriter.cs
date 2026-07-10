using System.Collections.Generic;
using System.IO;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.IO
{
    /// <summary>
    /// 格式写入接口
    /// 对标架构文档4.7节几何IO规范
    /// </summary>
    public interface IFormatWriter
    {
        /// <summary>格式扩展名（含点号，如 ".stl"）</summary>
        string FormatExtension { get; }

        /// <summary>格式描述</summary>
        string FormatDescription { get; }

        /// <summary>
        /// 将单个几何对象写入文件
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <param name="geometry">几何对象</param>
        /// <returns>写入结果</returns>
        VoidResult Write(string filePath, GeometryBase geometry);

        /// <summary>
        /// 将多个几何对象写入文件
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <param name="geometries">几何对象集合</param>
        /// <returns>写入结果</returns>
        VoidResult Write(string filePath, IEnumerable<GeometryBase> geometries);

        /// <summary>
        /// 将单个几何对象写入流
        /// </summary>
        /// <param name="stream">数据流</param>
        /// <param name="geometry">几何对象</param>
        /// <returns>写入结果</returns>
        VoidResult Write(Stream stream, GeometryBase geometry);
    }
}
