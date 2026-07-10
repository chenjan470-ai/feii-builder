namespace Feii.Core.Geometry.SubDs
{
    /// <summary>
    /// SubD顶点标签类型
    /// 对标 Rhino.Geometry.SubDVertexTag
    /// 控制Catmull-Clark细分时该顶点的位置计算规则
    /// </summary>
    public enum SubDVertexTag
    {
        /// <summary>平滑顶点 - 使用标准Catmull-Clark内部顶点规则</summary>
        Smooth = 0,

        /// <summary>折痕顶点 - 位于至少一条折痕边上，使用边界顶点规则</summary>
        Crease = 1,

        /// <summary>角点 - 位于两条或更多折痕边的交点，保持不动</summary>
        Corner = 2,

        /// <summary>飞镖点 - 两条折痕边交汇但不在角点的特殊顶点</summary>
        Dart = 3
    }

    /// <summary>
    /// SubD边标签类型
    /// 对标 Rhino.Geometry.SubDEdgeTag
    /// 控制Catmull-Clark细分时该边的行为
    /// </summary>
    public enum SubDEdgeTag
    {
        /// <summary>光滑边 - 使用标准Catmull-Clark权重</summary>
        Smooth = 0,

        /// <summary>折痕边（无限尖锐） - 边上的新顶点取中点，端点使用边界规则</summary>
        Crease = 1
    }

    /// <summary>
    /// SubD边类型
    /// 对标 Rhino.Geometry.SubDEdgeType
    /// 描述边在拓扑中的位置类型
    /// </summary>
    public enum SubDEdgeType
    {
        /// <summary>边界边 - 仅属于一个面</summary>
        Boundary = 0,

        /// <summary>内部边 - 属于两个面</summary>
        Interior = 1,

        /// <summary>线框边 - 不属于任何面</summary>
        Wire = 2
    }

    /// <summary>
    /// SubD链类型
    /// 对标 Rhino.Geometry.SubDChainType
    /// 描述折痕边的连接链类型
    /// </summary>
    public enum SubDChainType
    {
        /// <summary>无链</summary>
        None = 0,

        /// <summary>开放链 - 两端为角点</summary>
        Open = 1,

        /// <summary>闭合链 - 首尾相连</summary>
        Closed = 2
    }

    /// <summary>
    /// SubD组件位置
    /// 对标 Rhino.Geometry.SubDComponentLocation
    /// 描述组件在细分曲面中的位置
    /// </summary>
    public enum SubDComponentLocation
    {
        /// <summary>未定义</summary>
        None = 0,

        /// <summary>内部</summary>
        Interior = 1,

        /// <summary>边界</summary>
        Boundary = 2
    }

    /// <summary>
    /// SubD端盖样式
    /// 对标 Rhino.Geometry.SubDEndCapStyle
    /// 控制开放SubD边缘的端盖处理方式
    /// </summary>
    public enum SubDEndCapStyle
    {
        /// <summary>无端盖</summary>
        None = 0,

        /// <summary>平面端盖</summary>
        Flat = 1,

        /// <summary>光滑端盖</summary>
        Smooth = 2
    }

    /// <summary>
    /// SubD顶点面片类型
    /// 对标 Rhino.Geometry.SubDVertexFacetType
    /// 描述顶点周围的面片拓扑类型
    /// </summary>
    public enum SubDVertexFacetType
    {
        /// <summary>未分类</summary>
        None = 0,

        /// <summary>三角形面片</summary>
        Triangle = 1,

        /// <summary>四边形面片</summary>
        Quad = 2,

        /// <summary>N边形面片</summary>
        Ngon = 3
    }
}
