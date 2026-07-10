namespace Feii.Core.Geometry
{
    /// <summary>
    /// 四元数（双精度）
    /// 对标 Rhino.Geometry.Quaternion
    /// 用于表示3D旋转，q = A + B*i + C*j + D*k
    /// </summary>
    public struct Quaternion : IEquatable<Quaternion>, IEpsilonComparable<Quaternion>
    {
        private double _a;
        private double _b;
        private double _c;
        private double _d;

        /// <summary>单位四元数（无旋转）</summary>
        public static Quaternion Identity => new(1.0, 0.0, 0.0, 0.0);

        /// <summary>零四元数</summary>
        public static Quaternion Zero => new(0.0, 0.0, 0.0, 0.0);

        /// <summary>未设置值</summary>
        public static Quaternion Unset => new(GeometryMath.UnsetValue, GeometryMath.UnsetValue, GeometryMath.UnsetValue, GeometryMath.UnsetValue);

        /// <summary>标量部分（实部）</summary>
        public double A { get => _a; set => _a = value; }

        /// <summary>i分量</summary>
        public double B { get => _b; set => _b = value; }

        /// <summary>j分量</summary>
        public double C { get => _c; set => _c = value; }

        /// <summary>k分量</summary>
        public double D { get => _d; set => _d = value; }

        /// <summary>四元数长度</summary>
        public double Length => Math.Sqrt(_a * _a + _b * _b + _c * _c + _d * _d);

        /// <summary>四元数长度平方</summary>
        public double LengthSquared => _a * _a + _b * _b + _c * _c + _d * _d;

        /// <summary>四元数是否有效</summary>
        public bool IsValid => GeometryMath.IsValidDouble(_a) && GeometryMath.IsValidDouble(_b) && GeometryMath.IsValidDouble(_c) && GeometryMath.IsValidDouble(_d);

        /// <summary>是否为单位四元数</summary>
        public bool IsUnitQuaternion => Math.Abs(Length - 1.0) <= GeometryMath.AngleEpsilon;

        /// <summary>共轭四元数</summary>
        public Quaternion Conjugate => new(_a, -_b, -_c, -_d);

        /// <summary>逆四元数</summary>
        public Quaternion Inverse
        {
            get
            {
                double lenSq = LengthSquared;
                return lenSq > 0 ? Conjugate * (1.0 / lenSq) : Unset;
            }
        }

        /// <summary>旋转轴</summary>
        public Vector3d RotationAxis
        {
            get
            {
                double s = Math.Sqrt(Math.Max(0.0, 1.0 - _a * _a));
                return s > GeometryMath.AngleEpsilon ? new Vector3d(_b / s, _c / s, _d / s) : Vector3d.ZAxis;
            }
        }

        /// <summary>旋转角度（弧度）</summary>
        public double RotationAngle => IsValid ? 2.0 * GeometryMath.SafeAcos(_a) : double.NaN;

        /// <summary>
        /// 从四个分量构造四元数
        /// </summary>
        /// <param name="a">标量部分</param>
        /// <param name="b">i分量</param>
        /// <param name="c">j分量</param>
        /// <param name="d">k分量</param>
        public Quaternion(double a, double b, double c, double d) { _a = a; _b = b; _c = c; _d = d; }

        /// <summary>
        /// 设置为绕指定轴旋转指定角度的四元数
        /// </summary>
        /// <param name="angleRadians">旋转角度（弧度）</param>
        /// <param name="axis">旋转轴（会被单位化）</param>
        public void SetRotation(double angleRadians, Vector3d axis)
        {
            if (!axis.Unitize())
            {
                this = Identity;
                return;
            }
            double half = angleRadians * 0.5;
            double s = Math.Sin(half);
            _a = Math.Cos(half);
            _b = axis.X * s;
            _c = axis.Y * s;
            _d = axis.Z * s;
        }

        /// <summary>
        /// 获取旋转的轴和角度
        /// </summary>
        /// <param name="axis">输出旋转轴</param>
        /// <param name="angleRadians">输出旋转角度（弧度）</param>
        public void GetRotation(out Vector3d axis, out double angleRadians)
        {
            angleRadians = RotationAngle;
            axis = RotationAxis;
        }

        /// <summary>
        /// 使用四元数旋转向量
        /// </summary>
        /// <param name="v">待旋转向量</param>
        /// <returns>旋转后的向量</returns>
        public Vector3d Transform(Vector3d v)
        {
            var qv = new Quaternion(0, v.X, v.Y, v.Z);
            var result = this * qv * Conjugate;
            return new Vector3d(result._b, result._c, result._d);
        }

        /// <summary>
        /// 单位化四元数（原地修改）
        /// </summary>
        /// <returns>是否成功</returns>
        public bool Unitize()
        {
            double len = Length;
            if (len <= 0.0) return false;
            double inv = 1.0 / len;
            _a *= inv; _b *= inv; _c *= inv; _d *= inv;
            return true;
        }

        /// <summary>
        /// 创建绕指定轴旋转指定角度的四元数
        /// </summary>
        /// <param name="angleRadians">旋转角度（弧度）</param>
        /// <param name="axis">旋转轴</param>
        /// <returns>旋转四元数</returns>
        public static Quaternion Rotation(double angleRadians, Vector3d axis)
        {
            if (!axis.Unitize()) return Identity;
            double half = angleRadians * 0.5;
            double s = Math.Sin(half);
            return new Quaternion(Math.Cos(half), axis.X * s, axis.Y * s, axis.Z * s);
        }

        /// <summary>
        /// 创建从一个平面旋转到另一个平面的四元数
        /// </summary>
        /// <param name="plane0">起始平面</param>
        /// <param name="plane1">目标平面</param>
        /// <returns>旋转四元数</returns>
        public static Quaternion Rotation(Plane plane0, Plane plane1)
        {
            var xform = Feii.Core.Geometry.Transform.ChangeBasis(plane1, plane0);
            double trace = xform[0, 0] + xform[1, 1] + xform[2, 2];
            if (trace > 0)
            {
                double s = Math.Sqrt(trace + 1.0) * 2.0;
                return new Quaternion(
                    0.25 * s,
                    (xform[2, 1] - xform[1, 2]) / s,
                    (xform[0, 2] - xform[2, 0]) / s,
                    (xform[1, 0] - xform[0, 1]) / s);
            }
            return Identity;
        }

        /// <summary>
        /// 球面线性插值（优化版）
        /// 使用更精确的SLERP公式，避免数值不稳定
        /// 当角度接近0时使用NLERP（快速路径）
        /// 当角度接近PI时使用特殊处理
        /// </summary>
        /// <param name="a">起始四元数</param>
        /// <param name="b">目标四元数</param>
        /// <param name="t">插值参数（0=a, 1=b）</param>
        /// <returns>插值四元数</returns>
        public static Quaternion Slerp(Quaternion a, Quaternion b, double t)
        {
            // 确保输入是单位四元数
            a.Unitize();
            b.Unitize();

            double dot = a._a * b._a + a._b * b._b + a._c * b._c + a._d * b._d;

            // 如果点积为负，取反一个四元数以选择最短路径
            if (dot < 0)
            {
                b = -b;
                dot = -dot;
            }

            // 快速路径：角度接近0时使用NLERP（线性插值+归一化）
            // 阈值0.9995对应约1.8度，误差小于0.1%
            if (dot > 0.9995)
            {
                Quaternion result = new(
                    a._a + t * (b._a - a._a),
                    a._b + t * (b._b - a._b),
                    a._c + t * (b._c - a._c),
                    a._d + t * (b._d - a._d));
                result.Unitize();
                return result;
            }

            // 标准SLERP路径
            double theta0 = GeometryMath.SafeAcos(dot);
            double theta = theta0 * t;
            double sinTheta = Math.Sin(theta);
            double sinTheta0 = Math.Sin(theta0);

            // 使用更稳定的公式：s0 = sin((1-t)*theta0) / sin(theta0)
            // 避免大数相减导致的精度损失
            double s0 = Math.Sin(theta0 - theta) / sinTheta0;
            double s1 = sinTheta / sinTheta0;

            return new(
                s0 * a._a + s1 * b._a,
                s0 * a._b + s1 * b._b,
                s0 * a._c + s1 * b._c,
                s0 * a._d + s1 * b._d);
        }

        /// <summary>
        /// 样条插值（Squad）
        /// </summary>
        /// <param name="q0">起始四元数</param>
        /// <param name="q1">起始切线四元数</param>
        /// <param name="q2">目标切线四元数</param>
        /// <param name="q3">目标四元数</param>
        /// <param name="t">插值参数（0=q0, 1=q3）</param>
        /// <returns>插值四元数</returns>
        public static Quaternion Squad(Quaternion q0, Quaternion q1, Quaternion q2, Quaternion q3, double t)
        {
            var slerp1 = Slerp(q0, q3, t);
            var slerp2 = Slerp(q1, q2, t);
            return Slerp(slerp1, slerp2, 2.0 * t * (1.0 - t));
        }

        /// <summary>
        /// 线性插值（归一化后近似球面插值）
        /// 适用于小角度差异的快速插值
        /// </summary>
        public static Quaternion Lerp(Quaternion a, Quaternion b, double t)
        {
            // 确保选择最短路径
            double dot = a._a * b._a + a._b * b._b + a._c * b._c + a._d * b._d;
            if (dot < 0)
            {
                b = -b;
            }
            Quaternion result = new(
                a._a + t * (b._a - a._a),
                a._b + t * (b._b - a._b),
                a._c + t * (b._c - a._c),
                a._d + t * (b._d - a._d));
            result.Unitize();
            return result;
        }

        #region Euler角转换

        /// <summary>
        /// Euler角序列参数结构
        /// 基于 Ken Shoemake 的算法（Graphics Gems IV）
        /// 参考 OCCT gp_Quaternion.cxx 中的 translateEulerSequence
        /// </summary>
        private readonly struct EulerSequenceParams
        {
            /// <summary>第一个旋转轴（1-based: 1=X, 2=Y, 3=Z）</summary>
            public readonly int I;

            /// <summary>下一个轴（根据 I 和 IsOdd 计算）</summary>
            public readonly int J;

            /// <summary>第三轴</summary>
            public readonly int K;

            /// <summary>前两个轴的顺序是否为奇排列（如 XZ, YX, ZY）</summary>
            public readonly bool IsOdd;

            /// <summary>是否为 Proper Euler（首尾轴相同，如 XYX, ZXZ）</summary>
            public readonly bool IsTwoAxes;

            /// <summary>是否为外旋（绕固定轴）</summary>
            public readonly bool IsExtrinsic;

            public EulerSequenceParams(int i, bool isOdd, bool isTwoAxes, bool isExtrinsic)
            {
                I = i;
                // OCCT 公式：j = 1 + (i + (isOdd ? 1 : 0)) % 3
                // k = 1 + (i + (isOdd ? 0 : 1)) % 3
                J = 1 + (i + (isOdd ? 1 : 0)) % 3;
                K = 1 + (i + (isOdd ? 0 : 1)) % 3;
                IsOdd = isOdd;
                IsTwoAxes = isTwoAxes;
                IsExtrinsic = isExtrinsic;
            }
        }

        /// <summary>
        /// 将 EulerSequence 转换为参数结构
        /// 参考 OCCT gp_Quaternion.cxx 中的 translateEulerSequence
        /// </summary>
        private static EulerSequenceParams TranslateEulerSequence(EulerSequence sequence)
        {
            // OCCT 使用 1-based 索引：1=X, 2=Y, 3=Z
            const bool F = false;
            const bool T = true;

            return sequence switch
            {
                // 外旋 Tait-Bryan（三个不同轴）
                EulerSequence.XYZ => new EulerSequenceParams(1, F, F, T),
                EulerSequence.XZY => new EulerSequenceParams(1, T, F, T),
                EulerSequence.YZX => new EulerSequenceParams(2, F, F, T),
                EulerSequence.YXZ => new EulerSequenceParams(2, T, F, T),
                EulerSequence.ZXY => new EulerSequenceParams(3, F, F, T),
                EulerSequence.ZYX => new EulerSequenceParams(3, T, F, T),

                // 内旋 Tait-Bryan
                // 内旋等价于逆序外旋，交换 Alpha 和 Gamma
                EulerSequence.IXYZ => new EulerSequenceParams(3, T, F, F),
                EulerSequence.IXZY => new EulerSequenceParams(2, F, F, F),
                EulerSequence.IYZX => new EulerSequenceParams(1, T, F, F),
                EulerSequence.IYXZ => new EulerSequenceParams(3, F, F, F),
                EulerSequence.IZXY => new EulerSequenceParams(2, T, F, F),
                EulerSequence.IZYX => new EulerSequenceParams(1, F, F, F),

                // 外旋 Proper Euler（首尾轴相同）
                EulerSequence.XYX => new EulerSequenceParams(1, F, T, T),
                EulerSequence.XZX => new EulerSequenceParams(1, T, T, T),
                EulerSequence.YZY => new EulerSequenceParams(2, F, T, T),
                EulerSequence.YXY => new EulerSequenceParams(2, T, T, T),
                EulerSequence.ZXZ => new EulerSequenceParams(3, F, T, T),
                EulerSequence.ZYZ => new EulerSequenceParams(3, T, T, T),

                // 内旋 Proper Euler
                EulerSequence.IXYX => new EulerSequenceParams(1, F, T, F),
                EulerSequence.IXZX => new EulerSequenceParams(1, T, T, F),
                EulerSequence.IYZY => new EulerSequenceParams(2, F, T, F),
                EulerSequence.IYXY => new EulerSequenceParams(2, T, T, F),
                EulerSequence.IZXZ => new EulerSequenceParams(3, F, T, F),
                EulerSequence.IZYZ => new EulerSequenceParams(3, T, T, F),

                _ => new EulerSequenceParams(1, F, F, T) // 默认 XYZ
            };
        }

        /// <summary>
        /// 从Euler角创建四元数
        /// 支持24种Euler角约定（12种Tait-Bryan + 12种Proper Euler）
        /// 基于 OCCT gp_Quaternion::SetEulerAngles 实现
        /// </summary>
        /// <param name="alpha">第一个旋转角度（弧度）</param>
        /// <param name="beta">第二个旋转角度（弧度）</param>
        /// <param name="gamma">第三个旋转角度（弧度）</param>
        /// <param name="sequence">Euler角序列约定</param>
        /// <returns>旋转四元数</returns>
        public static Quaternion FromEulerAngles(double alpha, double beta, double gamma, EulerSequence sequence)
        {
            EulerSequenceParams o = TranslateEulerSequence(sequence);

            // 内旋时交换 alpha 和 gamma
            double a = alpha, b = beta, c = gamma;
            if (!o.IsExtrinsic)
            {
                a = gamma;
                c = alpha;
            }

            // IsOdd 时取反 beta
            if (o.IsOdd)
                b = -b;

            // 半角计算
            double ti = 0.5 * a;
            double tj = 0.5 * b;
            double th = 0.5 * c;
            double ci = Math.Cos(ti);
            double cj = Math.Cos(tj);
            double ch = Math.Cos(th);
            double si = Math.Sin(ti);
            double sj = Math.Sin(tj);
            double sh = Math.Sin(th);

            double cc = ci * ch;
            double cs = ci * sh;
            double sc = si * ch;
            double ss = si * sh;

            // values[0] = w, values[1] = x, values[2] = y, values[3] = z
            double[] values = new double[4];

            if (o.IsTwoAxes)
            {
                // Proper Euler（首尾轴相同）
                values[o.I] = cj * (cs + sc);
                values[o.J] = sj * (cc + ss);
                values[o.K] = sj * (cs - sc);
                values[0] = cj * (cc - ss);
            }
            else
            {
                // Tait-Bryan（三个不同轴）
                values[o.I] = cj * sc - sj * cs;
                values[o.J] = cj * ss + sj * cc;
                values[o.K] = cj * cs - sj * sc;
                values[0] = cj * cc + sj * ss;
            }

            // IsOdd 时取反 J 分量
            if (o.IsOdd)
                values[o.J] = -values[o.J];

            return new Quaternion(values[0], values[1], values[2], values[3]);
        }

        /// <summary>
        /// 从四元数提取Euler角
        /// 基于 OCCT gp_Quaternion::GetEulerAngles 实现
        /// </summary>
        /// <param name="sequence">Euler角序列约定</param>
        /// <param name="alpha">输出的第一个旋转角度（弧度）</param>
        /// <param name="beta">输出的第二个旋转角度（弧度）</param>
        /// <param name="gamma">输出的第三个旋转角度（弧度）</param>
        /// <returns>是否成功提取（万向节锁时返回false）</returns>
        public bool ToEulerAngles(EulerSequence sequence, out double alpha, out double beta, out double gamma)
        {
            alpha = 0; beta = 0; gamma = 0;

            if (!IsValid) return false;

            // 归一化四元数
            var q = this;
            q.Unitize();

            // 构建旋转矩阵（OCCT 使用 1-based 索引）
            // OCCT 的矩阵索引：M(行, 列)，行和列都是 1-3
            // 我们使用 0-based 索引的数组，需要转换
            double[,] M = new double[4, 4]; // 使用 1-3 索引，忽略 0

            // 从四元数构建旋转矩阵
            // OCCT 的 GetMatrix 公式：
            // M(1,1) = 1.0 - (yy + zz)  其中 y, z 是四元数的 y, z 分量（乘以 2/squareNorm）
            double s = 2.0 / (q._a * q._a + q._b * q._b + q._c * q._c + q._d * q._d);
            double x2 = q._b * s, y2 = q._c * s, z2 = q._d * s;
            double xx = q._b * x2, xy = q._b * y2, xz = q._b * z2;
            double yy = q._c * y2, yz = q._c * z2, zz = q._d * z2;
            double wx = q._a * x2, wy = q._a * y2, wz = q._a * z2;

            // OCCT 矩阵（1-based 索引）
            M[1, 1] = 1.0 - (yy + zz);
            M[1, 2] = xy - wz;
            M[1, 3] = xz + wy;
            M[2, 1] = xy + wz;
            M[2, 2] = 1.0 - (xx + zz);
            M[2, 3] = yz - wx;
            M[3, 1] = xz - wy;
            M[3, 2] = yz + wx;
            M[3, 3] = 1.0 - (xx + yy);

            EulerSequenceParams o = TranslateEulerSequence(sequence);

            // 万向节锁标志
            bool gimbalLock;

            if (o.IsTwoAxes)
            {
                // Proper Euler（首尾轴相同）
                double sy = Math.Sqrt(M[o.I, o.J] * M[o.I, o.J] + M[o.I, o.K] * M[o.I, o.K]);
                // 万向节锁阈值：使用更合理的值（1e-6）
                gimbalLock = sy <= 1e-6;
                if (!gimbalLock)
                {
                    alpha = Math.Atan2(M[o.I, o.J], M[o.I, o.K]);
                    gamma = Math.Atan2(M[o.J, o.I], -M[o.K, o.I]);
                }
                else
                {
                    // 万向节锁
                    alpha = Math.Atan2(-M[o.J, o.K], M[o.J, o.J]);
                    gamma = 0.0;
                }
                beta = Math.Atan2(sy, M[o.I, o.I]);
            }
            else
            {
                // Tait-Bryan（三个不同轴）
                double cy = Math.Sqrt(M[o.I, o.I] * M[o.I, o.I] + M[o.J, o.I] * M[o.J, o.I]);
                // 万向节锁阈值：使用更合理的值（1e-6）
                gimbalLock = cy <= 1e-6;
                if (!gimbalLock)
                {
                    alpha = Math.Atan2(M[o.K, o.J], M[o.K, o.K]);
                    gamma = Math.Atan2(M[o.J, o.I], M[o.I, o.I]);
                }
                else
                {
                    // 万向节锁
                    alpha = Math.Atan2(-M[o.J, o.K], M[o.J, o.J]);
                    gamma = 0.0;
                }
                beta = Math.Atan2(-M[o.K, o.I], cy);
            }

            // IsOdd 时取反所有角度
            if (o.IsOdd)
            {
                alpha = -alpha;
                beta = -beta;
                gamma = -gamma;
            }

            // 内旋时交换 alpha 和 gamma
            if (!o.IsExtrinsic)
            {
                double temp = alpha;
                alpha = gamma;
                gamma = temp;
            }

            // 返回是否成功（非万向节锁）
            // gimbalLock 已在前面计算
            return !gimbalLock;
        }

        /// <summary>
        /// 计算两个四元数之间的角度距离（弧度）
        /// </summary>
        public static double Distance(Quaternion a, Quaternion b)
        {
            double dot = a._a * b._a + a._b * b._b + a._c * b._c + a._d * b._d;
            return 2.0 * GeometryMath.SafeAcos(Math.Abs(dot));
        }

        /// <summary>
        /// 限制最大角度旋转，从当前四元数向目标旋转，但不超过maxAngleRadians
        /// </summary>
        public static Quaternion RotateTowards(Quaternion from, Quaternion to, double maxAngleRadians)
        {
            double angle = Distance(from, to);
            if (angle <= maxAngleRadians)
                return to;
            double t = maxAngleRadians / angle;
            return Slerp(from, to, t);
        }

        /// <summary>
        /// 将四元数转换为3×3旋转矩阵
        /// GPU渲染管线必需，用于将旋转传递给着色器
        /// </summary>
        public Matrix3x3 MatrixForm
        {
            get
            {
                double a = _a, b = _b, c = _c, d = _d;
                double bb = b * b, cc = c * c, dd = d * d;
                double bc = b * c, bd = b * d, cd = c * d;
                double ac = a * c, ad = a * d, ab = a * b;
                return new Matrix3x3(
                    1.0 - 2.0 * (cc + dd), 2.0 * (bc - ad),       2.0 * (bd + ac),
                    2.0 * (bc + ad),       1.0 - 2.0 * (bb + dd), 2.0 * (cd - ab),
                    2.0 * (bd - ac),       2.0 * (cd + ab),       1.0 - 2.0 * (bb + cc));
            }
        }

        /// <summary>
        /// 四元数叉积（向量部分叉积）
        /// 结果的标量部分为0，向量部分为 (a的向量部分) × (b的向量部分)
        /// </summary>
        public static Quaternion CrossProduct(Quaternion a, Quaternion b) =>
            new(0.0, a._c * b._d - a._d * b._c, a._d * b._b - a._b * b._d, a._b * b._c - a._c * b._b);

        /// <summary>i 四元数 (0, 1, 0, 0)</summary>
        public static Quaternion I => new(0.0, 1.0, 0.0, 0.0);

        /// <summary>j 四元数 (0, 0, 1, 0)</summary>
        public static Quaternion J => new(0.0, 0.0, 1.0, 0.0);

        /// <summary>k 四元数 (0, 0, 0, 1)</summary>
        public static Quaternion K => new(0.0, 0.0, 0.0, 1.0);



        #endregion

        public static Quaternion operator *(Quaternion a, Quaternion b) => new(
            a._a * b._a - a._b * b._b - a._c * b._c - a._d * b._d,
            a._a * b._b + a._b * b._a + a._c * b._d - a._d * b._c,
            a._a * b._c - a._b * b._d + a._c * b._a + a._d * b._b,
            a._a * b._d + a._b * b._c - a._c * b._b + a._d * b._a);

        public static Quaternion operator *(Quaternion q, double s) => new(q._a * s, q._b * s, q._c * s, q._d * s);
        public static Quaternion operator *(double s, Quaternion q) => q * s;
        public static Quaternion operator +(Quaternion a, Quaternion b) => new(a._a + b._a, a._b + b._b, a._c + b._c, a._d + b._d);
        public static Quaternion operator -(Quaternion a, Quaternion b) => new(a._a - b._a, a._b - b._b, a._c - b._c, a._d - b._d);
        public static Quaternion operator -(Quaternion q) => new(-q._a, -q._b, -q._c, -q._d);
        public static Quaternion operator /(Quaternion q, double s) => new(q._a / s, q._b / s, q._c / s, q._d / s);
        public static bool operator ==(Quaternion a, Quaternion b) => a._a == b._a && a._b == b._b && a._c == b._c && a._d == b._d;
        public static bool operator !=(Quaternion a, Quaternion b) => !(a == b);

        /// <summary>
        /// 判断两个四元数是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较四元数</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Quaternion other, double epsilon) =>
            Math.Abs(_a - other._a) <= epsilon && Math.Abs(_b - other._b) <= epsilon &&
            Math.Abs(_c - other._c) <= epsilon && Math.Abs(_d - other._d) <= epsilon;

        public bool Equals(Quaternion other) => this == other;
        public override bool Equals(object? obj) => obj is Quaternion q && this == q;
        public override int GetHashCode() => HashCode.Combine(_a, _b, _c, _d);
        public override string ToString() => $"Quaternion({_a:F6}, {_b:F6}, {_c:F6}, {_d:F6})";
    }
}
