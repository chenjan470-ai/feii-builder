namespace Feii.Core.Geometry
{
    /// <summary>
    /// 文本实体
    /// 对标 Rhino.Geometry.TextEntity
    /// </summary>
    public class TextEntity : AnnotationBase
    {
        private int _fontIndex;
        private double _textHeight = 1.0;

        /// <summary>文本内容</summary>
        public new string Text { get => base.Text; set => base.Text = value; }

        /// <summary>字体索引</summary>
        public int FontIndex { get => _fontIndex; set => _fontIndex = value; }

        /// <summary>文本高度</summary>
        public double TextHeight { get => _textHeight; set => _textHeight = Math.Max(0, value); }

        public TextEntity() { }

        public TextEntity(string text, Plane plane, double textHeight)
            : base(plane, text)
        {
            _textHeight = textHeight;
        }

        public override bool Transform(Transform xform)
        {
            base.Transform(xform);
            return true;
        }

        public override BoundingBox GetBoundingBox(bool accurate)
        {
            double w = Text.Length * _textHeight * 0.6;
            double h = _textHeight;
            var origin = Plane.Origin;
            return new BoundingBox(
                origin - new Vector3d(w / 2, 0, 0) - new Vector3d(0, h, 0),
                origin + new Vector3d(w / 2, 0, 0));
        }

        public override GeometryBase Duplicate() =>
            new TextEntity(Text, Plane, _textHeight);
    }
}
