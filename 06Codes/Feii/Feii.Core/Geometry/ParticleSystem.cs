namespace Feii.Core.Geometry
{
    /// <summary>
    /// 粒子系统
    /// 对标 Rhino.Geometry.ParticleSystem
    /// </summary>
    public class ParticleSystem : GeometryBase
    {
        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.ParticleSystem;

        public ParticleSystem() { }

        public override bool Transform(Transform xform) => true;

        public override BoundingBox GetBoundingBox(bool accurate) => BoundingBox.Unset;

        public override GeometryBase Duplicate() => (ParticleSystem)MemberwiseClone();
    }
}
