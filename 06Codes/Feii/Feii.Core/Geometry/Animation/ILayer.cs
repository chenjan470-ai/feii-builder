namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 动画层接口
    /// 对标 Blender animrig Layer
    /// </summary>
    public interface ILayer
    {
        /// <summary>层名称</summary>
        string Name { get; set; }

        /// <summary>层混合模式</summary>
        LayerBlendMode BlendMode { get; set; }

        /// <summary>层影响权重（0~1）</summary>
        double Influence { get; set; }

        /// <summary>是否静音</summary>
        bool IsMuted { get; set; }

        /// <summary>是否选中</summary>
        bool IsSelected { get; set; }

        /// <summary>条带列表</summary>
        IReadOnlyList<IStrip> Strips { get; }

        /// <summary>
        /// 添加条带
        /// </summary>
        IStrip AddStrip(string name, double startFrame, double endFrame);

        /// <summary>
        /// 移除条带
        /// </summary>
        bool RemoveStrip(int index);
    }
}
