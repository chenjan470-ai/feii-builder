using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.IO
{
    /// <summary>
    /// OBJ格式读取器
    /// 实现 IFormatReader 接口
    /// 支持 v、vn、vt、f 指令，支持三角面、四边面和多边形面
    /// </summary>
    public class ObjReader : IFormatReader
    {
        private static readonly char[] s_splitChars = [' ', '\t'];

        /// <summary>格式扩展名</summary>
        public string FormatExtension => ".obj";

        /// <summary>格式描述</summary>
        public string FormatDescription => "Wavefront OBJ网格格式";

        /// <summary>
        /// 从文件路径读取OBJ
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <returns>读取结果</returns>
        public Result<GeometryBase[]> Read(string filePath)
        {
            if (!File.Exists(filePath))
                return Result<GeometryBase[]>.Failure("GEOM_IO_FILE_NOT_FOUND", $"文件不存在: {filePath}");

            try
            {
                var mesh = new Mesh();
                var vertices = new List<Point3d>();
                var normals = new List<Vector3d>();
                var texCoords = new List<Point2d>();

                foreach (string rawLine in File.ReadAllLines(filePath))
                {
                    string line = rawLine.Trim();
                    if (line.StartsWith('#') || string.IsNullOrEmpty(line))
                        continue;

                    string[] parts = line.Split(s_splitChars, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 0) continue;

                    switch (parts[0])
                    {
                        case "v" when parts.Length >= 4:
                            vertices.Add(new Point3d(
                                double.Parse(parts[1], CultureInfo.InvariantCulture),
                                double.Parse(parts[2], CultureInfo.InvariantCulture),
                                double.Parse(parts[3], CultureInfo.InvariantCulture)));
                            break;

                        case "vn" when parts.Length >= 4:
                            normals.Add(new Vector3d(
                                double.Parse(parts[1], CultureInfo.InvariantCulture),
                                double.Parse(parts[2], CultureInfo.InvariantCulture),
                                double.Parse(parts[3], CultureInfo.InvariantCulture)));
                            break;

                        case "vt" when parts.Length >= 3:
                            texCoords.Add(new Point2d(
                                double.Parse(parts[1], CultureInfo.InvariantCulture),
                                double.Parse(parts[2], CultureInfo.InvariantCulture)));
                            break;

                        case "f":
                            var faceVertexIndices = new List<int>();
                            for (int i = 1; i < parts.Length; i++)
                            {
                                string[] idxParts = parts[i].Split('/');
                                int vIdx = int.Parse(idxParts[0], CultureInfo.InvariantCulture) - 1;
                                faceVertexIndices.Add(vIdx);
                            }

                            if (faceVertexIndices.Count == 3)
                            {
                                int i0 = mesh.Vertices.AddVertex(vertices[faceVertexIndices[0]]);
                                int i1 = mesh.Vertices.AddVertex(vertices[faceVertexIndices[1]]);
                                int i2 = mesh.Vertices.AddVertex(vertices[faceVertexIndices[2]]);
                                mesh.Faces.AddFace(new TriFace(i0, i1, i2));
                            }
                            else if (faceVertexIndices.Count == 4)
                            {
                                int i0 = mesh.Vertices.AddVertex(vertices[faceVertexIndices[0]]);
                                int i1 = mesh.Vertices.AddVertex(vertices[faceVertexIndices[1]]);
                                int i2 = mesh.Vertices.AddVertex(vertices[faceVertexIndices[2]]);
                                int i3 = mesh.Vertices.AddVertex(vertices[faceVertexIndices[3]]);
                                mesh.Faces.AddFace(new QuadFace(i0, i1, i2, i3));
                            }
                            else if (faceVertexIndices.Count > 4)
                            {
                                var ngonIndices = new List<int>();
                                foreach (int idx in faceVertexIndices)
                                    ngonIndices.Add(mesh.Vertices.AddVertex(vertices[idx]));
                                mesh.Ngons.AddNgonFromIndices(ngonIndices, Array.Empty<int>());
                            }
                            break;
                    }
                }

                foreach (var n in normals)
                    mesh.Normals.AddNormal(n);

                foreach (var tc in texCoords)
                    mesh.TextureCoordinates.AddTextureCoordinate(tc);

                return mesh.VertexCount > 0
                    ? Result<GeometryBase[]>.Success(new GeometryBase[] { mesh })
                    : Result<GeometryBase[]>.Failure("GEOM_IO_READ_FAILED", "OBJ读取失败：未读取到有效数据");
            }
            catch (Exception ex)
            {
                return Result<GeometryBase[]>.Failure("GEOM_IO_READ_ERROR", ex.Message);
            }
        }

        /// <summary>
        /// 从流读取OBJ
        /// </summary>
        /// <param name="stream">数据流</param>
        /// <returns>读取结果</returns>
        public Result<GeometryBase[]> Read(Stream stream)
        {
            try
            {
                using var reader = new StreamReader(stream);
                var content = reader.ReadToEnd();
                var tempFile = Path.GetTempFileName();
                try
                {
                    File.WriteAllText(tempFile, content);
                    return Read(tempFile);
                }
                finally
                {
                    if (File.Exists(tempFile))
                        File.Delete(tempFile);
                }
            }
            catch (Exception ex)
            {
                return Result<GeometryBase[]>.Failure("GEOM_IO_READ_ERROR", ex.Message);
            }
        }
    }
}
