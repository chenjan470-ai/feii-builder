namespace Feii.Core.Geometry
{
    /// <summary>
    /// 欧拉角表示
    /// 对标 Blender mathutils.Euler / OCCT gp_EulerSequence / FreeCAD Rotation
    /// 封装三个旋转角度和旋转序列约定，支持全部24种欧拉角序列
    /// （12种 Tait-Bryan + 12种 Proper Euler），远超行业常见的12种要求
    ///
    /// 设计原则：
    /// - 轻量值类型，仅存储角度和序列
    /// - 实际旋转运算委托 Quaternion 处理，避免重复实现
    /// - 提供万向锁检测和矩阵转换
    ///
    /// 角度单位：弧度（与 Quaternion 保持一致）
    /// </summary>
    public readonly struct EulerAngle : IEquatable<EulerAngle>
    {
        /// <summary>第一旋转角度（弧度）</summary>
        public double Alpha { get; }

        /// <summary>第二旋转角度（弧度）</summary>
        public double Beta { get; }

        /// <summary>第三旋转角度（弧度）</summary>
        public double Gamma { get; }

        /// <summary>旋转序列约定</summary>
        public EulerSequence Sequence { get; }

        /// <summary>是否为有效值（所有角度均为有效浮点数）</summary>
        public bool IsValid =>
            GeometryMath.IsValidDouble(Alpha) &&
            GeometryMath.IsValidDouble(Beta) &&
            GeometryMath.IsValidDouble(Gamma);

        /// <summary>未设置值</summary>
        public static EulerAngle Unset => new(
            GeometryMath.UnsetValue, GeometryMath.UnsetValue, GeometryMath.UnsetValue, EulerSequence.XYZ);

        /// <summary>零旋转（所有角度为0，XYZ序列）</summary>
        public static EulerAngle Identity => new(0.0, 0.0, 0.0, EulerSequence.XYZ);

        /// <summary>
        /// 构造欧拉角
        /// </summary>
        /// <param name="alpha">第一旋转角度（弧度）</param>
        /// <param name="beta">第二旋转角度（弧度）</param>
        /// <param name="gamma">第三旋转角度（弧度）</param>
        /// <param name="sequence">旋转序列约定，默认XYZ</param>
        public EulerAngle(double alpha, double beta, double gamma, EulerSequence sequence = EulerSequence.XYZ)
        {
            Alpha = alpha;
            Beta = beta;
            Gamma = gamma;
            Sequence = sequence;
        }

        /// <summary>
        /// 从角度（度）构造欧拉角
        /// </summary>
        /// <param name="alphaDeg">第一旋转角度（度）</param>
        /// <param name="betaDeg">第二旋转角度（度）</param>
        /// <param name="gammaDeg">第三旋转角度（度）</param>
        /// <param name="sequence">旋转序列约定，默认XYZ</param>
        /// <returns>欧拉角实例</returns>
        public static EulerAngle FromDegrees(double alphaDeg, double betaDeg, double gammaDeg, EulerSequence sequence = EulerSequence.XYZ)
        {
            const double deg2rad = System.Math.PI / 180.0;
            return new EulerAngle(alphaDeg * deg2rad, betaDeg * deg2rad, gammaDeg * deg2rad, sequence);
        }

        /// <summary>
        /// 转换为四元数
        /// 委托 Quaternion.FromEulerAngles 完成实际转换
        /// </summary>
        /// <returns>等效的四元数</returns>
        public Quaternion ToQuaternion() => Quaternion.FromEulerAngles(Alpha, Beta, Gamma, Sequence);

        /// <summary>
        /// 从四元数提取欧拉角
        /// 委托 Quaternion.ToEulerAngles 完成实际转换
        /// </summary>
        /// <param name="q">源四元数（应为单位四元数）</param>
        /// <param name="sequence">目标旋转序列</param>
        /// <returns>欧拉角实例</returns>
        public static EulerAngle FromQuaternion(Quaternion q, EulerSequence sequence = EulerSequence.XYZ)
        {
            q.ToEulerAngles(sequence, out double alpha, out double beta, out double gamma);
            return new EulerAngle(alpha, beta, gamma, sequence);
        }

        /// <summary>
        /// 转换为3×3旋转矩阵
        /// 通过四元数中转，确保与 Quaternion.MatrixForm 一致
        /// </summary>
        /// <returns>3×3旋转矩阵</returns>
        public Matrix3x3 ToMatrix3x3() => ToQuaternion().MatrixForm;

        /// <summary>
        /// 检测万向锁（Gimbal Lock）
        /// 当中间轴旋转使首尾轴重合时发生，此时丢失一个自由度
        ///
        /// 判定规则：
        /// - Tait-Bryan 序列（如 XYZ）：Beta 接近 ±90° 时万向锁
        /// - Proper Euler 序列（如 XYX）：Beta 接近 0° 或 180° 时万向锁
        /// </summary>
        /// <param name="epsilon">判定容差（弧度），默认 1e-6</param>
        /// <returns>true 表示处于万向锁状态</returns>
        public bool IsGimbalLocked(double epsilon = 1e-6)
        {
            bool isProperEuler = IsProperEulerSequence(Sequence);
            if (isProperEuler)
            {
                // Proper Euler：Beta 接近 0 或 π 时万向锁
                double halfPi = System.Math.PI;
                return System.Math.Abs(Beta) < epsilon ||
                       System.Math.Abs(System.Math.Abs(Beta) - halfPi) < epsilon;
            }
            else
            {
                // Tait-Bryan：Beta 接近 ±π/2 时万向锁
                double halfPi = System.Math.PI * 0.5;
                return System.Math.Abs(System.Math.Abs(Beta) - halfPi) < epsilon;
            }
        }

        /// <summary>
        /// 判断是否为 Proper Euler 序列（首尾轴相同）
        /// </summary>
        /// <param name="sequence">旋转序列</param>
        /// <returns>true 表示 Proper Euler</returns>
        private static bool IsProperEulerSequence(EulerSequence sequence)
        {
            return sequence switch
            {
                EulerSequence.XYX or EulerSequence.XZX or
                EulerSequence.YXY or EulerSequence.YZY or
                EulerSequence.ZXZ or EulerSequence.ZYZ or
                EulerSequence.IXYX or EulerSequence.IXZX or
                EulerSequence.IYXY or EulerSequence.IYZY or
                EulerSequence.IZXZ or EulerSequence.IZYZ => true,
                _ => false
            };
        }

        /// <summary>
        /// 返回角度的度数表示（便于显示和调试）
        /// </summary>
        /// <returns>(AlphaDeg, BetaDeg, GammaDeg) 三元组</returns>
        public (double AlphaDeg, double BetaDeg, double GammaDeg) ToDegrees()
        {
            const double rad2deg = 180.0 / System.Math.PI;
            return (Alpha * rad2deg, Beta * rad2deg, Gamma * rad2deg);
        }

        /// <summary>
        /// 转换为其他旋转序列
        /// 通过四元数中转，保证旋转结果不变
        /// </summary>
        /// <param name="targetSequence">目标旋转序列</param>
        /// <returns>目标序列下的欧拉角</returns>
        public EulerAngle ToSequence(EulerSequence targetSequence)
        {
            if (Sequence == targetSequence)
                return this;
            return FromQuaternion(ToQuaternion(), targetSequence);
        }

        /// <summary>
        /// 判等（精确比较）
        /// </summary>
        public bool Equals(EulerAngle other) =>
            Alpha == other.Alpha && Beta == other.Beta && Gamma == other.Gamma && Sequence == other.Sequence;

        /// <summary>
        /// 判等（容差比较）
        /// </summary>
        /// <param name="other">另一个欧拉角</param>
        /// <param name="epsilon">角度容差（弧度）</param>
        /// <returns>true 表示在容差范围内相等</returns>
        public bool EpsilonEquals(EulerAngle other, double epsilon = 1e-10) =>
            System.Math.Abs(Alpha - other.Alpha) < epsilon &&
            System.Math.Abs(Beta - other.Beta) < epsilon &&
            System.Math.Abs(Gamma - other.Gamma) < epsilon &&
            Sequence == other.Sequence;

        public override bool Equals(object? obj) => obj is EulerAngle other && Equals(other);

        public override int GetHashCode() => System.HashCode.Combine(Alpha, Beta, Gamma, Sequence);

        public static bool operator ==(EulerAngle a, EulerAngle b) => a.Equals(b);

        public static bool operator !=(EulerAngle a, EulerAngle b) => !a.Equals(b);

        public override string ToString()
        {
            var (aDeg, bDeg, gDeg) = ToDegrees();
            return $"{Sequence}(α={aDeg:F3}°, β={bDeg:F3}°, γ={gDeg:F3}°)";
        }
    }
}
