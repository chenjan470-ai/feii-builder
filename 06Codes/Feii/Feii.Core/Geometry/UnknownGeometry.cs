namespace Feii.Core.Geometry
{
    /// <summary>
    /// 未知几何类型
    /// 对标 Rhino.Geometry 中的未知几何对象处理
    /// </summary>
    public class UnknownGeometry : GeometryBase
    {
        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.None;

        public UnknownGeometry() { }

        public override bool Transform(Transform xform) => false;

        public override BoundingBox GetBoundingBox(bool accurate) => BoundingBox.Unset;

        public override GeometryBase Duplicate() => new UnknownGeometry();
    }
}
