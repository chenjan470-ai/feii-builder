namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// NLA片段接口
    /// 对标 Blender NlaStrip
    /// </summary>
    public interface INlaStrip
    {
        /// <summary>片段名称</summary>
        string Name { get; set; }

        /// <summary>关联动作</summary>
        IAction? Action { get; set; }

        /// <summary>起始帧</summary>
        double StartFrame { get; set; }

        /// <summary>结束帧</summary>
        double EndFrame { get; set; }

        /// <summary>混合模式</summary>
        NlaBlendMode BlendMode { get; set; }

        /// <summary>是否静音</summary>
        bool IsMuted { get; set; }

        /// <summary>是否锁定</summary>
        bool IsLocked { get; set; }

        /// <summary>动作重映射起始帧</summary>
        double ActionFrameStart { get; set; }

        /// <summary>动作重映射结束帧</summary>
        double ActionFrameEnd { get; set; }

        /// <summary>
        /// 在指定帧处求值
        /// </summary>
        void Evaluate(double frame);
    }
}
