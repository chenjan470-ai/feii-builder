namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 放样高级选项
    /// 对标 Rhino.Geometry.LoftOptions
    /// </summary>
    public class LoftOptions
    {
        /// <summary>放样类型，决定U方向控制点构建方式</summary>
        public LoftType Type { get; set; } = LoftType.Normal;

        /// <summary>U方向是否闭合（周期曲面）</summary>
        public bool Closed { get; set; }

        /// <summary>是否自动对齐截面曲线方向</summary>
        public bool AlignCurves { get; set; } = true;

        /// <summary>
        /// 放样拟合容差（绝对距离，单位与文档一致）
        /// 用于以下场景：
        /// 1. 相邻截面曲线重合退化检查（距离 &lt; Tolerance 视为重合，抛出异常）
        /// 2. AlignCurves 方向对齐时的距离判断（距离差 &lt; Tolerance 不翻转）
        /// 3. UnifyCurvesVDirection 节点合并的相等判断（替代 GeometryMath.Epsilon）
        /// 默认值引用 Precision.Confusion，与 OCCT GeomAPI_PointsToBSpline 一致
        /// </summary>
        public double Tolerance { get; set; } = Precision.Confusion;
    }
}
