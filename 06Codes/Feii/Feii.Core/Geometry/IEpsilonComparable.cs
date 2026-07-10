namespace Feii.Core.Geometry
{
    /// <summary>
    /// 容差比较接口
    /// 提供在指定容差范围内判断相等的能力
    /// </summary>
    /// <typeparam name="T">比较类型</typeparam>
    public interface IEpsilonComparable<T>
    {
        /// <summary>
        /// 判断两个对象是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较对象</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        bool EpsilonEquals(T other, double epsilon);
    }
}
