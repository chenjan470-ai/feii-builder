namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// NURBS曲线节点列表
    /// 对标 Rhino.Geometry.Collections.NurbsCurveKnotList
    /// 管理NURBS曲线的节点(Knot)向量
    /// </summary>
    public class NurbsCurveKnotList
    {
        private readonly List<double> _knots = [];

        /// <summary>节点数量</summary>
        public int Count => _knots.Count;

        /// <summary>
        /// 索引访问节点值
        /// </summary>
        /// <param name="index">节点索引</param>
        public double this[int index] => _knots[index];

        /// <summary>
        /// 添加节点值
        /// </summary>
        /// <param name="knot">节点值</param>
        public void Add(double knot) => _knots.Add(knot);

        /// <summary>
        /// 使用Boehm算法插入节点
        /// 在不改变曲线形状的前提下，将指定值的节点插入节点向量
        /// </summary>
        /// <param name="value">要插入的节点值</param>
        public void InsertKnot(double value)
        {
            if (_knots.Count == 0)
            {
                _knots.Add(value);
                return;
            }

            // 找到插入位置（节点向量应保持非递减）
            int insertIndex = _knots.Count;
            for (int i = 0; i < _knots.Count; i++)
            {
                if (value < _knots[i])
                {
                    insertIndex = i;
                    break;
                }
            }

            _knots.Insert(insertIndex, value);
        }

        /// <summary>
        /// 移除指定位置的重数节点
        /// 尝试在指定索引处减少节点的重数
        /// </summary>
        /// <param name="index">节点索引</param>
        /// <param name="multiplicity">移除重数（要减少的重数次数）</param>
        public void RemoveKnot(int index, int multiplicity)
        {
            if (index < 0 || index >= _knots.Count || multiplicity <= 0)
                return;

            double knotValue = _knots[index];

            // 计算当前重数
            int currentMultiplicity = 0;
            for (int i = 0; i < _knots.Count; i++)
            {
                if (Math.Abs(_knots[i] - knotValue) < 1e-10)
                    currentMultiplicity++;
            }

            // 实际移除数量不超过当前重数
            int removeCount = Math.Min(multiplicity, currentMultiplicity);

            // 从后向前移除，避免索引偏移
            for (int removed = 0; removed < removeCount; removed++)
            {
                for (int i = _knots.Count - 1; i >= 0; i--)
                {
                    if (Math.Abs(_knots[i] - knotValue) < 1e-10)
                    {
                        _knots.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// 获取指定索引处节点的重数
        /// </summary>
        /// <param name="index">节点索引</param>
        /// <returns>重数</returns>
        public int MultiplicityAt(int index)
        {
            if (index < 0 || index >= _knots.Count) return 0;
            double knotValue = _knots[index];
            int multiplicity = 0;
            foreach (var k in _knots)
            {
                if (Math.Abs(k - knotValue) < 1e-10)
                    multiplicity++;
            }
            return multiplicity;
        }

        /// <summary>
        /// 获取节点向量的跨度数
        /// 即不同节点值的数量
        /// </summary>
        public int SpanCount
        {
            get
            {
                if (_knots.Count == 0) return 0;
                int count = 1;
                for (int i = 1; i < _knots.Count; i++)
                {
                    if (Math.Abs(_knots[i] - _knots[i - 1]) > 1e-10)
                        count++;
                }
                return count;
            }
        }

        /// <summary>清除所有节点</summary>
        public void Clear() => _knots.Clear();
    }
}
