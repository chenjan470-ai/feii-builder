namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 动画条带接口
    /// 对标 Blender animrig Strip
    /// </summary>
    public interface IStrip
    {
        /// <summary>条带名称</summary>
        string Name { get; set; }

        /// <summary>起始帧</summary>
        double StartFrame { get; set; }

        /// <summary>结束帧</summary>
        double EndFrame { get; set; }

        /// <summary>条带标志</summary>
        StripFlags Flags { get; set; }

        /// <summary>条带缩放</summary>
        double Scale { get; set; }

        /// <summary>条带偏移</summary>
        double Offset { get; set; }

        /// <summary>条带长度</summary>
        double Length { get; }

        /// <summary>
        /// 函数曲线列表
        /// <para>每个条带持有一组FCurve，定义该条带作用期间的动画值变化</para>
        /// </summary>
        IReadOnlyList<IFCurve> FCurves { get; }

        /// <summary>
        /// 添加函数曲线
        /// </summary>
        /// <param name="dataPath">数据路径（标识目标属性）</param>
        /// <param name="arrayIndex">数组索引（默认0）</param>
        IFCurve AddFCurve(string dataPath, int arrayIndex = 0);
    }
}
