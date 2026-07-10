namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// NURBS曲线控制点列表
    /// 对标 Rhino.Geometry.Collections.NurbsCurvePointList
    /// 管理NURBS曲线的控制点集合
    /// </summary>
    public class NurbsCurvePointList
    {
        private readonly List<ControlPoint> _points = [];

        /// <summary>控制点数量</summary>
        public int Count => _points.Count;

        /// <summary>
        /// 索引访问控制点
        /// </summary>
        /// <param name="index">控制点索引</param>
        public ControlPoint this[int index] => _points[index];

        /// <summary>
        /// 添加控制点
        /// </summary>
        /// <param name="point">控制点</param>
        public void Add(ControlPoint point) => _points.Add(point);

        /// <summary>
        /// 设置指定索引处控制点的位置
        /// </summary>
        /// <param name="index">控制点索引</param>
        /// <param name="location">新的三维位置</param>
        public void SetPoint(int index, Point3d location)
        {
            if (index < 0 || index >= _points.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            _points[index] = new ControlPoint(location, _points[index].Weight);
        }

        /// <summary>
        /// 设置指定索引处控制点的权重
        /// </summary>
        /// <param name="index">控制点索引</param>
        /// <param name="weight">新的权重值</param>
        public void SetWeight(int index, double weight)
        {
            if (index < 0 || index >= _points.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            _points[index] = new ControlPoint(_points[index].Location, weight);
        }

        /// <summary>
        /// 获取指定索引处控制点的权重
        /// </summary>
        /// <param name="index">控制点索引</param>
        /// <returns>权重值</returns>
        public double GetWeight(int index)
        {
            if (index < 0 || index >= _points.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            return _points[index].Weight;
        }

        /// <summary>
        /// 获取指定索引处控制点的位置
        /// </summary>
        /// <param name="index">控制点索引</param>
        /// <returns>三维位置</returns>
        public Point3d GetPoint(int index)
        {
            if (index < 0 || index >= _points.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            return _points[index].Location;
        }

        /// <summary>清除所有控制点</summary>
        public void Clear() => _points.Clear();
    }
}
