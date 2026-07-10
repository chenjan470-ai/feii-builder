namespace Feii.Core.Geometry.Intersect
{
    /// <summary>
    /// 线-圆相交类型
    /// 对标 Rhino.Geometry.Intersect.LineCircleIntersection
    /// </summary>
    public enum LineCircleIntersection : int
    {
        /// <summary>不相交</summary>
        None = 0,

        /// <summary>单个交点（相切）</summary>
        Single = 1,

        /// <summary>相切</summary>
        Tangent = 2,

        /// <summary>两个交点</summary>
        Multiple = 3
    }

    /// <summary>
    /// 线-球体相交类型
    /// 对标 Rhino.Geometry.Intersect.LineSphereIntersection
    /// </summary>
    public enum LineSphereIntersection : int
    {
        /// <summary>不相交</summary>
        None = 0,

        /// <summary>单个交点（相切）</summary>
        Single = 1,

        /// <summary>两个交点（割线）</summary>
        Secant = 2
    }

    /// <summary>
    /// 线-圆柱相交类型
    /// </summary>
    public enum LineCylinderIntersection : int
    {
        /// <summary>不相交</summary>
        None = 0,

        /// <summary>相切</summary>
        Tangent = 1,

        /// <summary>两个交点</summary>
        Multiple = 2
    }

    /// <summary>
    /// 平面-圆相交类型
    /// 对标 Rhino.Geometry.Intersect.PlaneCircleIntersection
    /// </summary>
    public enum PlaneCircleIntersection : int
    {
        /// <summary>不相交</summary>
        None = 0,

        /// <summary>相切</summary>
        Tangent = 1,

        /// <summary>两个交点（割线）</summary>
        Secant = 2
    }

    /// <summary>
    /// 圆-圆相交类型
    /// </summary>
    public enum CircleCircleIntersection : int
    {
        /// <summary>不相交</summary>
        None = 0,

        /// <summary>相切</summary>
        Tangent = 1,

        /// <summary>两个交点</summary>
        TwoPoint = 2,

        /// <summary>重叠</summary>
        Overlap = 3
    }

    /// <summary>
    /// 平面-球体相交类型
    /// 对标 Rhino.Geometry.Intersect.PlaneSphereIntersection
    /// </summary>
    public enum PlaneSphereIntersection : int
    {
        /// <summary>不相交</summary>
        None = 0,

        /// <summary>相切</summary>
        Tangent = 1,

        /// <summary>相交（一个圆）</summary>
        Circle = 2
    }

    /// <summary>
    /// 球体-球体相交类型
    /// 对标 Rhino.Geometry.Intersect.SphereSphereIntersection
    /// </summary>
    public enum SphereSphereIntersection : int
    {
        /// <summary>不相交</summary>
        None = 0,

        /// <summary>相切于一点</summary>
        Point = 1,

        /// <summary>相交（一个圆）</summary>
        Circle = 2,

        /// <summary>重叠</summary>
        Overlap = 3
    }
}
