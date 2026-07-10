namespace Feii.Core.Geometry
{
    /// <summary>
    /// 标注基类（抽象）
    /// 对标 Rhino.Geometry.AnnotationBase
    /// 所有标注类型的父类
    /// </summary>
    public abstract class AnnotationBase : GeometryBase
    {
        private string _text = string.Empty;
        private int _dimensionStyleIndex;
        private Plane _plane;

        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.Annotation;

        /// <summary>标注文本</summary>
        public string Text { get => _text; set => _text = value ?? string.Empty; }

        /// <summary>标注样式索引</summary>
        public int DimensionStyleIndex { get => _dimensionStyleIndex; set => _dimensionStyleIndex = value; }

        /// <summary>标注平面</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        protected AnnotationBase() { _plane = Plane.WorldXY; }

        protected AnnotationBase(Plane plane, string text)
        {
            _plane = plane;
            _text = text ?? string.Empty;
        }

        public override bool Transform(Transform xform) { _plane.Transform(xform); return true; }

        public override BoundingBox GetBoundingBox(bool accurate) => new BoundingBox(new[] { _plane.Origin }.AsSpan());
    }
}
