using System.Collections.Generic;
using System.IO;
using System.Text;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.IO
{
    /// <summary>
    /// 3DM格式写入器（Rhino3dm原生格式）
    /// 基于OpenNURBS 3DM文件格式规范实现基本写入
    /// </summary>
    public class ThreeDmWriter : IFormatWriter
    {
        private const int Version = 7;

        /// <summary>格式扩展名</summary>
        public string FormatExtension => ".3dm";

        /// <summary>格式描述</summary>
        public string FormatDescription => "Rhino 3DM";

        /// <summary>
        /// 将单个几何对象写入文件
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <param name="geometry">几何对象</param>
        /// <returns>写入结果</returns>
        public VoidResult Write(string filePath, GeometryBase geometry)
        {
            ArgumentNullException.ThrowIfNull(geometry);
            return Write(filePath, new[] { geometry });
        }

        /// <summary>
        /// 将多个几何对象写入文件
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <param name="geometries">几何对象集合</param>
        /// <returns>写入结果</returns>
        public VoidResult Write(string filePath, IEnumerable<GeometryBase> geometries)
        {
            ArgumentNullException.ThrowIfNull(geometries);

            try
            {
                using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
                return WriteToStream(stream, geometries);
            }
            catch (Exception ex)
            {
                return VoidResult.Failure(ErrorCodes.Geom.IOWriteFailed, $"3DM写入错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 将单个几何对象写入流
        /// </summary>
        /// <param name="stream">数据流</param>
        /// <param name="geometry">几何对象</param>
        /// <returns>写入结果</returns>
        public VoidResult Write(Stream stream, GeometryBase geometry)
        {
            ArgumentNullException.ThrowIfNull(geometry);

            try
            {
                return WriteToStream(stream, new[] { geometry });
            }
            catch (Exception ex)
            {
                return VoidResult.Failure(ErrorCodes.Geom.IOWriteFailed, $"3DM流写入错误: {ex.Message}");
            }
        }

        private static VoidResult WriteToStream(Stream stream, IEnumerable<GeometryBase> geometries)
        {
            using var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true);

            WriteFileHeader(writer);

            // 写入对象表块
            var geoList = new List<GeometryBase>(geometries);
            WriteObjectTableBlock(writer, geoList);

            // 写入文件结束块
            WriteEndOfFileBlock(writer);

            return VoidResult.Success();
        }

        private static void WriteFileHeader(BinaryWriter writer)
        {
            // 魔数 "3DMO"
            writer.Write(Encoding.ASCII.GetBytes("3DMO"));

            // 版本号（大端序）
            WriteBigEndianInt32(writer, Version);

            // 限定符
            WriteBigEndianInt32(writer, 0);

            // 块头剩余填充（24字节）
            writer.Write(new byte[24]);
        }

        private static void WriteObjectTableBlock(BinaryWriter writer, List<GeometryBase> geometries)
        {
            // 先计算块大小
            using var dataStream = new MemoryStream();
            using var dataWriter = new BinaryWriter(dataStream, Encoding.ASCII);

            foreach (var geo in geometries)
            {
                if (geo is LineCurve lineCurve)
                    WriteLineObject(dataWriter, lineCurve);
                else if (geo is Mesh mesh)
                    WriteMeshObject(dataWriter, mesh);
                else if (geo is NurbsCurve nurbsCurve)
                    WriteNurbsCurveObject(dataWriter, nurbsCurve);
            }

            byte[] data = dataStream.ToArray();

            // 写入对象表块头
            WriteBigEndianInt32(writer, 10000); // TCODE_OBJECT_TABLE
            int blockSize = 32 + data.Length;
            WriteBigEndianInt32(writer, blockSize);
            writer.Write(new byte[24]); // 块头填充

            // 写入对象表数据
            writer.Write(data);
        }

        private static void WriteLineObject(BinaryWriter writer, LineCurve lineCurve)
        {
            var line = lineCurve.Line;

            // 计算线段对象数据大小
            int dataSize = 8 + 6 * sizeof(double);

            // 写入几何对象头
            WriteBigEndianInt32(writer, 20000); // 几何对象
            WriteBigEndianInt32(writer, 8 + 8 + dataSize); // 对象块大小

            // 写入线段子类型
            WriteBigEndianInt32(writer, 30000); // 线段类型码
            WriteBigEndianInt32(writer, 8 + dataSize); // 子块大小

            // 写入线段端点
            writer.Write(line.From.X);
            writer.Write(line.From.Y);
            writer.Write(line.From.Z);
            writer.Write(line.To.X);
            writer.Write(line.To.Y);
            writer.Write(line.To.Z);
        }

        private static void WriteMeshObject(BinaryWriter writer, Mesh mesh)
        {
            int vertexCount = mesh.VertexCount;
            int faceCount = mesh.Faces.Count;

            // 计算面数据大小
            int faceDataSize = 0;
            for (int i = 0; i < faceCount; i++)
            {
                var face = mesh.Faces[i];
                faceDataSize += 4 + face.VertexCount * 4;
            }

            int dataSize = 8 + vertexCount * 3 * sizeof(double) + faceDataSize;

            // 写入几何对象头
            WriteBigEndianInt32(writer, 20000);
            WriteBigEndianInt32(writer, 8 + 8 + dataSize);

            // 写入网格子类型
            WriteBigEndianInt32(writer, 30001); // 网格类型码
            WriteBigEndianInt32(writer, 8 + dataSize);

            // 写入顶点和面数量
            writer.Write(vertexCount);
            writer.Write(faceCount);

            // 写入顶点
            for (int i = 0; i < vertexCount; i++)
            {
                var v = mesh.Vertices[i];
                writer.Write(v.X);
                writer.Write(v.Y);
                writer.Write(v.Z);
            }

            // 写入面
            for (int i = 0; i < faceCount; i++)
            {
                var face = mesh.Faces[i];
                var indices = face.VertexIndices;
                writer.Write(indices.Count);
                for (int j = 0; j < indices.Count; j++)
                    writer.Write(indices[j]);
            }
        }

        private static void WriteNurbsCurveObject(BinaryWriter writer, NurbsCurve nurbsCurve)
        {
            int degree = nurbsCurve.Degree;
            var controlPoints = nurbsCurve.ControlPoints;
            var knots = nurbsCurve.Knots;
            bool isRational = nurbsCurve.IsRational;

            int cpCount = controlPoints.Count;
            int knotCount = knots.Count;
            int cpDataSize = isRational ? cpCount * 4 * sizeof(double) : cpCount * 3 * sizeof(double);
            int dataSize = 4 + 4 + 4 + 1 + cpDataSize + knotCount * sizeof(double);

            // 写入几何对象头
            WriteBigEndianInt32(writer, 20000);
            WriteBigEndianInt32(writer, 8 + 8 + dataSize);

            // 写入NURBS曲线子类型
            WriteBigEndianInt32(writer, 30002);
            WriteBigEndianInt32(writer, 8 + dataSize);

            writer.Write(degree);
            writer.Write(cpCount);
            writer.Write(knotCount);
            writer.Write(isRational);

            for (int i = 0; i < cpCount; i++)
            {
                var cp = controlPoints[i];
                writer.Write(cp.Location.X);
                writer.Write(cp.Location.Y);
                writer.Write(cp.Location.Z);
                if (isRational)
                    writer.Write(cp.Weight);
            }

            for (int i = 0; i < knotCount; i++)
                writer.Write(knots[i]);
        }

        private static void WriteEndOfFileBlock(BinaryWriter writer)
        {
            WriteBigEndianInt32(writer, 0); // 结束标记
            WriteBigEndianInt32(writer, 32); // 最小块大小
            writer.Write(new byte[24]); // 填充
        }

        private static void WriteBigEndianInt32(BinaryWriter writer, int value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(bytes);
            writer.Write(bytes);
        }
    }
}
