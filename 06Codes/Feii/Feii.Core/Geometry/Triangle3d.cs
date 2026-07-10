namespace Feii.Core.Geometry
{
    /// <summary>
    /// 三维三角形
    /// 对标 Rhino.Geometry.Triangle3d
    /// 由三个顶点定义
    /// </summary>
    public struct Triangle3d : IEquatable<Triangle3d>, IEpsilonComparable<Triangle3d>
    {
        private Point3d _a;
        private Point3d _b;
        private Point3d _c;

        /// <summary>顶点A</summary>
        public Point3d A { get => _a; set => _a = value; }

        /// <summary>顶点B</summary>
        public Point3d B { get => _b; set => _b = value; }

        /// <summary>顶点C</summary>
        public Point3d C { get => _c; set => _c = value; }

        /// <summary>三角形是否有效（三点不共线）</summary>
        public bool IsValid
        {
            get
            {
                if (!_a.IsValid || !_b.IsValid || !_c.IsValid) return false;
                return !GeometryMath.AreCollinear(_a, _b, _c);
            }
        }

        /// <summary>三角形面积（叉积法）</summary>
        public double Area
        {
            get
            {
                Vector3d ab = _b - _a;
                Vector3d ac = _c - _a;
                return Vector3d.CrossProduct(ab, ac).Length * 0.5;
            }
        }

        /// <summary>三角形重心</summary>
        public Point3d Center => new((_a.X + _b.X + _c.X) / 3.0, (_a.Y + _b.Y + _c.Y) / 3.0, (_a.Z + _b.Z + _c.Z) / 3.0);

        /// <summary>三角形法向量（单位向量，遵循右手定则）</summary>
        public Vector3d Normal => GeometryMath.TriangleNormal(_a, _b, _c);

        /// <summary>轴对齐包围盒</summary>
        public BoundingBox BoundingBox
        {
            get
            {
                double minX = Math.Min(_a.X, Math.Min(_b.X, _c.X));
                double minY = Math.Min(_a.Y, Math.Min(_b.Y, _c.Y));
                double minZ = Math.Min(_a.Z, Math.Min(_b.Z, _c.Z));
                double maxX = Math.Max(_a.X, Math.Max(_b.X, _c.X));
                double maxY = Math.Max(_a.Y, Math.Max(_b.Y, _c.Y));
                double maxZ = Math.Max(_a.Z, Math.Max(_b.Z, _c.Z));
                return new BoundingBox(new Point3d(minX, minY, minZ), new Point3d(maxX, maxY, maxZ));
            }
        }

        /// <summary>
        /// 从三个顶点构造三角形
        /// </summary>
        /// <param name="a">顶点A</param>
        /// <param name="b">顶点B</param>
        /// <param name="c">顶点C</param>
        public Triangle3d(Point3d a, Point3d b, Point3d c) { _a = a; _b = b; _c = c; }

        /// <summary>
        /// 在重心坐标(u,v)处求点（u=AB方向权重，v=AC方向权重）
        /// </summary>
        /// <param name="u">AB方向参数</param>
        /// <param name="v">AC方向参数</param>
        /// <returns>三角形上的点</returns>
        public Point3d PointAt(double u, double v)
        {
            return _a + u * (_b - _a) + v * (_c - _a);
        }

        /// <summary>
        /// 计算距离给定点最近的点
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最近点</returns>
        public Point3d ClosestPoint(Point3d point)
        {
            Vector3d ab = _b - _a;
            Vector3d ac = _c - _a;
            Vector3d ap = point - _a;

            double d1 = Vector3d.DotProduct(ab, ap);
            double d2 = Vector3d.DotProduct(ac, ap);
            if (d1 <= 0 && d2 <= 0) return _a;

            Vector3d bp = point - _b;
            double d3 = Vector3d.DotProduct(ab, bp);
            double d4 = Vector3d.DotProduct(ac, bp);
            if (d3 >= 0 && d4 <= d3) return _b;

            double vc = d1 * d4 - d3 * d2;
            if (vc <= 0 && d1 >= 0 && d3 <= 0)
            {
                double v = d1 / (d1 - d3);
                return _a + v * ab;
            }

            Vector3d cp = point - _c;
            double d5 = Vector3d.DotProduct(ab, cp);
            double d6 = Vector3d.DotProduct(ac, cp);
            if (d6 >= 0 && d5 <= d6) return _c;

            double vb = d5 * d2 - d1 * d6;
            if (vb <= 0 && d2 >= 0 && d6 <= 0)
            {
                double w = d2 / (d2 - d6);
                return _a + w * ac;
            }

            double va = d3 * d6 - d5 * d4;
            if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0)
            {
                double w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
                return _b + w * (_c - _b);
            }

            double denom = 1.0 / (va + vb + vc);
            double vbn = vb * denom;
            double vcn = vc * denom;
            return _a + ab * vbn + ac * vcn;
        }

        /// <summary>
        /// 判断点是否在三角形内部（使用重心坐标法）
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>点是否在三角形内部</returns>
        public bool Contains(Point3d point)
        {
            if (!IsValid) return false;
            Vector3d v0 = _c - _a;
            Vector3d v1 = _b - _a;
            Vector3d v2 = point - _a;

            double dot00 = Vector3d.DotProduct(v0, v0);
            double dot01 = Vector3d.DotProduct(v0, v1);
            double dot02 = Vector3d.DotProduct(v0, v2);
            double dot11 = Vector3d.DotProduct(v1, v1);
            double dot12 = Vector3d.DotProduct(v1, v2);

            double invDenom = 1.0 / (dot00 * dot11 - dot01 * dot01);
            double u = (dot11 * dot02 - dot01 * dot12) * invDenom;
            double v = (dot00 * dot12 - dot01 * dot02) * invDenom;

            return u >= -GeometryMath.Epsilon && v >= -GeometryMath.Epsilon && (u + v) <= 1.0 + GeometryMath.Epsilon;
        }

        public static bool operator ==(Triangle3d a, Triangle3d b) => a._a == b._a && a._b == b._b && a._c == b._c;
        public static bool operator !=(Triangle3d a, Triangle3d b) => !(a == b);

        /// <summary>
        /// 判断两个三角形是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较三角形</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Triangle3d other, double epsilon) =>
            _a.EpsilonEquals(other._a, epsilon) &&
            _b.EpsilonEquals(other._b, epsilon) &&
            _c.EpsilonEquals(other._c, epsilon);

        public bool Equals(Triangle3d other) => this == other;
        public override bool Equals(object? obj) => obj is Triangle3d t && this == t;
        public override int GetHashCode() => HashCode.Combine(_a, _b, _c);
        public override string ToString() => $"Triangle3d(A={_a}, B={_b}, C={_c})";
    }
}
