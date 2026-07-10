namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 关键帧设置
    /// 对标 blender::animrig::KeyframeSettings
    /// </summary>
    public class KeyframeSettings
    {
        /// <summary>插值类型</summary>
        public InterpolationType Interpolation { get; set; } = InterpolationType.Bezier;

        /// <summary>关键帧类型</summary>
        public KeyframeType KeyframeType { get; set; } = KeyframeType.Keyframe;

        /// <summary>是否自动手柄</summary>
        public bool AutoHandle { get; set; }

        /// <summary>
        /// 默认关键帧设置
        /// </summary>
        public static KeyframeSettings Default { get; } = new()
        {
            Interpolation = InterpolationType.Bezier,
            KeyframeType = KeyframeType.Keyframe,
            AutoHandle = false
        };

        /// <summary>
        /// 创建当前设置的深拷贝
        /// </summary>
        /// <returns>拷贝的设置</returns>
        public KeyframeSettings Copy()
        {
            return new KeyframeSettings
            {
                Interpolation = Interpolation,
                KeyframeType = KeyframeType,
                AutoHandle = AutoHandle
            };
        }
    }
}
