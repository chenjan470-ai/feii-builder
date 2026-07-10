namespace Feii.Core.Geometry.HiddenLine
{
    /// <summary>
    /// 隐藏线绘制对象
    /// 对标 Rhino.Geometry.HiddenLineDrawingObject
    /// 封装参与隐藏线计算的几何对象及其变换
    /// </summary>
    public sealed class HiddenLineDrawingObject
    {
        private readonly GeometryBase _geometry;
        private readonly Transform _transform;
        private readonly int _index;

        /// <summary>几何对象</summary>
        public GeometryBase Geometry => _geometry;

        /// <summary>变换矩阵</summary>
        public Transform Transform => _transform;

        /// <summary>对象索引</summary>
        public int Index => _index;

        public HiddenLineDrawingObject(GeometryBase geometry, Transform xform, int index)
        {
            _geometry = geometry;
            _transform = xform;
            _index = index;
        }

        /// <summary>
        /// 判断对象是否有效
        /// </summary>
        public bool IsValid => _geometry is not null;
    }
}
