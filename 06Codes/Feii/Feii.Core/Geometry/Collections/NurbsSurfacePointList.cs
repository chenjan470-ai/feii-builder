namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// NURBS曲面控制点列表
    /// 管理控制点网格（二维数组）
    /// 对标 Rhino.Collections.NurbsSurfacePointList
    /// </summary>
    public class NurbsSurfacePointList
    {
        private readonly ControlPoint[,] _points;

        /// <summary>U方向控制点数</summary>
        public int CountU => _points.GetLength(0);

        /// <summary>V方向控制点数</summary>
        public int CountV => _points.GetLength(1);

        /// <summary>控制点总数</summary>
        public int Count => CountU * CountV;

        /// <summary>
        /// 按索引访问控制点
        /// </summary>
        /// <param name="i">U方向索引</param>
        /// <param name="j">V方向索引</param>
        /// <returns>控制点</returns>
        public ControlPoint this[int i, int j]
        {
            get => _points[i, j];
            set => _points[i, j] = value;
        }

        /// <summary>
        /// 构造控制点列表
        /// </summary>
        /// <param name="countU">U方向控制点数</param>
        /// <param name="countV">V方向控制点数</param>
        public NurbsSurfacePointList(int countU, int countV)
        {
            if (countU < 1) throw new ArgumentOutOfRangeException(nameof(countU), "U方向控制点数必须大于0");
            if (countV < 1) throw new ArgumentOutOfRangeException(nameof(countV), "V方向控制点数必须大于0");
            _points = new ControlPoint[countU, countV];
            for (int i = 0; i < countU; i++)
                for (int j = 0; j < countV; j++)
                    _points[i, j] = new ControlPoint();
        }

        /// <summary>
        /// 从已有控制点数组构造
        /// </summary>
        /// <param name="controlPoints">控制点二维数组</param>
        public NurbsSurfacePointList(ControlPoint[,] controlPoints)
        {
            ArgumentNullException.ThrowIfNull(controlPoints);
            int countU = controlPoints.GetLength(0);
            int countV = controlPoints.GetLength(1);
            _points = new ControlPoint[countU, countV];
            for (int i = 0; i < countU; i++)
                for (int j = 0; j < countV; j++)
                    _points[i, j] = controlPoints[i, j];
        }

        /// <summary>
        /// 设置指定位置的控制点坐标
        /// </summary>
        /// <param name="i">U方向索引</param>
        /// <param name="j">V方向索引</param>
        /// <param name="point">控制点三维坐标</param>
        public void SetPoint(int i, int j, Point3d point)
        {
            if (i < 0 || i >= CountU) throw new ArgumentOutOfRangeException(nameof(i));
            if (j < 0 || j >= CountV) throw new ArgumentOutOfRangeException(nameof(j));
            _points[i, j] = new ControlPoint(point, _points[i, j].Weight);
        }

        /// <summary>
        /// 获取指定位置的控制点坐标
        /// </summary>
        /// <param name="i">U方向索引</param>
        /// <param name="j">V方向索引</param>
        /// <returns>控制点三维坐标</returns>
        public Point3d GetPoint(int i, int j)
        {
            if (i < 0 || i >= CountU) throw new ArgumentOutOfRangeException(nameof(i));
            if (j < 0 || j >= CountV) throw new ArgumentOutOfRangeException(nameof(j));
            return _points[i, j].Location;
        }

        /// <summary>
        /// 设置指定位置控制点的权重
        /// </summary>
        /// <param name="i">U方向索引</param>
        /// <param name="j">V方向索引</param>
        /// <param name="weight">权重值</param>
        public void SetWeight(int i, int j, double weight)
        {
            if (i < 0 || i >= CountU) throw new ArgumentOutOfRangeException(nameof(i));
            if (j < 0 || j >= CountV) throw new ArgumentOutOfRangeException(nameof(j));
            _points[i, j] = new ControlPoint(_points[i, j].Location, weight);
        }

        /// <summary>
        /// 获取指定位置控制点的权重
        /// </summary>
        /// <param name="i">U方向索引</param>
        /// <param name="j">V方向索引</param>
        /// <returns>权重值</returns>
        public double GetWeight(int i, int j)
        {
            if (i < 0 || i >= CountU) throw new ArgumentOutOfRangeException(nameof(i));
            if (j < 0 || j >= CountV) throw new ArgumentOutOfRangeException(nameof(j));
            return _points[i, j].Weight;
        }

        /// <summary>
        /// 获取底层控制点二维数组的副本
        /// </summary>
        /// <returns>控制点二维数组</returns>
        public ControlPoint[,] ToArray()
        {
            var result = new ControlPoint[CountU, CountV];
            for (int i = 0; i < CountU; i++)
                for (int j = 0; j < CountV; j++)
                    result[i, j] = new ControlPoint(_points[i, j].Location, _points[i, j].Weight);
            return result;
        }

        /// <summary>
        /// 获取U方向一行控制点
        /// </summary>
        /// <param name="j">V方向索引</param>
        /// <returns>控制点列表</returns>
        public List<ControlPoint> GetRow(int j)
        {
            if (j < 0 || j >= CountV) throw new ArgumentOutOfRangeException(nameof(j));
            var row = new List<ControlPoint>();
            for (int i = 0; i < CountU; i++)
                row.Add(_points[i, j]);
            return row;
        }

        /// <summary>
        /// 获取V方向一列控制点
        /// </summary>
        /// <param name="i">U方向索引</param>
        /// <returns>控制点列表</returns>
        public List<ControlPoint> GetColumn(int i)
        {
            if (i < 0 || i >= CountU) throw new ArgumentOutOfRangeException(nameof(i));
            var column = new List<ControlPoint>();
            for (int j = 0; j < CountV; j++)
                column.Add(_points[i, j]);
            return column;
        }
    }
}
