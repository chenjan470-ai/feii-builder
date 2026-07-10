namespace Feii.Core.Geometry.SubDs
{
    /// <summary>
    /// SubD转Brep选项
    /// 对标 Rhino.Geometry.SubDToBrepOptions
    /// 控制SubD转换为Brep时的行为
    /// </summary>
    public class SubDToBrepOptions
    {
        private bool _packFaces;
        private bool _mergeFaces;

        /// <summary>是否打包面（优化Brep面的排列）</summary>
        public bool PackFaces { get => _packFaces; set => _packFaces = value; }

        /// <summary>是否合并共面相邻面</summary>
        public bool MergeFaces { get => _mergeFaces; set => _mergeFaces = value; }

        public SubDToBrepOptions() { }

        public SubDToBrepOptions(bool packFaces, bool mergeFaces)
        {
            _packFaces = packFaces;
            _mergeFaces = mergeFaces;
        }

        /// <summary>默认转换选项</summary>
        public static SubDToBrepOptions Default => new(false, false);

        /// <summary>高质量转换选项（打包并合并面）</summary>
        public static SubDToBrepOptions HighQuality => new(true, true);
    }
}
