namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格面基类（抽象）
    /// 对标 Rhino.Geometry.MeshFace
    /// 所有网格面类型的父类，提供顶点数量和索引的统一抽象
    /// </summary>
    public abstract class MeshFace : IEquatable<MeshFace>
    {
        /// <summary>面的顶点数量</summary>
        public abstract int VertexCount { get; }

        /// <summary>面的顶点索引列表</summary>
        public abstract IReadOnlyList<int> VertexIndices { get; }

        /// <summary>面类型</summary>
        public abstract MeshFaceType FaceType { get; }

        /// <summary>面法线（需外部计算后赋值）</summary>
        public Vector3d Normal { get; set; } = Vector3d.Unset;

        /// <summary>是否为三角形面</summary>
        public bool IsTriangle => FaceType == MeshFaceType.Triangle;

        /// <summary>是否为四边形面</summary>
        public bool IsQuad => FaceType == MeshFaceType.Quad;

        /// <summary>是否为多边形面</summary>
        public bool IsNgon => FaceType == MeshFaceType.Ngon;

        /// <summary>
        /// 按索引访问顶点索引
        /// </summary>
        /// <param name="index">顶点索引位置（0 ~ VertexCount-1）</param>
        public int this[int index] => VertexIndices[index];

        public abstract bool Equals(MeshFace? other);

        public override bool Equals(object? obj) => Equals(obj as MeshFace);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (int idx in VertexIndices)
                hash.Add(idx);
            return hash.ToHashCode();
        }

        public static bool operator ==(MeshFace? a, MeshFace? b)
        {
            if (a is null && b is null) return true;
            if (a is null || b is null) return false;
            return a.Equals(b);
        }

        public static bool operator !=(MeshFace? a, MeshFace? b) => !(a == b);
    }
}
