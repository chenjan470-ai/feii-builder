namespace Feii.Core.Geometry
{
    using Xform = Transform;

    /// <summary>
    /// 块参照几何
    /// 对标 Rhino.Geometry.InstanceReferenceGeometry
    /// </summary>
    public class InstanceReferenceGeometry : GeometryBase
    {
        private int _definitionIndex;
        private Xform _transformXform = Xform.Identity;

        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.InstanceReference;

        /// <summary>块定义索引</summary>
        public int DefinitionIndex { get => _definitionIndex; set => _definitionIndex = value; }

        /// <summary>块参照变换</summary>
        public Xform TransformXform { get => _transformXform; set => _transformXform = value; }

        public InstanceReferenceGeometry() { }

        public InstanceReferenceGeometry(int definitionIndex, Xform transformXform)
        {
            _definitionIndex = definitionIndex;
            _transformXform = transformXform;
        }

        public override bool Transform(Xform xform)
        {
            _transformXform = xform * _transformXform;
            return true;
        }

        public override BoundingBox GetBoundingBox(bool accurate) => BoundingBox.Unset;

        public override GeometryBase Duplicate() =>
            new InstanceReferenceGeometry(_definitionIndex, _transformXform);
    }
}
