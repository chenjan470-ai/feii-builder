using System.Collections.Generic;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// Brep区域
    /// 对标 Rhino.Geometry.BrepRegion
    /// 表示Brep拓扑空间中的一个连通区域，由一组面侧界定
    /// 有限区域对应实体，无限区域对应外部空间
    /// </summary>
    public class BrepRegion : IValidable
    {
        private readonly Brep _brep;
        private readonly int _regionIndex;
        private readonly List<int> _faceSideIndices = new();

        /// <summary>所属Brep</summary>
        public Brep Brep => _brep;

        /// <summary>区域在Brep中的索引</summary>
        public int RegionIndex => _regionIndex;

        /// <summary>界定此区域的面侧索引列表</summary>
        public List<int> FaceSideIndices => _faceSideIndices;

        /// <summary>区域是否为有限区域（有限区域对应实体）</summary>
        public bool IsFinite { get; }

        /// <summary>区域是否有效</summary>
        public bool IsValid => _regionIndex >= 0 && _faceSideIndices.Count > 0;

        /// <summary>
        /// 构造Brep区域
        /// </summary>
        /// <param name="brep">所属Brep</param>
        /// <param name="regionIndex">区域索引</param>
        /// <param name="isFinite">是否为有限区域</param>
        public BrepRegion(Brep brep, int regionIndex, bool isFinite)
        {
            _brep = brep;
            _regionIndex = regionIndex;
            IsFinite = isFinite;
        }

        /// <summary>
        /// 添加面侧索引
        /// </summary>
        /// <param name="faceSideIndex">面侧索引</param>
        internal void AddFaceSideIndex(int faceSideIndex)
        {
            _faceSideIndices.Add(faceSideIndex);
        }
    }
}
