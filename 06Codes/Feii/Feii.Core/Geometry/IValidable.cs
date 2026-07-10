namespace Feii.Core.Geometry
{
    /// <summary>
    /// 可验证接口
    /// 对标 Rhino.Geometry.IValidable
    /// 提供对象有效性检查能力
    /// </summary>
    public interface IValidable
    {
        /// <summary>
        /// 对象是否有效
        /// </summary>
        bool IsValid { get; }
    }
}
