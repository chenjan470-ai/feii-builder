using System.Collections.Generic;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// Brep顶点
    /// 对标 Rhino.Geometry.BrepVertex
    /// 表示Brep拓扑结构中的顶点，存储位置、容差和关联边索引
    /// </summary>
    public class BrepVertex : IValidable
    {
        private Point3d _location;
        private double _tolerance;
        private ComponentStatus _status;
        private List<int> _edgeIndices = new();

        /// <summary>顶点在Brep中的索引</summary>
        public int VertexIndex { get; internal set; } = -1;

        /// <summary>顶点三维坐标</summary>
        public Point3d Location { get => _location; set => _location = value; }

        /// <summary>顶点容差（用于判断顶点重合的距离阈值）</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = value; }

        /// <summary>组件状态（选中/高亮/隐藏/锁定）</summary>
        public ComponentStatus Status { get => _status; set => _status = value; }

        /// <summary>关联边的索引列表</summary>
        public List<int> EdgeIndices { get => _edgeIndices; set => _edgeIndices = value; }

        /// <summary>顶点是否有效：坐标有效且索引非负</summary>
        public bool IsValid => _location.IsValid && VertexIndex >= 0;

        /// <summary>
        /// 构造Brep顶点
        /// </summary>
        /// <param name="location">顶点三维坐标</param>
        public BrepVertex(Point3d location)
        {
            _location = location;
            _tolerance = Precision.Confusion;
            _status = ComponentStatus.None;
        }
    }
}
