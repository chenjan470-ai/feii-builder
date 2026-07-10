using Feii.Core.Geometry.Curves;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 曲线持有器
    /// 对标 Rhino.Geometry.CurveHolder
    /// 安全持有曲线引用的容器，支持延迟加载和引用计数管理
    /// </summary>
    public sealed class CurveHolder : IEquatable<CurveHolder>, IDisposable
    {
        private Curve? _curve;
        private bool _disposed;
        private int _referenceCount;

        /// <summary>持有器ID</summary>
        public Guid Id { get; } = Guid.NewGuid();

        /// <summary>持有的曲线（可能为null）</summary>
        public Curve? Curve => _curve;

        /// <summary>是否已持有曲线</summary>
        public bool HasCurve => _curve is not null;

        /// <summary>引用计数</summary>
        public int ReferenceCount => _referenceCount;

        /// <summary>曲线域</summary>
        public Interval Domain => _curve is not null ? _curve.Domain : Interval.Unset;

        /// <summary>
        /// 默认构造（空持有器）
        /// </summary>
        public CurveHolder() { }

        /// <summary>
        /// 从曲线构造
        /// </summary>
        /// <param name="curve">要持有的曲线</param>
        public CurveHolder(Curve curve)
        {
            ArgumentNullException.ThrowIfNull(curve);
            _curve = curve;
            _referenceCount = 1;
        }

        /// <summary>
        /// 设置持有的曲线
        /// </summary>
        /// <param name="curve">曲线对象</param>
        public void SetCurve(Curve curve)
        {
            ArgumentNullException.ThrowIfNull(curve);
            _curve = curve;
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
        /// 减少引用计数，计数归零时释放曲线
        /// </summary>
        /// <returns>减少后的引用计数</returns>
        public int Release()
        {
            ObjectDisposedException.ThrowIf(_disposed, GetType());
            if (_referenceCount <= 0) return 0;
            _referenceCount--;
            if (_referenceCount == 0)
                _curve = null;
            return _referenceCount;
        }

        /// <summary>
        /// 获取曲线的副本
        /// </summary>
        /// <returns>曲线副本，无曲线时返回null</returns>
        public Curve? DuplicateCurve()
        {
            return _curve is not null ? (Curve)_curve.Duplicate() : null;
        }

        /// <summary>
        /// 在指定参数处获取曲线上的点
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>曲线上的点</returns>
        public Point3d PointAt(double t)
        {
            if (_curve is null) throw new InvalidOperationException("持有器中没有曲线");
            return _curve.PointAt(t);
        }

        /// <summary>
        /// 在指定参数处获取曲线的切向量
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>切向量</returns>
        public Vector3d TangentAt(double t)
        {
            if (_curve is null) throw new InvalidOperationException("持有器中没有曲线");
            return _curve.TangentAt(t);
        }

        /// <summary>
        /// 获取曲线的包围盒
        /// </summary>
        /// <returns>包围盒</returns>
        public BoundingBox GetBoundingBox()
        {
            if (_curve is null) return BoundingBox.Unset;
            return _curve.GetBoundingBox(true);
        }

        public bool Equals(CurveHolder? other)
        {
            if (other is null) return false;
            return Id == other.Id;
        }

        public override bool Equals(object? obj) => Equals(obj as CurveHolder);
        public override int GetHashCode() => Id.GetHashCode();

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _curve = null;
            _referenceCount = 0;
        }
    }
}
