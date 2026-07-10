using System.IO;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.IO
{
    /// <summary>
    /// 格式读取接口
    /// 对标架构文档4.7节几何IO规范
    /// 
    /// 【职责边界说明】
    /// - Core.IO 仅负责轻量级几何格式的读写（STL/OBJ/DXF/3DM）
    /// - 复杂工业格式（STEP/IGES/IFC/FBX/glTF）由 Feii.Exchange 模块处理
    /// - Exchange 通过 ExchangeBridge 适配器将 IFormatConverter 适配为本接口
    /// - 使用者通过 FormatRegistry 统一访问所有格式，无需关心具体实现位置
    /// 
    /// 【分层依赖】
    /// - Exchange 依赖 Core（可调用 Core.Geometry 类型）
    /// - Core 不依赖 Exchange（保持独立，避免循环依赖）
    /// </summary>
    public interface IFormatReader
    {
        /// <summary>格式扩展名（含点号，如 ".stl"）</summary>
        string FormatExtension { get; }

        /// <summary>格式描述</summary>
        string FormatDescription { get; }

        /// <summary>
        /// 从文件路径读取几何对象
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <returns>读取结果</returns>
        Result<GeometryBase[]> Read(string filePath);

        /// <summary>
        /// 从流读取几何对象
        /// </summary>
        /// <param name="stream">数据流</param>
        /// <returns>读取结果</returns>
        Result<GeometryBase[]> Read(Stream stream);
    }
}
