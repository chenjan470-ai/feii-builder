namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// FCurve描述符，用于查找/创建FCurve
    /// 对标 blender::animrig::FCurveDescriptor
    /// </summary>
    public class FCurveDescriptor : IEquatable<FCurveDescriptor>
    {
        /// <summary>RNA路径</summary>
        public string RnaPath { get; init; } = string.Empty;

        /// <summary>数组索引</summary>
        public int ArrayIndex { get; init; }

        /// <summary>
        /// 判断是否与另一个FCurveDescriptor相等
        /// </summary>
        /// <param name="other">另一个描述符</param>
        /// <returns>是否相等</returns>
        public bool Equals(FCurveDescriptor? other)
        {
            if (other is null) return false;
            return ArrayIndex == other.ArrayIndex && RnaPath == other.RnaPath;
        }

        /// <summary>
        /// 判断是否与另一个对象相等
        /// </summary>
        public override bool Equals(object? obj) => Equals(obj as FCurveDescriptor);

        /// <summary>
        /// 获取哈希码
        /// </summary>
        public override int GetHashCode() => HashCode.Combine(RnaPath, ArrayIndex);

        /// <summary>
        /// 获取字符串表示
        /// </summary>
        public override string ToString() => $"FCurveDescriptor({RnaPath}[{ArrayIndex}])";

        public static bool operator ==(FCurveDescriptor? left, FCurveDescriptor? right) => left?.Equals(right) ?? right is null;
        public static bool operator !=(FCurveDescriptor? left, FCurveDescriptor? right) => !(left == right);
    }
}
