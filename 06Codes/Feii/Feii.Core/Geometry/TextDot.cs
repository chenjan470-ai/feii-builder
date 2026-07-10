namespace Feii.Core.Geometry
{
    /// <summary>
    /// 文本标注点
    /// 对标 Rhino.Geometry.TextDot
    /// </summary>
    public class TextDot : GeometryBase
    {
        private Point3d _center;
        private string _text = string.Empty;
        private string _secondaryText = string.Empty;

        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.TextDot;

        /// <summary>标注点中心</summary>
        public Point3d Center { get => _center; set => _center = value; }

        /// <summary>主文本</summary>
        public string Text { get => _text; set => _text = value ?? string.Empty; }

        /// <summary>次文本</summary>
        public string SecondaryText { get => _secondaryText; set => _secondaryText = value ?? string.Empty; }

        public TextDot() { _center = Point3d.Origin; }

        public TextDot(Point3d center, string text)
        {
            _center = center;
            _text = text ?? string.Empty;
        }

        public TextDot(Point3d center, string text, string secondaryText)
        {
            _center = center;
            _text = text ?? string.Empty;
            _secondaryText = secondaryText ?? string.Empty;
        }

        public override bool Transform(Transform xform) { _center.Transform(xform); return true; }

        public override BoundingBox GetBoundingBox(bool accurate) => new(_center, _center);

        public override GeometryBase Duplicate() => new TextDot(_center, _text, _secondaryText);
    }
}
