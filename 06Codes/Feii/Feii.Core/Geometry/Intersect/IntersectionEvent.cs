namespace Feii.Core.Geometry.Intersect
{
    /// <summary>
    /// 单个相交事件
    /// 对标 Rhino.Geometry.Intersect.IntersectionEvent
    /// 描述曲线-曲线或曲线-曲面相交的一个事件（点相交或重叠区间）
    /// </summary>
    public class IntersectionEvent
    {
        private readonly bool _isOverlap;
        private readonly Point3d _pointA;
        private readonly Point3d _pointB;
        private readonly double _parameterA;
        private readonly double _parameterB;
        private readonly Point3d _overlapStartA;
        private readonly Point3d _overlapEndA;
        private readonly Point3d _overlapStartB;
        private readonly Point3d _overlapEndB;
        private readonly double _overlapStartParameterA;
        private readonly double _overlapEndParameterA;
        private readonly double _overlapStartParameterB;
        private readonly double _overlapEndParameterB;

        /// <summary>是否为重叠区间</summary>
        public bool IsOverlap => _isOverlap;

        /// <summary>是否为点相交</summary>
        public bool IsPoint => !_isOverlap;

        /// <summary>第一个对象上的交点</summary>
        public Point3d PointA => _pointA;

        /// <summary>第二个对象上的交点</summary>
        public Point3d PointB => _pointB;

        /// <summary>第一个对象上的参数</summary>
        public double ParameterA => _parameterA;

        /// <summary>第二个对象上的参数</summary>
        public double ParameterB => _parameterB;

        /// <summary>重叠区间在第一个对象上的起点</summary>
        public Point3d OverlapStartA => _overlapStartA;

        /// <summary>重叠区间在第一个对象上的终点</summary>
        public Point3d OverlapEndA => _overlapEndA;

        /// <summary>重叠区间在第二个对象上的起点</summary>
        public Point3d OverlapStartB => _overlapStartB;

        /// <summary>重叠区间在第二个对象上的终点</summary>
        public Point3d OverlapEndB => _overlapEndB;

        /// <summary>重叠区间在第一个对象上的起始参数</summary>
        public double OverlapStartParameterA => _overlapStartParameterA;

        /// <summary>重叠区间在第一个对象上的终止参数</summary>
        public double OverlapEndParameterA => _overlapEndParameterA;

        /// <summary>重叠区间在第二个对象上的起始参数</summary>
        public double OverlapStartParameterB => _overlapStartParameterB;

        /// <summary>重叠区间在第二个对象上的终止参数</summary>
        public double OverlapEndParameterB => _overlapEndParameterB;

        /// <summary>
        /// 构造相交事件
        /// </summary>
        internal IntersectionEvent(
            bool isOverlap,
            Point3d pointA, Point3d pointB,
            double parameterA, double parameterB,
            Point3d overlapStartA, Point3d overlapEndA,
            Point3d overlapStartB, Point3d overlapEndB,
            double overlapStartParameterA, double overlapEndParameterA,
            double overlapStartParameterB, double overlapEndParameterB)
        {
            _isOverlap = isOverlap;
            _pointA = pointA;
            _pointB = pointB;
            _parameterA = parameterA;
            _parameterB = parameterB;
            _overlapStartA = overlapStartA;
            _overlapEndA = overlapEndA;
            _overlapStartB = overlapStartB;
            _overlapEndB = overlapEndB;
            _overlapStartParameterA = overlapStartParameterA;
            _overlapEndParameterA = overlapEndParameterA;
            _overlapStartParameterB = overlapStartParameterB;
            _overlapEndParameterB = overlapEndParameterB;
        }
    }
}
