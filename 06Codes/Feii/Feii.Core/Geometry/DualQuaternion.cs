namespace Feii.Core.Geometry
{
    /// <summary>
    /// 双四元数
    /// 参考 Blender/FreeCAD 的双四元数实现
    /// 用于蒙皮动画和骨骼动画，将旋转和平移统一表示
    /// q = q_real + ε * q_dual，其中 ε² = 0
    /// </summary>
    public struct DualQuaternion : IEquatable<DualQuaternion>
    {
        private Quaternion _real;
        private Quaternion _dual;

        /// <summary>实部（旋转四元数）</summary>
        public Quaternion Real { get => _real; set => _real = value; }
        /// <summary>对偶部（平移四元数）</summary>
        public Quaternion Dual { get => _dual; set => _dual = value; }
        /// <summary>是否有效</summary>
        public bool IsValid => _real.IsValid && _dual.IsValid;
        /// <summary>单位双四元数</summary>
        public static DualQuaternion Identity => new(Quaternion.Identity, Quaternion.Zero);

        /// <summary>
        /// 从实部和对偶部构造
        /// </summary>
        public DualQuaternion(Quaternion real, Quaternion dual) { _real = real; _dual = dual; }

        /// <summary>
        /// 从Transform构造双四元数
        /// 提取Transform的旋转部分作为real，平移部分编码到dual
        /// dual = 0.5 * (tx*i + ty*j + tz*k) * real
        /// </summary>
        public DualQuaternion(Transform xform)
        {
            // 从3×3子矩阵提取旋转四元数（使用Shephard方法）
            _real = QuaternionFromMatrix(xform);
            // 从平移分量构造对偶部
            var t = xform.GetTranslation();
            _dual = 0.5 * new Quaternion(0, t.X, t.Y, t.Z) * _real;
        }

        /// <summary>
        /// 归一化双四元数
        /// </summary>
        public void Normalize()
        {
            double len = _real.Length;
            if (len < 1e-15) return;
            double inv = 1.0 / len;
            _real *= inv;
            _dual *= inv;
            // 消除实部和对偶部之间的耦合
            double dot = _real.A * _dual.A + _real.B * _dual.B + _real.C * _dual.C + _real.D * _dual.D;
            _dual -= dot * _real;
        }

        /// <summary>
        /// 双四元数乘法（组合两个刚体变换）
        /// (r1 + ε*d1)(r2 + ε*d2) = r1*r2 + ε*(r1*d2 + d1*r2)
        /// </summary>
        public static DualQuaternion operator *(DualQuaternion a, DualQuaternion b) =>
            new(a._real * b._real, a._real * b._dual + a._dual * b._real);

        /// <summary>标量乘法</summary>
        public static DualQuaternion operator *(DualQuaternion q, double s) => new(q._real * s, q._dual * s);
        /// <summary>标量乘法</summary>
        public static DualQuaternion operator *(double s, DualQuaternion q) => q * s;

        /// <summary>加法（用于混合）</summary>
        public static DualQuaternion operator +(DualQuaternion a, DualQuaternion b) => new(a._real + b._real, a._dual + b._dual);

        /// <summary>
        /// 转换为Transform矩阵
        /// </summary>
        public Transform ToTransform()
        {
            var normalized = this;
            normalized.Normalize();

            var r = normalized._real;
            r.Unitize();

            // 从实部提取旋转矩阵
            var rot = r.MatrixForm;

            // 从对偶部提取平移：t = 2 * dual * conjugate(real) 的向量部分
            var conjReal = r.Conjugate;
            var tQuat = 2.0 * (normalized._dual * conjReal);

            var xform = Transform.Identity;
            xform[0, 0] = rot[0, 0]; xform[0, 1] = rot[0, 1]; xform[0, 2] = rot[0, 2];
            xform[1, 0] = rot[1, 0]; xform[1, 1] = rot[1, 1]; xform[1, 2] = rot[1, 2];
            xform[2, 0] = rot[2, 0]; xform[2, 1] = rot[2, 1]; xform[2, 2] = rot[2, 2];
            xform[0, 3] = tQuat.B;
            xform[1, 3] = tQuat.C;
            xform[2, 3] = tQuat.D;

            return xform;
        }

        /// <summary>
        /// 双四元数线性混合（DLB）
        /// 蒙皮动画的标准混合方法
        /// </summary>
        public static DualQuaternion Blend(DualQuaternion a, DualQuaternion b, double t)
        {
            // 确保选择最短路径
            double dot = a._real.A * b._real.A + a._real.B * b._real.B +
                         a._real.C * b._real.C + a._real.D * b._real.D;
            if (dot < 0) b = new DualQuaternion(-b._real, -b._dual);

            var result = (1.0 - t) * a + t * b;
            result.Normalize();
            return result;
        }

        /// <summary>
        /// 从旋转矩阵提取四元数（Shephard方法）
        /// </summary>
        private static Quaternion QuaternionFromMatrix(Transform xform)
        {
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
            // 找对角线最大元素
            if (xform[0, 0] > xform[1, 1] && xform[0, 0] > xform[2, 2])
            {
                double s = Math.Sqrt(1.0 + xform[0, 0] - xform[1, 1] - xform[2, 2]) * 2.0;
                return new Quaternion(
                    (xform[2, 1] - xform[1, 2]) / s,
                    0.25 * s,
                    (xform[0, 1] + xform[1, 0]) / s,
                    (xform[0, 2] + xform[2, 0]) / s);
            }
            if (xform[1, 1] > xform[2, 2])
            {
                double s = Math.Sqrt(1.0 + xform[1, 1] - xform[0, 0] - xform[2, 2]) * 2.0;
                return new Quaternion(
                    (xform[0, 2] - xform[2, 0]) / s,
                    (xform[0, 1] + xform[1, 0]) / s,
                    0.25 * s,
                    (xform[1, 2] + xform[2, 1]) / s);
            }
            else
            {
                double s = Math.Sqrt(1.0 + xform[2, 2] - xform[0, 0] - xform[1, 1]) * 2.0;
                return new Quaternion(
                    (xform[1, 0] - xform[0, 1]) / s,
                    (xform[0, 2] + xform[2, 0]) / s,
                    (xform[1, 2] + xform[2, 1]) / s,
                    0.25 * s);
            }
        }

        public bool Equals(DualQuaternion other) => _real == other._real && _dual == other._dual;
        public override bool Equals(object? obj) => obj is DualQuaternion dq && this == dq;
        public override int GetHashCode() => HashCode.Combine(_real, _dual);
        public override string ToString() => $"DualQuaternion(Real={_real}, Dual={_dual})";

        public static bool operator ==(DualQuaternion a, DualQuaternion b) => a._real == b._real && a._dual == b._dual;
        public static bool operator !=(DualQuaternion a, DualQuaternion b) => !(a == b);
    }
}
