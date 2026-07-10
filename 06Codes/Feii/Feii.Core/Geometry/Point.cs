namespace Feii.Core.Geometry
{
    /// <summary>
    /// 几何点
    /// 对标 Rhino.Geometry.Point
    /// </summary>
    public class Point : GeometryBase
    {
        private Point3d _location;

        /// <summary>点位置</summary>
        public Point3d Location { get => _location; set => _location = value; }

        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.Point;

        /// <summary>是否有效</summary>
        public override bool IsValid => _location.IsValid;

        public Point() { _location = Point3d.Origin; }

        public Point(Point3d location) { _location = location; }

        public override bool Transform(Transform xform) { _location.Transform(xform); return true; }

        public override BoundingBox GetBoundingBox(bool accurate) => new(_location, _location);

        public override GeometryBase Duplicate() => new Point(_location);
    }
}
