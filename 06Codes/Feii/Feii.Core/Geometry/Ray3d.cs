namespace Feii.Core.Geometry
{
    /// <summary>
    /// 三维射线
    /// 对标 Rhino.Geometry.Ray3d
    /// 由起点和方向定义的半无限射线
    /// </summary>
    public struct Ray3d : IEquatable<Ray3d>
    {
        private Point3d _position;
        private Vector3d _direction;
        private double _startWidth;
        private double _endWidth;

        /// <summary>射线起点</summary>
        public Point3d Position { get => _position; set => _position = value; }

        /// <summary>射线起点（Position 的别名）</summary>
        public Point3d Origin { get => _position; set => _position = value; }

        /// <summary>射线方向（单位向量）</summary>
        public Vector3d Direction { get => _direction; set => _direction = value; }

        /// <summary>
        /// 起点线宽（世界单位或像素，由调用方约定）
        /// <para>0 表示未指定，使用渲染器默认线宽。</para>
        /// </summary>
        public double StartWidth { get => _startWidth; set => _startWidth = value; }

        /// <summary>
        /// 远端线宽（用于沿射线方向渐变线宽；半无限射线无终点，仅在裁剪范围内有效）
        /// </summary>
        public double EndWidth { get => _endWidth; set => _endWidth = value; }

        /// <summary>
        /// 是否为均匀线宽
        /// </summary>
        public bool IsUniformWidth => Math.Abs(_startWidth - _endWidth) < double.Epsilon;

        /// <summary>
        /// 获取参数 t 处的线宽（t>=0，0=起点）
        /// </summary>
        /// <param name="t">沿射线方向的距离参数</param>
        /// <returns>该位置的线宽</returns>
        public double GetWidthAt(double t)
        {
            t = Math.Max(0.0, t);
            return _startWidth + (_endWidth - _startWidth) * Math.Min(t, 1.0);
        }

        /// <summary>
        /// 射线是否有效（起点有效且方向为单位向量）
        /// </summary>
        public bool IsValid => _position.IsValid && _direction.IsValid && _direction.IsUnitVector;

        /// <summary>
        /// 从起点和方向构造射线
        /// </summary>
        /// <param name="position">射线起点</param>
        /// <param name="direction">射线方向（会被单位化）</param>
        public Ray3d(Point3d position, Vector3d direction)
        {
            _position = position;
            _direction = direction;
            _direction.Unitize();
            _startWidth = 0;
            _endWidth = 0;
        }

        /// <summary>
        /// 从 Line 构造射线（起点为 Line.From，方向为 Line.UnitTangent）
        /// </summary>
        /// <param name="line">源直线</param>
        public Ray3d(Line line)
        {
            _position = line.From;
            _direction = line.UnitTangent;
            _startWidth = 0;
            _endWidth = 0;
        }

        /// <summary>
        /// 从起点、方向和均匀线宽构造射线
        /// </summary>
        /// <param name="position">射线起点</param>
        /// <param name="direction">射线方向（会被单位化）</param>
        /// <param name="width">均匀线宽</param>
        public Ray3d(Point3d position, Vector3d direction, double width)
        {
            _position = position;
            _direction = direction;
            _direction.Unitize();
            _startWidth = width;
            _endWidth = width;
        }

        /// <summary>
        /// 在参数t处求点（t>=0，t=0为起点）
        /// </summary>
        /// <param name="t">沿射线方向的距离参数</param>
        /// <returns>参数处的点</returns>
        public Point3d PointAt(double t) => _position + t * _direction;

        /// <summary>
        /// 最近点到射线的距离
        /// </summary>
        /// <param name="point">目标点</param>
        /// <returns>点到射线的最短距离</returns>
        public double DistanceTo(Point3d point)
        {
            Vector3d op = point - _position;
            double t = Vector3d.DotProduct(op, _direction);

            if (t < 0)
                return point.DistanceTo(_position); // 点在射线起点之前

            Point3d closest = _position + _direction * t;
            return point.DistanceTo(closest);
        }

        /// <summary>
        /// 射线上距目标点最近的点
        /// </summary>
        /// <param name="point">目标点</param>
        /// <returns>射线上距目标点最近的点</returns>
        public Point3d ClosestPointTo(Point3d point)
        {
            Vector3d op = point - _position;
            double t = Vector3d.DotProduct(op, _direction);

            if (t < 0)
                return _position;

            return _position + _direction * t;
        }

        /// <summary>
        /// 反转射线（起点不变，方向反转）
        /// </summary>
        /// <returns>方向反转的新射线</returns>
        public Ray3d Reverse()
        {
            return new Ray3d(_position, -_direction);
        }

        /// <summary>
        /// 应用变换矩阵（原地修改）
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        public void Transform(Transform xform)
        {
            _position.Transform(xform);
            _direction.Transform(xform);
            _direction.Unitize();
        }

        /// <summary>
        /// 变换射线（返回新实例）
        /// 向量变换：只应用旋转/缩放，不应用平移
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        /// <returns>变换后的新射线</returns>
        public Ray3d TransformTo(Transform xform)
        {
            var newOrigin = xform * _position;
            // 向量变换：只应用旋转/缩放，不应用平移
            var originAtZero = Point3d.Origin;
            var transformedZero = xform * originAtZero;
            var dirAsPoint = originAtZero + _direction;
            var transformedDirPoint = xform * dirAsPoint;
            var newDir = transformedDirPoint - transformedZero;
            return new Ray3d(newOrigin, newDir);
        }

        /// <summary>
        /// 射线与平面求交
        /// </summary>
        /// <param name="plane">目标平面</param>
        /// <param name="point">交点</param>
        /// <returns>是否相交（t>=0时相交）</returns>
        public bool IntersectWithPlane(Plane plane, out Point3d point)
        {
            point = default;
            double denom = Vector3d.DotProduct(_direction, plane.ZAxis);
            if (Math.Abs(denom) < GeometryMath.Epsilon) return false;
            double t = Vector3d.DotProduct(plane.Origin - _position, plane.ZAxis) / denom;
            if (t < 0) return false;
            point = PointAt(t);
            return true;
        }

        /// <summary>
        /// 射线与平面求交（返回距离参数和交点）
        /// </summary>
        /// <param name="plane">目标平面</param>
        /// <param name="distance">交点沿射线的距离参数</param>
        /// <param name="intersectionPoint">交点</param>
        /// <returns>是否相交</returns>
        public bool Intersects(Plane plane, out double distance, out Point3d intersectionPoint)
        {
            distance = 0;
            intersectionPoint = Point3d.Origin;

            double denom = Vector3d.DotProduct(_direction, plane.ZAxis);
            if (Math.Abs(denom) < Precision.Confusion)
                return false; // 射线与平面平行

            double t = -(Vector3d.DotProduct(_position - plane.Origin, plane.ZAxis)) / denom;
            if (t < 0)
                return false; // 相交点在射线起点之前

            distance = t;
            intersectionPoint = _position + _direction * t;
            return true;
        }

        /// <summary>
        /// 射线-三角形相交（Möller-Trumbore 算法）
        /// </summary>
        /// <param name="v0">三角形顶点0</param>
        /// <param name="v1">三角形顶点1</param>
        /// <param name="v2">三角形顶点2</param>
        /// <param name="distance">交点沿射线的距离参数</param>
        /// <param name="intersectionPoint">交点</param>
        /// <returns>是否相交</returns>
        public bool IntersectsTriangle(Point3d v0, Point3d v1, Point3d v2, out double distance, out Point3d intersectionPoint)
        {
            return RobustPredicates.RayTriangleIntersection(_position, _direction, v0, v1, v2, out distance, out intersectionPoint);
        }

        /// <summary>
        /// 射线与球体求交
        /// </summary>
        /// <param name="sphere">目标球体</param>
        /// <param name="t1">第一个交点的射线参数</param>
        /// <param name="t2">第二个交点的射线参数</param>
        /// <returns>是否相交</returns>
        public bool IntersectWithSphere(Sphere sphere, out double t1, out double t2)
        {
            t1 = double.NaN;
            t2 = double.NaN;
            if (!sphere.IsValid) return false;
            Vector3d oc = _position - sphere.Center;
            double a = Vector3d.DotProduct(_direction, _direction);
            double b = 2.0 * Vector3d.DotProduct(oc, _direction);
            double c = Vector3d.DotProduct(oc, oc) - sphere.Radius * sphere.Radius;
            double disc = b * b - 4.0 * a * c;
            if (disc < 0) return false;
            double sqrtDisc = Math.Sqrt(disc);
            t1 = (-b - sqrtDisc) / (2.0 * a);
            t2 = (-b + sqrtDisc) / (2.0 * a);
            return t2 >= 0;
        }

        /// <summary>
        /// 射线与轴对齐包围盒求交（slab方法）
        /// </summary>
        /// <param name="box">目标包围盒</param>
        /// <param name="tNear">进入包围盒的射线参数</param>
        /// <param name="tFar">离开包围盒的射线参数</param>
        /// <returns>是否相交</returns>
        public bool IntersectWithBoundingBox(BoundingBox box, out double tNear, out double tFar)
        {
            tNear = 0.0;
            tFar = double.MaxValue;
            if (!box.IsValid) return false;
            double[] minC = [box.Min.X, box.Min.Y, box.Min.Z];
            double[] maxC = [box.Max.X, box.Max.Y, box.Max.Z];
            double[] orig = [_position.X, _position.Y, _position.Z];
            double[] dir = [_direction.X, _direction.Y, _direction.Z];
            for (int i = 0; i < 3; i++)
            {
                if (Math.Abs(dir[i]) < GeometryMath.Epsilon)
                {
                    if (orig[i] < minC[i] || orig[i] > maxC[i]) return false;
                }
                else
                {
                    double invD = 1.0 / dir[i];
                    double t0 = (minC[i] - orig[i]) * invD;
                    double t1 = (maxC[i] - orig[i]) * invD;
                    if (t0 > t1) (t0, t1) = (t1, t0);
                    if (t0 > tNear) tNear = t0;
                    if (t1 < tFar) tFar = t1;
                    if (tNear > tFar) return false;
                    if (tFar < 0) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 射线与圆求交
        /// </summary>
        /// <param name="circle">目标圆</param>
        /// <param name="t1">第一个交点的射线参数</param>
        /// <param name="t2">第二个交点的射线参数</param>
        /// <returns>是否相交</returns>
        public bool IntersectWithCircle(Circle circle, out double t1, out double t2)
        {
            t1 = double.NaN;
            t2 = double.NaN;
            if (!circle.IsValid) return false;
            // 先与圆所在平面求交
            if (!IntersectWithPlane(circle.Plane, out Point3d hitPoint)) return false;
            // 计算交点到圆心的距离
            double dist = hitPoint.DistanceTo(circle.Center);
            if (dist > circle.Radius + Precision.Confusion) return false;
            // 交点在圆上或圆内
            double t = Vector3d.DotProduct(hitPoint - _position, _direction);
            t1 = t;
            t2 = t;
            return true;
        }

        public static bool operator ==(Ray3d a, Ray3d b) =>
            a._position == b._position
            && a._direction == b._direction
            && a._startWidth.Equals(b._startWidth)
            && a._endWidth.Equals(b._endWidth);
        public static bool operator !=(Ray3d a, Ray3d b) => !(a == b);

        public bool Equals(Ray3d other) => this == other;
        public override bool Equals(object? obj) => obj is Ray3d r && this == r;
        public override int GetHashCode() => HashCode.Combine(_position, _direction, _startWidth, _endWidth);
        public override string ToString() => $"Position={_position}, Direction={_direction}";
    }
}
