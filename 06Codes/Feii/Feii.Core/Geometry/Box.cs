namespace Feii.Core.Geometry
{
    /// <summary>
    /// 任意朝向包围盒
    /// 对标 Rhino.Geometry.Box
    /// 由平面和三个方向上的区间定义
    /// </summary>
    public struct Box : IEquatable<Box>
    {
        private Plane _plane;
        private Interval _xInterval;
        private Interval _yInterval;
        private Interval _zInterval;

        /// <summary>未设置值</summary>
        public static Box Unset => new() { _xInterval = Interval.Unset };

        /// <summary>Box所在平面</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        /// <summary>X方向区间</summary>
        public Interval X { get => _xInterval; set => _xInterval = value; }

        /// <summary>Y方向区间</summary>
        public Interval Y { get => _yInterval; set => _yInterval = value; }

        /// <summary>Z方向区间</summary>
        public Interval Z { get => _zInterval; set => _zInterval = value; }

        /// <summary>Box是否有效（平面有效且三个区间均为递增的有效区间）</summary>
        public bool IsValid => _plane.IsValid && _xInterval.IsValid && _xInterval.Length > 0 && _yInterval.IsValid && _yInterval.Length > 0 && _zInterval.IsValid && _zInterval.Length > 0;

        /// <summary>中心点</summary>
        public Point3d Center => _plane.PointAt(_xInterval.Mid, _yInterval.Mid, _zInterval.Mid);

        /// <summary>表面积</summary>
        public double Area { get { double dx = _xInterval.Length, dy = _yInterval.Length, dz = _zInterval.Length; return 2.0 * (dx * dy + dy * dz + dz * dx); } }

        /// <summary>体积</summary>
        public double Volume => _xInterval.Length * _yInterval.Length * _zInterval.Length;

        /// <summary>对角向量（从最小角点到最大角点）</summary>
        public Vector3d Diagonal => _plane.XAxis * _xInterval.Length + _plane.YAxis * _yInterval.Length + _plane.ZAxis * _zInterval.Length;

        /// <summary>
        /// 从平面和三个区间构造Box
        /// </summary>
        /// <param name="plane">所在平面</param>
        /// <param name="xInterval">X方向区间</param>
        /// <param name="yInterval">Y方向区间</param>
        /// <param name="zInterval">Z方向区间</param>
        public Box(Plane plane, Interval xInterval, Interval yInterval, Interval zInterval) { _plane = plane; _xInterval = xInterval; _yInterval = yInterval; _zInterval = zInterval; }

        /// <summary>
        /// 从平面和轴对齐包围盒构造Box
        /// </summary>
        /// <param name="plane">所在平面</param>
        /// <param name="boundingBox">轴对齐包围盒</param>
        public Box(Plane plane, BoundingBox boundingBox)
        {
            _plane = plane;
            _xInterval = new Interval(boundingBox.Min.X, boundingBox.Max.X);
            _yInterval = new Interval(boundingBox.Min.Y, boundingBox.Max.Y);
            _zInterval = new Interval(boundingBox.Min.Z, boundingBox.Max.Z);
        }

        /// <summary>
        /// 从轴对齐包围盒构造Box（使用世界XY平面）
        /// </summary>
        /// <param name="boundingBox">轴对齐包围盒</param>
        public Box(BoundingBox boundingBox) : this(Plane.WorldXY, boundingBox) { }

        /// <summary>
        /// 获取指定角点
        /// </summary>
        /// <param name="xId">0=X区间起始, 1=X区间终止</param>
        /// <param name="yId">0=Y区间起始, 1=Y区间终止</param>
        /// <param name="zId">0=Z区间起始, 1=Z区间终止</param>
        /// <returns>角点</returns>
        public Point3d Corner(int xId, int yId, int zId) => _plane.PointAt(
            xId == 0 ? _xInterval.T0 : _xInterval.T1,
            yId == 0 ? _yInterval.T0 : _yInterval.T1,
            zId == 0 ? _zInterval.T0 : _zInterval.T1);

        /// <summary>
        /// 计算轴对齐包围盒
        /// </summary>
        /// <returns>轴对齐包围盒</returns>
        public BoundingBox BoundingBox()
        {
            var corners = new Point3d[8];
            for (int i = 0; i < 8; i++) corners[i] = Corner(i & 1, (i >> 1) & 1, (i >> 2) & 1);
            return new BoundingBox(corners.AsSpan());
        }

        /// <summary>
        /// 判断点是否在Box内部
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>是否包含</returns>
        public bool Contains(Point3d point)
        {
            if (!IsValid) return false;
            Vector3d v = point - _plane.Origin;
            double u = Vector3d.DotProduct(v, _plane.XAxis);
            double vv = Vector3d.DotProduct(v, _plane.YAxis);
            double w = Vector3d.DotProduct(v, _plane.ZAxis);
            return _xInterval.Includes(u) && _yInterval.Includes(vv) && _zInterval.Includes(w);
        }

        /// <summary>
        /// 判断轴对齐包围盒是否完全在Box内部
        /// </summary>
        /// <param name="bbox">轴对齐包围盒</param>
        /// <returns>是否完全包含</returns>
        public bool Contains(BoundingBox bbox)
        {
            if (!IsValid || !bbox.IsValid) return false;
            return Contains(bbox.Min) && Contains(bbox.Max);
        }

        /// <summary>
        /// 判断Box与轴对齐包围盒是否相交
        /// </summary>
        /// <param name="other">轴对齐包围盒</param>
        /// <returns>是否相交</returns>
        public bool Intersects(BoundingBox other)
        {
            if (!IsValid || !other.IsValid) return false;
            BoundingBox self = BoundingBox();
            return self.Intersects(other);
        }

        /// <summary>
        /// 合并两个Box
        /// </summary>
        /// <param name="other">另一个Box</param>
        /// <returns>合并后的轴对齐包围盒</returns>
        public BoundingBox Union(Box other)
        {
            if (!IsValid) return other.BoundingBox();
            if (!other.IsValid) return BoundingBox();
            return BoundingBox().Union(other.BoundingBox());
        }

        /// <summary>
        /// 将点扩展到Box中
        /// </summary>
        /// <param name="point">要扩展的点</param>
        /// <returns>扩展后的轴对齐包围盒</returns>
        public BoundingBox Union(Point3d point)
        {
            if (!IsValid) return new BoundingBox(point, point);
            return BoundingBox().Union(point);
        }

        /// <summary>
        /// 按指定量膨胀Box
        /// </summary>
        /// <param name="amount">膨胀量</param>
        /// <returns>膨胀后的新Box</returns>
        public Box Inflate(double amount)
        {
            if (!IsValid) return this;
            return new Box(_plane,
                new Interval(_xInterval.T0 - amount, _xInterval.T1 + amount),
                new Interval(_yInterval.T0 - amount, _yInterval.T1 + amount),
                new Interval(_zInterval.T0 - amount, _zInterval.T1 + amount));
        }

        /// <summary>
        /// 应用变换矩阵
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        /// <returns>变换后的轴对齐包围盒</returns>
        public BoundingBox Transform(Transform xform)
        {
            if (!IsValid) return Feii.Core.Geometry.BoundingBox.Unset;
            Point3d[] corners = new Point3d[8];
            for (int i = 0; i < 8; i++)
            {
                corners[i] = Corner(i & 1, (i >> 1) & 1, (i >> 2) & 1);
                corners[i].Transform(xform);
            }
            return new BoundingBox(corners.AsSpan());
        }

        /// <summary>
        /// 判断Box是否退化（对角线长度小于容差）
        /// </summary>
        /// <param name="tolerance">容差</param>
        /// <returns>是否退化</returns>
        public bool IsDegenerate(double tolerance) => Diagonal.Length <= tolerance;

        public static bool operator ==(Box a, Box b) => a._plane == b._plane && a._xInterval == b._xInterval && a._yInterval == b._yInterval && a._zInterval == b._zInterval;
        public static bool operator !=(Box a, Box b) => !(a == b);

        public bool Equals(Box other) => this == other;
        public override bool Equals(object? obj) => obj is Box b && this == b;
        public override int GetHashCode() => HashCode.Combine(_plane, _xInterval, _yInterval, _zInterval);
        public override string ToString() => IsValid ? $"Box(Center={Center})" : "Box(Invalid)";
    }
}
