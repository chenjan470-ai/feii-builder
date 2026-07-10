using System.Collections.Generic;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// Brep面
    /// 对标 Rhino.Geometry.BrepFace / OCCT TopoDS_Face
    /// 表示Brep拓扑结构中的面，关联底层曲面、环和方向信息
    ///
    /// <para><b>SameDomain机制（对标OCCT）：</b></para>
    /// <para>- SameDomainFaceIndex：指向共享相同几何域的另一面索引</para>
    /// <para>- 布尔运算后，共面会被标记为SameDomain以便拓扑简化</para>
    /// </summary>
    public class BrepFace : IValidable
    {
        private Surface? _surface;
        private List<int> _loopIndices = new();
        private int _surfaceIndex = -1;
        private bool _isReversed;
        private BrepSolidOrientation _orientation;
        private int _materialIndex = -1;
        private double _tolerance = Precision.Confusion;

        /// <summary>面在Brep中的索引</summary>
        public int FaceIndex { get; internal set; } = -1;

        /// <summary>底层曲面在Surfaces列表中的索引</summary>
        public int SurfaceIndex { get => _surfaceIndex; internal set => _surfaceIndex = value; }

        /// <summary>关联环的索引列表</summary>
        public List<int> LoopIndices { get => _loopIndices; }

        /// <summary>面法线是否与底层曲面法线方向相反</summary>
        public bool IsReversed { get => _isReversed; set => _isReversed = value; }

        /// <summary>面在实体中的朝向</summary>
        public BrepSolidOrientation Orientation { get => _orientation; set => _orientation = value; }

        /// <summary>底层曲面</summary>
        public Surface? Surface { get => _surface; set => _surface = value; }

        /// <summary>外环索引（-1表示未设置）</summary>
        public int OuterLoopIndex { get; set; } = -1;

        /// <summary>材质索引（-1表示未分配）</summary>
        public int MaterialIndex { get => _materialIndex; set => _materialIndex = value; }

        /// <summary>
        /// 面容差（底层曲面与实际几何的偏差阈值）
        /// 对标 OCCT BRep_Tool::Tolerance(TopoDS_Face) / Rhino BrepFace.Tolerance
        /// 默认值 Precision.Confusion = 1e-7
        /// </summary>
        public double Tolerance { get => _tolerance; set => _tolerance = value; }

        /// <summary>
        /// SameDomain面索引（对标OCCT BRepTools::SameDomain）
        /// 指向共享相同几何域的另一面索引，-1表示无SameDomain关联
        /// 布尔运算后，共面会被标记为SameDomain以便拓扑简化
        /// </summary>
        public int SameDomainFaceIndex { get; set; } = -1;

        /// <summary>面是否有效：底层曲面非空</summary>
        public bool IsValid => _surface != null;

        /// <summary>
        /// 构造Brep面
        /// </summary>
        /// <param name="surface">底层曲面</param>
        public BrepFace(Surface? surface)
        {
            _surface = surface;
            _orientation = BrepSolidOrientation.Unset;
        }

        /// <summary>
        /// 添加环索引
        /// </summary>
        /// <param name="loopIndex">环索引</param>
        public void AddLoop(int loopIndex) { _loopIndices.Add(loopIndex); }

        /// <summary>
        /// 计算面上指定参数位置的点
        /// </summary>
        /// <param name="u">U参数</param>
        /// <param name="v">V参数</param>
        /// <returns>三维点</returns>
        public Point3d PointAt(double u, double v)
        {
            if (_surface == null) throw new System.InvalidOperationException("面缺少底层曲面");
            return _surface.PointAt(u, v);
        }

        /// <summary>
        /// 计算面上指定参数位置的法线
        /// </summary>
        /// <param name="u">U参数</param>
        /// <param name="v">V参数</param>
        /// <returns>法线向量（考虑IsReversed）</returns>
        public Vector3d NormalAt(double u, double v)
        {
            if (_surface == null) throw new System.InvalidOperationException("面缺少底层曲面");
            var n = _surface.NormalAt(u, v);
            return _isReversed ? -n : n;
        }

        /// <summary>
        /// 将面转换为NurbsSurface
        /// </summary>
        /// <returns>NurbsSurface，面无效时返回null</returns>
        public NurbsSurface? ToNurbsSurface()
        {
            if (_surface == null) return null;
            return _surface.ToNurbsSurface();
        }

        /// <summary>
        /// 深拷贝面
        /// </summary>
        /// <returns>新的BrepFace</returns>
        public BrepFace DuplicateFace()
        {
            var dupSurface = _surface?.Duplicate() as Surface;
            var newFace = new BrepFace(dupSurface);
            newFace.FaceIndex = FaceIndex;
            newFace.SurfaceIndex = _surfaceIndex;
            newFace.IsReversed = _isReversed;
            newFace.Orientation = _orientation;
            newFace.OuterLoopIndex = OuterLoopIndex;
            newFace.MaterialIndex = _materialIndex;
            newFace.Tolerance = _tolerance;
            newFace.SameDomainFaceIndex = SameDomainFaceIndex;
            foreach (var loopIdx in _loopIndices)
                newFace.AddLoop(loopIdx);
            return newFace;
        }

        /// <summary>
        /// 获取面的包围盒
        /// </summary>
        /// <param name="accurate">是否精确计算</param>
        /// <returns>包围盒</returns>
        public BoundingBox GetBoundingBox(bool accurate = false)
        {
            if (_surface == null) return BoundingBox.Empty;
            return _surface.GetBoundingBox(true);
        }
    }
}
