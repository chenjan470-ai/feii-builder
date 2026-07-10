namespace Feii.Core.Geometry.Advanced
{
    public class RibbonOffsetParameters
    {
        public double Distance { get; set; }
        public double AngleRadians { get; set; }
        public bool FlipDirection { get; set; }
        public CurveOffsetCornerStyle CornerStyle { get; set; } = CurveOffsetCornerStyle.Round;
    }
}
