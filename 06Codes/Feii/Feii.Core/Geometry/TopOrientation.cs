namespace Feii.Core.Geometry
{
    /// <summary>
    /// 拓扑朝向枚举
    /// 参考 OCCT TopAbs_Orientation 实现
    /// 用于标识拓扑元素的朝向状态
    /// </summary>
    public enum TopOrientation
    {
        /// <summary>
        /// 正向 - 元素按其几何定义的方向使用
        /// 例如：边的方向从起点到终点，面的法线朝外
        /// </summary>
        Forward = 0,

        /// <summary>
        /// 反向 - 元素按其几何定义的反方向使用
        /// 例如：边的方向从终点到起点，面的法线朝内
        /// </summary>
        Reversed = 1,

        /// <summary>
        /// 内部 - 元素在更高维元素的内部边界上
        /// 例如：边在面的内部（不是外边界）
        /// </summary>
        Internal = 2,

        /// <summary>
        /// 外部 - 元素在更高维元素的外部边界上
        /// 例如：边在面的外部（不是边界）
        /// </summary>
        External = 3
    }

    /// <summary>
    /// 朝向工具类
    /// 提供朝向操作和判断的辅助方法
    /// </summary>
    public static class OrientationHelper
    {
        /// <summary>
        /// 反转朝向
        /// Forward → Reversed, Reversed → Forward
        /// Internal 和 External 保持不变
        /// </summary>
        public static TopOrientation Reverse(TopOrientation orientation)
        {
            return orientation switch
            {
                TopOrientation.Forward => TopOrientation.Reversed,
                TopOrientation.Reversed => TopOrientation.Forward,
                _ => orientation // Internal/External 保持不变
            };
        }

        /// <summary>
        /// 判断朝向是否为正向（Forward 或 Internal）
        /// </summary>
        public static bool IsForward(TopOrientation orientation)
        {
            return orientation == TopOrientation.Forward || orientation == TopOrientation.Internal;
        }

        /// <summary>
        /// 判断朝向是否为反向（Reversed 或 External）
        /// </summary>
        public static bool IsReversed(TopOrientation orientation)
        {
            return orientation == TopOrientation.Reversed || orientation == TopOrientation.External;
        }

        /// <summary>
        /// 组合两个朝向
        /// 用于嵌套拓扑元素（如：面在实体中，边在面中）
        /// </summary>
        public static TopOrientation Compose(TopOrientation outer, TopOrientation inner)
        {
            // 组合规则：
            // Forward + Forward = Forward
            // Forward + Reversed = Reversed
            // Reversed + Forward = Reversed
            // Reversed + Reversed = Forward
            // Internal/External 不参与组合

            if (outer == TopOrientation.Internal || outer == TopOrientation.External)
                return outer;
            if (inner == TopOrientation.Internal || inner == TopOrientation.External)
                return inner;

            bool outerForward = outer == TopOrientation.Forward;
            bool innerForward = inner == TopOrientation.Forward;

            return (outerForward == innerForward) ? TopOrientation.Forward : TopOrientation.Reversed;
        }

        /// <summary>
        /// 判断两个朝向是否一致
        /// </summary>
        public static bool IsSame(TopOrientation o1, TopOrientation o2)
        {
            return o1 == o2;
        }

        /// <summary>
        /// 判断两个朝向是否相反
        /// </summary>
        public static bool IsOpposite(TopOrientation o1, TopOrientation o2)
        {
            return (o1 == TopOrientation.Forward && o2 == TopOrientation.Reversed) ||
                   (o1 == TopOrientation.Reversed && o2 == TopOrientation.Forward);
        }

        /// <summary>
        /// 获取朝向的符号（+1 或 -1）
        /// Forward/Internal 返回 +1
        /// Reversed/External 返回 -1
        /// </summary>
        public static int Sign(TopOrientation orientation)
        {
            return IsForward(orientation) ? +1 : -1;
        }

        /// <summary>
        /// 从符号获取朝向
        /// </summary>
        public static TopOrientation FromSign(int sign)
        {
            return sign >= 0 ? TopOrientation.Forward : TopOrientation.Reversed;
        }

        /// <summary>
        /// 朝向名称字符串
        /// </summary>
        public static string Name(TopOrientation orientation)
        {
            return orientation switch
            {
                TopOrientation.Forward => "Forward",
                TopOrientation.Reversed => "Reversed",
                TopOrientation.Internal => "Internal",
                TopOrientation.External => "External",
                _ => "Unknown"
            };
        }
    }
}