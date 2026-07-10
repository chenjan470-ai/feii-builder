namespace Feii.Core.Geometry.Advanced
{
    public class SquishParameters
    {
        public double AbsoluteTolerance { get; set; } = 0.01;
        public double RelativeTolerance { get; set; } = 0.01;
        public bool PreserveBoundary { get; set; } = true;
        public bool SpringConstant { get; set; }
    }
}
