using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 4×4变换矩阵
    /// 对标 Rhino.Geometry.Transform
    /// 使用行主序存储，m[i][j] 表示第i行第j列
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8, Size = 128)]
    public struct Transform : IEquatable<Transform>
    {
        private double m_00, m_01, m_02, m_03;
        private double m_10, m_11, m_12, m_13;
        private double m_20, m_21, m_22, m_23;
        private double m_30, m_31, m_32, m_33;

        /// <summary>单位矩阵</summary>
        public static Transform Identity => new() { m_00 = 1, m_11 = 1, m_22 = 1, m_33 = 1 };

        /// <summary>未设置值</summary>
        public static Transform Unset => new() { m_00 = GeometryMath.UnsetValue };

        /// <summary>
        /// 按行列索引访问矩阵元素
        /// </summary>
        /// <param name="row">行索引（0~3）</param>
        /// <param name="column">列索引（0~3）</param>
        public double this[int row, int column]
        {
            get => (row, column) switch
            {
                (0, 0) => m_00, (0, 1) => m_01, (0, 2) => m_02, (0, 3) => m_03,
                (1, 0) => m_10, (1, 1) => m_11, (1, 2) => m_12, (1, 3) => m_13,
                (2, 0) => m_20, (2, 1) => m_21, (2, 2) => m_22, (2, 3) => m_23,
                (3, 0) => m_30, (3, 1) => m_31, (3, 2) => m_32, (3, 3) => m_33,
                _ => throw new ArgumentOutOfRangeException(nameof(row))
            };
            set
            {
                switch ((row, column))
                {
                    case (0, 0): m_00 = value; break; case (0, 1): m_01 = value; break;
                    case (0, 2): m_02 = value; break; case (0, 3): m_03 = value; break;
                    case (1, 0): m_10 = value; break; case (1, 1): m_11 = value; break;
                    case (1, 2): m_12 = value; break; case (1, 3): m_13 = value; break;
                    case (2, 0): m_20 = value; break; case (2, 1): m_21 = value; break;
                    case (2, 2): m_22 = value; break; case (2, 3): m_23 = value; break;
                    case (3, 0): m_30 = value; break; case (3, 1): m_31 = value; break;
                    case (3, 2): m_32 = value; break; case (3, 3): m_33 = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(row));
                }
            }
        }

        /// <summary>矩阵元素M00</summary>
        public double M00 { get => m_00; set => m_00 = value; }
        /// <summary>矩阵元素M01</summary>
        public double M01 { get => m_01; set => m_01 = value; }
        /// <summary>矩阵元素M02</summary>
        public double M02 { get => m_02; set => m_02 = value; }
        /// <summary>矩阵元素M03</summary>
        public double M03 { get => m_03; set => m_03 = value; }
        /// <summary>矩阵元素M10</summary>
        public double M10 { get => m_10; set => m_10 = value; }
        /// <summary>矩阵元素M11</summary>
        public double M11 { get => m_11; set => m_11 = value; }
        /// <summary>矩阵元素M12</summary>
        public double M12 { get => m_12; set => m_12 = value; }
        /// <summary>矩阵元素M13</summary>
        public double M13 { get => m_13; set => m_13 = value; }
        /// <summary>矩阵元素M20</summary>
        public double M20 { get => m_20; set => m_20 = value; }
        /// <summary>矩阵元素M21</summary>
        public double M21 { get => m_21; set => m_21 = value; }
        /// <summary>矩阵元素M22</summary>
        public double M22 { get => m_22; set => m_22 = value; }
        /// <summary>矩阵元素M23</summary>
        public double M23 { get => m_23; set => m_23 = value; }
        /// <summary>矩阵元素M30</summary>
        public double M30 { get => m_30; set => m_30 = value; }
        /// <summary>矩阵元素M31</summary>
        public double M31 { get => m_31; set => m_31 = value; }
        /// <summary>矩阵元素M32</summary>
        public double M32 { get => m_32; set => m_32 = value; }
        /// <summary>矩阵元素M33</summary>
        public double M33 { get => m_33; set => m_33 = value; }

        /// <summary>矩阵是否有效</summary>
        public bool IsValid => GeometryMath.IsValidDouble(m_00) && GeometryMath.IsValidDouble(m_01) &&
                               GeometryMath.IsValidDouble(m_02) && GeometryMath.IsValidDouble(m_03) &&
                               GeometryMath.IsValidDouble(m_10) && GeometryMath.IsValidDouble(m_11) &&
                               GeometryMath.IsValidDouble(m_12) && GeometryMath.IsValidDouble(m_13) &&
                               GeometryMath.IsValidDouble(m_20) && GeometryMath.IsValidDouble(m_21) &&
                               GeometryMath.IsValidDouble(m_22) && GeometryMath.IsValidDouble(m_23) &&
                               GeometryMath.IsValidDouble(m_30) && GeometryMath.IsValidDouble(m_31) &&
                               GeometryMath.IsValidDouble(m_32) && GeometryMath.IsValidDouble(m_33);

        /// <summary>是否为单位矩阵</summary>
        public bool IsIdentity => this == Identity;

        /// <summary>是否为刚体变换</summary>
        public bool IsRigid => SimilarityType != TransformSimilarityType.NotSimilarity;

        /// <summary>变换相似性类型</summary>
        public TransformSimilarityType SimilarityType => ComputeSimilarityType();

        /// <summary>变换刚性类型</summary>
        public TransformRigidType RigidType => ComputeRigidType();

        public static Transform operator *(Transform a, Transform b) => Multiply(a, b);

        public static Point3d operator *(Transform a, Point3d b)
        {
            double w = a.m_30 * b.X + a.m_31 * b.Y + a.m_32 * b.Z + a.m_33;
            if (w != 0.0) w = 1.0 / w; else return Point3d.Unset;
            double x = w * (a.m_00 * b.X + a.m_01 * b.Y + a.m_02 * b.Z + a.m_03);
            double y = w * (a.m_10 * b.X + a.m_11 * b.Y + a.m_12 * b.Z + a.m_13);
            double z = w * (a.m_20 * b.X + a.m_21 * b.Y + a.m_22 * b.Z + a.m_23);
            return new Point3d(x, y, z);
        }

        public static bool operator ==(Transform a, Transform b) =>
            a.m_00 == b.m_00 && a.m_01 == b.m_01 && a.m_02 == b.m_02 && a.m_03 == b.m_03 &&
            a.m_10 == b.m_10 && a.m_11 == b.m_11 && a.m_12 == b.m_12 && a.m_13 == b.m_13 &&
            a.m_20 == b.m_20 && a.m_21 == b.m_21 && a.m_22 == b.m_22 && a.m_23 == b.m_23 &&
            a.m_30 == b.m_30 && a.m_31 == b.m_31 && a.m_32 == b.m_32 && a.m_33 == b.m_33;

        public static bool operator !=(Transform a, Transform b) => !(a == b);

        /// <summary>
        /// 创建平移变换
        /// </summary>
        /// <param name="vector">平移向量</param>
        /// <returns>平移变换矩阵</returns>
        public static Transform Translation(Vector3d vector) => Translation(vector.X, vector.Y, vector.Z);

        /// <summary>
        /// 创建平移变换
        /// </summary>
        /// <param name="dx">X方向平移量</param>
        /// <param name="dy">Y方向平移量</param>
        /// <param name="dz">Z方向平移量</param>
        /// <returns>平移变换矩阵</returns>
        public static Transform Translation(double dx, double dy, double dz)
        {
            var t = Identity;
            t.m_03 = dx; t.m_13 = dy; t.m_23 = dz;
            return t;
        }

        /// <summary>
        /// 创建缩放变换
        /// </summary>
        /// <param name="center">缩放中心</param>
        /// <param name="factor">缩放因子</param>
        /// <returns>缩放变换矩阵</returns>
        public static Transform Scale(Point3d center, double factor)
        {
            var t = Identity;
            t.m_00 = factor; t.m_11 = factor; t.m_22 = factor;
            t.m_03 = center.X * (1.0 - factor);
            t.m_13 = center.Y * (1.0 - factor);
            t.m_23 = center.Z * (1.0 - factor);
            return t;
        }

        /// <summary>
        /// 创建旋转变换
        /// </summary>
        /// <param name="angleRadians">旋转角度（弧度）</param>
        /// <param name="axis">旋转轴</param>
        /// <param name="center">旋转中心</param>
        /// <returns>旋转变换矩阵</returns>
        public static Transform Rotation(double angleRadians, Vector3d axis, Point3d center)
        {
            if (axis.Length < GeometryMath.Epsilon)
                throw new ArgumentException("旋转轴不能为零向量", nameof(axis));
            // 委托给 Matrix3x3.Rotation 统一 Rodrigues 公式实现
            var rot3x3 = Matrix3x3.Rotation(angleRadians, axis);
            var r = Identity;
            r.m_00 = rot3x3[0, 0]; r.m_01 = rot3x3[0, 1]; r.m_02 = rot3x3[0, 2];
            r.m_10 = rot3x3[1, 0]; r.m_11 = rot3x3[1, 1]; r.m_12 = rot3x3[1, 2];
            r.m_20 = rot3x3[2, 0]; r.m_21 = rot3x3[2, 1]; r.m_22 = rot3x3[2, 2];
            if (center != Point3d.Origin)
            {
                var toOrigin = Translation(-center.X, -center.Y, -center.Z);
                var fromOrigin = Translation(center.X, center.Y, center.Z);
                r = fromOrigin * r * toOrigin;
            }
            return r;
        }

        /// <summary>
        /// 创建绕原点的旋转变换
        /// </summary>
        /// <param name="angleRadians">旋转角度（弧度）</param>
        /// <param name="axis">旋转轴</param>
        /// <returns>旋转变换矩阵</returns>
        public static Transform Rotation(double angleRadians, Vector3d axis) => Rotation(angleRadians, axis, Point3d.Origin);

        /// <summary>
        /// 创建镜像变换
        /// </summary>
        /// <param name="plane">镜像平面</param>
        /// <returns>镜像变换矩阵</returns>
        public static Transform Mirror(Plane plane)
        {
            var t = Identity;
            double a = plane.ZAxis.X, b = plane.ZAxis.Y, c = plane.ZAxis.Z;
            double d = -Vector3d.DotProduct(plane.ZAxis, plane.Origin - Point3d.Origin);
            t.m_00 = 1.0 - 2.0 * a * a; t.m_01 = -2.0 * a * b; t.m_02 = -2.0 * a * c; t.m_03 = -2.0 * a * d;
            t.m_10 = -2.0 * a * b; t.m_11 = 1.0 - 2.0 * b * b; t.m_12 = -2.0 * b * c; t.m_13 = -2.0 * b * d;
            t.m_20 = -2.0 * a * c; t.m_21 = -2.0 * b * c; t.m_22 = 1.0 - 2.0 * c * c; t.m_23 = -2.0 * c * d;
            return t;
        }

        /// <summary>
        /// 创建基变换矩阵
        /// </summary>
        /// <param name="plane0">源平面</param>
        /// <param name="plane1">目标平面</param>
        /// <returns>基变换矩阵</returns>
        public static Transform ChangeBasis(Plane plane0, Plane plane1)
        {
            var xform = Identity;
            for (int i = 0; i < 3; i++)
            {
                xform[i, 0] = plane1.XAxis[i];
                xform[i, 1] = plane1.YAxis[i];
                xform[i, 2] = plane1.ZAxis[i];
            }
            var invXform = xform;
            if (!Invert(ref invXform)) return Unset;
            var toWorld = Identity;
            for (int i = 0; i < 3; i++)
            {
                toWorld[0, i] = plane0.XAxis[i];
                toWorld[1, i] = plane0.YAxis[i];
                toWorld[2, i] = plane0.ZAxis[i];
                toWorld[i, 3] = -plane0.Origin[i];
            }
            return invXform * toWorld;
        }

        /// <summary>
        /// 创建从一个平面到另一个平面的变换
        /// </summary>
        /// <param name="sourcePlane">源平面</param>
        /// <param name="targetPlane">目标平面</param>
        /// <returns>变换矩阵</returns>
        public static Transform PlaneToPlane(Plane sourcePlane, Plane targetPlane)
        {
            var rotation = ChangeBasis(sourcePlane, targetPlane);
            var translation = Translation(targetPlane.Origin - sourcePlane.Origin);
            return translation * rotation;
        }

        private static Transform Multiply(Transform a, Transform b)
        {
            var r = new Transform();
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                {
                    double sum = 0;
                    for (int k = 0; k < 4; k++) sum += a[i, k] * b[k, j];
                    r[i, j] = sum;
                }
            return r;
        }

        private static bool Invert(ref Transform t)
        {
            var m = new double[4, 4];
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) m[i, j] = t[i, j];
            var idx = new int[4];
            for (int i = 0; i < 4; i++)
            {
                double big = 0; int pivot = -1;
                for (int j = i; j < 4; j++) if (Math.Abs(m[j, i]) > big) { big = Math.Abs(m[j, i]); pivot = j; }
                if (pivot < 0) return false;
                idx[i] = pivot;
                for (int j = 0; j < 4; j++) (m[i, j], m[pivot, j]) = (m[pivot, j], m[i, j]);
                double div = m[i, i]; if (Math.Abs(div) < 1e-15) return false;
                m[i, i] = 1.0;
                for (int j = 0; j < 4; j++) m[i, j] /= div;
                for (int k = 0; k < 4; k++)
                {
                    if (k == i) continue;
                    double factor = m[k, i]; m[k, i] = 0;
                    for (int j = 0; j < 4; j++) m[k, j] -= factor * m[i, j];
                }
            }
            for (int i = 3; i >= 0; i--)
                for (int j = 0; j < 4; j++) (m[i, j], m[idx[i], j]) = (m[idx[i], j], m[i, j]);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) t[i, j] = m[i, j];
            return true;
        }

        public bool TryGetInverse(out Transform inverse)
        {
            inverse = this;
            bool success = Invert(ref inverse);
            if (!success)
            {
                // 不可逆时返回Unset，与Matrix3x3.TryInverse行为一致
                inverse = Unset;
            }
            return success;
        }

        public Transform Inverse
        {
            get
            {
                var inv = this;
                return Invert(ref inv) ? inv : Unset;
            }
        }

        private TransformSimilarityType ComputeSimilarityType()
        {
            if (!IsValid) return TransformSimilarityType.NotSimilarity;
            double det = Determinant();
            if (Math.Abs(Math.Abs(det) - 1.0) > 1e-6) return TransformSimilarityType.NotSimilarity;
            return det > 0 ? TransformSimilarityType.OrientationPreserving : TransformSimilarityType.OrientationReversing;
        }

        private TransformRigidType ComputeRigidType()
        {
            var sim = SimilarityType;
            if (sim == TransformSimilarityType.NotSimilarity) return TransformRigidType.None;
            // Both OrientationPreserving (rotation+translation) and OrientationReversing (reflection) are rigid
            return TransformRigidType.Rigid;
        }

        /// <summary>
        /// 计算行列式
        /// </summary>
        /// <returns>行列式值</returns>
        public double Determinant()
        {
            return m_00 * (m_11 * (m_22 * m_33 - m_23 * m_32) - m_12 * (m_21 * m_33 - m_23 * m_31) + m_13 * (m_21 * m_32 - m_22 * m_31))
                 - m_01 * (m_10 * (m_22 * m_33 - m_23 * m_32) - m_12 * (m_20 * m_33 - m_23 * m_30) + m_13 * (m_20 * m_32 - m_22 * m_30))
                 + m_02 * (m_10 * (m_21 * m_33 - m_23 * m_31) - m_11 * (m_20 * m_33 - m_23 * m_30) + m_13 * (m_20 * m_31 - m_21 * m_30))
                 - m_03 * (m_10 * (m_21 * m_32 - m_22 * m_31) - m_11 * (m_20 * m_32 - m_22 * m_30) + m_12 * (m_20 * m_31 - m_21 * m_30));
        }

        public bool Equals(Transform other) => this == other;
        public override bool Equals(object? obj) => obj is Transform t && this == t;
        public override int GetHashCode() => HashCode.Combine(m_00, m_11, m_22, m_33);
        public override string ToString() => $"Transform(Det={Determinant():F6})";

        public TransformType GetTransformType()
        {
            if (!IsValid) return TransformType.Invalid;

            bool isIdentity = Math.Abs(m_00 - 1) < 1e-10 && Math.Abs(m_11 - 1) < 1e-10 && Math.Abs(m_22 - 1) < 1e-10 &&
                              Math.Abs(m_01) < 1e-10 && Math.Abs(m_02) < 1e-10 &&
                              Math.Abs(m_10) < 1e-10 && Math.Abs(m_12) < 1e-10 &&
                              Math.Abs(m_20) < 1e-10 && Math.Abs(m_21) < 1e-10 &&
                              Math.Abs(m_03) < 1e-10 && Math.Abs(m_13) < 1e-10 && Math.Abs(m_23) < 1e-10;
            if (isIdentity) return TransformType.Identity;

            bool isTranslation = Math.Abs(m_00 - 1) < 1e-10 && Math.Abs(m_11 - 1) < 1e-10 && Math.Abs(m_22 - 1) < 1e-10 &&
                                 Math.Abs(m_01) < 1e-10 && Math.Abs(m_02) < 1e-10 &&
                                 Math.Abs(m_10) < 1e-10 && Math.Abs(m_12) < 1e-10 &&
                                 Math.Abs(m_20) < 1e-10 && Math.Abs(m_21) < 1e-10;
            if (isTranslation) return TransformType.Translation;

            bool isRotation = Math.Abs(m_03) < 1e-10 && Math.Abs(m_13) < 1e-10 && Math.Abs(m_23) < 1e-10 &&
                              Math.Abs(Determinant() - 1) < 1e-6;
            if (isRotation) return TransformType.Rotation;

            double scale = Math.Pow(Math.Abs(Determinant()), 1.0 / 3.0);
            bool isUniformScale = Math.Abs(m_00 - scale) < 1e-6 && Math.Abs(m_11 - scale) < 1e-6 && Math.Abs(m_22 - scale) < 1e-6 &&
                                  Math.Abs(m_01) < 1e-6 && Math.Abs(m_02) < 1e-6 &&
                                  Math.Abs(m_10) < 1e-6 && Math.Abs(m_12) < 1e-6 &&
                                  Math.Abs(m_20) < 1e-6 && Math.Abs(m_21) < 1e-6;
            if (isUniformScale) return TransformType.UniformScale;

            // 透视投影：m_32 != 0 且 m_33 == 0，第四行非标准仿射
            if (Math.Abs(m_32) > 1e-10 && Math.Abs(m_33) < 1e-10)
                return TransformType.PerspectiveProjection;

            // 平面投影：3×3子矩阵为 I - n*n^T（对称幂等矩阵），m_30=m_31=m_32=0, m_33=1
            bool isProjection = Math.Abs(m_30) < 1e-10 && Math.Abs(m_31) < 1e-10 && Math.Abs(m_32) < 1e-10
                             && Math.Abs(m_33 - 1.0) < 1e-10
                             && Math.Abs(m_01 - m_10) < 1e-6 && Math.Abs(m_02 - m_20) < 1e-6 && Math.Abs(m_12 - m_21) < 1e-6;
            if (isProjection) return TransformType.Projection;

            return TransformType.General;
        }

        public bool TryGetSRTDecomposition(out double scale, out Vector3d translation)
        {
            scale = 1.0;
            translation = new Vector3d(m_03, m_13, m_23);

            double sx = Math.Sqrt(m_00 * m_00 + m_10 * m_10 + m_20 * m_20);
            double sy = Math.Sqrt(m_01 * m_01 + m_11 * m_11 + m_21 * m_21);
            double sz = Math.Sqrt(m_02 * m_02 + m_12 * m_12 + m_22 * m_22);

            if (sx < 1e-10 || sy < 1e-10 || sz < 1e-10)
                return false;

            scale = Math.Pow(sx * sy * sz, 1.0 / 3.0);
            return true;
        }

        public double GetUniformScale()
        {
            double sx = Math.Sqrt(m_00 * m_00 + m_10 * m_10 + m_20 * m_20);
            double sy = Math.Sqrt(m_01 * m_01 + m_11 * m_11 + m_21 * m_21);
            double sz = Math.Sqrt(m_02 * m_02 + m_12 * m_12 + m_22 * m_22);
            return Math.Pow(sx * sy * sz, 1.0 / 3.0);
        }

        public Vector3d GetTranslation() => new(m_03, m_13, m_23);

        /// <summary>
        /// 创建透视投影矩阵
        /// 对标 RhinoCommon Transform.PerspectiveProjection
        /// </summary>
        /// <param name="fovY">垂直视场角（弧度）</param>
        /// <param name="aspect">宽高比</param>
        /// <param name="nearDistance">近裁剪面距离</param>
        /// <param name="farDistance">远裁剪面距离</param>
        /// <returns>透视投影矩阵</returns>
        public static Transform PerspectiveProjection(double fovY, double aspect, double nearDistance, double farDistance)
        {
            double f = 1.0 / Math.Tan(fovY * 0.5);
            var t = new Transform();
            t.m_00 = f / aspect;
            t.m_11 = f;
            // Vulkan/D3D11深度范围[0,1]：z_ndc = far/(near-far)*z + far*near/(near-far)
            // ★ 暂时恢复原公式，等待进一步诊断
            t.m_22 = farDistance / (nearDistance - farDistance);
            t.m_23 = farDistance * nearDistance / (nearDistance - farDistance);
            t.m_32 = -1.0;
            t.m_33 = 0.0;
            return t;
        }

        /// <summary>
        /// 创建正交投影矩阵
        /// 对标 RhinoCommon Transform.OrthographicProjection
        /// </summary>
        /// <param name="left">左裁剪面</param>
        /// <param name="right">右裁剪面</param>
        /// <param name="bottom">下裁剪面</param>
        /// <param name="top">上裁剪面</param>
        /// <param name="nearDistance">近裁剪面距离</param>
        /// <param name="farDistance">远裁剪面距离</param>
        /// <returns>正交投影矩阵</returns>
        public static Transform OrthographicProjection(double left, double right, double bottom, double top, double nearDistance, double farDistance)
        {
            var t = new Transform();
            t.m_00 = 2.0 / (right - left);
            t.m_11 = 2.0 / (top - bottom);
            // Vulkan/D3D11深度范围[0,1]：z_ndc = 2/(near-far)*z + near/(near-far)  → 修正为 1/(near-far)*z + near/(near-far)
            t.m_22 = 1.0 / (nearDistance - farDistance);
            t.m_03 = -(right + left) / (right - left);
            t.m_13 = -(top + bottom) / (top - bottom);
            t.m_23 = nearDistance / (nearDistance - farDistance);
            t.m_33 = 1.0;
            return t;
        }

        /// <summary>
        /// 创建视图变换矩阵（LookAt）
        /// 对标 RhinoCommon Transform.LookAt
        /// </summary>
        /// <param name="eye">相机位置</param>
        /// <param name="target">目标点</param>
        /// <param name="up">上方向</param>
        /// <returns>视图变换矩阵</returns>
        public static Transform LookAt(Point3d eye, Point3d target, Vector3d up)
        {
            var zAxis = (eye - target);
            zAxis.Unitize();
            var xAxis = Vector3d.CrossProduct(up, zAxis);

            // 当up与zAxis平行时，CrossProduct为零向量，需要选择替代的up方向
            if (xAxis.Length < GeometryMath.Epsilon)
            {
                // 尝试使用X轴作为替代up
                var altUp = Vector3d.XAxis;
                xAxis = Vector3d.CrossProduct(altUp, zAxis);
                if (xAxis.Length < GeometryMath.Epsilon)
                {
                    // X轴也平行，使用Y轴
                    altUp = Vector3d.YAxis;
                    xAxis = Vector3d.CrossProduct(altUp, zAxis);
                }
            }

            xAxis.Unitize();
            var yAxis = Vector3d.CrossProduct(zAxis, xAxis);

            var t = new Transform();
            t.m_00 = xAxis.X; t.m_01 = xAxis.Y; t.m_02 = xAxis.Z; t.m_03 = -Vector3d.DotProduct(xAxis, eye - Point3d.Origin);
            t.m_10 = yAxis.X; t.m_11 = yAxis.Y; t.m_12 = yAxis.Z; t.m_13 = -Vector3d.DotProduct(yAxis, eye - Point3d.Origin);
            t.m_20 = zAxis.X; t.m_21 = zAxis.Y; t.m_22 = zAxis.Z; t.m_23 = -Vector3d.DotProduct(zAxis, eye - Point3d.Origin);
            t.m_30 = 0.0;     t.m_31 = 0.0;     t.m_32 = 0.0;     t.m_33 = 1.0;
            return t;
        }

        /// <summary>
        /// 创建平面投影变换
        /// 对标 RhinoCommon Transform.Projection
        /// 将点投影到指定平面上
        /// </summary>
        /// <param name="plane">目标投影平面</param>
        /// <returns>投影变换矩阵</returns>
        public static Transform Projection(Plane plane)
        {
            double nx = plane.ZAxis.X, ny = plane.ZAxis.Y, nz = plane.ZAxis.Z;
            var t = new Transform();
            t.m_00 = 1.0 - nx * nx; t.m_01 = -nx * ny;      t.m_02 = -nx * nz;      t.m_03 = 0.0;
            t.m_10 = -ny * nx;      t.m_11 = 1.0 - ny * ny;  t.m_12 = -ny * nz;      t.m_13 = 0.0;
            t.m_20 = -nz * nx;      t.m_21 = -nz * ny;       t.m_22 = 1.0 - nz * nz; t.m_23 = 0.0;
            t.m_30 = 0.0;           t.m_31 = 0.0;            t.m_32 = 0.0;           t.m_33 = 1.0;

            // 平移分量：将投影后的点偏移到平面的位置
            double d = Vector3d.DotProduct(plane.ZAxis, plane.Origin - Point3d.Origin);
            t.m_03 = nx * d;
            t.m_13 = ny * d;
            t.m_23 = nz * d;
            return t;
        }

        /// <summary>
        /// 创建透视投影变换（投影到指定视点）
        /// 对标 RhinoCommon Transform.PerspectiveProjection(Plane, Point3d)
        /// </summary>
        /// <param name="plane">投影平面</param>
        /// <param name="point">视点</param>
        /// <returns>透视投影矩阵</returns>
        public static Transform PerspectiveProjection(Plane plane, Point3d point)
        {
            double nx = plane.ZAxis.X, ny = plane.ZAxis.Y, nz = plane.ZAxis.Z;
            double d = Vector3d.DotProduct(plane.ZAxis, plane.Origin - Point3d.Origin);
            double w = Vector3d.DotProduct(plane.ZAxis, point - Point3d.Origin) - d;

            if (Math.Abs(w) < GeometryMath.Epsilon)
                return Unset;

            var t = new Transform();
            t.m_00 = w - nx * (point - Point3d.Origin).X; t.m_01 = -ny * (point - Point3d.Origin).X; t.m_02 = -nz * (point - Point3d.Origin).X; t.m_03 = d * (point - Point3d.Origin).X;
            t.m_10 = -nx * (point - Point3d.Origin).Y; t.m_11 = w - ny * (point - Point3d.Origin).Y; t.m_12 = -nz * (point - Point3d.Origin).Y; t.m_13 = d * (point - Point3d.Origin).Y;
            t.m_20 = -nx * (point - Point3d.Origin).Z; t.m_21 = -ny * (point - Point3d.Origin).Z; t.m_22 = w - nz * (point - Point3d.Origin).Z; t.m_23 = d * (point - Point3d.Origin).Z;
            t.m_30 = -nx; t.m_31 = -ny; t.m_32 = -nz; t.m_33 = w + d;
            return t;
        }

        /// <summary>
        /// 获取变换的缩放类型
        /// </summary>
        public TransformScaleType ScaleType
        {
            get
            {
                double sx = Math.Sqrt(m_00 * m_00 + m_10 * m_10 + m_20 * m_20);
                double sy = Math.Sqrt(m_01 * m_01 + m_11 * m_11 + m_21 * m_21);
                double sz = Math.Sqrt(m_02 * m_02 + m_12 * m_12 + m_22 * m_22);

                if (Math.Abs(sx - 1.0) < Precision.Confusion &&
                    Math.Abs(sy - 1.0) < Precision.Confusion &&
                    Math.Abs(sz - 1.0) < Precision.Confusion)
                    return TransformScaleType.NoScale;

                if (Math.Abs(sx - sy) < Precision.Confusion && Math.Abs(sy - sz) < Precision.Confusion)
                    return TransformScaleType.Uniform;

                return TransformScaleType.NonUniform;
            }
        }

        /// <summary>
        /// 正交化变换矩阵
        /// 使用Gram-Schmidt正交化防止浮点累积误差
        /// 保持平移分量不变，仅正交化3×3旋转/缩放子矩阵
        /// </summary>
        public void Orthogonalize()
        {
            // 提取三个行向量
            var row0 = new Vector3d(m_00, m_01, m_02);
            var row1 = new Vector3d(m_10, m_11, m_12);
            var row2 = new Vector3d(m_20, m_21, m_22);

            // Gram-Schmidt正交化
            var u0 = row0.Normalized;
            if (!u0.IsValid) return;

            var u1 = row1 - u0 * Vector3d.DotProduct(row1, u0);
            u1 = u1.Normalized;
            if (!u1.IsValid) return;

            var u2 = row2 - u0 * Vector3d.DotProduct(row2, u0) - u1 * Vector3d.DotProduct(row2, u1);
            u2 = u2.Normalized;
            if (!u2.IsValid) return;

            m_00 = u0.X; m_01 = u0.Y; m_02 = u0.Z;
            m_10 = u1.X; m_11 = u1.Y; m_12 = u1.Z;
            m_20 = u2.X; m_21 = u2.Y; m_22 = u2.Z;
        }

        /// <summary>
        /// 相似变换分解
        /// 从4×4矩阵分解出均匀缩放、旋转和平移
        /// 提取3×3子矩阵的列向量长度作为缩放因子，归一化后提取旋转四元数，平移分量直接读取
        /// </summary>
        /// <param name="scale">输出的均匀缩放因子</param>
        /// <param name="rotation">输出的旋转四元数</param>
        /// <param name="translation">输出的平移向量</param>
        /// <returns>是否为相似变换（三个轴缩放因子一致）</returns>
        public bool DecomposeSimilarity(out double scale, out Quaternion rotation, out Vector3d translation)
        {
            scale = 1.0;
            rotation = Quaternion.Identity;
            translation = new Vector3d(m_03, m_13, m_23);

            // 提取3×3子矩阵的列向量长度（行主序中，列向量由行元素组成）
            double sx = Math.Sqrt(m_00 * m_00 + m_10 * m_10 + m_20 * m_20);
            double sy = Math.Sqrt(m_01 * m_01 + m_11 * m_11 + m_21 * m_21);
            double sz = Math.Sqrt(m_02 * m_02 + m_12 * m_12 + m_22 * m_22);

            // 任一轴缩放为零则无法分解
            if (sx < Precision.Confusion || sy < Precision.Confusion || sz < Precision.Confusion)
                return false;

            // 检查是否为均匀缩放（相似变换要求）
            bool isSimilarity = Math.Abs(sx - sy) < Precision.Confusion && Math.Abs(sy - sz) < Precision.Confusion;
            if (!isSimilarity)
                return false;

            scale = sx;

            // 归一化3×3子矩阵提取旋转部分
            double invSx = 1.0 / sx, invSy = 1.0 / sy, invSz = 1.0 / sz;
            double r00 = m_00 * invSx, r01 = m_01 * invSy, r02 = m_02 * invSz;
            double r10 = m_10 * invSx, r11 = m_11 * invSy, r12 = m_12 * invSz;
            double r20 = m_20 * invSx, r21 = m_21 * invSy, r22 = m_22 * invSz;

            // 从旋转矩阵提取四元数（Shephard方法，选择最大对角线元素避免数值不稳定）
            double trace = r00 + r11 + r22;
            if (trace > 0)
            {
                double s = Math.Sqrt(trace + 1.0) * 2.0;
                rotation = new Quaternion(
                    0.25 * s,
                    (r21 - r12) / s,
                    (r02 - r20) / s,
                    (r10 - r01) / s);
            }
            else if (r00 > r11 && r00 > r22)
            {
                double s = Math.Sqrt(1.0 + r00 - r11 - r22) * 2.0;
                rotation = new Quaternion(
                    (r21 - r12) / s,
                    0.25 * s,
                    (r01 + r10) / s,
                    (r02 + r20) / s);
            }
            else if (r11 > r22)
            {
                double s = Math.Sqrt(1.0 + r11 - r00 - r22) * 2.0;
                rotation = new Quaternion(
                    (r02 - r20) / s,
                    (r01 + r10) / s,
                    0.25 * s,
                    (r12 + r21) / s);
            }
            else
            {
                double s = Math.Sqrt(1.0 + r22 - r00 - r11) * 2.0;
                rotation = new Quaternion(
                    (r10 - r01) / s,
                    (r02 + r20) / s,
                    (r12 + r21) / s,
                    0.25 * s);
            }

            rotation.Unitize();
            return true;
        }

        /// <summary>
        /// 刚体变换分解
        /// 从4×4矩阵分解出旋转和平移（无缩放）
        /// 提取3×3子矩阵转为旋转四元数，平移分量直接读取
        /// </summary>
        /// <param name="rotation">输出的旋转四元数</param>
        /// <param name="translation">输出的平移向量</param>
        /// <returns>是否为刚体变换（3×3子矩阵行列式绝对值接近1）</returns>
        public bool DecomposeRigid(out Quaternion rotation, out Vector3d translation)
        {
            rotation = Quaternion.Identity;
            translation = new Vector3d(m_03, m_13, m_23);

            // 检查3×3子矩阵行列式绝对值是否接近1
            double det3x3 = m_00 * (m_11 * m_22 - m_12 * m_21)
                          - m_01 * (m_10 * m_22 - m_12 * m_20)
                          + m_02 * (m_10 * m_21 - m_11 * m_20);

            if (Math.Abs(Math.Abs(det3x3) - 1.0) > Precision.Approximation)
                return false;

            // 从3×3子矩阵提取旋转四元数
            double trace = m_00 + m_11 + m_22;
            if (trace > 0)
            {
                double s = Math.Sqrt(trace + 1.0) * 2.0;
                rotation = new Quaternion(
                    0.25 * s,
                    (m_21 - m_12) / s,
                    (m_02 - m_20) / s,
                    (m_10 - m_01) / s);
            }
            else if (m_00 > m_11 && m_00 > m_22)
            {
                double s = Math.Sqrt(1.0 + m_00 - m_11 - m_22) * 2.0;
                rotation = new Quaternion(
                    (m_21 - m_12) / s,
                    0.25 * s,
                    (m_01 + m_10) / s,
                    (m_02 + m_20) / s);
            }
            else if (m_11 > m_22)
            {
                double s = Math.Sqrt(1.0 + m_11 - m_00 - m_22) * 2.0;
                rotation = new Quaternion(
                    (m_02 - m_20) / s,
                    (m_01 + m_10) / s,
                    0.25 * s,
                    (m_12 + m_21) / s);
            }
            else
            {
                double s = Math.Sqrt(1.0 + m_22 - m_00 - m_11) * 2.0;
                rotation = new Quaternion(
                    (m_10 - m_01) / s,
                    (m_02 + m_20) / s,
                    (m_12 + m_21) / s,
                    0.25 * s);
            }

            rotation.Unitize();
            return true;
        }

        /// <summary>
        /// 仿射变换分解
        /// 从4×4矩阵分解出线性部分（3×3）和平移部分
        /// 线性部分直接提取3×3子矩阵，平移分量直接读取
        /// </summary>
        /// <param name="linear">输出的3×3线性部分</param>
        /// <param name="translation">输出的平移向量</param>
        /// <returns>是否为仿射变换（最后一行为[0,0,0,1]）</returns>
        public bool DecomposeAffine(out Matrix3x3 linear, out Vector3d translation)
        {
            translation = new Vector3d(m_03, m_13, m_23);

            // 检查最后一行是否为 [0, 0, 0, 1]
            bool isAffine = Math.Abs(m_30) < Precision.Confusion
                         && Math.Abs(m_31) < Precision.Confusion
                         && Math.Abs(m_32) < Precision.Confusion
                         && Math.Abs(m_33 - 1.0) < Precision.Confusion;

            // 无论是否严格仿射，都提取3×3子矩阵
            linear = new Matrix3x3(
                m_00, m_01, m_02,
                m_10, m_11, m_12,
                m_20, m_21, m_22);

            return isAffine;
        }

        /// <summary>
        /// 创建剪切变换
        /// 在指定平面上应用剪切，x和y分别为X和Y方向的剪切量
        /// 构造方法：组合平面变换 T = P * S * P^-1，其中S为剪切3×3矩阵
        /// </summary>
        /// <param name="plane">剪切参考平面</param>
        /// <param name="x">X方向剪切量</param>
        /// <param name="y">Y方向剪切量</param>
        /// <returns>剪切变换矩阵</returns>
        public static Transform Shear(Plane plane, Vector3d x, Vector3d y)
        {
            // 构造局部坐标系下的剪切3×3矩阵
            // 剪切矩阵 = I + x * e3^T + y * e3^T 的变体
            // 在平面局部坐标系中，Z方向受X和Y剪切影响：
            //   [1  0  0]   [x.X  x.Y  x.Z]   [1  0  0]
            //   [0  1  0] + [y.X  y.Y  y.Z] = [0  1  0]
            //   [0  0  1]   [0    0    0  ]   [x.X x.Y 1+y.Z]
            // 但参考RhinoCommon实现：剪切矩阵的第三行加上x和y分量
            var shear3x3 = new Matrix3x3(
                1.0, 0.0, 0.0,
                0.0, 1.0, 0.0,
                x.X, x.Y, 1.0 + y.Z);

            // 将剪切矩阵从平面局部坐标系转换到世界坐标系
            // T = P * S * P^-1
            // P 的列向量为平面的XAxis, YAxis, ZAxis
            var P = Identity;
            P.m_00 = plane.XAxis.X; P.m_01 = plane.YAxis.X; P.m_02 = plane.ZAxis.X;
            P.m_10 = plane.XAxis.Y; P.m_11 = plane.YAxis.Y; P.m_12 = plane.ZAxis.Y;
            P.m_20 = plane.XAxis.Z; P.m_21 = plane.YAxis.Z; P.m_22 = plane.ZAxis.Z;

            var Pinv = P;
            if (!Invert(ref Pinv))
                return Unset;

            // 将3×3剪切矩阵嵌入4×4
            var S4 = Identity;
            S4.m_00 = shear3x3[0, 0]; S4.m_01 = shear3x3[0, 1]; S4.m_02 = shear3x3[0, 2];
            S4.m_10 = shear3x3[1, 0]; S4.m_11 = shear3x3[1, 1]; S4.m_12 = shear3x3[1, 2];
            S4.m_20 = shear3x3[2, 0]; S4.m_21 = shear3x3[2, 1]; S4.m_22 = shear3x3[2, 2];

            // 加入平面的平移分量
            var toPlane = Translation(plane.Origin - Point3d.Origin);
            var fromPlane = Translation(Point3d.Origin - plane.Origin);

            return toPlane * P * S4 * Pinv * fromPlane;
        }

        /// <summary>
        /// 创建ZYX顺序Euler角旋转变换（Tait-Bryan角，航空航天常用）
        /// 旋转组合顺序：R = Rz(yaw) * Ry(pitch) * Rx(roll)
        /// 即先绕X轴旋转roll，再绕Y轴旋转pitch，最后绕Z轴旋转yaw
        /// </summary>
        /// <param name="yaw">偏航角（弧度），绕Z轴旋转</param>
        /// <param name="pitch">俯仰角（弧度），绕Y轴旋转</param>
        /// <param name="roll">翻滚角（弧度），绕X轴旋转</param>
        /// <returns>ZYX顺序Euler角旋转变换矩阵</returns>
        public static Transform RotationZYX(double yaw, double pitch, double roll)
        {
            var rz = Matrix3x3.Rotation(yaw, Vector3d.ZAxis);
            var ry = Matrix3x3.Rotation(pitch, Vector3d.YAxis);
            var rx = Matrix3x3.Rotation(roll, Vector3d.XAxis);
            var rot3x3 = rz * ry * rx;
            var r = Identity;
            r.m_00 = rot3x3[0, 0]; r.m_01 = rot3x3[0, 1]; r.m_02 = rot3x3[0, 2];
            r.m_10 = rot3x3[1, 0]; r.m_11 = rot3x3[1, 1]; r.m_12 = rot3x3[1, 2];
            r.m_20 = rot3x3[2, 0]; r.m_21 = rot3x3[2, 1]; r.m_22 = rot3x3[2, 2];
            return r;
        }

        /// <summary>
        /// 创建ZYZ顺序Euler角旋转变换（Proper Euler角，机器人学常用）
        /// 旋转组合顺序：R = Rz(alpha) * Ry(beta) * Rz(gamma)
        /// 即先绕Z轴旋转gamma，再绕Y轴旋转beta，最后绕Z轴旋转alpha
        /// </summary>
        /// <param name="alpha">进动角（弧度），绕Z轴的第一次旋转</param>
        /// <param name="beta">章动角（弧度），绕Y轴的旋转</param>
        /// <param name="gamma">自转角（弧度），绕Z轴的第二次旋转</param>
        /// <returns>ZYZ顺序Euler角旋转变换矩阵</returns>
        public static Transform RotationZYZ(double alpha, double beta, double gamma)
        {
            var rz1 = Matrix3x3.Rotation(alpha, Vector3d.ZAxis);
            var ry = Matrix3x3.Rotation(beta, Vector3d.YAxis);
            var rz2 = Matrix3x3.Rotation(gamma, Vector3d.ZAxis);
            var rot3x3 = rz1 * ry * rz2;
            var r = Identity;
            r.m_00 = rot3x3[0, 0]; r.m_01 = rot3x3[0, 1]; r.m_02 = rot3x3[0, 2];
            r.m_10 = rot3x3[1, 0]; r.m_11 = rot3x3[1, 1]; r.m_12 = rot3x3[1, 2];
            r.m_20 = rot3x3[2, 0]; r.m_21 = rot3x3[2, 1]; r.m_22 = rot3x3[2, 2];
            return r;
        }

        /// <summary>
        /// 创建对角变换矩阵
        /// 3×3子矩阵为对角矩阵 diag(d0, d1, d2)，平移分量为零，最后一行为[0,0,0,1]
        /// 可用于非均匀缩放等场景
        /// </summary>
        /// <param name="d0">X方向对角元素</param>
        /// <param name="d1">Y方向对角元素</param>
        /// <param name="d2">Z方向对角元素</param>
        /// <returns>对角变换矩阵</returns>
        public static Transform Diagonal(double d0, double d1, double d2)
        {
            var t = new Transform();
            t.m_00 = d0;
            t.m_11 = d1;
            t.m_22 = d2;
            t.m_33 = 1.0;
            return t;
        }

        /// <summary>
        /// 检测变换矩阵是否退化
        /// 退化矩阵的3×3子矩阵行列式接近零，无法进行有效变换
        /// </summary>
        public bool IsDegenerate
        {
            get
            {
                double det3x3 = m_00 * (m_11 * m_22 - m_12 * m_21)
                              - m_01 * (m_10 * m_22 - m_12 * m_20)
                              + m_02 * (m_10 * m_21 - m_11 * m_20);
                return Math.Abs(det3x3) < Precision.Confusion;
            }
        }

        #region 矩阵存储格式转换

        /// <summary>
        /// 转换为列主序数组（用于与OpenGL/Vulkan/Silk.NET等对接）
        /// </summary>
        /// <returns>16个double的列主序数组</returns>
        public double[] ToColumnMajorArray()
        {
            return new double[16]
            {
                m_00, m_10, m_20, m_30,
                m_01, m_11, m_21, m_31,
                m_02, m_12, m_22, m_32,
                m_03, m_13, m_23, m_33
            };
        }

        /// <summary>
        /// 从列主序数组创建变换矩阵
        /// </summary>
        /// <param name="columnMajor">16个double的列主序数组</param>
        /// <returns>变换矩阵</returns>
        public static Transform FromColumnMajor(double[] columnMajor)
        {
            if (columnMajor == null || columnMajor.Length < 16)
                throw new ArgumentException("数组长度必须至少为16", nameof(columnMajor));
            
            return new Transform
            {
                m_00 = columnMajor[0], m_01 = columnMajor[4], m_02 = columnMajor[8], m_03 = columnMajor[12],
                m_10 = columnMajor[1], m_11 = columnMajor[5], m_12 = columnMajor[9], m_13 = columnMajor[13],
                m_20 = columnMajor[2], m_21 = columnMajor[6], m_22 = columnMajor[10], m_23 = columnMajor[14],
                m_30 = columnMajor[3], m_31 = columnMajor[7], m_32 = columnMajor[11], m_33 = columnMajor[15]
            };
        }

        /// <summary>
        /// 转换为行主序数组（用于与DirectX/Math.NET等对接）
        /// </summary>
        /// <returns>16个double的行主序数组</returns>
        public double[] ToRowMajorArray()
        {
            return new double[16]
            {
                m_00, m_01, m_02, m_03,
                m_10, m_11, m_12, m_13,
                m_20, m_21, m_22, m_23,
                m_30, m_31, m_32, m_33
            };
        }

        /// <summary>
        /// 从行主序数组创建变换矩阵
        /// </summary>
        /// <param name="rowMajor">16个double的行主序数组</param>
        /// <returns>变换矩阵</returns>
        public static Transform FromRowMajor(double[] rowMajor)
        {
            if (rowMajor == null || rowMajor.Length < 16)
                throw new ArgumentException("数组长度必须至少为16", nameof(rowMajor));
            
            return new Transform
            {
                m_00 = rowMajor[0], m_01 = rowMajor[1], m_02 = rowMajor[2], m_03 = rowMajor[3],
                m_10 = rowMajor[4], m_11 = rowMajor[5], m_12 = rowMajor[6], m_13 = rowMajor[7],
                m_20 = rowMajor[8], m_21 = rowMajor[9], m_22 = rowMajor[10], m_23 = rowMajor[11],
                m_30 = rowMajor[12], m_31 = rowMajor[13], m_32 = rowMajor[14], m_33 = rowMajor[15]
            };
        }

        /// <summary>
        /// 转置矩阵（对于正交矩阵，转置即逆）
        /// </summary>
        /// <returns>转置矩阵</returns>
        public Transform Transpose()
        {
            return new Transform
            {
                m_00 = m_00, m_01 = m_10, m_02 = m_20, m_03 = m_30,
                m_10 = m_01, m_11 = m_11, m_12 = m_21, m_13 = m_31,
                m_20 = m_02, m_21 = m_12, m_22 = m_22, m_23 = m_32,
                m_30 = m_03, m_31 = m_13, m_32 = m_23, m_33 = m_33
            };
        }

        #endregion
    }

    /// <summary>
    /// 缩放类型
    /// </summary>
    public enum TransformScaleType
    {
        /// <summary>无缩放（各轴缩放因子均为1）</summary>
        NoScale,
        /// <summary>均匀缩放（各轴缩放因子相同）</summary>
        Uniform,
        /// <summary>非均匀缩放（各轴缩放因子不同）</summary>
        NonUniform
    }

    public enum TransformType
    {
        Invalid,
        Identity,
        Translation,
        Rotation,
        UniformScale,
        Projection,
        PerspectiveProjection,
        General
    }
}
