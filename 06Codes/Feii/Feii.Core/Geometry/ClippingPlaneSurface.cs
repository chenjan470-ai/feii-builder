namespace Feii.Core.Geometry
{
    /// <summary>
    /// 裁剪平面
    /// 对标 Rhino.Geometry.ClippingPlaneSurface
    /// </summary>
    public class ClippingPlaneSurface : GeometryBase
    {
        private Plane _plane;

        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.ClippingPlane;

        /// <summary>裁剪平面</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        public ClippingPlaneSurface() { _plane = Plane.WorldXY; }

        public ClippingPlaneSurface(Plane plane) { _plane = plane; }

        public override bool Transform(Transform xform) { _plane.Transform(xform); return true; }

        public override BoundingBox GetBoundingBox(bool accurate) => BoundingBox.Unset;

        public override GeometryBase Duplicate() => new ClippingPlaneSurface(_plane);
    }
}
