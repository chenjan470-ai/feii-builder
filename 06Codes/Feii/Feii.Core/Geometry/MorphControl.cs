namespace Feii.Core.Geometry
{
    /// <summary>
    /// 变形控制
    /// 对标 Rhino.Geometry.MorphControl
    /// </summary>
    public class MorphControl : GeometryBase
    {
        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.MorphControl;

        public MorphControl() { }

        public override bool Transform(Transform xform) => true;

        public override BoundingBox GetBoundingBox(bool accurate) => BoundingBox.Unset;

        public override GeometryBase Duplicate() => (MorphControl)MemberwiseClone();
    }
}
