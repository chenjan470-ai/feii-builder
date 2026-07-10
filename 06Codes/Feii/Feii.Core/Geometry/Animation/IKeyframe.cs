namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 关键帧接口
    /// 对标 Blender Keyframe
    /// </summary>
    public interface IKeyframe
    {
        /// <summary>帧位置</summary>
        double Frame { get; set; }

        /// <summary>关键帧值</summary>
        double Value { get; set; }

        /// <summary>插值类型</summary>
        InterpolationType Interpolation { get; set; }

        /// <summary>关键帧类型</summary>
        KeyframeType KeyframeType { get; set; }

        /// <summary>贝塞尔三元组</summary>
        IBezTriple BezTriple { get; }
    }
}
