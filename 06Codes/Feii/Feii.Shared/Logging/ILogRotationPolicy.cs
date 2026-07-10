namespace Feii.Shared.Logging
{

    /// <summary>
    /// 日志轮转策略接口，定义日志文件轮转的判断和执行逻辑
    /// </summary>
    public interface ILogRotationPolicy
    {
        /// <summary>
        /// 策略名称
        /// </summary>
        string Name { get; }

        /// <summary>
        /// 判断是否需要轮转
        /// </summary>
        bool ShouldRotate(string filePath);

        /// <summary>
        /// 执行轮转操作
        /// </summary>
        void Rotate(string filePath);
    }

}
