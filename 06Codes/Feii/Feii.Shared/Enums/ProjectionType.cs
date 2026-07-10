namespace Feii.Shared.Enums
{
    /// <summary>
    /// 投影类型枚举
    /// 统一 Feii.Project 和 Feii.Render 的投影类型定义
    /// </summary>
    public enum ProjectionType
    {
        /// <summary>透视投影</summary>
        Perspective = 0,
        /// <summary>正交投影</summary>
        Orthographic = 1,
        /// <summary>等轴测投影</summary>
        Isometric = 2,
        /// <summary>两点透视</summary>
        TwoPointPerspective = 3,
        /// <summary>自定义投影</summary>
        Custom = 4
    }
}
