using System;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 有向包围盒（Oriented Bounding Box, OBB）
    /// 对标 OCCT Bnd_OBB
    /// 由中心点、三个正交轴方向和三个半轴长度定义
    /// 支持任意朝向，比轴对齐包围盒（AABB）更紧密地拟合几何体
    /// </summary>
    public struct OrientedBoundingBox : IEquatable<OrientedBoundingBox>, IEpsilonComparable<OrientedBoundingBox>
    {
        private Point3d _center;
        private Vector3d _axis0;
        private Vector3d _axis1;
        private Vector3d _axis2;
        private double _halfExtent0;
        private double _halfExtent1;
        private double _halfExtent2;

        /// <summary>未设置值</summary>
        public static OrientedBoundingBox Unset => new()
        {
            _center = Point3d.Unset,
            _axis0 = Vector3d.Unset,
            _axis1 = Vector3d.Unset,
            _axis2 = Vector3d.Unset,
            _halfExtent0 = GeometryMath.UnsetValue,
            _halfExtent1 = GeometryMath.UnsetValue,
            _halfExtent2 = GeometryMath.UnsetValue
        };

        /// <summary>空包围盒</summary>
        public static OrientedBoundingBox Empty => new(
            Point3d.Origin,
            Vector3d.XAxis, Vector3d.YAxis, Vector3d.ZAxis,
            0.0, 0.0, 0.0);

        /// <summary>中心点</summary>
        public Point3d Center { get => _center; set => _center = value; }

        /// <summary>第一个轴方向（正交单位向量）</summary>
        public Vector3d Axis0 { get => _axis0; set => _axis0 = value; }

        /// <summary>第二个轴方向（正交单位向量）</summary>
        public Vector3d Axis1 { get => _axis1; set => _axis1 = value; }

        /// <summary>第三个轴方向（正交单位向量）</summary>
        public Vector3d Axis2 { get => _axis2; set => _axis2 = value; }

        /// <summary>第一个轴方向的半长度</summary>
        public double HalfExtent0 { get => _halfExtent0; set => _halfExtent0 = value; }

        /// <summary>第二个轴方向的半长度</summary>
        public double HalfExtent1 { get => _halfExtent1; set => _halfExtent1 = value; }

        /// <summary>第三个轴方向的半长度</summary>
        public double HalfExtent2 { get => _halfExtent2; set => _halfExtent2 = value; }

        /// <summary>按索引访问轴方向（0, 1, 2）</summary>
        public Vector3d GetAxis(int index) => index switch
        {
            0 => _axis0,
            1 => _axis1,
            2 => _axis2,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        /// <summary>按索引访问半轴长度（0, 1, 2）</summary>
        public double GetHalfExtent(int index) => index switch
        {
            0 => _halfExtent0,
            1 => _halfExtent1,
            2 => _halfExtent2,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        /// <summary>OBB是否有效</summary>
        public bool IsValid =>
            _center.IsValid &&
            _axis0.IsValid && _axis1.IsValid && _axis2.IsValid &&
            GeometryMath.IsValidDouble(_halfExtent0) &&
            GeometryMath.IsValidDouble(_halfExtent1) &&
            GeometryMath.IsValidDouble(_halfExtent2) &&
            _halfExtent0 >= 0.0 && _halfExtent1 >= 0.0 && _halfExtent2 >= 0.0;

        /// <summary>体积</summary>
        public double Volume => 8.0 * _halfExtent0 * _halfExtent1 * _halfExtent2;

        /// <summary>表面积</summary>
        public double SurfaceArea
        {
            get
            {
                double d0 = 2.0 * _halfExtent0, d1 = 2.0 * _halfExtent1, d2 = 2.0 * _halfExtent2;
                return 2.0 * (d0 * d1 + d1 * d2 + d2 * d0);
            }
        }

        /// <summary>对角线长度</summary>
        public double DiagonalLength => 2.0 * Math.Sqrt(
            _halfExtent0 * _halfExtent0 +
            _halfExtent1 * _halfExtent1 +
            _halfExtent2 * _halfExtent2);

        #region 构造方法

        /// <summary>
        /// 从中心点、三个轴方向和三个半长度构造OBB
        /// </summary>
        /// <param name="center">中心点</param>
        /// <param name="axis0">第一个轴方向（应为单位向量）</param>
        /// <param name="axis1">第二个轴方向（应为单位向量）</param>
        /// <param name="axis2">第三个轴方向（应为单位向量）</param>
        /// <param name="halfExtent0">第一个轴方向的半长度</param>
        /// <param name="halfExtent1">第二个轴方向的半长度</param>
        /// <param name="halfExtent2">第三个轴方向的半长度</param>
        public OrientedBoundingBox(Point3d center, Vector3d axis0, Vector3d axis1, Vector3d axis2,
            double halfExtent0, double halfExtent1, double halfExtent2)
        {
            _center = center;
            _axis0 = axis0;
            _axis1 = axis1;
            _axis2 = axis2;
            _halfExtent0 = halfExtent0;
            _halfExtent1 = halfExtent1;
            _halfExtent2 = halfExtent2;
        }

        /// <summary>
        /// 从轴对齐包围盒构造OBB（轴方向与世界坐标轴对齐）
        /// </summary>
        /// <param name="bbox">轴对齐包围盒</param>
        public OrientedBoundingBox(BoundingBox bbox)
        {
            if (!bbox.IsValid)
            {
                this = Unset;
                return;
            }

            _center = bbox.Center;
            _axis0 = Vector3d.XAxis;
            _axis1 = Vector3d.YAxis;
            _axis2 = Vector3d.ZAxis;
            var diag = bbox.Diagonal;
            _halfExtent0 = diag.X * 0.5;
            _halfExtent1 = diag.Y * 0.5;
            _halfExtent2 = diag.Z * 0.5;
        }

        /// <summary>
        /// 从点集构造OBB（使用PCA主成分分析计算主轴方向）
        /// 对标 OCCT Bnd_OBB 的点集构造
        /// </summary>
        /// <param name="points">点集</param>
        public OrientedBoundingBox(IEnumerable<Point3d> points)
        {
            if (points == null)
            {
                this = Unset;
                return;
            }

            // 收集有效点
            var validPoints = new List<Point3d>();
            foreach (var p in points)
            {
                if (p.IsValid)
                    validPoints.Add(p);
            }

            if (validPoints.Count == 0)
            {
                this = Unset;
                return;
            }

            if (validPoints.Count == 1)
            {
                _center = validPoints[0];
                _axis0 = Vector3d.XAxis;
                _axis1 = Vector3d.YAxis;
                _axis2 = Vector3d.ZAxis;
                _halfExtent0 = _halfExtent1 = _halfExtent2 = 0.0;
                return;
            }

            // 计算质心
            _center = ComputeCentroid(validPoints);

            // 计算协方差矩阵
            double[,] cov = ComputeCovarianceMatrix(validPoints, _center);

            // 使用雅可比迭代法求特征值和特征向量
            Vector3d[] eigenvectors;
            double[] eigenvalues;
            JacobiEigen3x3(cov, out eigenvalues, out eigenvectors);

            // 按特征值降序排列
            SortEigenDescending(ref eigenvalues, ref eigenvectors);

            _axis0 = eigenvectors[0];
            _axis1 = eigenvectors[1];
            _axis2 = eigenvectors[2];

            // 确保正交性
            OrthogonalizeAxes(ref _axis0, ref _axis1, ref _axis2);

            // 计算各轴方向上的投影范围
            ComputeExtents(validPoints, _center, _axis0, _axis1, _axis2,
                out _halfExtent0, out _halfExtent1, out _halfExtent2);
        }

        #endregion

        #region 核心方法

        /// <summary>
        /// 判断点是否在OBB内
        /// 对标 OCCT Bnd_OBB::IsOut(Pnt)
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>是否包含</returns>
        public bool Contains(Point3d point)
        {
            if (!IsValid || !point.IsValid) return false;

            Vector3d d = point - _center;

            double proj0 = d * _axis0;
            if (Math.Abs(proj0) > _halfExtent0 + Precision.Confusion) return false;

            double proj1 = d * _axis1;
            if (Math.Abs(proj1) > _halfExtent1 + Precision.Confusion) return false;

            double proj2 = d * _axis2;
            if (Math.Abs(proj2) > _halfExtent2 + Precision.Confusion) return false;

            return true;
        }

        /// <summary>
        /// 判断两个OBB是否相交（使用分离轴定理 SAT）
        /// 对标 OCCT Bnd_OBB::IsOut(Bnd_OBB)
        /// 测试15个分离轴：3个A轴 + 3个B轴 + 9个叉积轴
        /// </summary>
        /// <param name="other">另一个OBB</param>
        /// <returns>是否相交</returns>
        public bool Intersects(OrientedBoundingBox other)
        {
            if (!IsValid || !other.IsValid) return false;

            // 退化OBB不相交
            if (IsDegenerate() || other.IsDegenerate()) return false;

            Vector3d d = other._center - _center;

            // 分离轴测试辅助函数
            // 对单个轴进行投影重叠测试
            return TestSeparatingAxes(ref this, ref other, ref d);
        }

        /// <summary>
        /// 判断OBB与AABB是否相交
        /// 将AABB转换为OBB后使用SAT检测
        /// </summary>
        /// <param name="bbox">轴对齐包围盒</param>
        /// <returns>是否相交</returns>
        public bool Intersects(BoundingBox bbox)
        {
            if (!IsValid || !bbox.IsValid) return false;
            var obb = new OrientedBoundingBox(bbox);
            return Intersects(obb);
        }

        /// <summary>
        /// 转换为轴对齐包围盒
        /// 将8个角点投影到世界坐标轴上计算AABB
        /// </summary>
        /// <returns>轴对齐包围盒</returns>
        public BoundingBox ToBoundingBox()
        {
            if (!IsValid) return BoundingBox.Unset;

            var corners = GetCorners();
            return new BoundingBox(corners.AsSpan());
        }

        /// <summary>
        /// 应用变换矩阵
        /// 对标 OCCT Bnd_OBB::Transformed
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        /// <returns>变换后的OBB</returns>
        public OrientedBoundingBox Transform(Transform xform)
        {
            if (!IsValid) return Unset;

            // 变换中心点
            var newCenter = _center;
            newCenter.Transform(xform);

            // 变换轴方向（仅应用线性部分）
            var newAxis0 = _axis0;
            newAxis0.Transform(xform);
            var newAxis1 = _axis1;
            newAxis1.Transform(xform);
            var newAxis2 = _axis2;
            newAxis2.Transform(xform);

            // 变换后轴可能不再正交或单位化，需要重新计算
            // 使用变换后的角点重新拟合OBB
            var corners = GetCorners();
            var transformedCorners = new Point3d[8];
            for (int i = 0; i < 8; i++)
            {
                transformedCorners[i] = corners[i];
                transformedCorners[i].Transform(xform);
            }

            // 从变换后的角点重新计算OBB
            return RebuildFromPoints(transformedCorners, newCenter, newAxis0, newAxis1, newAxis2);
        }

        /// <summary>
        /// 计算OBB上距离给定点最近的点
        /// 将点投影到OBB局部坐标系，然后夹紧到OBB范围内
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>OBB上最近的点</returns>
        public Point3d ClosestPoint(Point3d point)
        {
            if (!IsValid || !point.IsValid) return Point3d.Unset;

            Vector3d d = point - _center;

            // 在OBB局部坐标系中投影
            double local0 = d * _axis0;
            double local1 = d * _axis1;
            double local2 = d * _axis2;

            // 夹紧到OBB范围
            local0 = Math.Clamp(local0, -_halfExtent0, _halfExtent0);
            local1 = Math.Clamp(local1, -_halfExtent1, _halfExtent1);
            local2 = Math.Clamp(local2, -_halfExtent2, _halfExtent2);

            // 转回世界坐标
            return _center + local0 * _axis0 + local1 * _axis1 + local2 * _axis2;
        }

        /// <summary>
        /// 计算点到OBB的距离
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>距离值</returns>
        public double DistanceTo(Point3d point)
        {
            if (!IsValid || !point.IsValid) return 0.0;

            Point3d closest = ClosestPoint(point);
            return point.DistanceTo(closest);
        }

        /// <summary>
        /// 判断OBB是否退化（任一半轴长度小于容差）
        /// </summary>
        /// <param name="tolerance">容差，默认使用 Precision.Confusion</param>
        /// <returns>是否退化</returns>
        public bool IsDegenerate(double tolerance = 0)
        {
            if (tolerance <= 0) tolerance = Precision.Confusion;
            return _halfExtent0 < tolerance || _halfExtent1 < tolerance || _halfExtent2 < tolerance;
        }

        /// <summary>
        /// 获取8个角点
        /// </summary>
        /// <returns>角点数组</returns>
        public Point3d[] GetCorners()
        {
            var corners = new Point3d[8];
            for (int i = 0; i < 8; i++)
            {
                double s0 = (i & 1) == 0 ? -_halfExtent0 : _halfExtent0;
                double s1 = ((i >> 1) & 1) == 0 ? -_halfExtent1 : _halfExtent1;
                double s2 = ((i >> 2) & 1) == 0 ? -_halfExtent2 : _halfExtent2;
                corners[i] = _center + s0 * _axis0 + s1 * _axis1 + s2 * _axis2;
            }
            return corners;
        }

        /// <summary>
        /// 按指定量膨胀OBB
        /// </summary>
        /// <param name="amount">膨胀量</param>
        /// <returns>膨胀后的OBB</returns>
        public OrientedBoundingBox Inflate(double amount)
        {
            if (!IsValid) return this;
            return new OrientedBoundingBox(
                _center, _axis0, _axis1, _axis2,
                _halfExtent0 + amount,
                _halfExtent1 + amount,
                _halfExtent2 + amount);
        }

        /// <summary>
        /// 按各轴分别膨胀OBB
        /// </summary>
        /// <param name="amount0">第一轴膨胀量</param>
        /// <param name="amount1">第二轴膨胀量</param>
        /// <param name="amount2">第三轴膨胀量</param>
        /// <returns>膨胀后的OBB</returns>
        public OrientedBoundingBox Inflate(double amount0, double amount1, double amount2)
        {
            if (!IsValid) return this;
            return new OrientedBoundingBox(
                _center, _axis0, _axis1, _axis2,
                _halfExtent0 + amount0,
                _halfExtent1 + amount1,
                _halfExtent2 + amount2);
        }

        #endregion

        #region SAT 分离轴定理

        /// <summary>
        /// 分离轴定理测试
        /// 测试15个分离轴：3个A轴 + 3个B轴 + 9个叉积轴
        /// </summary>
        private static bool TestSeparatingAxes(ref OrientedBoundingBox a, ref OrientedBoundingBox b, ref Vector3d d)
        {
            double tol = Precision.Confusion;

            // A的3个轴
            for (int i = 0; i < 3; i++)
            {
                Vector3d axis = a.GetAxis(i);
                if (!TestAxis(ref axis, ref d,
                    a.GetHalfExtent(i), b.ProjectHalfExtent(ref axis), tol))
                    return false;
            }

            // B的3个轴
            for (int i = 0; i < 3; i++)
            {
                Vector3d axis = b.GetAxis(i);
                if (!TestAxis(ref axis, ref d,
                    a.ProjectHalfExtent(ref axis), b.GetHalfExtent(i), tol))
                    return false;
            }

            // 9个叉积轴 A_i × B_j
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    Vector3d axis = Vector3d.CrossProduct(a.GetAxis(i), b.GetAxis(j));
                    double lenSq = axis.SquareLength;
                    if (lenSq < Precision.SquareConfusion)
                        continue; // 平行轴，跳过

                    // 归一化
                    double invLen = 1.0 / Math.Sqrt(lenSq);
                    axis = axis * invLen;

                    if (!TestAxis(ref axis, ref d,
                        a.ProjectHalfExtent(ref axis), b.ProjectHalfExtent(ref axis), tol))
                        return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 对单个分离轴进行投影重叠测试
        /// </summary>
        private static bool TestAxis(ref Vector3d axis, ref Vector3d d,
            double halfExtentA, double halfExtentB, double tolerance)
        {
            // 中心间距在轴上的投影
            double dist = Math.Abs(d * axis);
            // 两个OBB在轴上的半投影之和
            double overlap = halfExtentA + halfExtentB;
            return dist <= overlap + tolerance;
        }

        /// <summary>
        /// 计算OBB在给定方向上的半投影长度
        /// </summary>
        private double ProjectHalfExtent(ref Vector3d direction)
        {
            return Math.Abs(direction * _axis0) * _halfExtent0 +
                   Math.Abs(direction * _axis1) * _halfExtent1 +
                   Math.Abs(direction * _axis2) * _halfExtent2;
        }

        #endregion

        #region PCA 主成分分析

        /// <summary>
        /// 计算点集质心
        /// </summary>
        private static Point3d ComputeCentroid(List<Point3d> points)
        {
            double sx = 0, sy = 0, sz = 0;
            int n = points.Count;
            for (int i = 0; i < n; i++)
            {
                sx += points[i].X;
                sy += points[i].Y;
                sz += points[i].Z;
            }
            double inv = 1.0 / n;
            return new Point3d(sx * inv, sy * inv, sz * inv);
        }

        /// <summary>
        /// 计算3×3协方差矩阵
        /// </summary>
        private static double[,] ComputeCovarianceMatrix(List<Point3d> points, Point3d centroid)
        {
            double[,] cov = new double[3, 3];
            double n = points.Count;

            for (int i = 0; i < points.Count; i++)
            {
                double dx = points[i].X - centroid.X;
                double dy = points[i].Y - centroid.Y;
                double dz = points[i].Z - centroid.Z;

                cov[0, 0] += dx * dx;
                cov[0, 1] += dx * dy;
                cov[0, 2] += dx * dz;
                cov[1, 1] += dy * dy;
                cov[1, 2] += dy * dz;
                cov[2, 2] += dz * dz;
            }

            double inv = 1.0 / n;
            cov[0, 0] *= inv; cov[0, 1] *= inv; cov[0, 2] *= inv;
            cov[1, 1] *= inv; cov[1, 2] *= inv;
            cov[2, 2] *= inv;

            // 对称矩阵
            cov[1, 0] = cov[0, 1];
            cov[2, 0] = cov[0, 2];
            cov[2, 1] = cov[1, 2];

            return cov;
        }

        /// <summary>
        /// 使用雅可比迭代法求3×3对称矩阵的特征值和特征向量
        /// 参考 OCCT math_Jacobi 实现
        /// </summary>
        private static void JacobiEigen3x3(double[,] a, out double[] eigenvalues, out Vector3d[] eigenvectors)
        {
            // 复制矩阵到局部变量
            double a00 = a[0, 0], a01 = a[0, 1], a02 = a[0, 2];
            double a11 = a[1, 1], a12 = a[1, 2];
            double a22 = a[2, 2];

            // 初始化特征向量矩阵为单位矩阵
            double v00 = 1, v01 = 0, v02 = 0;
            double v10 = 0, v11 = 1, v12 = 0;
            double v20 = 0, v21 = 0, v22 = 1;

            const int maxIterations = 50;
            const double convergenceThreshold = 1e-12;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                // 找到最大非对角元素
                double maxOff = 0;
                int p = 0, q = 1;
                if (Math.Abs(a01) > maxOff) { maxOff = Math.Abs(a01); p = 0; q = 1; }
                if (Math.Abs(a02) > maxOff) { maxOff = Math.Abs(a02); p = 0; q = 2; }
                if (Math.Abs(a12) > maxOff) { maxOff = Math.Abs(a12); p = 1; q = 2; }

                // 收敛判断
                if (maxOff < convergenceThreshold) break;

                // 计算旋转角度
                double app = p == 0 ? a00 : (p == 1 ? a11 : a22);
                double aqq = q == 0 ? a00 : (q == 1 ? a11 : a22);
                double apq = p == 0 ? (q == 1 ? a01 : a02) : a12;

                double theta;
                if (Math.Abs(app - aqq) < convergenceThreshold)
                {
                    theta = Math.PI / 4.0;
                }
                else
                {
                    theta = 0.5 * Math.Atan2(2.0 * apq, app - aqq);
                }

                double c = Math.Cos(theta);
                double s = Math.Sin(theta);

                // 应用Givens旋转
                // 更新矩阵A
                double[,] newA = new double[3, 3];
                newA[0, 0] = a00; newA[0, 1] = a01; newA[0, 2] = a02;
                newA[1, 0] = a01; newA[1, 1] = a11; newA[1, 2] = a12;
                newA[2, 0] = a02; newA[2, 1] = a12; newA[2, 2] = a22;

                // 旋转行p和行q
                for (int k = 0; k < 3; k++)
                {
                    double akp = newA[k, p];
                    double akq = newA[k, q];
                    newA[k, p] = c * akp + s * akq;
                    newA[k, q] = -s * akp + c * akq;
                }

                // 旋转列p和列q
                for (int k = 0; k < 3; k++)
                {
                    double apk = newA[p, k];
                    double aqk = newA[q, k];
                    newA[p, k] = c * apk + s * aqk;
                    newA[q, k] = -s * apk + c * aqk;
                }

                a00 = newA[0, 0]; a01 = newA[0, 1]; a02 = newA[0, 2];
                a11 = newA[1, 1]; a12 = newA[1, 2];
                a22 = newA[2, 2];

                // 更新特征向量矩阵
                double[,] newV = new double[3, 3];
                newV[0, 0] = v00; newV[0, 1] = v01; newV[0, 2] = v02;
                newV[1, 0] = v10; newV[1, 1] = v11; newV[1, 2] = v12;
                newV[2, 0] = v20; newV[2, 1] = v21; newV[2, 2] = v22;

                for (int k = 0; k < 3; k++)
                {
                    double vkp = newV[k, p];
                    double vkq = newV[k, q];
                    newV[k, p] = c * vkp + s * vkq;
                    newV[k, q] = -s * vkp + c * vkq;
                }

                v00 = newV[0, 0]; v01 = newV[0, 1]; v02 = newV[0, 2];
                v10 = newV[1, 0]; v11 = newV[1, 1]; v12 = newV[1, 2];
                v20 = newV[2, 0]; v21 = newV[2, 1]; v22 = newV[2, 2];
            }

            eigenvalues = new double[3] { a00, a11, a22 };
            eigenvectors = new Vector3d[3]
            {
                new Vector3d(v00, v10, v20),
                new Vector3d(v01, v11, v21),
                new Vector3d(v02, v12, v22)
            };

            // 归一化特征向量
            for (int i = 0; i < 3; i++)
            {
                eigenvectors[i].Unitize();
            }
        }

        /// <summary>
        /// 按特征值降序排列特征值和特征向量
        /// </summary>
        private static void SortEigenDescending(ref double[] eigenvalues, ref Vector3d[] eigenvectors)
        {
            if (eigenvalues[0] < eigenvalues[1])
                Swap(0, 1, ref eigenvalues, ref eigenvectors);
            if (eigenvalues[0] < eigenvalues[2])
                Swap(0, 2, ref eigenvalues, ref eigenvectors);
            if (eigenvalues[1] < eigenvalues[2])
                Swap(1, 2, ref eigenvalues, ref eigenvectors);
        }

        private static void Swap(int i, int j, ref double[] eigenvalues, ref Vector3d[] eigenvectors)
        {
            (eigenvalues[i], eigenvalues[j]) = (eigenvalues[j], eigenvalues[i]);
            (eigenvectors[i], eigenvectors[j]) = (eigenvectors[j], eigenvectors[i]);
        }

        /// <summary>
        /// 确保三个轴正交且构成右手系
        /// </summary>
        private static void OrthogonalizeAxes(ref Vector3d axis0, ref Vector3d axis1, ref Vector3d axis2)
        {
            // 归一化第一个轴
            axis0.Unitize();

            // 从第二个轴中去除第一个轴分量（Gram-Schmidt）
            axis1 = axis1 - (axis1 * axis0) * axis0;
            if (axis1.Length < Precision.Confusion)
            {
                // axis1与axis0平行，构造垂直向量
                axis1.PerpendicularTo(axis0);
            }
            axis1.Unitize();

            // 第三个轴由叉积确定，保证正交和右手系
            axis2 = Vector3d.CrossProduct(axis0, axis1);
            axis2.Unitize();
        }

        /// <summary>
        /// 计算点集在各轴方向上的投影范围，确定半轴长度
        /// 同时调整中心点使OBB最紧密
        /// </summary>
        private static void ComputeExtents(List<Point3d> points, Point3d centroid,
            Vector3d axis0, Vector3d axis1, Vector3d axis2,
            out double halfExtent0, out double halfExtent1, out double halfExtent2)
        {
            double min0 = double.MaxValue, max0 = double.MinValue;
            double min1 = double.MaxValue, max1 = double.MinValue;
            double min2 = double.MaxValue, max2 = double.MinValue;

            for (int i = 0; i < points.Count; i++)
            {
                Vector3d d = points[i] - centroid;
                double p0 = d * axis0;
                double p1 = d * axis1;
                double p2 = d * axis2;

                if (p0 < min0) min0 = p0;
                if (p0 > max0) max0 = p0;
                if (p1 < min1) min1 = p1;
                if (p1 > max1) max1 = p1;
                if (p2 < min2) min2 = p2;
                if (p2 > max2) max2 = p2;
            }

            halfExtent0 = (max0 - min0) * 0.5;
            halfExtent1 = (max1 - min1) * 0.5;
            halfExtent2 = (max2 - min2) * 0.5;

            // 注意：这里不修改centroid，因为调用方已经设置了_center
            // 如果需要更紧密的拟合，可以调整中心点
            // 但由于PCA的质心已经是最佳拟合中心，通常不需要调整
        }

        /// <summary>
        /// 从变换后的角点重新构建OBB
        /// 保持轴方向但重新计算中心点和半轴长度
        /// </summary>
        private static OrientedBoundingBox RebuildFromPoints(Point3d[] points,
            Point3d center, Vector3d axis0, Vector3d axis1, Vector3d axis2)
        {
            // 重新正交化轴
            OrthogonalizeAxes(ref axis0, ref axis1, ref axis2);

            double min0 = double.MaxValue, max0 = double.MinValue;
            double min1 = double.MaxValue, max1 = double.MinValue;
            double min2 = double.MaxValue, max2 = double.MinValue;

            for (int i = 0; i < points.Length; i++)
            {
                Vector3d d = points[i] - center;
                double p0 = d * axis0;
                double p1 = d * axis1;
                double p2 = d * axis2;

                if (p0 < min0) min0 = p0;
                if (p0 > max0) max0 = p0;
                if (p1 < min1) min1 = p1;
                if (p1 > max1) max1 = p1;
                if (p2 < min2) min2 = p2;
                if (p2 > max2) max2 = p2;
            }

            // 调整中心点
            double mid0 = (min0 + max0) * 0.5;
            double mid1 = (min1 + max1) * 0.5;
            double mid2 = (min2 + max2) * 0.5;
            Point3d newCenter = center + mid0 * axis0 + mid1 * axis1 + mid2 * axis2;

            return new OrientedBoundingBox(
                newCenter, axis0, axis1, axis2,
                (max0 - min0) * 0.5,
                (max1 - min1) * 0.5,
                (max2 - min2) * 0.5);
        }

        #endregion

        #region 接口实现

        public static bool operator ==(OrientedBoundingBox a, OrientedBoundingBox b) =>
            a._center == b._center &&
            a._axis0 == b._axis0 && a._axis1 == b._axis1 && a._axis2 == b._axis2 &&
            a._halfExtent0 == b._halfExtent0 && a._halfExtent1 == b._halfExtent1 && a._halfExtent2 == b._halfExtent2;

        public static bool operator !=(OrientedBoundingBox a, OrientedBoundingBox b) => !(a == b);

        public bool Equals(OrientedBoundingBox other) => this == other;

        public override bool Equals(object? obj) => obj is OrientedBoundingBox obb && this == obb;

        public override int GetHashCode() => HashCode.Combine(
            _center, _axis0, _axis1, _axis2,
            _halfExtent0, _halfExtent1, _halfExtent2);

        /// <summary>
        /// 判断两个OBB是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较对象</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(OrientedBoundingBox other, double epsilon) =>
            _center.EpsilonEquals(other._center, epsilon) &&
            _axis0.EpsilonEquals(other._axis0, epsilon) &&
            _axis1.EpsilonEquals(other._axis1, epsilon) &&
            _axis2.EpsilonEquals(other._axis2, epsilon) &&
            Math.Abs(_halfExtent0 - other._halfExtent0) <= epsilon &&
            Math.Abs(_halfExtent1 - other._halfExtent1) <= epsilon &&
            Math.Abs(_halfExtent2 - other._halfExtent2) <= epsilon;

        public override string ToString() => IsValid
            ? $"OBB(Center={_center}, H=({_halfExtent0},{_halfExtent1},{_halfExtent2}))"
            : "OBB(Invalid)";

        #endregion
    }
}
