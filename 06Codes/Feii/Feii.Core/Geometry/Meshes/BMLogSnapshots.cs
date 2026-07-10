using Feii.Core.Geometry;
using Feii.Shared.Types;

namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 顶点值快照，记录顶点的位置、法线、颜色、纹理坐标
    /// 用于日志式撤销系统中捕获顶点在某一时刻的完整状态
    /// </summary>
    public readonly struct BMLogVertSnapshot : IEquatable<BMLogVertSnapshot>
    {
        /// <summary>顶点位置</summary>
        public Point3d Position { get; }

        /// <summary>顶点法线</summary>
        public Vector3d Normal { get; }

        /// <summary>顶点颜色（可选，网格无颜色时为 null）</summary>
        public Color? Color { get; }

        /// <summary>纹理坐标（可选，网格无UV时为 null）</summary>
        public Point2d? TextureCoordinate { get; }

        /// <summary>
        /// 从所有字段构造顶点快照
        /// </summary>
        /// <param name="position">顶点位置</param>
        /// <param name="normal">顶点法线</param>
        /// <param name="color">顶点颜色，可为 null</param>
        /// <param name="textureCoordinate">纹理坐标，可为 null</param>
        public BMLogVertSnapshot(Point3d position, Vector3d normal, Color? color = null, Point2d? textureCoordinate = null)
        {
            Position = position;
            Normal = normal;
            Color = color;
            TextureCoordinate = textureCoordinate;
        }

        /// <summary>
        /// 从网格实例捕获指定顶点的当前状态
        /// </summary>
        /// <param name="mesh">网格实例</param>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>顶点快照</returns>
        public static BMLogVertSnapshot Capture(Mesh mesh, int vertexIndex)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            var position = mesh.Vertices[vertexIndex];
            var normal = mesh.HasVertexNormals && vertexIndex < mesh.Normals.Count
                ? mesh.Normals[vertexIndex]
                : Vector3d.Unset;
            var color = mesh.HasVertexColors && vertexIndex < mesh.Colors.Count
                ? mesh.Colors[vertexIndex]
                : (Color?)null;
            var tc = mesh.HasTextureCoordinates && vertexIndex < mesh.TextureCoordinates.Count
                ? mesh.TextureCoordinates[vertexIndex]
                : (Point2d?)null;
            return new BMLogVertSnapshot(position, normal, color, tc);
        }

        /// <summary>判断是否与另一个顶点快照相等</summary>
        public bool Equals(BMLogVertSnapshot other)
        {
            if (Position != other.Position || Normal != other.Normal)
                return false;
            if (Color.HasValue != other.Color.HasValue)
                return false;
            if (Color.HasValue && !Color.Value.Equals(other.Color!.Value))
                return false;
            if (TextureCoordinate.HasValue != other.TextureCoordinate.HasValue)
                return false;
            if (TextureCoordinate.HasValue && TextureCoordinate.Value != other.TextureCoordinate!.Value)
                return false;
            return true;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is BMLogVertSnapshot other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Position, Normal, Color, TextureCoordinate);

        /// <summary>相等比较运算符</summary>
        public static bool operator ==(BMLogVertSnapshot left, BMLogVertSnapshot right) => left.Equals(right);

        /// <summary>不等比较运算符</summary>
        public static bool operator !=(BMLogVertSnapshot left, BMLogVertSnapshot right) => !left.Equals(right);
    }

    /// <summary>
    /// 面值快照，记录面的顶点索引列表、法线、面类型和顶点持久化ID
    /// 顶点持久化ID用于撤销/重做时正确重映射顶点索引
    /// </summary>
    public readonly struct BMLogFaceSnapshot : IEquatable<BMLogFaceSnapshot>
    {
        /// <summary>面的顶点索引列表（捕获时的快照值）</summary>
        public int[] VertexIndices { get; }

        /// <summary>面法线</summary>
        public Vector3d Normal { get; }

        /// <summary>面类型（用于重建正确的 MeshFace 子类）</summary>
        public MeshFaceType FaceType { get; }

        /// <summary>
        /// 顶点持久化ID列表，用于撤销/重做时的索引重映射
        /// Capture 方法不填充此字段，由 BMLog 在记录时补充
        /// </summary>
        public uint[] VertexIds { get; }

        /// <summary>
        /// 从所有字段构造面快照
        /// </summary>
        /// <param name="vertexIndices">顶点索引数组（内部复制）</param>
        /// <param name="normal">面法线</param>
        /// <param name="faceType">面类型</param>
        /// <param name="vertexIds">顶点持久化ID数组（内部复制），可为 null</param>
        public BMLogFaceSnapshot(int[] vertexIndices, Vector3d normal, MeshFaceType faceType, uint[]? vertexIds = null)
        {
            VertexIndices = (int[])vertexIndices.Clone();
            Normal = normal;
            FaceType = faceType;
            VertexIds = vertexIds is not null ? (uint[])vertexIds.Clone() : [];
        }

        /// <summary>
        /// 从网格实例捕获指定面的当前状态（不包含顶点持久化ID）
        /// </summary>
        /// <param name="mesh">网格实例</param>
        /// <param name="faceIndex">面索引</param>
        /// <returns>面快照（VertexIds 为空数组，需由 BMLog 补充）</returns>
        public static BMLogFaceSnapshot Capture(Mesh mesh, int faceIndex)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            var face = mesh.Faces[faceIndex];
            var indices = new int[face.VertexIndices.Count];
            for (int i = 0; i < indices.Length; i++)
                indices[i] = face.VertexIndices[i];
            return new BMLogFaceSnapshot(indices, face.Normal, face.FaceType);
        }

        /// <summary>
        /// 使用指定的顶点持久化ID创建面快照的副本
        /// </summary>
        /// <param name="vertexIds">顶点持久化ID数组</param>
        /// <returns>包含顶点ID的新面快照</returns>
        public BMLogFaceSnapshot WithVertexIds(uint[] vertexIds)
        {
            return new BMLogFaceSnapshot(VertexIndices, Normal, FaceType, vertexIds);
        }

        /// <summary>判断是否与另一个面快照相等</summary>
        public bool Equals(BMLogFaceSnapshot other)
        {
            if (Normal != other.Normal || FaceType != other.FaceType)
                return false;
            if (VertexIndices.Length != other.VertexIndices.Length)
                return false;
            for (int i = 0; i < VertexIndices.Length; i++)
            {
                if (VertexIndices[i] != other.VertexIndices[i])
                    return false;
            }
            if (VertexIds.Length != other.VertexIds.Length)
                return false;
            for (int i = 0; i < VertexIds.Length; i++)
            {
                if (VertexIds[i] != other.VertexIds[i])
                    return false;
            }
            return true;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is BMLogFaceSnapshot other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(Normal);
            hash.Add(FaceType);
            foreach (var idx in VertexIndices)
                hash.Add(idx);
            foreach (var id in VertexIds)
                hash.Add(id);
            return hash.ToHashCode();
        }

        /// <summary>相等比较运算符</summary>
        public static bool operator ==(BMLogFaceSnapshot left, BMLogFaceSnapshot right) => left.Equals(right);

        /// <summary>不等比较运算符</summary>
        public static bool operator !=(BMLogFaceSnapshot left, BMLogFaceSnapshot right) => !left.Equals(right);
    }
}
