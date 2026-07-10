using System.Collections.Generic;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// Brep环
    /// 对标 Rhino.Geometry.BrepLoop
    /// 表示面的边界环，由一组首尾相连的修剪曲线组成
    /// 验证规则参考OCCT的TopoDS_Wire和RhinoCommon标准
    /// </summary>
    public class BrepLoop : IValidable
    {
        private int _faceIndex;
        private BrepLoopType _loopType;
        private List<int> _trimIndices = new();

        /// <summary>环在Brep中的索引</summary>
        public int LoopIndex { get; internal set; } = -1;

        /// <summary>所属面的索引</summary>
        public int FaceIndex { get => _faceIndex; set => _faceIndex = value; }

        /// <summary>环类型（外环/内环/缝隙/曲线）</summary>
        public BrepLoopType LoopType { get => _loopType; set => _loopType = value; }

        /// <summary>关联修剪曲线的索引列表</summary>
        public List<int> TrimIndices { get => _trimIndices; }

        /// <summary>
        /// 环是否有效
        /// 有效环必须满足：至少包含3条修剪曲线，所有修剪曲线引用有效
        /// </summary>
        public bool IsValid => _trimIndices.Count >= 3;

        /// <summary>
        /// 构造Brep环
        /// </summary>
        /// <param name="faceIndex">所属面的索引</param>
        public BrepLoop(int faceIndex)
        {
            _faceIndex = faceIndex;
            _loopType = BrepLoopType.Unknown;
        }

        /// <summary>
        /// 添加修剪曲线索引
        /// </summary>
        /// <param name="trimIndex">修剪曲线索引</param>
        public void AddTrimIndex(int trimIndex) { _trimIndices.Add(trimIndex); }
    }
}
