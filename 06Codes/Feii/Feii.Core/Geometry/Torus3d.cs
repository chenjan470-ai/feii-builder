namespace Feii.Core.Geometry
{
    /// <summary>
    /// 圆环
    /// 参考 RhinoCommon 的 Torus 实现
    /// 由中心、轴方向、主半径和管半径定义
    /// </summary>
    public struct Torus3d : IEquatable<Torus3d>
    {
        private Point3d _center;
        private Vector3d _axis;
        private double _majorRadius;
        private double _minorRadius;

        /// <summary>圆环中心</summary>
        public Point3d Center { get => _center; set => _center = value; }

        /// <summary>轴方向（单位向量，垂直于圆环所在平面）</summary>
        public Vector3d Axis { get => _axis; set => _axis = value; }

        /// <summary>主半径（圆环中心轴到管截面中心的距离）</summary>
        public double MajorRadius { get => _majorRadius; set => _majorRadius = value; }

        /// <summary>管半径（管截面半径）</summary>
        public double MinorRadius { get => _minorRadius; set => _minorRadius = value; }

        /// <summary>圆环体积（2π²·R·r²）</summary>
        public double Volume => 2.0 * Math.PI * Math.PI * _majorRadius * _minorRadius * _minorRadius;

        /// <summary>圆环表面积（4π²·R·r）</summary>
        public double SurfaceArea => 4.0 * Math.PI * Math.PI * _majorRadius * _minorRadius;

        /// <summary>圆环是否有效</summary>
        public bool IsValid =>
            _center.IsValid && _axis.IsValid && _axis.IsUnitVector &&
            _majorRadius > 0 && _minorRadius > 0 && _minorRadius <= _majorRadius;

        /// <summary>
        /// 从中心、轴方向、主半径和管半径构造圆环
        /// </summary>
        /// <param name="center">圆环中心</param>
        /// <param name="axis">轴方向（会被单位化）</param>
        /// <param name="majorRadius">主半径</param>
        /// <param name="minorRadius">管半径</param>
        public Torus3d(Point3d center, Vector3d axis, double majorRadius, double minorRadius)
        {
            _center = center;
            _axis = axis;
            _axis.Unitize();
            _majorRadius = majorRadius;
            _minorRadius = minorRadius;
        }

        /// <summary>
        /// 判断点是否在圆环内
        /// 使用圆环的隐式方程：(R - sqrt(x²+y²))² + z² ≤ r²
        /// 在局部坐标系中计算
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>是否在圆环内</returns>
        public bool Contains(Point3d point)
        {
            if (!IsValid) return false;

            // 将点变换到圆环的局部坐标系
            Vector3d v = point - _center;

            // 计算沿轴方向的分量（局部z）
            double z = Vector3d.DotProduct(v, _axis);

            // 计算垂直于轴的平面上的分量
            Vector3d perp = v - _axis * z;
            double perpDist = perp.Length;

            // 圆环隐式方程：(R - perpDist)² + z² ≤ r²
            double d = _majorRadius - perpDist;
            return d * d + z * z <= _minorRadius * _minorRadius;
        }

        /// <summary>
        /// 计算圆环面上距离给定点最近的点
        /// 将点投影到圆环的主圆上，再沿管截面方向找到最近点
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>圆环面上最近的点</returns>
        public Point3d ClosestPoint(Point3d point)
        {
            if (!IsValid) return Point3d.Unset;

            Vector3d v = point - _center;

            // 计算沿轴方向的分量
            double z = Vector3d.DotProduct(v, _axis);

            // 计算垂直于轴的平面上的分量
            Vector3d perp = v - _axis * z;
            double perpDist = perp.Length;

            // 主圆上的最近点方向
            if (perpDist > Precision.Confusion)
            {
                // 主圆上的点
                Point3d mainCirclePoint = _center + perp * (_majorRadius / perpDist);

                // 从主圆点沿管截面方向到最近管面点
                Vector3d toPoint = point - mainCirclePoint;
                double dist = toPoint.Length;
                if (dist > Precision.Confusion)
                {
                    return mainCirclePoint + toPoint * (_minorRadius / dist);
                }
                else
                {
                    // 点在主圆上，沿任意径向方向
                    return mainCirclePoint + perp * (_minorRadius / perpDist);
                }
            }
            else
            {
                // 点在轴上，主圆上任意点等距
                // 选择XAxis方向
                Vector3d u;
                if (Math.Abs(_axis.X) < 0.9)
                    u = Vector3d.CrossProduct(_axis, Vector3d.XAxis);
                else
                    u = Vector3d.CrossProduct(_axis, Vector3d.YAxis);
                u.Unitize();

                Point3d mainCirclePoint = _center + u * _majorRadius;
                return mainCirclePoint + u * _minorRadius;
            }
        }

        /// <summary>
        /// 转换为轴对齐包围盒
        /// 圆环的包围盒范围：
        /// X/Y方向：R+r（考虑轴方向）
        /// Z方向：r（考虑轴方向）
        /// </summary>
        /// <returns>包围盒</returns>
        public BoundingBox ToBoundingBox()
        {
            if (!IsValid) return BoundingBox.Unset;

            // 构建圆环局部坐标系的两个正交轴
            Vector3d u, w;
            if (Math.Abs(_axis.X) < 0.9)
                u = Vector3d.CrossProduct(_axis, Vector3d.XAxis);
            else
                u = Vector3d.CrossProduct(_axis, Vector3d.YAxis);
            u.Unitize();
            w = Vector3d.CrossProduct(_axis, u);
            w.Unitize();

            // 圆环的包围盒范围由主半径+管半径决定
            double outerR = _majorRadius + _minorRadius;

            // 在u和w方向上的范围
            double uMin = 0, uMax = 0, wMin = 0, wMax = 0, zMin = 0, zMax = 0;

            // 采样主圆上的8个方向，计算管截面极值
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4.0;
                double cosA = Math.Cos(angle);
                double sinA = Math.Sin(angle);

                // 主圆上的中心点方向
                double cu = _majorRadius * cosA;
                double cw = _majorRadius * sinA;

                // 管截面在u和w方向上的极值
                uMin = Math.Min(uMin, cu - _minorRadius * Math.Abs(cosA));
                uMax = Math.Max(uMax, cu + _minorRadius * Math.Abs(cosA));
                wMin = Math.Min(wMin, cw - _minorRadius * Math.Abs(sinA));
                wMax = Math.Max(wMax, cw + _minorRadius * Math.Abs(sinA));
            }

            // Z方向（轴方向）的范围
            zMin = -_minorRadius;
            zMax = _minorRadius;

            // 简化：使用精确的包围盒
            // u方向极值：主圆在u方向的极值 ± 管半径
            // 对于标准圆环，u方向最大值 = R+r（当主圆点在u方向时）
            // 最小值 = -(R+r)（对称）
            uMin = -outerR; uMax = outerR;
            wMin = -outerR; wMax = outerR;

            // 转换到世界坐标
            Point3d min = _center + u * uMin + w * wMin + _axis * zMin;
            Point3d max = _center + u * uMax + w * wMax + _axis * zMax;

            // 需要正确计算AABB（轴对齐），不是OBB
            // 使用采样点方法
            Point3d[] corners = new Point3d[8];
            int idx = 0;
            for (int i = 0; i < 2; i++)
            {
                for (int j = 0; j < 2; j++)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        double uu = i == 0 ? -outerR : outerR;
                        double ww = j == 0 ? -outerR : outerR;
                        double zz = k == 0 ? -_minorRadius : _minorRadius;
                        corners[idx++] = _center + u * uu + w * ww + _axis * zz;
                    }
                }
            }

            return new BoundingBox(corners.AsSpan());
        }

        /// <summary>
        /// 在参数(u,v)处求圆环面上的点
        /// </summary>
        /// <param name="u">主角度参数（弧度，0~2π，绕主轴旋转）</param>
        /// <param name="v">次角度参数（弧度，0~2π，绕管截面旋转）</param>
        /// <returns>圆环面上的点</returns>
        public Point3d PointAt(double u, double v)
        {
            if (!IsValid) return Point3d.Unset;

            // 构建局部坐标系
            Vector3d uAxis, wAxis;
            if (Math.Abs(_axis.X) < 0.9)
                uAxis = Vector3d.CrossProduct(_axis, Vector3d.XAxis);
            else
                uAxis = Vector3d.CrossProduct(_axis, Vector3d.YAxis);
            uAxis.Unitize();
            wAxis = Vector3d.CrossProduct(_axis, uAxis);
            wAxis.Unitize();

            // 主圆上的管截面中心
            double r = _majorRadius + _minorRadius * Math.Cos(v);
            double x = r * Math.Cos(u);
            double y = r * Math.Sin(u);
            double z = _minorRadius * Math.Sin(v);

            return _center + uAxis * x + wAxis * y + _axis * z;
        }

        /// <summary>
        /// 在参数(u,v)处求圆环面的法向量
        /// </summary>
        /// <param name="u">主角度参数（弧度，0~2π，绕主轴旋转）</param>
        /// <param name="v">次角度参数（弧度，0~2π，绕管截面旋转）</param>
        /// <returns>法向量（单位向量）</returns>
        public Vector3d NormalAt(double u, double v)
        {
            if (!IsValid) return Vector3d.Unset;

            // 构建局部坐标系
            Vector3d uAxis, wAxis;
            if (Math.Abs(_axis.X) < 0.9)
                uAxis = Vector3d.CrossProduct(_axis, Vector3d.XAxis);
            else
                uAxis = Vector3d.CrossProduct(_axis, Vector3d.YAxis);
            uAxis.Unitize();
            wAxis = Vector3d.CrossProduct(_axis, uAxis);
            wAxis.Unitize();

            // 管截面中心方向（从主圆中心指向管截面中心）
            Vector3d mainCircleDir = uAxis * Math.Cos(u) + wAxis * Math.Sin(u);

            // 法向量 = 从管截面中心指向面点的方向
            Vector3d normal = mainCircleDir * Math.Cos(v) + _axis * Math.Sin(v);
            normal.Unitize();

            return normal;
        }

        public static bool operator ==(Torus3d a, Torus3d b) =>
            a._center == b._center && a._axis == b._axis &&
            a._majorRadius == b._majorRadius && a._minorRadius == b._minorRadius;

        public static bool operator !=(Torus3d a, Torus3d b) => !(a == b);

        public bool Equals(Torus3d other) => this == other;
        public override bool Equals(object? obj) => obj is Torus3d t && this == t;
        public override int GetHashCode() => HashCode.Combine(_center, _axis, _majorRadius, _minorRadius);
        public override string ToString() => IsValid
            ? $"Torus3d(Center={_center}, R={_majorRadius:F6}, r={_minorRadius:F6})"
            : "Torus3d(Invalid)";

        /// <summary>
        /// 判断圆环是否位于给定平面上
        /// 圆环位于平面上的条件：轴方向平行于平面法线，且中心在平面上
        /// </summary>
        /// <param name="plane">参考平面</param>
        /// <param name="tolerance">容差（默认使用 DistanceEpsilon）</param>
        /// <returns>是否位于平面上</returns>
        public bool IsInPlane(Plane plane, double tolerance = -1)
        {
            if (tolerance < 0)
                tolerance = GeometryMath.DistanceEpsilon;

            // 轴方向必须平行于平面法线
            double dot = Math.Abs(Vector3d.DotProduct(_axis, plane.ZAxis));
            if (dot < 1.0 - GeometryMath.AngleEpsilonRadians)
                return false;

            // 中心必须在平面上
            double dist = plane.DistanceTo(_center);
            return Math.Abs(dist) <= tolerance;
        }
    }
}
