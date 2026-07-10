namespace Feii.Core.Geometry
{
    /// <summary>
    /// 直线
    /// 对标 Rhino.Geometry.Line
    /// 由起点和终点定义的有向线段
    /// </summary>
    public struct Line : IEquatable<Line>, IEpsilonComparable<Line>
    {
        private Point3d _from;
        private Point3d _to;

        /// <summary>未设置的无效直线</summary>
        public static Line Unset => new(Point3d.Unset, Point3d.Unset);

        /// <summary>起点</summary>
        public Point3d From { get => _from; set => _from = value; }

        /// <summary>终点</summary>
        public Point3d To { get => _to; set => _to = value; }

        /// <summary>起点X坐标</summary>
        public double FromX => _from.X;

        /// <summary>起点Y坐标</summary>
        public double FromY => _from.Y;

        /// <summary>起点Z坐标</summary>
        public double FromZ => _from.Z;

        /// <summary>终点X坐标</summary>
        public double ToX => _to.X;

        /// <summary>终点Y坐标</summary>
        public double ToY => _to.Y;

        /// <summary>终点Z坐标</summary>
        public double ToZ => _to.Z;

        /// <summary>方向向量（从起点指向终点）</summary>
        public Vector3d Direction => _to - _from;

        /// <summary>单位切向量</summary>
        public Vector3d UnitTangent
        {
            get
            {
                var dir = Direction;
                dir.Unitize();
                return dir;
            }
        }

        /// <summary>直线长度</summary>
        public double Length => Direction.Length;

        /// <summary>长度平方</summary>
        public double LengthSquared => (_to - _from).SquareLength;

        /// <summary>直线是否有效（两端点有效且长度大于零）</summary>
        public bool IsValid => _from.IsValid && _to.IsValid && LengthSquared > 0.0;

        /// <summary>
        /// 从起点和终点构造直线
        /// </summary>
        /// <param name="from">起点</param>
        /// <param name="to">终点</param>
        public Line(Point3d from, Point3d to) { _from = from; _to = to; }

        /// <summary>
        /// 从起点、方向和长度构造直线
        /// </summary>
        /// <param name="start">起点</param>
        /// <param name="direction">方向向量</param>
        /// <param name="length">直线长度</param>
        public Line(Point3d start, Vector3d direction, double length)
        {
            _from = start;
            _to = start + direction * (length / direction.Length);
        }

        /// <summary>
        /// 在参数t处求点（t=0为起点，t=1为终点）
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>参数处的点</returns>
        public Point3d PointAt(double t) => _from + t * (_to - _from);

        /// <summary>
        /// 将参数值归一化到[0,1]区间
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>归一化参数</returns>
        public double ParameterAt(double t)
        {
            double len = Length;
            return len > 0 ? t / len : 0;
        }

        /// <summary>
        /// 计算直线上距离给定点最近的参数值
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最近参数值（0=起点，1=终点）</returns>
        public double ClosestParameter(Point3d point)
        {
            Vector3d dir = Direction;
            double lenSq = dir.SquareLength;
            if (lenSq <= 0.0) return 0.0;
            return Vector3d.DotProduct(point - _from, dir) / lenSq;
        }

        /// <summary>
        /// 计算直线上距离给定点最近的点
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最近点</returns>
        public Point3d ClosestPoint(Point3d point) => PointAt(ClosestParameter(point));

        /// <summary>
        /// 计算点到直线的最短距离
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最短距离</returns>
        public double DistanceTo(Point3d point) => ClosestPoint(point).DistanceTo(point);

        /// <summary>
        /// 应用变换矩阵
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        public void Transform(Transform xform) { _from.Transform(xform); _to.Transform(xform); }

        /// <summary>
        /// 延伸直线（正数向终点方向延伸，负数向起点方向延伸）
        /// </summary>
        /// <param name="startLength">起点方向延伸量</param>
        /// <param name="endLength">终点方向延伸量</param>
        public void Extend(double startLength, double endLength)
        {
            var dir = UnitTangent;
            _from -= dir * startLength;
            _to += dir * endLength;
        }

        /// <summary>
        /// 翻转直线方向（交换起点和终点）
        /// </summary>
        public void Flip() => (_from, _to) = (_to, _from);

        /// <summary>
        /// 计算两条直线的交点参数
        /// </summary>
        /// <param name="lineA">第一条直线</param>
        /// <param name="lineB">第二条直线</param>
        /// <param name="a">第一条直线上的交点参数</param>
        /// <param name="b">第二条直线上的交点参数</param>
        /// <returns>是否相交</returns>
        public static bool LineLineIntersection(Line lineA, Line lineB, out double a, out double b)
        {
            a = 0;
            b = 0;
            Vector3d p1 = new Vector3d(lineA._from);
            Vector3d d1 = lineA.Direction;
            Vector3d p2 = new Vector3d(lineB._from);
            Vector3d d2 = lineB.Direction;
            Vector3d w = p1 - p2;
            double d11 = Vector3d.DotProduct(d1, d1);
            double d12 = Vector3d.DotProduct(d1, d2);
            double d22 = Vector3d.DotProduct(d2, d2);
            double w1 = Vector3d.DotProduct(d1, w);
            double w2 = Vector3d.DotProduct(d2, w);
            double denom = d11 * d22 - d12 * d12;
            if (Math.Abs(denom) < GeometryMath.Epsilon) return false;
            a = (d12 * w2 - d22 * w1) / denom;
            b = (d11 * w2 - d12 * w1) / denom;
            return true;
        }

        /// <summary>
        /// 尝试在两点之间创建直线（两点距离需大于容差）
        /// </summary>
        /// <param name="start">起点</param>
        /// <param name="end">终点</param>
        /// <param name="line">输出直线</param>
        /// <param name="tolerance">容差</param>
        /// <returns>是否成功创建</returns>
        public static bool TryCreateBetweenPoints(Point3d start, Point3d end, out Line line, double tolerance = 0)
        {
            line = default;
            if (!start.IsValid || !end.IsValid) return false;
            double dist = start.DistanceTo(end);
            if (tolerance > 0 && dist < tolerance) return false;
            if (dist <= 0) return false;
            line = new Line(start, end);
            return true;
        }

        public static bool operator ==(Line a, Line b) => a._from == b._from && a._to == b._to;
        public static bool operator !=(Line a, Line b) => !(a == b);

        /// <summary>
        /// 判断两条直线是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较直线</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Line other, double epsilon) =>
            _from.EpsilonEquals(other._from, epsilon) && _to.EpsilonEquals(other._to, epsilon);

        public bool Equals(Line other) => this == other;
        public override bool Equals(object? obj) => obj is Line l && this == l;
        public override int GetHashCode() => HashCode.Combine(_from, _to);
        public override string ToString() => $"From={_from}, To={_to}";
    }
}
