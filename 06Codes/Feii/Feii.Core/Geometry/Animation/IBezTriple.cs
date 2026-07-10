namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 贝塞尔三元组接口
    /// 对标 Blender BezTriple
    /// </summary>
    public interface IBezTriple
    {
        /// <summary>控制点位置（帧, 值）</summary>
        (double Frame, double Value) Co { get; set; }

        /// <summary>左侧控制柄</summary>
        (double Frame, double Value) HandleLeft { get; set; }

        /// <summary>右侧控制柄</summary>
        (double Frame, double Value) HandleRight { get; set; }

        /// <summary>插值类型</summary>
        InterpolationType Interpolation { get; set; }

        /// <summary>关键帧类型</summary>
        KeyframeType KeyframeType { get; set; }
    }
}
