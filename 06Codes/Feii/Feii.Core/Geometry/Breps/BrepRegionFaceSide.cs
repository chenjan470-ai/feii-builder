namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// Brep区域面侧
    /// 对标 Rhino.Geometry.BrepRegionFaceSide
    /// </summary>
    public class BrepRegionFaceSide
    {
        /// <summary>所属区域索引</summary>
        public int RegionIndex { get; set; }

        /// <summary>所属面索引</summary>
        public int FaceIndex { get; set; }

        /// <summary>面法线方向（相对于区域）</summary>
        public BrepSolidOrientation Orientation { get; set; }
    }
}
