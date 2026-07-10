namespace Feii.Core.Geometry
{
    /// <summary>
    /// 块定义几何
    /// 对标 Rhino.Geometry.InstanceDefinitionGeometry
    /// </summary>
    public class InstanceDefinitionGeometry : GeometryBase
    {
        private List<Guid> _objectIds = new();

        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.InstanceReference;

        /// <summary>块定义包含的对象ID列表</summary>
        public List<Guid> ObjectIds { get => _objectIds; set => _objectIds = value ?? new(); }

        public InstanceDefinitionGeometry() { }

        public InstanceDefinitionGeometry(IEnumerable<Guid> objectIds)
        {
            _objectIds = new List<Guid>(objectIds);
        }

        public override bool Transform(Transform xform) => true;

        public override BoundingBox GetBoundingBox(bool accurate) => BoundingBox.Unset;

        public override GeometryBase Duplicate() =>
            new InstanceDefinitionGeometry(_objectIds);
    }
}
