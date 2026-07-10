using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.IO
{
    /// <summary>
    /// STL格式读取器
    /// 实现 IFormatReader 接口，支持ASCII和Binary STL格式
    /// </summary>
    public class StlReader : IFormatReader
    {
        private double _tolerance = 0.001;

        /// <summary>格式扩展名</summary>
        public string FormatExtension => ".stl";

        /// <summary>格式描述</summary>
        public string FormatDescription => "STL网格格式（支持ASCII和Binary）";

        /// <summary>合并容差</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = Math.Max(0, value); }

        /// <summary>
        /// 从文件路径读取STL
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <returns>读取结果</returns>
        public Result<GeometryBase[]> Read(string filePath)
        {
            if (!File.Exists(filePath))
                return Result<GeometryBase[]>.Failure("GEOM_IO_FILE_NOT_FOUND", $"文件不存在: {filePath}");

            try
            {
                if (IsAsciiStl(filePath))
                {
                    var mesh = ReadAsciiStlMesh(filePath);
                    return mesh != null
                        ? Result<GeometryBase[]>.Success(new GeometryBase[] { mesh })
                        : Result<GeometryBase[]>.Failure("GEOM_IO_READ_FAILED", "STL读取失败：未读取到有效数据");
                }
                else
                {
                    using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                    using var reader = new BinaryReader(stream);
                    var mesh = ReadBinaryStlMesh(reader);
                    return mesh != null
                        ? Result<GeometryBase[]>.Success(new GeometryBase[] { mesh })
                        : Result<GeometryBase[]>.Failure("GEOM_IO_READ_FAILED", "STL读取失败：未读取到有效数据");
                }
            }
            catch (Exception ex)
            {
                return Result<GeometryBase[]>.Failure("GEOM_IO_READ_ERROR", ex.Message);
            }
        }

        /// <summary>
        /// 从流读取STL
        /// </summary>
        /// <param name="stream">数据流</param>
        /// <returns>读取结果</returns>
        public Result<GeometryBase[]> Read(Stream stream)
        {
            try
            {
                using var reader = new BinaryReader(stream);
                var mesh = ReadBinaryStlMesh(reader);
                return mesh != null
                    ? Result<GeometryBase[]>.Success(new GeometryBase[] { mesh })
                    : Result<GeometryBase[]>.Failure("GEOM_IO_READ_FAILED", "STL读取失败：未读取到有效数据");
            }
            catch (Exception ex)
            {
                return Result<GeometryBase[]>.Failure("GEOM_IO_READ_ERROR", ex.Message);
            }
        }

        private static bool IsAsciiStl(string filePath)
        {
            using var reader = new StreamReader(filePath);
            string? line = reader.ReadLine();
            return line != null && line.TrimStart().StartsWith("solid", StringComparison.OrdinalIgnoreCase);
        }

        private static readonly char[] s_splitChars = [' ', '\t'];

        private static Mesh? ReadAsciiStlMesh(string filePath)
        {
            var mesh = new Mesh();
            var lines = File.ReadAllLines(filePath);
            Point3d[] vertices = new Point3d[3];
            int vertexIndex = 0;

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("vertex", StringComparison.OrdinalIgnoreCase))
                {
                    string[] parts = line.Split(s_splitChars, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 4)
                    {
                        double x = double.Parse(parts[1], CultureInfo.InvariantCulture);
                        double y = double.Parse(parts[2], CultureInfo.InvariantCulture);
                        double z = double.Parse(parts[3], CultureInfo.InvariantCulture);
                        vertices[vertexIndex] = new Point3d(x, y, z);
                        vertexIndex++;
                        if (vertexIndex == 3)
                        {
                            int i0 = mesh.Vertices.AddVertex(vertices[0]);
                            int i1 = mesh.Vertices.AddVertex(vertices[1]);
                            int i2 = mesh.Vertices.AddVertex(vertices[2]);
                            mesh.Faces.AddFace(new TriFace(i0, i1, i2));
                            vertexIndex = 0;
                        }
                    }
                }
            }

            return mesh.VertexCount > 0 ? mesh : null;
        }

        private static Mesh? ReadBinaryStlMesh(BinaryReader reader)
        {
            var mesh = new Mesh();
            reader.ReadBytes(80);
            int triangleCount = reader.ReadInt32();

            for (int i = 0; i < triangleCount; i++)
            {
                float nx = reader.ReadSingle(), ny = reader.ReadSingle(), nz = reader.ReadSingle();
                float v0x = reader.ReadSingle(), v0y = reader.ReadSingle(), v0z = reader.ReadSingle();
                float v1x = reader.ReadSingle(), v1y = reader.ReadSingle(), v1z = reader.ReadSingle();
                float v2x = reader.ReadSingle(), v2y = reader.ReadSingle(), v2z = reader.ReadSingle();
                reader.ReadInt16();

                int i0 = mesh.Vertices.AddVertex(new Point3d(v0x, v0y, v0z));
                int i1 = mesh.Vertices.AddVertex(new Point3d(v1x, v1y, v1z));
                int i2 = mesh.Vertices.AddVertex(new Point3d(v2x, v2y, v2z));
                mesh.Faces.AddFace(new TriFace(i0, i1, i2));
                mesh.Normals.AddNormal(new Vector3d(nx, ny, nz));
            }

            return mesh.VertexCount > 0 ? mesh : null;
        }
    }
}
