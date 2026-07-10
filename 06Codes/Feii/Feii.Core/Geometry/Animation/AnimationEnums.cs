namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 动画枚举定义
    /// 对标 Blender animrig 模块枚举
    /// </summary>
    public enum InterpolationType
    {
        /// <summary>常数插值（阶跃）</summary>
        Constant = 0,
        /// <summary>线性插值</summary>
        Linear = 1,
        /// <summary>贝塞尔插值</summary>
        Bezier = 2,
        /// <summary>B样条插值</summary>
        BSpline = 3,
        /// <summary>缓动插值</summary>
        EaseIn = 4,
        /// <summary>缓出插值</summary>
        EaseOut = 5,
        /// <summary>缓入缓出插值</summary>
        EaseInOut = 6
    }

    /// <summary>
    /// 关键帧插值类型
    /// </summary>
    public enum KeyframeType
    {
        /// <summary>关键帧</summary>
        Keyframe = 0,
        /// <summary>极端帧</summary>
        Extreme = 1,
        /// <summary>崩溃点</summary>
        Breakdown = 2,
        /// <summary>抖动关键帧</summary>
        Jitter = 3,
        /// <summary>生成关键帧</summary>
        Generated = 4
    }

    /// <summary>
    /// 函数曲线扩展模式
    /// </summary>
    public enum FCurveExtrapolation
    {
        /// <summary>常数外推</summary>
        Constant = 0,
        /// <summary>线性外推</summary>
        Linear = 1,
        /// <summary>循环外推</summary>
        Cyclic = 2
    }

    /// <summary>
    /// NLA片段混合模式
    /// </summary>
    public enum NlaBlendMode
    {
        /// <summary>替换</summary>
        Replace = 0,
        /// <summary>叠加</summary>
        Combine = 1,
        /// <summary>相加</summary>
        Add = 2,
        /// <summary>相乘</summary>
        Multiply = 3
    }

    /// <summary>
    /// NLA片段动作
    /// </summary>
    public enum NlaAction
    {
        /// <summary>无动作</summary>
        Nothing = 0,
        /// <summary>推入</summary>
        Push = 1,
        /// <summary>添加</summary>
        Add = 2
    }

    /// <summary>
    /// 驱动器类型
    /// </summary>
    public enum DriverType
    {
        /// <summary>平均值</summary>
        Average = 0,
        /// <summary>求和</summary>
        Sum = 1,
        /// <summary>最小值</summary>
        Min = 2,
        /// <summary>最大值</summary>
        Max = 3,
        /// <summary>表达式</summary>
        Scripted = 4
    }

    /// <summary>
    /// 动画层混合模式
    /// </summary>
    public enum LayerBlendMode
    {
        /// <summary>替换</summary>
        Replace = 0,
        /// <summary>叠加</summary>
        Overlay = 1,
        /// <summary>相加</summary>
        Add = 2,
        /// <summary>相减</summary>
        Subtract = 3,
        /// <summary>相乘</summary>
        Multiply = 4
    }

    /// <summary>
    /// 动画条带标志
    /// </summary>
    [Flags]
    public enum StripFlags
    {
        /// <summary>无标志</summary>
        None = 0,
        /// <summary>静音</summary>
        Muted = 1,
        /// <summary>锁定</summary>
        Locked = 2,
        /// <summary>选中</summary>
        Selected = 4,
        /// <summary>反转</summary>
        Reversed = 8
    }

    /// <summary>
    /// 动画槽类型
    /// </summary>
    public enum SlotType
    {
        /// <summary>动作槽</summary>
        Action = 0,
        /// <summary>形变槽</summary>
        Shapekey = 1,
        /// <summary>自定义属性槽</summary>
        Custom = 2
    }

    /// <summary>
    /// NLA外推模式
    /// 对标 Blender eNlaStrip_Extrapolation_Mode
    /// </summary>
    public enum NlaExtrapolationMode
    {
        /// <summary>无外推</summary>
        Nothing = 0,
        /// <summary>保持</summary>
        Hold = 1,
        /// <summary>向前保持</summary>
        HoldForward = 2
    }
}
