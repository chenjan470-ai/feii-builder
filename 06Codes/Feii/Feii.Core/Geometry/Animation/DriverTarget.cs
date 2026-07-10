namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 驱动器目标接口
    /// 对标 Blender DriverTarget
    /// </summary>
    public interface IDriverTarget
    {
        /// <summary>RNA路径</summary>
        string RnaPath { get; set; }

        /// <summary>数组索引</summary>
        int ArrayIndex { get; set; }
    }

    /// <summary>
    /// 驱动器目标实现
    /// 对标 Blender DriverTarget
    /// </summary>
    public class DriverTarget : IDriverTarget
    {
        /// <summary>RNA路径</summary>
        public string RnaPath { get; set; } = string.Empty;

        /// <summary>数组索引</summary>
        public int ArrayIndex { get; set; }

        /// <summary>目标对象ID（用于引用场景中的对象）</summary>
        public string ObjectId { get; set; } = string.Empty;

        /// <summary>变换通道（当变量类型为TransformChannel时使用）</summary>
        public TransformChannel TransformChannelType { get; set; } = TransformChannel.LocationX;

        /// <summary>旋转模式</summary>
        public RotationMode RotationMode { get; set; } = RotationMode.AutoEuler;

        /// <summary>
        /// 从上下文字典中解析目标值
        /// 优先通过RNA路径查找，其次通过ObjectId+ArrayIndex查找
        /// </summary>
        /// <param name="context">上下文字典，键为路径或对象ID，值为属性值</param>
        /// <returns>解析到的值，未找到返回0.0</returns>
        public double ResolveValue(IReadOnlyDictionary<string, object> context)
        {
            ArgumentNullException.ThrowIfNull(context);

            // 优先通过RNA路径查找
            if (!string.IsNullOrEmpty(RnaPath) && context.TryGetValue(RnaPath, out var rnaValue))
            {
                return ConvertToDouble(rnaValue, ArrayIndex);
            }

            // 通过ObjectId查找
            if (!string.IsNullOrEmpty(ObjectId))
            {
                string key = $"{ObjectId}[{ArrayIndex}]";
                if (context.TryGetValue(key, out var objValue))
                    return ConvertToDouble(objValue, 0);

                // 尝试不带索引查找
                if (context.TryGetValue(ObjectId, out var baseValue))
                    return ConvertToDouble(baseValue, ArrayIndex);
            }

            return 0.0;
        }

        /// <summary>
        /// 解析目标值（无上下文版本，返回默认值0.0）
        /// </summary>
        /// <returns>目标值</returns>
        public static double ResolveValue()
        {
            return 0.0;
        }

        private static double ConvertToDouble(object value, int arrayIndex)
        {
            return value switch
            {
                double d => d,
                float f => f,
                int i => i,
                long l => l,
                bool b => b ? 1.0 : 0.0,
                double[] arr when arrayIndex >= 0 && arrayIndex < arr.Length => arr[arrayIndex],
                float[] arr when arrayIndex >= 0 && arrayIndex < arr.Length => arr[arrayIndex],
                int[] arr when arrayIndex >= 0 && arrayIndex < arr.Length => arr[arrayIndex],
                IConvertible c => c.ToDouble(System.Globalization.CultureInfo.InvariantCulture),
                _ => 0.0
            };
        }
    }

    /// <summary>
    /// 变换通道类型
    /// 对标 Blender eDriverTarget_TransformChannel
    /// </summary>
    public enum TransformChannel
    {
        LocationX = 0,
        LocationY = 1,
        LocationZ = 2,
        RotationX = 3,
        RotationY = 4,
        RotationZ = 5,
        ScaleX = 6,
        ScaleY = 7,
        ScaleZ = 8
    }

    /// <summary>
    /// 旋转模式
    /// 对标 Blender eDriverTarget_RotationMode
    /// </summary>
    public enum RotationMode
    {
        AutoEuler = 0,
        XYZEuler = 1,
        XZYEuler = 2,
        YXZEuler = 3,
        YZXEuler = 4,
        ZXYEuler = 5,
        ZYXEuler = 6,
        Quaternion = 7
    }
}
