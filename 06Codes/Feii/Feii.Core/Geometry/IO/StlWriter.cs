using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.IO
{
    /// <summary>
    /// STL格式写入器
    /// 实现 IFormatWriter 接口，支持ASCII和Binary STL格式
    /// </summary>
    public class StlWriter : IFormatWriter
    {
        /// <summary>格式扩展名</summary>
        public string FormatExtension => ".stl";

        /// <summary>格式描述</summary>
        public string FormatDescription => "STL网格格式（支持ASCII和Binary）";

        /// <summary>是否写入二进制格式（默认true）</summary>
        public bool WriteBinary { get; set; } = true;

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
                if (WriteBinary)
                    WriteBinaryStl(filePath, geometries);
                else
                    WriteAsciiStl(filePath, geometries);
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
                if (geometry is Mesh mesh)
                {
                    using var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true);
                    WriteMeshBinary(writer, mesh);
                }
                return VoidResult.Success();
            }
            catch (Exception ex)
            {
                return VoidResult.Failure("GEOM_IO_WRITE_ERROR", ex.Message);
            }
        }

        private static void WriteAsciiStl(string filePath, IEnumerable<GeometryBase> geometries)
        {
            using var writer = new StreamWriter(filePath);
            writer.WriteLine("solid FeiiExport");
            foreach (var geo in geometries)
            {
                if (geo is Mesh mesh)
                    WriteMeshAscii(writer, mesh);
            }
            writer.WriteLine("endsolid FeiiExport");
        }

        private static void WriteMeshAscii(StreamWriter writer, Mesh mesh)
        {
            for (int i = 0; i < mesh.FaceCount; i++)
            {
                var face = mesh.Faces[i];
                var indices = face.VertexIndices;
                if (indices.Count < 3) continue;

                var v0 = mesh.Vertices[indices[0]];
                var v1 = mesh.Vertices[indices[1]];
                var v2 = mesh.Vertices[indices[2]];
                var normal = Vector3d.CrossProduct(v1 - v0, v2 - v0);
                if (normal.Length > 1e-20) normal.Unitize();

                writer.WriteLine($"  facet normal {normal.X} {normal.Y} {normal.Z}");
                writer.WriteLine("    outer loop");
                writer.WriteLine($"      vertex {v0.X} {v0.Y} {v0.Z}");
                writer.WriteLine($"      vertex {v1.X} {v1.Y} {v1.Z}");
                writer.WriteLine($"      vertex {v2.X} {v2.Y} {v2.Z}");
                writer.WriteLine("    endloop");
                writer.WriteLine("  endfacet");

                if (indices.Count == 4)
                {
                    var v3 = mesh.Vertices[indices[3]];
                    var normal2 = Vector3d.CrossProduct(v2 - v0, v3 - v0);
                    if (normal2.Length > 1e-20) normal2.Unitize();
                    writer.WriteLine($"  facet normal {normal2.X} {normal2.Y} {normal2.Z}");
                    writer.WriteLine("    outer loop");
                    writer.WriteLine($"      vertex {v0.X} {v0.Y} {v0.Z}");
                    writer.WriteLine($"      vertex {v2.X} {v2.Y} {v2.Z}");
                    writer.WriteLine($"      vertex {v3.X} {v3.Y} {v3.Z}");
                    writer.WriteLine("    endloop");
                    writer.WriteLine("  endfacet");
                }
            }
        }

        private static void WriteBinaryStl(string filePath, IEnumerable<GeometryBase> geometries)
        {
            using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
            using var writer = new BinaryWriter(stream, Encoding.ASCII);
            byte[] header = new byte[80];
            writer.Write(header);

            int totalTriangles = 0;
            foreach (var geo in geometries)
            {
                if (geo is Mesh mesh)
                    for (int i = 0; i < mesh.FaceCount; i++)
                        totalTriangles += mesh.Faces[i].IsQuad ? 2 : 1;
            }
            writer.Write(totalTriangles);

            foreach (var geo in geometries)
            {
                if (geo is Mesh mesh)
                    WriteMeshBinary(writer, mesh);
            }
        }

        private static void WriteMeshBinary(BinaryWriter writer, Mesh mesh)
        {
            for (int i = 0; i < mesh.FaceCount; i++)
            {
                var face = mesh.Faces[i];
                var indices = face.VertexIndices;
                if (indices.Count < 3) continue;

                WriteTriangleBinary(writer, mesh, indices[0], indices[1], indices[2]);
                if (indices.Count == 4)
                    WriteTriangleBinary(writer, mesh, indices[0], indices[2], indices[3]);
            }
        }

        private static void WriteTriangleBinary(BinaryWriter writer, Mesh mesh, int i0, int i1, int i2)
        {
            var v0 = mesh.Vertices[i0];
            var v1 = mesh.Vertices[i1];
            var v2 = mesh.Vertices[i2];
            var normal = Vector3d.CrossProduct(v1 - v0, v2 - v0);
            if (normal.Length > 1e-20) normal.Unitize();

            writer.Write((float)normal.X);
            writer.Write((float)normal.Y);
            writer.Write((float)normal.Z);
            writer.Write((float)v0.X);
            writer.Write((float)v0.Y);
            writer.Write((float)v0.Z);
            writer.Write((float)v1.X);
            writer.Write((float)v1.Y);
            writer.Write((float)v1.Z);
            writer.Write((float)v2.X);
            writer.Write((float)v2.Y);
            writer.Write((float)v2.Z);
            writer.Write((short)0);
        }
    }
}
