namespace Feii.Core.Geometry.Attributes
{
    /// <summary>
    /// 属性数据类型枚举
    /// 定义属性存储的数据类型
    /// 对标 Blender的Attribute数据类型（Float, Int, Bool, Vector, Color等）
    /// </summary>
    public enum AttributeDataType
    {
        /// <summary>单精度浮点数：常用于权重、强度值</summary>
        Float = 0,
        /// <summary>32位整数：常用于索引、离散值</summary>
        Int = 1,
        /// <summary>布尔值：用于二元条件</summary>
        Bool = 2,
        /// <summary>三维向量：常用于位置、方向、缩放</summary>
        Vector = 3,
        /// <summary>RGBA颜色：线性色彩空间，支持高动态范围</summary>
        Color = 4,
        /// <summary>字符串：用于名称、标签</summary>
        String = 5,
        /// <summary>二维向量：常用于UV坐标</summary>
        Vector2 = 6,
        /// <summary>四元数：用于旋转表示</summary>
        Quaternion = 7,
        /// <summary>4x4矩阵：用于变换或空间关系</summary>
        Matrix = 8,
        /// <summary>8位整数：范围-128到127</summary>
        Int8 = 9,
        /// <summary>字节颜色：RGBA 8位整数，sRGB色彩空间</summary>
        ByteColor = 10
    }
}