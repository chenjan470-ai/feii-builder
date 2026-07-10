namespace Feii.Core.Geometry
{
    /// <summary>
    /// 详图视图
    /// 对标 Rhino.Geometry.DetailView
    /// </summary>
    public class DetailView : GeometryBase
    {
        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.DetailView;

        public DetailView() { }

        public override bool Transform(Transform xform) => true;

        public override BoundingBox GetBoundingBox(bool accurate) => BoundingBox.Unset;

        public override GeometryBase Duplicate() => (DetailView)MemberwiseClone();
    }
}
