namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 函数曲线接口
    /// 对标 Blender FCurve
    /// </summary>
    public interface IFCurve
    {
        /// <summary>关键帧列表</summary>
        IReadOnlyList<IKeyframe> Keyframes { get; }

        /// <summary>外推模式</summary>
        FCurveExtrapolation Extrapolation { get; set; }

        /// <summary>数据路径</summary>
        string DataPath { get; set; }

        /// <summary>数组索引</summary>
        int ArrayIndex { get; set; }

        /// <summary>
        /// 在指定帧处求值
        /// </summary>
        double Evaluate(double frame);

        /// <summary>
        /// 添加关键帧
        /// </summary>
        IKeyframe AddKeyframe(double frame, double value);

        /// <summary>
        /// 移除关键帧
        /// </summary>
        bool RemoveKeyframe(double frame);
    }
}
