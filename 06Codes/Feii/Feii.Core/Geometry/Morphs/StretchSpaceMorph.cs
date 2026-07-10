namespace Feii.Core.Geometry.Morphs
{
    /// <summary>
    /// 拉伸空间变形
    /// 对标 Rhino.Geometry.Morphs.StretchSpaceMorph
    /// 沿指定轴方向拉伸或压缩几何体
    /// </summary>
    public class StretchSpaceMorph : SpaceMorph
    {
        private readonly Point3d _start;
        private readonly Point3d _end;
        private readonly double _originalLength;
        private readonly double _newLength;
        private readonly Vector3d _axis;
        private readonly double _influenceRadius;

        /// <summary>拉伸轴起点</summary>
        public Point3d StartPoint => _start;

        /// <summary>拉伸轴终点</summary>
        public Point3d EndPoint => _end;

        /// <summary>原始轴长度</summary>
        public double OriginalLength => _originalLength;

        /// <summary>新轴长度</summary>
        public double NewLength => _newLength;

        /// <summary>
        /// 构造拉伸空间变形（通过新终点指定）
        /// </summary>
        /// <param name="start">拉伸轴起点</param>
        /// <param name="end">拉伸轴终点</param>
        /// <param name="newEndPoint">新的终点位置</param>
        /// <param name="influenceRadius">影响半径（0表示无限远）</param>
        public StretchSpaceMorph(Point3d start, Point3d end, Point3d newEndPoint, double influenceRadius = 0)
        {
            _start = start;
            _end = end;
            _axis = end - start;
            _originalLength = _axis.Length;
            _newLength = (newEndPoint - start).Length;
            _influenceRadius = influenceRadius;

            if (_originalLength > GeometryMath.Epsilon)
                _axis.Unitize();
        }

        /// <summary>
        /// 构造拉伸空间变形（通过新长度指定）
        /// </summary>
        /// <param name="start">拉伸轴起点</param>
        /// <param name="end">拉伸轴终点</param>
        /// <param name="newLength">新的轴长度</param>
        /// <param name="influenceRadius">影响半径（0表示无限远）</param>
        public StretchSpaceMorph(Point3d start, Point3d end, double newLength, double influenceRadius = 0)
        {
            _start = start;
            _end = end;
            _axis = end - start;
            _originalLength = _axis.Length;
            _newLength = newLength;
            _influenceRadius = influenceRadius;

            if (_originalLength > GeometryMath.Epsilon)
                _axis.Unitize();
        }

        /// <summary>
        /// 对点执行拉伸变形
        /// 将点投影到轴上，根据投影位置计算拉伸比例
        /// </summary>
        public override Point3d MorphPoint(Point3d point)
        {
            if (_originalLength < GeometryMath.Epsilon)
                return point;

            Vector3d toPoint = point - _start;
            double projLength = Vector3d.DotProduct(toPoint, _axis);
            Vector3d perpComponent = toPoint - _axis * projLength;

            double ratio = _newLength / _originalLength;
            double newProjLength;

            if (_influenceRadius > GeometryMath.Epsilon)
            {
                double perpDist = perpComponent.Length;
                if (perpDist > _influenceRadius)
                    return point;

                double falloff = 1.0 - perpDist / _influenceRadius;
                falloff = falloff * falloff * (3.0 - 2.0 * falloff);

                double normalizedProj = projLength / _originalLength;
                double stretchFactor = 1.0 + (ratio - 1.0) * falloff;
                newProjLength = normalizedProj * _originalLength * stretchFactor;

                return _start + _axis * newProjLength + perpComponent;
            }

            newProjLength = projLength * ratio;
            return _start + _axis * newProjLength + perpComponent;
        }
    }
}
