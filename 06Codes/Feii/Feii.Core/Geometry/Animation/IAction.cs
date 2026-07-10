namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 动作接口
    /// 对标 Blender animrig Action
    /// </summary>
    public interface IAction
    {
        /// <summary>动作名称</summary>
        string Name { get; set; }

        /// <summary>动作标识符</summary>
        Guid Id { get; }

        /// <summary>层列表</summary>
        IReadOnlyList<ILayer> Layers { get; }

        /// <summary>槽列表</summary>
        IReadOnlyList<ISlot> Slots { get; }

        /// <summary>帧范围起始</summary>
        double FrameStart { get; set; }

        /// <summary>帧范围结束</summary>
        double FrameEnd { get; set; }

        /// <summary>
        /// 添加层
        /// </summary>
        ILayer AddLayer(string name);

        /// <summary>
        /// 添加槽
        /// </summary>
        ISlot AddSlot(string name);

        /// <summary>
        /// 在指定帧处求值
        /// <para>遍历所有层和条带，按混合模式组合FCurve求值结果</para>
        /// <para>返回 DataPath → 求值值 的字典，供调用方应用到目标对象</para>
        /// </summary>
        /// <param name="frame">全局帧号</param>
        /// <returns>DataPath 到求值值的映射（空字典表示无动画数据）</returns>
        IReadOnlyDictionary<string, double> Evaluate(double frame);
    }
}
