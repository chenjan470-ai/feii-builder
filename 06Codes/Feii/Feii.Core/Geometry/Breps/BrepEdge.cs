using System.Collections.Generic;
using Feii.Core.Geometry.Curves;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// Brep边
    /// 对标 Rhino.Geometry.BrepEdge / OCCT TopoDS_Edge
    /// 表示Brep拓扑结构中的边，连接两个顶点，关联3D曲线和修剪曲线
    ///
    /// <para><b>SameParameter/SameRange/SameDomain标志位（对标OCCT）：</b></para>
    /// <para>- SameParameter：3D曲线与2D修剪曲线在相同参数下映射到相同的3D点</para>
    /// <para>- SameRange：3D曲线与2D修剪曲线具有相同的参数范围</para>
    /// <para>- SameDomain：该边与另一条边共享相同的几何域（布尔运算后拓扑简化标记）</para>
    /// </summary>
    public class BrepEdge : IValidable
    {
        private Curve? _curve;
        private int _startVertex;
        private int _endVertex;
        private Interval _domain;
        private double _tolerance;
        private List<int> _trimIndices = new();
        private List<int> _faceIndices = new();

        /// <summary>边在Brep中的索引</summary>
        public int EdgeIndex { get; internal set; } = -1;

        /// <summary>起始顶点索引</summary>
        public int StartVertex { get => _startVertex; set => _startVertex = value; }

        /// <summary>终止顶点索引</summary>
        public int EndVertex { get => _endVertex; set => _endVertex = value; }

        /// <summary>关联修剪曲线的索引列表</summary>
        public List<int> TrimIndices { get => _trimIndices; set => _trimIndices = value; }

        /// <summary>关联面的索引列表</summary>
        public List<int> FaceIndices { get => _faceIndices; set => _faceIndices = value; }

        /// <summary>底层3D曲线在Curves3d列表中的索引</summary>
        public int Curve3dIndex { get; set; } = -1;

        /// <summary>边的3D底层曲线</summary>
        public Curve? Curve { get => _curve; set => _curve = value; }

        /// <summary>边的参数域</summary>
        public Interval Domain { get => _domain; set => _domain = value; }

        /// <summary>边容差（3D曲线与实际几何的偏差阈值）</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = value; }

        /// <summary>
        /// SameParameter标志（对标OCCT BRep_Tool::SameParameter）
        /// 为true时，3D曲线与2D修剪曲线在相同参数t下映射到相同的3D点
        /// 即：Edge.Curve.PointAt(t) == Face.Surface.PointAt(TrimCurve2d.PointAt(t))
        /// 布尔运算后可能需要重新设置此标志
        /// </summary>
        public bool SameParameter { get; set; } = true;

        /// <summary>
        /// SameRange标志（对标OCCT BRep_Tool::SameRange）
        /// 为true时，3D曲线与2D修剪曲线具有相同的参数范围
        /// 即：Edge.Domain == TrimCurve2d.Domain
        /// </summary>
        public bool SameRange { get; set; } = true;

        /// <summary>
        /// SameDomain标志（对标OCCT BRep_Tool::SameDomain）
        /// 为true时，该边与SameDomainEdgeIndex指定的边共享相同的几何域
        /// 布尔运算后，共面边会被标记为SameDomain以便拓扑简化
        /// </summary>
        public bool SameDomain { get; set; }

        /// <summary>
        /// SameDomain边的索引（对标OCCT BRep_Tool::SameDomain引用）
        /// 当SameDomain为true时，指向共享相同几何域的另一条边
        /// -1表示无SameDomain关联
        /// </summary>
        public int SameDomainEdgeIndex { get; set; } = -1;

        /// <summary>边是否有效：曲线非空且参数域有效</summary>
        public bool IsValid => _curve != null && _domain.IsValid;

        /// <summary>
        /// 构造Brep边
        /// </summary>
        /// <param name="curve">3D底层曲线</param>
        /// <param name="startVertex">起始顶点索引</param>
        /// <param name="endVertex">终止顶点索引</param>
        /// <param name="domain">参数域</param>
        public BrepEdge(Curve? curve, int startVertex, int endVertex, Interval domain)
        {
            _curve = curve;
            _startVertex = startVertex;
            _endVertex = endVertex;
            _domain = domain;
            _tolerance = Precision.Confusion;
        }
    }
}
