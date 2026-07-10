using Feii.Core.Geometry.Curves;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 曲线布尔区域
    /// 对标 Rhino.Geometry.CurveBooleanRegions
    /// </summary>
    public class CurveBooleanRegions
    {
        public Curve Boundary { get; set; } = null!;
        public List<Curve> Regions { get; } = [];
    }
}
