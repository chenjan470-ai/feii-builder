using System.Collections.Generic;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// Brep壳体拓扑元素
    /// 对标 Rhino.Geometry.BrepShell 和 OCCT TopoDS_Shell
    /// 表示Brep拓扑结构中的壳体，是面的容器
    /// 壳体是一组相连的面，可以是闭合的（实体外壳）或开放的（开放壳体）
    /// </summary>
    public class BrepShellData : IValidable
    {
        private List<int> _faceIndices = [];

        /// <summary>壳体在Brep中的索引</summary>
        public int ShellIndex { get; internal set; } = -1;

        /// <summary>壳体包含的面索引列表</summary>
        public List<int> FaceIndices => _faceIndices;

        /// <summary>壳体是否闭合（所有边恰好被2个面共享）</summary>
        public bool IsClosed { get; set; }

        /// <summary>壳体方向（法线朝向）</summary>
        public BrepSolidOrientation Orientation { get; set; } = BrepSolidOrientation.Unset;

        /// <summary>壳体是否有效：至少包含一个面</summary>
        public bool IsValid => _faceIndices.Count > 0;

        /// <summary>
        /// 添加面索引到壳体
        /// </summary>
        /// <param name="faceIndex">面索引</param>
        public void AddFace(int faceIndex) => _faceIndices.Add(faceIndex);

        /// <summary>
        /// 深拷贝壳体数据
        /// </summary>
        public BrepShellData DuplicateShell()
        {
            var dup = new BrepShellData
            {
                ShellIndex = ShellIndex,
                IsClosed = IsClosed,
                Orientation = Orientation
            };
            foreach (var fi in _faceIndices)
                dup.AddFace(fi);
            return dup;
        }
    }
}
