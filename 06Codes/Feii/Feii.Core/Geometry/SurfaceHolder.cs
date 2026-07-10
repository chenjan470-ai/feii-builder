using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 曲面持有器
    /// 对标 Rhino.Geometry.SurfaceHolder
    /// 安全持有曲面引用的容器，支持延迟加载和引用计数管理
    /// </summary>
    public sealed class SurfaceHolder : IEquatable<SurfaceHolder>, IDisposable
    {
        private Surface? _surface;
        private bool _disposed;
        private int _referenceCount;

        /// <summary>持有器ID</summary>
        public Guid Id { get; } = Guid.NewGuid();

        /// <summary>持有的曲面（可能为null）</summary>
        public Surface? Surface => _surface;

        /// <summary>是否已持有曲面</summary>
        public bool HasSurface => _surface is not null;

        /// <summary>引用计数</summary>
        public int ReferenceCount => _referenceCount;

        /// <summary>U方向参数域</summary>
        public Interval DomainU => _surface is not null ? _surface.DomainU : Interval.Unset;

        /// <summary>V方向参数域</summary>
        public Interval DomainV => _surface is not null ? _surface.DomainV : Interval.Unset;

        /// <summary>
        /// 默认构造（空持有器）
        /// </summary>
        public SurfaceHolder() { }

        /// <summary>
        /// 从曲面构造
        /// </summary>
        /// <param name="surface">要持有的曲面</param>
        public SurfaceHolder(Surface surface)
        {
            ArgumentNullException.ThrowIfNull(surface);
            _surface = surface;
            _referenceCount = 1;
        }

        /// <summary>
        /// 设置持有的曲面
        /// </summary>
        /// <param name="surface">曲面对象</param>
        public void SetSurface(Surface surface)
        {
            ArgumentNullException.ThrowIfNull(surface);
            _surface = surface;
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
        /// 减少引用计数，计数归零时释放曲面
        /// </summary>
        /// <returns>减少后的引用计数</returns>
        public int Release()
        {
            ObjectDisposedException.ThrowIf(_disposed, GetType());
            if (_referenceCount <= 0) return 0;
            _referenceCount--;
            if (_referenceCount == 0)
                _surface = null;
            return _referenceCount;
        }

        /// <summary>
        /// 获取曲面的副本
        /// </summary>
        /// <returns>曲面副本，无曲面时返回null</returns>
        public Surface? DuplicateSurface()
        {
            return _surface is not null ? (Surface)_surface.Duplicate() : null;
        }

        /// <summary>
        /// 在指定参数处获取曲面上的点
        /// </summary>
        /// <param name="u">U方向参数</param>
        /// <param name="v">V方向参数</param>
        /// <returns>曲面上的点</returns>
        public Point3d PointAt(double u, double v)
        {
            if (_surface is null) throw new InvalidOperationException("持有器中没有曲面");
            return _surface.PointAt(u, v);
        }

        /// <summary>
        /// 获取曲面的包围盒
        /// </summary>
        /// <returns>包围盒</returns>
        public BoundingBox GetBoundingBox()
        {
            if (_surface is null) return BoundingBox.Unset;
            return _surface.GetBoundingBox(true);
        }

        /// <summary>
        /// 在指定参数处获取曲面的法向量
        /// </summary>
        /// <param name="u">U方向参数</param>
        /// <param name="v">V方向参数</param>
        /// <returns>法向量</returns>
        public Vector3d NormalAt(double u, double v)
        {
            if (_surface is null) throw new InvalidOperationException("持有器中没有曲面");
            return _surface.NormalAt(u, v);
        }

        public bool Equals(SurfaceHolder? other)
        {
            if (other is null) return false;
            return Id == other.Id;
        }

        public override bool Equals(object? obj) => Equals(obj as SurfaceHolder);
        public override int GetHashCode() => Id.GetHashCode();

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _surface = null;
            _referenceCount = 0;
        }
    }
}
