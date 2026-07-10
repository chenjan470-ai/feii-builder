namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 节点向量
    /// 对标 Rhino.Geometry.Collections.KnotVector 和 GShark KnotVector
    /// 用于B样条曲线、NURBS曲线和曲面的节点向量表示
    /// 提供节点查找、插入、删除、验证等操作
    /// 参考 The NURBS Book (Piegl & Tiller) 的节点向量定义
    /// </summary>
    public sealed class KnotVector : IEquatable<KnotVector>, IReadOnlyList<double>
    {
        private readonly List<double> _knots;

        /// <summary>节点数量</summary>
        public int Count => _knots.Count;

        /// <summary>关联的阶数</summary>
        public int Degree { get; }

        /// <summary>是否为夹紧（clamped）节点向量
        /// 夹紧节点向量首尾各有degree+1个重复节点</summary>
        public bool IsClamped => _knots.Count >= 2 * (Degree + 1) &&
            _knots.Take(Degree + 1).All(k => Math.Abs(k - _knots[0]) < GeometryMath.Epsilon) &&
            _knots.Skip(_knots.Count - Degree - 1).All(k => Math.Abs(k - _knots[^1]) < GeometryMath.Epsilon);

        /// <summary>参数域起始值</summary>
        public double DomainStart => _knots.Count > 0 ? _knots[0] : 0;

        /// <summary>参数域终止值</summary>
        public double DomainEnd => _knots.Count > 0 ? _knots[^1] : 0;

        /// <summary>有效跨度数量（不同节点值之间的区间数）</summary>
        public int SpanCount
        {
            get
            {
                if (_knots.Count == 0) return 0;
                int count = 0;
                double prev = _knots[0];
                for (int i = 1; i < _knots.Count; i++)
                {
                    if (_knots[i] - prev > GeometryMath.Epsilon)
                    {
                        count++;
                        prev = _knots[i];
                    }
                }
                return count;
            }
        }

        /// <summary>按索引访问节点值</summary>
        public double this[int index] => _knots[index];

        /// <summary>
        /// 从阶数和节点数量构造节点向量
        /// 节点值初始化为0，需后续手动设置有效值
        /// </summary>
        /// <param name="degree">阶数（必须>=1）</param>
        /// <param name="knotCount">节点数量（必须>=2*(degree+1)）</param>
        public KnotVector(int degree, int knotCount)
        {
            if (degree < 1) throw new ArgumentOutOfRangeException(nameof(degree), "阶数必须 >= 1");
            if (knotCount < 2 * (degree + 1)) throw new ArgumentOutOfRangeException(nameof(knotCount), "节点数必须 >= 2*(degree+1)");
            Degree = degree;
            _knots = new List<double>(knotCount);
            for (int i = 0; i < knotCount; i++) _knots.Add(0.0);
        }

        /// <summary>
        /// 从阶数和节点列表构造节点向量
        /// </summary>
        /// <param name="degree">阶数（必须>=1）</param>
        /// <param name="knots">节点值列表</param>
        public KnotVector(int degree, List<double> knots)
        {
            if (degree < 1) throw new ArgumentOutOfRangeException(nameof(degree), "阶数必须 >= 1");
            ArgumentNullException.ThrowIfNull(knots);
            Degree = degree;
            _knots = new List<double>(knots);
        }

        /// <summary>
        /// 创建夹紧（clamped）均匀节点向量
        /// 首尾各有degree+1个重复节点，中间均匀分布
        /// 参考 NURBS Book 式(9.7)
        /// </summary>
        public static KnotVector CreateClamped(int degree, int controlPointCount)
        {
            int knotCount = controlPointCount + degree + 1;
            var knots = new List<double>(knotCount);
            for (int i = 0; i <= degree; i++) knots.Add(0.0);
            int innerCount = controlPointCount - degree - 1;
            for (int i = 1; i <= innerCount; i++) knots.Add((double)i / (innerCount + 1));
            for (int i = 0; i <= degree; i++) knots.Add(1.0);
            return new KnotVector(degree, knots);
        }

        /// <summary>
        /// 创建均匀节点向量
        /// 所有节点等间距分布
        /// </summary>
        public static KnotVector CreateUniform(int degree, int controlPointCount)
        {
            int knotCount = controlPointCount + degree + 1;
            var knots = new List<double>(knotCount);
            for (int i = 0; i < knotCount; i++) knots.Add((double)i / (knotCount - 1));
            return new KnotVector(degree, knots);
        }

        /// <summary>
        /// 创建周期性节点向量
        /// 节点值从0开始递增，用于周期性B样条曲线
        /// </summary>
        public static KnotVector CreatePeriodic(int degree, int controlPointCount)
        {
            int knotCount = controlPointCount + degree + 1;
            var knots = new List<double>(knotCount);
            for (int i = 0; i < knotCount; i++) knots.Add((double)i);
            return new KnotVector(degree, knots);
        }

        /// <summary>
        /// 使用平均参数法构造夹紧节点向量
        /// 参考 NURBS Book 式(9.8)
        /// </summary>
        /// <param name="degree">阶数</param>
        /// <param name="parameters">参数值数组</param>
        public static KnotVector CreateAveraged(int degree, double[] parameters)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            int n = parameters.Length - 1;
            int m = n + degree + 1;
            var knots = new List<double>(new double[m + 1]);

            for (int i = 0; i <= degree; i++)
                knots[i] = 0.0;

            for (int j = 1; j <= n - degree; j++)
            {
                double sum = 0;
                for (int i = j; i <= j + degree - 1; i++)
                    sum += parameters[i];
                knots[j + degree] = sum / degree;
            }

            for (int i = m - degree; i <= m; i++)
                knots[i] = 1.0;

            return new KnotVector(degree, knots);
        }

        /// <summary>
        /// 验证节点向量是否有效
        /// 检查：节点数>=2*(degree+1)，非递减，所有值为有效double
        /// </summary>
        public bool Validate()
        {
            if (_knots.Count < 2 * (Degree + 1)) return false;
            for (int i = 0; i < _knots.Count; i++)
            {
                if (!GeometryMath.IsValidDouble(_knots[i])) return false;
            }
            for (int i = 1; i < _knots.Count; i++)
            {
                if (_knots[i] < _knots[i - 1] - GeometryMath.Epsilon) return false;
            }
            return true;
        }

        /// <summary>
        /// 将节点向量夹紧到[0,1]范围
        /// 首尾节点分别映射到0和1，中间节点线性映射
        /// </summary>
        public KnotVector Clamp()
        {
            if (_knots.Count == 0) return this;
            double min = _knots[0];
            double max = _knots[^1];
            double range = max - min;
            if (Math.Abs(range) < GeometryMath.Epsilon) return this;

            var clamped = new List<double>(_knots.Count);
            for (int i = 0; i < _knots.Count; i++)
                clamped.Add((_knots[i] - min) / range);
            return new KnotVector(Degree, clamped);
        }

        /// <summary>
        /// 归一化节点向量到指定范围[a,b]
        /// </summary>
        /// <param name="a">目标起始值</param>
        /// <param name="b">目标终止值</param>
        public KnotVector Normalize(double a = 0.0, double b = 1.0)
        {
            if (_knots.Count == 0) return this;
            double min = _knots[0];
            double max = _knots[^1];
            double range = max - min;
            if (Math.Abs(range) < GeometryMath.Epsilon) return this;

            var normalized = new List<double>(_knots.Count);
            for (int i = 0; i < _knots.Count; i++)
                normalized.Add(a + (_knots[i] - min) / range * (b - a));
            return new KnotVector(Degree, normalized);
        }

        /// <summary>
        /// 查找参数所在的节点区间索引（二分查找）
        /// 对标 NURBS Book 算法 A2.1
        /// 返回span使得 knots[span] <= u < knots[span+1]
        /// </summary>
        /// <param name="parameter">参数值</param>
        /// <returns>节点区间索引</returns>
        public int FindSpan(double parameter)
        {
            if (_knots.Count == 0) return 0;
            if (parameter >= _knots[^1]) return _knots.Count - Degree - 2;
            if (parameter <= _knots[0]) return Degree;

            int low = Degree;
            int high = _knots.Count - Degree - 1;
            int mid = (low + high) / 2;

            while (parameter < _knots[mid] || parameter >= _knots[mid + 1])
            {
                if (parameter < _knots[mid])
                    high = mid;
                else
                    low = mid;
                mid = (low + high) / 2;
            }

            return mid;
        }

        /// <summary>
        /// 计算指定节点值的重数
        /// </summary>
        /// <param name="knot">节点值</param>
        /// <returns>该节点值在向量中出现的次数</returns>
        public int Multiplicity(double knot)
        {
            int multiplicity = 0;
            foreach (var k in _knots)
            {
                if (Math.Abs(k - knot) < GeometryMath.Epsilon)
                    multiplicity++;
            }
            return multiplicity;
        }

        /// <summary>
        /// 计算指定索引处节点的重数
        /// </summary>
        /// <param name="knotIndex">节点索引</param>
        /// <returns>该索引处节点值的重数</returns>
        public int MultiplicityAt(int knotIndex)
        {
            if (knotIndex < 0 || knotIndex >= _knots.Count) return 0;
            double knot = _knots[knotIndex];
            return Multiplicity(knot);
        }

        /// <summary>
        /// 插入节点
        /// 参考 NURBS Book 算法 A5.1 的节点插入部分
        /// </summary>
        /// <param name="knot">要插入的节点值</param>
        /// <param name="multiplicity">插入次数（默认1）</param>
        /// <returns>插入节点后的新节点向量</returns>
        public KnotVector InsertKnot(double knot, int multiplicity = 1)
        {
            if (multiplicity < 1) return this;
            var newKnots = new List<double>(_knots);
            int insertIndex = FindInsertIndex(knot);
            for (int i = 0; i < multiplicity; i++)
                newKnots.Insert(insertIndex, knot);
            return new KnotVector(Degree, newKnots);
        }

        /// <summary>
        /// 删除节点
        /// 从节点向量中移除指定值的节点
        /// </summary>
        /// <param name="knot">要删除的节点值</param>
        /// <param name="multiplicity">删除次数（默认1）</param>
        /// <returns>删除节点后的新节点向量</returns>
        public KnotVector RemoveKnot(double knot, int multiplicity = 1)
        {
            if (multiplicity < 1) return this;
            var newKnots = new List<double>(_knots);
            int removeCount = 0;
            int i = 0;
            while (i < newKnots.Count && removeCount < multiplicity)
            {
                if (Math.Abs(newKnots[i] - knot) < GeometryMath.Epsilon)
                {
                    newKnots.RemoveAt(i);
                    removeCount++;
                }
                else
                {
                    i++;
                }
            }
            return new KnotVector(Degree, newKnots);
        }

        /// <summary>
        /// 查找节点插入位置索引
        /// 返回第一个大于t的节点索引
        /// </summary>
        private int FindInsertIndex(double t)
        {
            for (int i = 0; i < _knots.Count; i++)
            {
                if (_knots[i] > t)
                    return i;
            }
            return _knots.Count;
        }

        /// <summary>
        /// 导出为List副本
        /// </summary>
        public List<double> ToList() => new(_knots);

        /// <summary>
        /// 获取枚举器
        /// </summary>
        public IEnumerator<double> GetEnumerator() => _knots.GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>
        /// 相等比较
        /// </summary>
        public bool Equals(KnotVector? other)
        {
            if (other is null) return false;
            if (Degree != other.Degree) return false;
            if (_knots.Count != other._knots.Count) return false;
            for (int i = 0; i < _knots.Count; i++)
            {
                if (Math.Abs(_knots[i] - other._knots[i]) > GeometryMath.Epsilon) return false;
            }
            return true;
        }

        public override bool Equals(object? obj) => Equals(obj as KnotVector);
        public override int GetHashCode() => HashCode.Combine(Degree, _knots.Count);
        public override string ToString() => $"KnotVector(Degree={Degree}, Count={Count})";
    }
}
