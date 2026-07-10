namespace Feii.Core.Geometry.Attributes
{
    /// <summary>
    /// 属性域枚举
    /// 定义属性数据存储在几何体的哪种元素上
    /// 对标 Blender的AttrDomain（Point, Edge, Face, FaceCorner等）
    /// </summary>
    public enum AttributeDomain
    {
        /// <summary>点域：属性存储在每个顶点上（最常用）</summary>
        Point = 0,
        /// <summary>边域：属性存储在每条边上</summary>
        Edge = 1,
        /// <summary>面域：属性存储在每个面上</summary>
        Face = 2,
        /// <summary>面角域：属性存储在每个面的角点上（如UV、顶点颜色）</summary>
        FaceCorner = 3,
        /// <summary>曲线域：属性存储在每条曲线上（用于曲线集合）</summary>
        Curve = 4,
        /// <summary>实例域：属性存储在每个实例上（用于实例化几何）</summary>
        Instance = 5,
        /// <summary>自动域：根据几何类型自动选择最合适的域</summary>
        Auto = 6
    }
}