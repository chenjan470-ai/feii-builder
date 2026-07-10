namespace Feii.Core.Geometry.SubDs
{
    /// <summary>
    /// SubD创建选项
    /// 对标 Rhino.Geometry.SubDCreationOptions
    /// 控制从网格或Brep创建SubD时的行为
    /// </summary>
    public class SubDCreationOptions
    {
        private int _subDLevel;
        private bool _interpolateSurface;

        /// <summary>细分级别</summary>
        public int SubDLevel { get => _subDLevel; set => _subDLevel = Math.Max(0, value); }

        /// <summary>是否插值曲面（使SubD通过控制顶点）</summary>
        public bool InterpolateSurface { get => _interpolateSurface; set => _interpolateSurface = value; }

        public SubDCreationOptions() { }

        public SubDCreationOptions(int subDLevel, bool interpolateSurface)
        {
            _subDLevel = Math.Max(0, subDLevel);
            _interpolateSurface = interpolateSurface;
        }

        /// <summary>默认创建选项</summary>
        public static SubDCreationOptions Default => new();
    }
}
