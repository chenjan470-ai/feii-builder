namespace Feii.Core.Geometry
{
    /// <summary>
    /// 欧拉角旋转序列
    /// 对标 FreeCAD EulerSequence / OCCT gp_EulerSequence
    /// 定义三个连续旋转的轴顺序
    ///
    /// 命名规则：XYX 表示先绕X轴旋转，再绕Y轴旋转，最后绕X轴旋转
    /// 前缀 I 表示内旋（intrinsic，绕旋转后的轴），无前缀表示外旋（extrinsic，绕固定轴）
    /// </summary>
    public enum EulerSequence
    {
        /// <summary>外旋 XYZ（先绕固定X轴，再绕固定Y轴，最后绕固定Z轴）</summary>
        XYZ = 0,

        /// <summary>外旋 XZY</summary>
        XZY = 1,

        /// <summary>外旋 YXZ</summary>
        YXZ = 2,

        /// <summary>外旋 YZX</summary>
        YZX = 3,

        /// <summary>外旋 ZXY</summary>
        ZXY = 4,

        /// <summary>外旋 ZYX（航空航天常用：偏航-俯仰-翻滚）</summary>
        ZYX = 5,

        /// <summary>内旋 XYZ（先绕自身X轴，再绕旋转后的Y轴，最后绕旋转后的Z轴）</summary>
        IXYZ = 6,

        /// <summary>内旋 XZY</summary>
        IXZY = 7,

        /// <summary>内旋 YXZ</summary>
        IYXZ = 8,

        /// <summary>内旋 YZX</summary>
        IYZX = 9,

        /// <summary>内旋 ZXY</summary>
        IZXY = 10,

        /// <summary>内旋 ZYX</summary>
        IZYX = 11,

        /// <summary>外旋 XYX</summary>
        XYX = 12,

        /// <summary>外旋 XZX</summary>
        XZX = 13,

        /// <summary>外旋 YXY</summary>
        YXY = 14,

        /// <summary>外旋 YZY</summary>
        YZY = 15,

        /// <summary>外旋 ZXZ</summary>
        ZXZ = 16,

        /// <summary>外旋 ZYZ（OCCT gp_YawPitchRoll默认）</summary>
        ZYZ = 17,

        /// <summary>内旋 XYX</summary>
        IXYX = 18,

        /// <summary>内旋 XZX</summary>
        IXZX = 19,

        /// <summary>内旋 YXY</summary>
        IYXY = 20,

        /// <summary>内旋 YZY</summary>
        IYZY = 21,

        /// <summary>内旋 ZXZ（万向节锁安全，OCCT常用）</summary>
        IZXZ = 22,

        /// <summary>内旋 ZYZ</summary>
        IZYZ = 23
    }
}
