namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 扫掠高级选项
    /// 对标 Rhino.Geometry.SweepOptions
    /// </summary>
    public class SweepOptions
    {
        public RailType RailType { get; set; } = RailType.OneRail;
        public bool Closed { get; set; }
        public double Spacing { get; set; } = 1.0;
        public bool RoadlikeFrame { get; set; }
    }
}
