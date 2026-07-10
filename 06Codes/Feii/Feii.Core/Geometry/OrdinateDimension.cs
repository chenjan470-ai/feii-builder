using System.Globalization;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 坐标标注
    /// 对标 Rhino.Geometry.OrdinateDimension
    /// 标注点到基准点在指定方向上的坐标距离
    /// </summary>
    public class OrdinateDimension : Dimension
    {
        private Point3d _basePoint;
        private Point3d _measuredPoint;
        private OrdinateDirection _direction;
        private double _leaderLength = 1.0;
        private double _kinkDistance1;
        private double _kinkDistance2;
        private double _kinkAngle1 = Math.PI / 4;
        private double _kinkAngle2 = Math.PI / 4;

        /// <summary>基准点（坐标原点）</summary>
        public Point3d BasePoint
        {
            get => _basePoint;
            set => _basePoint = value;
        }

        /// <summary>测量点</summary>
        public Point3d MeasuredPoint
        {
            get => _measuredPoint;
            set => _measuredPoint = value;
        }

        /// <summary>标注方向（X方向或Y方向）</summary>
        public OrdinateDirection Direction
        {
            get => _direction;
            set => _direction = value;
        }

        /// <summary>引线长度</summary>
        public double LeaderLength
        {
            get => _leaderLength;
            set => _leaderLength = Math.Max(0, value);
        }

        /// <summary>第一折弯距离</summary>
        public double KinkDistance1
        {
            get => _kinkDistance1;
            set => _kinkDistance1 = value;
        }

        /// <summary>第二折弯距离</summary>
        public double KinkDistance2
        {
            get => _kinkDistance2;
            set => _kinkDistance2 = value;
        }

        /// <summary>第一折弯角度（弧度）</summary>
        public double KinkAngle1
        {
            get => _kinkAngle1;
            set => _kinkAngle1 = Math.Max(0, Math.Min(Math.PI / 2, value));
        }

        /// <summary>第二折弯角度（弧度）</summary>
        public double KinkAngle2
        {
            get => _kinkAngle2;
            set => _kinkAngle2 = Math.Max(0, Math.Min(Math.PI / 2, value));
        }

        /// <summary>测量值（基准点到测量点在标注方向上的距离）</summary>
        public override double Measurement
        {
            get
            {
                return _direction switch
                {
                    OrdinateDirection.X => _measuredPoint.X - _basePoint.X,
                    OrdinateDirection.Y => _measuredPoint.Y - _basePoint.Y,
                    OrdinateDirection.Z => _measuredPoint.Z - _basePoint.Z,
                    _ => 0
                };
            }
        }

        /// <summary>标注文本位置</summary>
        public Point3d TextPosition
        {
            get
            {
                Vector3d offset = _direction switch
                {
                    OrdinateDirection.X => new Vector3d(0, _leaderLength, 0),
                    OrdinateDirection.Y => new Vector3d(_leaderLength, 0, 0),
                    OrdinateDirection.Z => new Vector3d(_leaderLength, 0, 0),
                    _ => Vector3d.Zero
                };
                return _measuredPoint + offset;
            }
        }

        /// <summary>
        /// 默认构造
        /// </summary>
        public OrdinateDimension() : base()
        {
            _basePoint = Point3d.Origin;
            _measuredPoint = Point3d.Origin;
            _direction = OrdinateDirection.X;
        }

        /// <summary>
        /// 指定基准点和测量点构造
        /// </summary>
        /// <param name="basePoint">基准点</param>
        /// <param name="measuredPoint">测量点</param>
        /// <param name="direction">标注方向</param>
        public OrdinateDimension(Point3d basePoint, Point3d measuredPoint, OrdinateDirection direction)
            : base(Plane.WorldXY, Math.Abs(direction == OrdinateDirection.X
                ? measuredPoint.X - basePoint.X
                : direction == OrdinateDirection.Y
                    ? measuredPoint.Y - basePoint.Y
                    : measuredPoint.Z - basePoint.Z).ToString("F2", CultureInfo.InvariantCulture))
        {
            _basePoint = basePoint;
            _measuredPoint = measuredPoint;
            _direction = direction;
        }

        /// <summary>
        /// 生成引线路径点
        /// </summary>
        /// <returns>引线路径点列表</returns>
        public List<Point3d> GetLeaderPoints()
        {
            var points = new List<Point3d> { _basePoint };

            if (_kinkDistance1 > 0)
            {
                Vector3d dir = GetMeasureDirection();
                Vector3d perp = GetPerpendicularDirection();
                Point3d kink1 = _measuredPoint + perp * _kinkDistance1;
                points.Add(kink1);

                if (_kinkDistance2 > 0)
                {
                    double dx = _kinkDistance2 * Math.Cos(_kinkAngle2);
                    double dy = _kinkDistance2 * Math.Sin(_kinkAngle2);
                    Point3d kink2 = kink1 + dir * dx + perp * dy;
                    points.Add(kink2);
                }
            }

            points.Add(_measuredPoint);
            points.Add(TextPosition);
            return points;
        }

        /// <summary>
        /// 获取标注方向向量
        /// </summary>
        private Vector3d GetMeasureDirection()
        {
            return _direction switch
            {
                OrdinateDirection.X => Vector3d.XAxis,
                OrdinateDirection.Y => Vector3d.YAxis,
                OrdinateDirection.Z => Vector3d.ZAxis,
                _ => Vector3d.XAxis
            };
        }

        /// <summary>
        /// 获取垂直于标注方向的向量
        /// </summary>
        private Vector3d GetPerpendicularDirection()
        {
            return _direction switch
            {
                OrdinateDirection.X => Vector3d.YAxis,
                OrdinateDirection.Y => Vector3d.XAxis,
                OrdinateDirection.Z => Vector3d.XAxis,
                _ => Vector3d.YAxis
            };
        }

        /// <summary>
        /// 计算标注线和测量点之间的偏移距离
        /// </summary>
        /// <returns>偏移距离</returns>
        public double ComputeOffsetDistance()
        {
            Vector3d diff = _measuredPoint - _basePoint;
            return _direction switch
            {
                OrdinateDirection.X => Math.Abs(diff.Y),
                OrdinateDirection.Y => Math.Abs(diff.X),
                OrdinateDirection.Z => Math.Sqrt(diff.X * diff.X + diff.Y * diff.Y),
                _ => 0
            };
        }

        public override bool Transform(Transform xform)
        {
            var bp = _basePoint; bp.Transform(xform); _basePoint = bp;
            var mp = _measuredPoint; mp.Transform(xform); _measuredPoint = mp;
            base.Transform(xform);
            return true;
        }

        public override BoundingBox GetBoundingBox(bool accurate) =>
            new BoundingBox(new Point3d[] { _basePoint, _measuredPoint, TextPosition }.AsSpan());

        public override GeometryBase Duplicate() =>
            new OrdinateDimension(_basePoint, _measuredPoint, _direction)
            {
                LeaderLength = _leaderLength,
                KinkDistance1 = _kinkDistance1,
                KinkDistance2 = _kinkDistance2,
                KinkAngle1 = _kinkAngle1,
                KinkAngle2 = _kinkAngle2
            };
    }

    /// <summary>
    /// 坐标标注方向
    /// </summary>
    public enum OrdinateDirection
    {
        /// <summary>X方向（水平）</summary>
        X = 0,
        /// <summary>Y方向（垂直）</summary>
        Y = 1,
        /// <summary>Z方向（深度）</summary>
        Z = 2
    }
}
