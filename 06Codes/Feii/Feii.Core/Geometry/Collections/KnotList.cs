namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// NURBS曲线节点列表
    /// 管理节点向量，提供节点插入、删除、均匀/钳位均匀节点向量生成功能
    /// </summary>
    public class KnotList : IList<double>, IReadOnlyList<double>
    {
        private readonly List<double> _knots;
        private int _degree;

        /// <summary>节点数量</summary>
        public int Count => _knots.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>关联的曲线阶数</summary>
        public int Degree { get => _degree; set => _degree = value; }

        /// <summary>
        /// 起始端是否钳位
        /// 钳位条件：前 degree+1 个节点值相同
        /// </summary>
        public bool IsClampedStart
        {
            get
            {
                if (_knots.Count < _degree + 1) return false;
                double startKnot = _knots[0];
                for (int i = 1; i <= _degree; i++)
                {
                    if (Math.Abs(_knots[i] - startKnot) > GeometryMath.Epsilon)
                        return false;
                }
                return true;
            }
        }

        /// <summary>
        /// 末端是否钳位
        /// 钳位条件：后 degree+1 个节点值相同
        /// </summary>
        public bool IsClampedEnd
        {
            get
            {
                if (_knots.Count < _degree + 1) return false;
                double endKnot = _knots[_knots.Count - 1];
                for (int i = _knots.Count - 2; i >= _knots.Count - _degree - 1; i--)
                {
                    if (i < 0) return false;
                    if (Math.Abs(_knots[i] - endKnot) > GeometryMath.Epsilon)
                        return false;
                }
                return true;
            }
        }

        /// <summary>
        /// 索引访问节点
        /// </summary>
        /// <param name="index">节点索引</param>
        public double this[int index]
        {
            get => _knots[index];
            set => _knots[index] = value;
        }

        /// <summary>默认构造</summary>
        public KnotList() { _knots = new List<double>(); _degree = 3; }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public KnotList(int capacity) { _knots = new List<double>(capacity); _degree = 3; }

        /// <summary>
        /// 从节点列表构造
        /// </summary>
        /// <param name="knots">节点值列表</param>
        /// <param name="degree">曲线阶数</param>
        public KnotList(IEnumerable<double> knots, int degree = 3)
        {
            _knots = new List<double>(knots);
            _degree = degree;
        }

        /// <summary>
        /// 插入节点
        /// </summary>
        /// <param name="u">节点值</param>
        /// <param name="multiplicity">插入次数</param>
        public void InsertKnot(double u, int multiplicity = 1)
        {
            if (multiplicity < 1) return;

            for (int m = 0; m < multiplicity; m++)
            {
                int insertIndex = _knots.Count;
                for (int i = 0; i < _knots.Count; i++)
                {
                    if (_knots[i] > u + GeometryMath.Epsilon)
                    {
                        insertIndex = i;
                        break;
                    }
                }
                _knots.Insert(insertIndex, u);
            }
        }

        /// <summary>
        /// 删除节点
        /// </summary>
        /// <param name="u">节点值</param>
        /// <param name="multiplicity">删除次数</param>
        /// <returns>实际删除的次数</returns>
        public int RemoveKnot(double u, int multiplicity = 1)
        {
            int removed = 0;
            for (int m = 0; m < multiplicity; m++)
            {
                int index = -1;
                for (int i = 0; i < _knots.Count; i++)
                {
                    if (Math.Abs(_knots[i] - u) < GeometryMath.Epsilon)
                    {
                        index = i;
                        break;
                    }
                }
                if (index >= 0)
                {
                    _knots.RemoveAt(index);
                    removed++;
                }
                else
                    break;
            }
            return removed;
        }

        /// <summary>
        /// 创建均匀节点向量
        /// 节点值均匀分布在[0,1]区间
        /// </summary>
        /// <param name="knotCount">节点数量</param>
        /// <returns>均匀节点向量</returns>
        public static KnotList CreateUniformKnots(int knotCount)
        {
            var knots = new KnotList(knotCount);
            for (int i = 0; i < knotCount; i++)
                knots.Add((double)i / (knotCount - 1));
            return knots;
        }

        /// <summary>
        /// 创建钳位均匀节点向量
        /// 起始和末端各有 degree+1 个重复节点
        /// </summary>
        /// <param name="controlPointCount">控制点数量</param>
        /// <param name="degree">曲线阶数</param>
        /// <returns>钳位均匀节点向量</returns>
        public static KnotList CreateClampedUniformKnots(int controlPointCount, int degree)
        {
            int knotCount = controlPointCount + degree + 1;
            var knots = new KnotList(knotCount) { _degree = degree };

            for (int i = 0; i <= degree; i++)
                knots.Add(0.0);

            int internalKnots = knotCount - 2 * (degree + 1);
            for (int i = 1; i <= internalKnots; i++)
                knots.Add((double)i / (internalKnots + 1));

            for (int i = 0; i <= degree; i++)
                knots.Add(1.0);

            return knots;
        }

        /// <summary>
        /// 获取指定节点值的重数
        /// </summary>
        /// <param name="u">节点值</param>
        /// <returns>重数</returns>
        public int Multiplicity(double u)
        {
            int mult = 0;
            foreach (var k in _knots)
            {
                if (Math.Abs(k - u) < GeometryMath.Epsilon)
                    mult++;
            }
            return mult;
        }

        /// <summary>
        /// 获取指定索引处节点的重数
        /// </summary>
        /// <param name="index">节点索引</param>
        /// <returns>重数</returns>
        public int MultiplicityAt(int index)
        {
            if (index < 0 || index >= _knots.Count) return 0;
            return Multiplicity(_knots[index]);
        }

        /// <summary>
        /// 验证节点向量的有效性
        /// </summary>
        /// <returns>是否有效</returns>
        public bool IsValid()
        {
            if (_knots.Count < 2) return false;

            for (int i = 0; i < _knots.Count; i++)
            {
                if (double.IsNaN(_knots[i]) || double.IsInfinity(_knots[i]))
                    return false;
            }

            for (int i = 1; i < _knots.Count; i++)
            {
                if (_knots[i] < _knots[i - 1] - GeometryMath.Epsilon)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// 获取节点域
        /// </summary>
        /// <returns>节点域区间</returns>
        public Interval GetDomain()
        {
            if (_knots.Count < 2) return new Interval(0, 0);
            return new Interval(_knots[0], _knots[_knots.Count - 1]);
        }

        /// <summary>
        /// 规范化节点向量到[0,1]区间
        /// </summary>
        public void Normalize()
        {
            if (_knots.Count < 2) return;

            double min = _knots[0];
            double max = _knots[_knots.Count - 1];
            double range = max - min;

            if (Math.Abs(range) < GeometryMath.Epsilon) return;

            for (int i = 0; i < _knots.Count; i++)
                _knots[i] = (_knots[i] - min) / range;
        }

        public void Add(double item) => _knots.Add(item);
        public void Clear() => _knots.Clear();
        public bool Contains(double item) => _knots.Contains(item);
        public void CopyTo(double[] array, int arrayIndex) => _knots.CopyTo(array, arrayIndex);
        public int IndexOf(double item) => _knots.IndexOf(item);
        public void Insert(int index, double item) => _knots.Insert(index, item);
        public bool Remove(double item) => _knots.Remove(item);
        public void RemoveAt(int index) => _knots.RemoveAt(index);
        public IEnumerator<double> GetEnumerator() => _knots.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _knots.GetEnumerator();
    }
}
