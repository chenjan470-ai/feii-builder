using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 网格持有器
    /// 对标 Rhino.Geometry.MeshHolder
    /// 安全持有网格引用的容器，支持延迟加载和引用计数管理
    /// </summary>
    public sealed class MeshHolder : IEquatable<MeshHolder>, IDisposable
    {
        private Mesh? _mesh;
        private bool _disposed;
        private int _referenceCount;

        /// <summary>持有器ID</summary>
        public Guid Id { get; } = Guid.NewGuid();

        /// <summary>持有的网格（可能为null）</summary>
        public Mesh? Mesh => _mesh;

        /// <summary>是否已持有网格</summary>
        public bool HasMesh => _mesh is not null;

        /// <summary>引用计数</summary>
        public int ReferenceCount => _referenceCount;

        /// <summary>顶点数量</summary>
        public int VertexCount => _mesh?.VertexCount ?? 0;

        /// <summary>面数量</summary>
        public int FaceCount => _mesh?.FaceCount ?? 0;

        /// <summary>
        /// 默认构造（空持有器）
        /// </summary>
        public MeshHolder() { }

        /// <summary>
        /// 从网格构造
        /// </summary>
        /// <param name="mesh">要持有的网格</param>
        public MeshHolder(Mesh mesh)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            _mesh = mesh;
            _referenceCount = 1;
        }

        /// <summary>
        /// 设置持有的网格
        /// </summary>
        /// <param name="mesh">网格对象</param>
        public void SetMesh(Mesh mesh)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            _mesh = mesh;
            if (_referenceCount == 0)
                _referenceCount = 1;
        }

        /// <summary>
        /// 增加引用计数
        /// </summary>
        /// <returns>增加后的引用计数</returns>
        public int AddRef()
        {
            ObjectDisposedException.ThrowIf(_disposed, GetType());
            return ++_referenceCount;
        }

        /// <summary>
        /// 减少引用计数，计数归零时释放网格
        /// </summary>
        /// <returns>减少后的引用计数</returns>
        public int Release()
        {
            ObjectDisposedException.ThrowIf(_disposed, GetType());
            if (_referenceCount <= 0) return 0;
            _referenceCount--;
            if (_referenceCount == 0)
                _mesh = null;
            return _referenceCount;
        }

        /// <summary>
        /// 获取网格的副本
        /// </summary>
        /// <returns>网格副本，无网格时返回null</returns>
        public Mesh? DuplicateMesh()
        {
            return _mesh is not null ? (Mesh)_mesh.Duplicate() : null;
        }

        /// <summary>
        /// 获取网格的包围盒
        /// </summary>
        /// <returns>包围盒</returns>
        public BoundingBox GetBoundingBox()
        {
            if (_mesh is null) return BoundingBox.Unset;
            return _mesh.GetBoundingBox(true);
        }

        /// <summary>
        /// 压缩内部网格数据
        /// </summary>
        public void Compact()
        {
            _mesh?.Compact();
        }

        /// <summary>
        /// 验证网格有效性
        /// </summary>
        /// <returns>验证结果</returns>
        public bool IsValid()
        {
            if (_mesh is null) return false;
            var result = _mesh.Validate();
            return result.IsSuccess;
        }

        public bool Equals(MeshHolder? other)
        {
            if (other is null) return false;
            return Id == other.Id;
        }

        public override bool Equals(object? obj) => Equals(obj as MeshHolder);
        public override int GetHashCode() => Id.GetHashCode();

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _mesh = null;
            _referenceCount = 0;
        }
    }
}
