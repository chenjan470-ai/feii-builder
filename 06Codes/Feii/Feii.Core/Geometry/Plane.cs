namespace Feii.Core.Geometry
{
    /// <summary>
    /// 平面
    /// 对标 Rhino.Geometry.Plane
    /// 由原点和三个正交轴定义
    /// </summary>
    public struct Plane : IEquatable<Plane>
    {
        private Point3d _origin;
        private Vector3d _xAxis;
        private Vector3d _yAxis;
        private Vector3d _zAxis;

        /// <summary>世界XY平面</summary>
        public static Plane WorldXY => new(Point3d.Origin, Vector3d.XAxis, Vector3d.YAxis, Vector3d.ZAxis);

        /// <summary>世界YZ平面</summary>
        public static Plane WorldYZ => new(Point3d.Origin, Vector3d.YAxis, Vector3d.ZAxis, Vector3d.XAxis);

        /// <summary>世界ZX平面</summary>
        public static Plane WorldZX => new(Point3d.Origin, Vector3d.ZAxis, Vector3d.XAxis, Vector3d.YAxis);

        /// <summary>未设置值</summary>
        public static Plane Unset => new(Point3d.Unset, Vector3d.Unset, Vector3d.Unset, Vector3d.Unset);

        /// <summary>平面原点</summary>
        public Point3d Origin { get => _origin; set => _origin = value; }

        /// <summary>平面X轴</summary>
        public Vector3d XAxis { get => _xAxis; set => _xAxis = value; }

        /// <summary>平面Y轴</summary>
        public Vector3d YAxis { get => _yAxis; set => _yAxis = value; }

        /// <summary>平面Z轴（法向量）</summary>
        public Vector3d ZAxis { get => _zAxis; set => _zAxis = value; }

        /// <summary>平面是否有效</summary>
        public bool IsValid => _origin.IsValid && _xAxis.IsValid && _yAxis.IsValid && _zAxis.IsValid &&
                               _xAxis.IsUnitVector && _yAxis.IsUnitVector && _zAxis.IsUnitVector;

        /// <summary>
        /// 从原点和两个轴构造平面（Z轴由叉积计算）
        /// </summary>
        /// <param name="origin">原点</param>
        /// <param name="xAxis">X轴方向</param>
        /// <param name="yAxis">Y轴方向</param>
        public Plane(Point3d origin, Vector3d xAxis, Vector3d yAxis)
        {
            _origin = origin;
            _xAxis = xAxis;
            _yAxis = yAxis;
            _zAxis = Vector3d.CrossProduct(xAxis, yAxis);
            _zAxis.Unitize();
        }

        /// <summary>
        /// 从原点和三个轴构造平面
        /// </summary>
        /// <param name="origin">原点</param>
        /// <param name="xAxis">X轴方向</param>
        /// <param name="yAxis">Y轴方向</param>
        /// <param name="zAxis">Z轴方向</param>
        public Plane(Point3d origin, Vector3d xAxis, Vector3d yAxis, Vector3d zAxis)
        {
            _origin = origin;
            _xAxis = xAxis;
            _yAxis = yAxis;
            _zAxis = zAxis;
        }

        /// <summary>
        /// 从原点和法向量构造平面
        /// </summary>
        /// <param name="origin">原点</param>
        /// <param name="normal">法向量</param>
        public Plane(Point3d origin, Vector3d normal)
        {
            _origin = origin;
            _zAxis = normal;
            _zAxis.Unitize();
            // 使用投影法推导XAxis：将参考向量投影到平面上，确保XAxis方向直观
            // 当normal=ZAxis时，XAxis=世界X轴，YAxis=世界Y轴（而非反转）
            var refVector = new Vector3d(1, 0, 0);
            if (Math.Abs(Vector3d.DotProduct(refVector, _zAxis)) > 0.99)
                refVector = new Vector3d(0, 1, 0);
            // 投影：去掉refVector在法向量方向的分量，得到平面内的方向
            _xAxis = refVector - _zAxis * Vector3d.DotProduct(refVector, _zAxis);
            _xAxis.Unitize();
            _yAxis = Vector3d.CrossProduct(_zAxis, _xAxis);
            _yAxis.Unitize();
        }

        /// <summary>
        /// 从三点构造平面
        /// </summary>
        /// <param name="a">第一点（原点）</param>
        /// <param name="b">第二点（确定X轴方向）</param>
        /// <param name="c">第三点（确定平面）</param>
        public Plane(Point3d a, Point3d b, Point3d c)
        {
            _origin = a;
            _xAxis = b - a;
            _xAxis.Unitize();
            _zAxis = Vector3d.CrossProduct(_xAxis, c - a);
            _zAxis.Unitize();
            _yAxis = Vector3d.CrossProduct(_zAxis, _xAxis);
            _yAxis.Unitize();
        }

        /// <summary>
        /// 在平面参数(u,v)处求点
        /// </summary>
        /// <param name="u">X轴方向参数</param>
        /// <param name="v">Y轴方向参数</param>
        /// <returns>平面上的点</returns>
        public Point3d PointAt(double u, double v) => _origin + _xAxis * u + _yAxis * v;

        /// <summary>
        /// 在平面参数(u,v,w)处求点
        /// </summary>
        /// <param name="u">X轴方向参数</param>
        /// <param name="v">Y轴方向参数</param>
        /// <param name="w">Z轴方向参数</param>
        /// <returns>空间点</returns>
        public Point3d PointAt(double u, double v, double w) => _origin + _xAxis * u + _yAxis * v + _zAxis * w;

        /// <summary>
        /// 计算平面上距离给定点最近的点
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>平面上最近的点</returns>
        public Point3d ClosestPointTo(Point3d point)
        {
            Vector3d v = point - _origin;
            double u = Vector3d.DotProduct(v, _xAxis);
            double vv = Vector3d.DotProduct(v, _yAxis);
            return PointAt(u, vv);
        }

        /// <summary>
        /// 计算点到平面的距离
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>距离值</returns>
        public double DistanceTo(Point3d point) => Math.Abs(Vector3d.DotProduct(point - _origin, _zAxis));

        /// <summary>
        /// 翻转平面法向量
        /// </summary>
        /// <returns>是否成功</returns>
        public bool Flip() { _zAxis = -_zAxis; (_xAxis, _yAxis) = (_yAxis, _xAxis); return true; }

        /// <summary>
        /// 应用变换矩阵
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        public void Transform(Transform xform) { _origin.Transform(xform); _xAxis.Transform(xform); _yAxis.Transform(xform); _zAxis.Transform(xform); }

        public static bool operator ==(Plane a, Plane b) => a._origin == b._origin && a._xAxis == b._xAxis && a._yAxis == b._yAxis && a._zAxis == b._zAxis;
        public static bool operator !=(Plane a, Plane b) => !(a == b);

        public bool Equals(Plane other) => this == other;
        public override bool Equals(object? obj) => obj is Plane p && this == p;
        public override int GetHashCode() => HashCode.Combine(_origin, _xAxis, _yAxis, _zAxis);
        public override string ToString() => $"Origin={_origin}, XAxis={_xAxis}, YAxis={_yAxis}, ZAxis={_zAxis}";

        /// <summary>
        /// 获取平面方程 Ax + By + Cz + D = 0 的系数
        /// (A,B,C) 为单位法向量，D = -法向量·原点
        /// </summary>
        public (double A, double B, double C, double D) GetPlaneEquation()
        {
            double d = -Vector3d.DotProduct(_zAxis, new Vector3d(_origin.X, _origin.Y, _origin.Z));
            return (_zAxis.X, _zAxis.Y, _zAxis.Z, d);
        }

        /// <summary>
        /// 将3D点重新映射到平面参数空间
        /// 返回 (u, v, w) 其中 w 为点到平面的有符号距离
        /// </summary>
        public (double u, double v, double w) RemapToPlaneSpace(Point3d point)
        {
            Vector3d v = point - _origin;
            double u = Vector3d.DotProduct(v, _xAxis);
            double vv = Vector3d.DotProduct(v, _yAxis);
            double w = Vector3d.DotProduct(v, _zAxis);
            return (u, vv, w);
        }

        /// <summary>
        /// 判断两个平面是否共面（平行且距离为零）
        /// </summary>
        public static bool IsCoplanar(Plane a, Plane b, double tolerance = -1)
        {
            if (tolerance < 0) tolerance = Precision.Confusion;
            // 法向量必须平行
            Vector3d cross = Vector3d.CrossProduct(a._zAxis, b._zAxis);
            if (cross.Length > tolerance) return false;
            // 原点距离必须为零（b的原点到a平面的距离）
            return a.DistanceTo(b._origin) < tolerance;
        }

        /// <summary>
        /// 平面绕指定轴旋转指定角度
        /// 旋转原点和三个轴向量，使用 Matrix3x3.Rotation 构造旋转矩阵
        /// </summary>
        /// <param name="angleRadians">旋转角度（弧度）</param>
        /// <param name="axis">旋转轴方向（不需要单位化）</param>
        public void Rotate(double angleRadians, Vector3d axis)
        {
            Matrix3x3 rot = Matrix3x3.Rotation(angleRadians, axis);
            // 旋转原点：将原点视为从坐标原点出发的向量进行旋转
            Vector3d originVec = new(_origin.X, _origin.Y, _origin.Z);
            Vector3d rotatedOrigin = rot * originVec;
            _origin = new Point3d(rotatedOrigin.X, rotatedOrigin.Y, rotatedOrigin.Z);
            // 旋转三个轴向量
            _xAxis = rot * _xAxis;
            _yAxis = rot * _yAxis;
            _zAxis = rot * _zAxis;
        }

        /// <summary>
        /// 安全构造平面，处理法向量接近零的情况
        /// 对输入方向进行单位化、正交化，确保生成有效的右手正交坐标系
        /// </summary>
        /// <param name="origin">平面原点</param>
        /// <param name="xDirection">X轴方向（不需要单位化）</param>
        /// <param name="yDirection">Y轴方向（不需要单位化）</param>
        /// <returns>构造好的平面；若输入方向为零或平行则返回 Unset</returns>
        public static Plane CreateFromFrame(Point3d origin, Vector3d xDirection, Vector3d yDirection)
        {
            // 单位化X轴方向
            Vector3d xAxis = xDirection;
            if (!xAxis.Unitize()) return Unset;

            // 单位化Y轴方向
            Vector3d yAxis = yDirection;
            if (!yAxis.Unitize()) return Unset;

            // 计算法向量 zAxis = xDirection × yDirection
            Vector3d zAxis = Vector3d.CrossProduct(xAxis, yAxis);
            if (zAxis.Length < Precision.Confusion) return Unset;

            // 正交化：确保三轴构成右手正交系
            zAxis.Unitize();
            // 重新计算Y轴 = Z × X，保证与X和Z都正交
            yAxis = Vector3d.CrossProduct(zAxis, xAxis);
            yAxis.Unitize();

            return new Plane(origin, xAxis, yAxis, zAxis);
        }

        /// <summary>
        /// 将平面延伸至包围盒边界
        /// 将平面原点移动到包围盒中心在平面上的投影点，使平面"穿过"包围盒
        /// </summary>
        /// <param name="box">目标包围盒</param>
        /// <returns>是否成功；包围盒无效时返回 false</returns>
        public bool ExtendThroughBox(BoundingBox box)
        {
            if (!box.IsValid) return false;

            // 计算包围盒中心在平面上的投影点
            Point3d boxCenter = box.Center;
            Point3d projected = ClosestPointTo(boxCenter);

            // 将原点移动到投影点，保持轴方向不变
            _origin = projected;
            return true;
        }
    }
}
