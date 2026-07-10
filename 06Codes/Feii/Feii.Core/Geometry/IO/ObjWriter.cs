using System;
using System.Collections.Generic;
using System.IO;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.IO
{
    /// <summary>
    /// OBJ格式写入器
    /// 实现 IFormatWriter 接口
    /// </summary>
    public class ObjWriter : IFormatWriter
    {
        /// <summary>格式扩展名</summary>
        public string FormatExtension => ".obj";

        /// <summary>格式描述</summary>
        public string FormatDescription => "Wavefront OBJ网格格式";

        /// <summary>
        /// 将单个几何对象写入文件
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <param name="geometry">几何对象</param>
        /// <returns>写入结果</returns>
        public VoidResult Write(string filePath, GeometryBase geometry)
        {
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
            try
            {
                using var writer = new StreamWriter(filePath);
                writer.WriteLine("# Feii OBJ Export");
                int vertexOffset = 0;

                foreach (var geo in geometries)
                {
                    if (geo is Mesh mesh)
                        WriteMeshObj(writer, mesh, ref vertexOffset);
                }

                return VoidResult.Success();
            }
            catch (Exception ex)
            {
                return VoidResult.Failure("GEOM_IO_WRITE_ERROR", ex.Message);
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
            try
            {
                using var writer = new StreamWriter(stream, leaveOpen: true);
                writer.WriteLine("# Feii OBJ Export");
                int vertexOffset = 0;

                if (geometry is Mesh mesh)
                    WriteMeshObj(writer, mesh, ref vertexOffset);

                return VoidResult.Success();
            }
            catch (Exception ex)
            {
                return VoidResult.Failure("GEOM_IO_WRITE_ERROR", ex.Message);
            }
        }

        private static void WriteMeshObj(StreamWriter writer, Mesh mesh, ref int vertexOffset)
        {
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var v = mesh.Vertices[i];
                writer.WriteLine($"v {v.X} {v.Y} {v.Z}");
            }

            for (int i = 0; i < mesh.NormalCount; i++)
            {
                var n = mesh.Normals[i];
                writer.WriteLine($"vn {n.X} {n.Y} {n.Z}");
            }

            for (int i = 0; i < mesh.TextureCoordinateCount; i++)
            {
                var tc = mesh.TextureCoordinates[i];
                writer.WriteLine($"vt {tc.X} {tc.Y}");
            }

            for (int i = 0; i < mesh.FaceCount; i++)
            {
                var face = mesh.Faces[i];
                var indices = face.VertexIndices;
                writer.Write("f");
                foreach (var idx in indices)
                    writer.Write($" {idx + vertexOffset + 1}");
                writer.WriteLine();
            }

            vertexOffset += mesh.VertexCount;
        }
    }
}
