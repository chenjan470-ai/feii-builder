using System.IO;
using System.Text;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.IO
{
    /// <summary>
    /// 3DM格式读取器（Rhino3dm原生格式）
    /// 基于OpenNURBS 3DM文件格式规范实现基本读取
    /// 支持：文件头解析、版本号读取、基本块结构遍历
    /// </summary>
    public class ThreeDmReader : IFormatReader
    {
        private static readonly byte[] MagicNumber = Encoding.ASCII.GetBytes("3DMO");

        /// <summary>格式扩展名</summary>
        public string FormatExtension => ".3dm";

        /// <summary>格式描述</summary>
        public string FormatDescription => "Rhino 3DM";

        /// <summary>
        /// 从文件路径读取3DM
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <returns>读取结果</returns>
        public Result<GeometryBase[]> Read(string filePath)
        {
            if (!File.Exists(filePath))
                return Result<GeometryBase[]>.Failure(ErrorCodes.Geom.IOReadFailed, $"文件不存在: {filePath}");

            try
            {
                using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                return ReadFromStream(stream);
            }
            catch (Exception ex)
            {
                return Result<GeometryBase[]>.Failure(ErrorCodes.Geom.IOReadFailed, $"3DM读取错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 从流读取3DM
        /// </summary>
        /// <param name="stream">数据流</param>
        /// <returns>读取结果</returns>
        public Result<GeometryBase[]> Read(Stream stream)
        {
            try
            {
                return ReadFromStream(stream);
            }
            catch (Exception ex)
            {
                return Result<GeometryBase[]>.Failure(ErrorCodes.Geom.IOReadFailed, $"3DM流读取错误: {ex.Message}");
            }
        }

        private static Result<GeometryBase[]> ReadFromStream(Stream stream)
        {
            using var reader = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true);

            // 验证魔数 "3DMO"
            byte[] magic = reader.ReadBytes(4);
            if (magic.Length < 4 || magic[0] != MagicNumber[0] || magic[1] != MagicNumber[1]
                || magic[2] != MagicNumber[2] || magic[3] != MagicNumber[3])
            {
                return Result<GeometryBase[]>.Failure(ErrorCodes.Geom.IOReadFailed, "无效的3DM文件：魔数不匹配");
            }

            // 读取版本号
            int version = ReadBigEndianInt32(reader);

            // 读取文件信息块
            var geometries = new List<GeometryBase>();
            long fileSize = stream.Length;

            // 跳过文件头中的附加信息
            // 3DM文件头结构：magic(4) + version(4) + qualifier(4) + commitHash(4*8=32)
            if (version >= 2)
            {
                // 跳过qualifier
                if (stream.Position + 4 <= fileSize)
                    reader.ReadBytes(4);

                // 跳过commit hash（8个uint）
                if (version >= 6 && stream.Position + 32 <= fileSize)
                    reader.ReadBytes(32);
            }

            // 遍历文件块
            while (stream.Position < fileSize - 32)
            {
                var blockResult = ReadBlock(reader, version, fileSize);
                if (blockResult is not null)
                    geometries.AddRange(blockResult);
            }

            return geometries.Count > 0
                ? Result<GeometryBase[]>.Success(geometries.ToArray())
                : Result<GeometryBase[]>.Failure(ErrorCodes.Geom.IOReadFailed, "3DM读取失败：未读取到有效几何数据");
        }

        private static int ReadBigEndianInt32(BinaryReader reader)
        {
            byte[] bytes = reader.ReadBytes(4);
            return (bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3];
        }

        private static uint ReadBigEndianUInt32(BinaryReader reader)
        {
            byte[] bytes = reader.ReadBytes(4);
            return (uint)((bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3]);
        }

        private static List<GeometryBase>? ReadBlock(BinaryReader reader, int version, long fileSize)
        {
            long startPos = reader.BaseStream.Position;
            if (startPos + 32 > fileSize) return null;

            // 块头结构：typeCode(4) + blockSize(4) + ... 总共32字节
            int typeCode = ReadBigEndianInt32(reader);
            long blockSize = ReadBigEndianInt32(reader);

            // 块头剩余部分
            byte[] headerRemainder = reader.ReadBytes(24);

            if (blockSize <= 0 || blockSize > fileSize - startPos)
            {
                // 无效块大小，跳过剩余数据
                reader.BaseStream.Position = fileSize;
                return null;
            }

            long dataStart = reader.BaseStream.Position;
            long dataLength = blockSize - 32;

            var result = new List<GeometryBase>();

            try
            {
                // 根据块类型码解析
                switch (typeCode)
                {
                    case 10000: // TCODE_OBJECT_TABLE
                        result.AddRange(ParseObjectTable(reader, dataLength, version));
                        break;
                    default:
                        // 跳过不处理的块
                        break;
                }
            }
            catch
            {
                // 解析失败时静默跳过
            }

            // 确保定位到块末尾
            reader.BaseStream.Position = startPos + blockSize;

            return result;
        }

        private static List<GeometryBase> ParseObjectTable(BinaryReader reader, long dataLength, int version)
        {
            var result = new List<GeometryBase>();
            long endPos = reader.BaseStream.Position + dataLength;

            while (reader.BaseStream.Position < endPos - 8)
            {
                int objTypeCode = ReadBigEndianInt32(reader);
                int objBlockSize = ReadBigEndianInt32(reader);

                if (objBlockSize <= 0 || objBlockSize > endPos - reader.BaseStream.Position + 8)
                    break;

                long objDataStart = reader.BaseStream.Position;
                long objDataLength = objBlockSize - 8;

                try
                {
                    switch (objTypeCode)
                    {
                        case 20000: // 几何对象
                            var geo = ParseGeometryObject(reader, objDataLength, version);
                            if (geo is not null)
                                result.Add(geo);
                            break;
                    }
                }
                catch
                {
                    // 解析失败时跳过
                }

                reader.BaseStream.Position = objDataStart + objDataLength;
            }

            return result;
        }

        private static GeometryBase? ParseGeometryObject(BinaryReader reader, long dataLength, int version)
        {
            long endPos = reader.BaseStream.Position + dataLength;

            if (dataLength < 8) return null;

            // 读取子对象类型
            int subTypeCode = ReadBigEndianInt32(reader);
            int subBlockSize = ReadBigEndianInt32(reader);

            if (subBlockSize <= 0 || subBlockSize > dataLength - 8) return null;

            try
            {
                switch (subTypeCode)
                {
                    case 30000: // 线段
                        return ParseLineObject(reader);
                    case 30001: // 网格
                        return ParseMeshObject(reader, subBlockSize - 8);
                    case 30002: // NURBS曲线
                        return ParseNurbsCurveObject(reader);
                }
            }
            catch
            {
                // 解析失败时返回null
            }

            return null;
        }

        private static LineCurve? ParseLineObject(BinaryReader reader)
        {
            double x0 = reader.ReadDouble();
            double y0 = reader.ReadDouble();
            double z0 = reader.ReadDouble();
            double x1 = reader.ReadDouble();
            double y1 = reader.ReadDouble();
            double z1 = reader.ReadDouble();
            return new LineCurve(new Point3d(x0, y0, z0), new Point3d(x1, y1, z1));
        }

        private static Mesh? ParseMeshObject(BinaryReader reader, long dataLength)
        {
            int vertexCount = reader.ReadInt32();
            int faceCount = reader.ReadInt32();

            if (vertexCount <= 0 || faceCount <= 0 || vertexCount > 10000000 || faceCount > 10000000)
                return null;

            var mesh = new Mesh();

            // 读取顶点
            for (int i = 0; i < vertexCount; i++)
            {
                double x = reader.ReadDouble();
                double y = reader.ReadDouble();
                double z = reader.ReadDouble();
                mesh.Vertices.AddVertex(new Point3d(x, y, z));
            }

            // 读取面
            for (int i = 0; i < faceCount; i++)
            {
                int sideCount = reader.ReadInt32();
                if (sideCount == 3)
                {
                    int a = reader.ReadInt32();
                    int b = reader.ReadInt32();
                    int c = reader.ReadInt32();
                    mesh.Faces.AddFace(new TriFace(a, b, c));
                }
                else if (sideCount == 4)
                {
                    int a = reader.ReadInt32();
                    int b = reader.ReadInt32();
                    int c = reader.ReadInt32();
                    int d = reader.ReadInt32();
                    mesh.Faces.AddFace(new QuadFace(a, b, c, d));
                }
                else if (sideCount > 4)
                {
                    var indices = new int[sideCount];
                    for (int j = 0; j < sideCount; j++)
                        indices[j] = reader.ReadInt32();
                    mesh.Faces.AddFace(new NgonFace(indices));
                }
            }

            return mesh.VertexCount > 0 ? mesh : null;
        }

        private static NurbsCurve? ParseNurbsCurveObject(BinaryReader reader)
        {
            int degree = reader.ReadInt32();
            int controlPointCount = reader.ReadInt32();
            int knotCount = reader.ReadInt32();
            bool isRational = reader.ReadBoolean();

            if (degree <= 0 || controlPointCount <= 0 || knotCount <= 0)
                return null;

            var controlPoints = new List<ControlPoint>();
            for (int i = 0; i < controlPointCount; i++)
            {
                double x = reader.ReadDouble();
                double y = reader.ReadDouble();
                double z = reader.ReadDouble();
                double w = isRational ? reader.ReadDouble() : 1.0;
                controlPoints.Add(new ControlPoint(new Point3d(x, y, z), w));
            }

            var knots = new List<double>();
            for (int i = 0; i < knotCount; i++)
                knots.Add(reader.ReadDouble());

            return new NurbsCurve(degree, knots, controlPoints);
        }
    }
}
