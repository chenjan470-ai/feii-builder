namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// NURBS曲面节点列表
    /// 管理U/V方向的节点向量
    /// 对标 Rhino.Collections.NurbsSurfaceKnotList
    /// </summary>
    public class NurbsSurfaceKnotList : IList<double>
    {
        private readonly List<double> _knots;
        private readonly int _degree;

        /// <summary>节点数量</summary>
        public int Count => _knots.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>关联的阶数</summary>
        public int Degree => _degree;

        /// <summary>
        /// 按索引访问节点值
        /// </summary>
        /// <param name="index">节点索引</param>
        /// <returns>节点值</returns>
        public double this[int index]
        {
            get => _knots[index];
            set => _knots[index] = value;
        }

        /// <summary>
        /// 构造节点列表
        /// </summary>
        /// <param name="degree">阶数</param>
        /// <param name="initialCapacity">初始容量</param>
        public NurbsSurfaceKnotList(int degree, int initialCapacity)
        {
            _degree = Math.Max(1, degree);
            _knots = new List<double>(new double[initialCapacity]);
        }

        /// <summary>
        /// 从已有节点向量构造
        /// </summary>
        /// <param name="degree">阶数</param>
        /// <param name="knots">节点向量</param>
        public NurbsSurfaceKnotList(int degree, IEnumerable<double> knots)
        {
            _degree = Math.Max(1, degree);
            _knots = new List<double>(knots);
        }

        /// <summary>
        /// 插入节点
        /// </summary>
        /// <param name="value">要插入的节点值</param>
        /// <param name="multiplicity">插入次数（默认1）</param>
        /// <returns>插入后的新节点列表</returns>
        public NurbsSurfaceKnotList InsertKnot(double value, int multiplicity = 1)
        {
            if (multiplicity < 1) return this;
            var newKnots = new List<double>(_knots);
            for (int m = 0; m < multiplicity; m++)
            {
                int insertIndex = newKnots.FindLastIndex(k => k <= value) + 1;
                newKnots.Insert(insertIndex, value);
            }
            return new NurbsSurfaceKnotList(_degree, newKnots);
        }

        /// <summary>
        /// 移除节点
        /// </summary>
        /// <param name="index">要移除的节点索引</param>
        /// <param name="multiplicity">移除次数（默认1）</param>
        /// <returns>是否成功移除</returns>
        public bool RemoveKnot(int index, int multiplicity = 1)
        {
            if (index < 0 || index >= _knots.Count) return false;
            if (multiplicity < 1) return false;
            for (int m = 0; m < multiplicity && index < _knots.Count; m++)
                _knots.RemoveAt(index);
            return true;
        }

        /// <summary>
        /// 创建钳位均匀节点向量
        /// </summary>
        /// <param name="controlPointCount">控制点数量</param>
        /// <param name="degree">阶数</param>
        /// <returns>钳位均匀节点向量</returns>
        public static NurbsSurfaceKnotList CreateClampedUniform(int controlPointCount, int degree)
        {
            int knotCount = controlPointCount + degree + 1;
            var knots = new double[knotCount];
            for (int i = 0; i <= degree; i++) knots[i] = 0.0;
            for (int i = knotCount - degree - 1; i < knotCount; i++) knots[i] = 1.0;
            int interiorCount = controlPointCount - degree - 1;
            for (int i = 1; i <= interiorCount; i++)
                knots[degree + i] = (double)i / (interiorCount + 1);
            return new NurbsSurfaceKnotList(degree, knots);
        }

        /// <summary>
        /// 创建周期均匀节点向量
        /// </summary>
        /// <param name="controlPointCount">控制点数量</param>
        /// <param name="degree">阶数</param>
        /// <returns>周期均匀节点向量</returns>
        public static NurbsSurfaceKnotList CreateUniformPeriodic(int controlPointCount, int degree)
        {
            int knotCount = controlPointCount + degree + 1;
            var knots = new double[knotCount];
            for (int i = 0; i < knotCount; i++)
                knots[i] = (double)i / (knotCount - 1);
            return new NurbsSurfaceKnotList(degree, knots);
        }

        /// <summary>获取节点值的超跨度数</summary>
        public int SuperfluousKnotCount => 2 * _degree;

        /// <summary>获取有效节点数（不含超跨度节点）</summary>
        public int ValidKnotCount => Math.Max(0, _knots.Count - SuperfluousKnotCount);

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
