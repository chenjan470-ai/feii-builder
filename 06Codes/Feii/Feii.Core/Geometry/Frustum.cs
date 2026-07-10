namespace Feii.Core.Geometry
{
    /// <summary>
    /// 视锥体
    /// 参考 Blender 和 Open3D 的视锥体实现
    /// 由6个裁剪面定义的截头锥体，用于视口裁剪和可见性检测
    /// </summary>
    public struct Frustum : IEquatable<Frustum>
    {
        /// <summary>裁剪面索引：左</summary>
        public const int LeftPlane = 0;
        /// <summary>裁剪面索引：右</summary>
        public const int RightPlane = 1;
        /// <summary>裁剪面索引：下</summary>
        public const int BottomPlane = 2;
        /// <summary>裁剪面索引：上</summary>
        public const int TopPlane = 3;
        /// <summary>裁剪面索引：近</summary>
        public const int NearPlane = 4;
        /// <summary>裁剪面索引：远</summary>
        public const int FarPlane = 5;

        private Plane _left;
        private Plane _right;
        private Plane _bottom;
        private Plane _top;
        private Plane _near;
        private Plane _far;

        /// <summary>6个裁剪面数组（顺序：Left, Right, Bottom, Top, Near, Far）</summary>
        public Plane[] Planes
        {
            get => new Plane[] { _left, _right, _bottom, _top, _near, _far };
            set
            {
                if (value == null || value.Length != 6)
                    throw new System.ArgumentException("裁剪面数组必须包含6个元素");
                _left = value[0]; _right = value[1]; _bottom = value[2];
                _top = value[3]; _near = value[4]; _far = value[5];
            }
        }

        /// <summary>左裁剪面</summary>
        public Plane Left { get => _left; set => _left = value; }
        /// <summary>右裁剪面</summary>
        public Plane Right { get => _right; set => _right = value; }
        /// <summary>下裁剪面</summary>
        public Plane Bottom { get => _bottom; set => _bottom = value; }
        /// <summary>上裁剪面</summary>
        public Plane Top { get => _top; set => _top = value; }
        /// <summary>近裁剪面</summary>
        public Plane Near { get => _near; set => _near = value; }
        /// <summary>远裁剪面</summary>
        public Plane Far { get => _far; set => _far = value; }

        /// <summary>视锥体是否有效（所有裁剪面均有效）</summary>
        public bool IsValid => _left.IsValid && _right.IsValid && _bottom.IsValid &&
                               _top.IsValid && _near.IsValid && _far.IsValid;

        /// <summary>
        /// 从6个裁剪面构造视锥体
        /// </summary>
        /// <param name="left">左裁剪面</param>
        /// <param name="right">右裁剪面</param>
        /// <param name="bottom">下裁剪面</param>
        /// <param name="top">上裁剪面</param>
        /// <param name="near">近裁剪面</param>
        /// <param name="far">远裁剪面</param>
        public Frustum(Plane left, Plane right, Plane bottom, Plane top, Plane near, Plane far)
        {
            _left = left; _right = right; _bottom = bottom;
            _top = top; _near = near; _far = far;
        }

        /// <summary>
        /// 从视角投影矩阵（ViewProjection Matrix）提取裁剪面构造视锥体
        /// 裁剪面法向量指向视锥体内部
        /// </summary>
        /// <param name="viewProjection">视角投影组合矩阵（4×4）</param>
        /// <param name="useReverseZ">是否使用Reverse-Z深度模式（近面和远面提取公式互换）</param>
        public Frustum(Transform viewProjection, bool useReverseZ = false)
        {
            // 从 ViewProjection 矩阵提取裁剪面
            // 裁剪面方程：ax + by + cz + d = 0
            // 法向量指向视锥体内部（即视点侧为正半空间）
            _left = ExtractPlane(viewProjection, 0, useReverseZ);
            _right = ExtractPlane(viewProjection, 1, useReverseZ);
            _bottom = ExtractPlane(viewProjection, 2, useReverseZ);
            _top = ExtractPlane(viewProjection, 3, useReverseZ);
            _near = ExtractPlane(viewProjection, 4, useReverseZ);
            _far = ExtractPlane(viewProjection, 5, useReverseZ);
        }

        /// <summary>
        /// 从相机参数构造视锥体
        /// </summary>
        /// <param name="position">相机位置</param>
        /// <param name="direction">相机前方向（单位向量）</param>
        /// <param name="up">相机上方向（单位向量）</param>
        /// <param name="fovY">垂直视场角（弧度）</param>
        /// <param name="aspect">宽高比</param>
        /// <param name="nearDistance">近裁剪面距离</param>
        /// <param name="farDistance">远裁剪面距离</param>
        public Frustum(Point3d position, Vector3d direction, Vector3d up,
            double fovY, double aspect, double nearDistance, double farDistance)
        {
            // 计算相机坐标系
            Vector3d zAxis = -direction; // 视锥体法向量指向内部（朝视点方向）
            zAxis.Unitize();
            Vector3d xAxis = Vector3d.CrossProduct(up, zAxis);
            xAxis.Unitize();
            Vector3d yAxis = Vector3d.CrossProduct(zAxis, xAxis);
            yAxis.Unitize();

            // 计算近远裁剪面上的半宽半高
            double tanHalfFov = Math.Tan(fovY * 0.5);
            double nearH = tanHalfFov * nearDistance;
            double nearW = nearH * aspect;
            double farH = tanHalfFov * farDistance;
            double farW = farH * aspect;

            // 近远裁剪面中心
            Point3d nearCenter = position - zAxis * nearDistance;
            Point3d farCenter = position - zAxis * farDistance;

            // 近裁剪面：法向量指向视锥体内部（即观察方向 = -zAxis方向）
            _near = new Plane(nearCenter, -zAxis);
            // 远裁剪面：法向量指向视锥体内部（即朝视点方向 = zAxis方向）
            _far = new Plane(farCenter, zAxis);

            // 四个侧裁剪面
            // 左裁剪面：从近面左端到远面左端
            Point3d nearLeft = nearCenter - xAxis * nearW;
            Point3d farLeft = farCenter - xAxis * farW;
            Vector3d leftNormal = Vector3d.CrossProduct(farLeft - nearLeft, yAxis);
            leftNormal.Unitize();
            _left = new Plane(position, leftNormal);

            // 右裁剪面
            Point3d nearRight = nearCenter + xAxis * nearW;
            Point3d farRight = farCenter + xAxis * farW;
            Vector3d rightNormal = Vector3d.CrossProduct(yAxis, farRight - nearRight);
            rightNormal.Unitize();
            _right = new Plane(position, rightNormal);

            // 下裁剪面：法向量指向上方（视锥体内部）
            Point3d nearBottom = nearCenter - yAxis * nearH;
            Point3d farBottom = farCenter - yAxis * farH;
            Vector3d bottomNormal = Vector3d.CrossProduct(xAxis, farBottom - nearBottom);
            bottomNormal.Unitize();
            _bottom = new Plane(position, bottomNormal);

            // 上裁剪面：法向量指向下方（视锥体内部）
            Point3d nearTop = nearCenter + yAxis * nearH;
            Point3d farTop = farCenter + yAxis * farH;
            Vector3d topNormal = Vector3d.CrossProduct(farTop - nearTop, xAxis);
            topNormal.Unitize();
            _top = new Plane(position, topNormal);
        }

        /// <summary>
        /// 从 ViewProjection 矩阵提取指定裁剪面
        /// <para>使用 Gribb/Hartmann 行提取法，适用于 P*V 列向量约定（clip = P*V*world）。</para>
        /// <para>左 = row3+row0, 右 = row3-row0, 下 = row3+row1, 上 = row3-row1</para>
        /// <para>标准Z近面 = row2, 远面 = row3-row2</para>
        /// <para>Reverse-Z近面 = row3-row2, 远面 = row2（近远面公式互换）</para>
        /// </summary>
        private static Plane ExtractPlane(Transform m, int planeIndex, bool useReverseZ)
        {
            double a, b, c, d;

            switch (planeIndex)
            {
                case 0: // 左：row3 + row0
                    a = m[3, 0] + m[0, 0];
                    b = m[3, 1] + m[0, 1];
                    c = m[3, 2] + m[0, 2];
                    d = m[3, 3] + m[0, 3];
                    break;
                case 1: // 右：row3 - row0
                    a = m[3, 0] - m[0, 0];
                    b = m[3, 1] - m[0, 1];
                    c = m[3, 2] - m[0, 2];
                    d = m[3, 3] - m[0, 3];
                    break;
                case 2: // 下：row3 + row1
                    a = m[3, 0] + m[1, 0];
                    b = m[3, 1] + m[1, 1];
                    c = m[3, 2] + m[1, 2];
                    d = m[3, 3] + m[1, 3];
                    break;
                case 3: // 上：row3 - row1
                    a = m[3, 0] - m[1, 0];
                    b = m[3, 1] - m[1, 1];
                    c = m[3, 2] - m[1, 2];
                    d = m[3, 3] - m[1, 3];
                    break;
                case 4: // 近面
                    if (useReverseZ)
                    {
                        // Reverse-Z：z_ndc=1 对应近面 → row3-row2
                        a = m[3, 0] - m[2, 0];
                        b = m[3, 1] - m[2, 1];
                        c = m[3, 2] - m[2, 2];
                        d = m[3, 3] - m[2, 3];
                    }
                    else
                    {
                        // 标准Z：z_ndc=0 对应近面 → row2
                        a = m[2, 0];
                        b = m[2, 1];
                        c = m[2, 2];
                        d = m[2, 3];
                    }
                    break;
                case 5: // 远面
                    if (useReverseZ)
                    {
                        // Reverse-Z：z_ndc=0 对应远面 → row2
                        a = m[2, 0];
                        b = m[2, 1];
                        c = m[2, 2];
                        d = m[2, 3];
                    }
                    else
                    {
                        // 标准Z：z_ndc=1 对应远面 → row3-row2
                        a = m[3, 0] - m[2, 0];
                        b = m[3, 1] - m[2, 1];
                        c = m[3, 2] - m[2, 2];
                        d = m[3, 3] - m[2, 3];
                    }
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(planeIndex));
            }

            // 归一化裁剪面方程
            double len = Math.Sqrt(a * a + b * b + c * c);
            if (len > 0.0)
            {
                double inv = 1.0 / len;
                a *= inv; b *= inv; c *= inv; d *= inv;
            }

            return new Plane(new Point3d(a * -d, b * -d, c * -d), new Vector3d(a, b, c));
        }

        /// <summary>
        /// 判断点是否在视锥体内
        /// 点必须在所有6个裁剪面的正半空间内
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>是否在视锥体内</returns>
        public bool Contains(Point3d point)
        {
            if (!IsValid) return false;

            // 点到裁剪面的有符号距离，正值表示在法向量侧（视锥体内部）
            if (SignedDistance(_left, point) < 0) return false;
            if (SignedDistance(_right, point) < 0) return false;
            if (SignedDistance(_bottom, point) < 0) return false;
            if (SignedDistance(_top, point) < 0) return false;
            if (SignedDistance(_near, point) < 0) return false;
            if (SignedDistance(_far, point) < 0) return false;

            return true;
        }

        /// <summary>
        /// 判断AABB包围盒是否完全在视锥体内
        /// </summary>
        /// <param name="box">轴对齐包围盒</param>
        /// <returns>是否完全包含</returns>
        public bool Contains(BoundingBox box)
        {
            if (!IsValid || !box.IsValid) return false;

            // 对每个裁剪面，检查包围盒8个角点是否全部在正半空间
            return IsBoxFullyInsidePlane(_left, box) &&
                   IsBoxFullyInsidePlane(_right, box) &&
                   IsBoxFullyInsidePlane(_bottom, box) &&
                   IsBoxFullyInsidePlane(_top, box) &&
                   IsBoxFullyInsidePlane(_near, box) &&
                   IsBoxFullyInsidePlane(_far, box);
        }

        /// <summary>
        /// 判断AABB包围盒是否与视锥体相交
        /// 使用法向量正负号选择p-vertex和n-vertex进行快速检测
        /// </summary>
        /// <param name="box">轴对齐包围盒</param>
        /// <returns>是否相交</returns>
        public bool Intersects(BoundingBox box)
        {
            if (!IsValid || !box.IsValid) return false;

            // 对每个裁剪面，检查包围盒是否完全在外侧
            if (IsBoxFullyOutsidePlane(_left, box)) return false;
            if (IsBoxFullyOutsidePlane(_right, box)) return false;
            if (IsBoxFullyOutsidePlane(_bottom, box)) return false;
            if (IsBoxFullyOutsidePlane(_top, box)) return false;
            if (IsBoxFullyOutsidePlane(_near, box)) return false;
            if (IsBoxFullyOutsidePlane(_far, box)) return false;

            return true;
        }

        /// <summary>
        /// 判断两个视锥体是否相交
        /// 使用近似检测：检查每个视锥体的8个角点是否在另一个视锥体内
        /// </summary>
        /// <param name="other">另一个视锥体</param>
        /// <returns>是否相交</returns>
        public bool Intersects(Frustum other)
        {
            if (!IsValid || !other.IsValid) return false;

            // 获取两个视锥体的角点
            Point3d[] cornersThis = GetCorners();
            Point3d[] cornersOther = other.GetCorners();

            // 检查此视锥体的角点是否在另一个视锥体内
            foreach (var corner in cornersThis)
            {
                if (other.Contains(corner)) return true;
            }

            // 检查另一个视锥体的角点是否在此视锥体内
            foreach (var corner in cornersOther)
            {
                if (Contains(corner)) return true;
            }

            // 检查裁剪面之间的相交情况（简化处理：检查各裁剪面的原点）
            if (Contains(other._near.Origin) || Contains(other._far.Origin)) return true;
            if (other.Contains(_near.Origin) || other.Contains(_far.Origin)) return true;

            return false;
        }

        /// <summary>
        /// 获取视锥体的8个角点
        /// 顺序：近面4角点（左下、右下、右上、左上），远面4角点（同序）
        /// </summary>
        public Point3d[] GetCorners()
        {
            Point3d[] corners = new Point3d[8];

            // 近面4个角点：三个平面交点
            corners[0] = IntersectThreePlanes(_near, _left, _bottom);   // 近-左-下
            corners[1] = IntersectThreePlanes(_near, _right, _bottom);  // 近-右-下
            corners[2] = IntersectThreePlanes(_near, _right, _top);     // 近-右-上
            corners[3] = IntersectThreePlanes(_near, _left, _top);      // 近-左-上

            // 远面4个角点
            corners[4] = IntersectThreePlanes(_far, _left, _bottom);    // 远-左-下
            corners[5] = IntersectThreePlanes(_far, _right, _bottom);   // 远-右-下
            corners[6] = IntersectThreePlanes(_far, _right, _top);      // 远-右-上
            corners[7] = IntersectThreePlanes(_far, _left, _top);       // 远-左-上

            return corners;
        }

        /// <summary>
        /// 计算点到裁剪面的有符号距离（正值在法向量侧）
        /// </summary>
        private static double SignedDistance(Plane plane, Point3d point)
        {
            return Vector3d.DotProduct(point - plane.Origin, plane.ZAxis);
        }

        /// <summary>
        /// 判断包围盒是否完全在裁剪面的内侧（正半空间）
        /// </summary>
        private static bool IsBoxFullyInsidePlane(Plane plane, BoundingBox box)
        {
            // 找到法向量方向的p-vertex（离法向量最远的角点）
            Point3d pVertex = new Point3d(
                plane.ZAxis.X >= 0 ? box.Max.X : box.Min.X,
                plane.ZAxis.Y >= 0 ? box.Max.Y : box.Min.Y,
                plane.ZAxis.Z >= 0 ? box.Max.Z : box.Min.Z);

            return SignedDistance(plane, pVertex) >= 0;
        }

        /// <summary>
        /// 判断包围盒是否完全在裁剪面的外侧（负半空间）
        /// </summary>
        private static bool IsBoxFullyOutsidePlane(Plane plane, BoundingBox box)
        {
            // ★ [2026-06-30修复] 使用p-vertex（最大有符号距离角点）替代n-vertex
            // p-vertex是包围盒中法向量方向上最远的角点（最大有符号距离）
            // 如果 p-vertex 在平面外侧（距离 < 0），则整个包围盒在平面外侧
            // n-vertex仅代表最近角点，在外侧不代表整个包围盒在外侧
            Point3d pVertex = new Point3d(
                plane.ZAxis.X >= 0 ? box.Max.X : box.Min.X,
                plane.ZAxis.Y >= 0 ? box.Max.Y : box.Min.Y,
                plane.ZAxis.Z >= 0 ? box.Max.Z : box.Min.Z);

            return SignedDistance(plane, pVertex) < 0;
        }

        /// <summary>
        /// 计算三个平面的交点
        /// 使用克莱默法则求解线性方程组
        /// </summary>
        private static Point3d IntersectThreePlanes(Plane p1, Plane p2, Plane p3)
        {
            Vector3d n1 = p1.ZAxis, n2 = p2.ZAxis, n3 = p3.ZAxis;
            double d1 = -Vector3d.DotProduct(n1, p1.Origin - Point3d.Origin);
            double d2 = -Vector3d.DotProduct(n2, p2.Origin - Point3d.Origin);
            double d3 = -Vector3d.DotProduct(n3, p3.Origin - Point3d.Origin);

            double denom = Vector3d.DotProduct(n1, Vector3d.CrossProduct(n2, n3));
            if (Math.Abs(denom) < Precision.SquareConfusion)
                return Point3d.Unset; // 三个平面无唯一交点

            Vector3d cross23 = Vector3d.CrossProduct(n2, n3);
            Vector3d cross31 = Vector3d.CrossProduct(n3, n1);
            Vector3d cross12 = Vector3d.CrossProduct(n1, n2);

            double invDenom = 1.0 / denom;
            double x = (-d1 * cross23.X + d2 * cross31.X - d3 * cross12.X) * invDenom;
            double y = (-d1 * cross23.Y + d2 * cross31.Y - d3 * cross12.Y) * invDenom;
            double z = (-d1 * cross23.Z + d2 * cross31.Z - d3 * cross12.Z) * invDenom;

            return new Point3d(x, y, z);
        }

        public static bool operator ==(Frustum a, Frustum b) =>
            a._left == b._left && a._right == b._right && a._bottom == b._bottom &&
            a._top == b._top && a._near == b._near && a._far == b._far;

        public static bool operator !=(Frustum a, Frustum b) => !(a == b);

        public bool Equals(Frustum other) => this == other;
        public override bool Equals(object? obj) => obj is Frustum f && this == f;
        public override int GetHashCode() => HashCode.Combine(_left, _right, _bottom, _top, _near, _far);
        public override string ToString() => IsValid ? "Frustum(Valid)" : "Frustum(Invalid)";
    }
}
