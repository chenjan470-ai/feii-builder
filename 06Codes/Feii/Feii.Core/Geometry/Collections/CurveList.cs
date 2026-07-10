namespace Feii.Core.Geometry.Collections
{
    using Feii.Core.Geometry.Curves;

    /// <summary>
    /// 曲线列表
    /// 管理曲线对象的集合，提供批量操作和查询功能
    /// </summary>
    public class CurveList : IList<Curve>, IReadOnlyList<Curve>
    {
        private readonly List<Curve> _curves;

        /// <summary>曲线数量</summary>
        public int Count => _curves.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问曲线
        /// </summary>
        /// <param name="index">曲线索引</param>
        public Curve this[int index]
        {
            get => _curves[index];
            set => _curves[index] = value;
        }

        /// <summary>默认构造</summary>
        public CurveList() { _curves = new List<Curve>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public CurveList(int capacity) { _curves = new List<Curve>(capacity); }

        /// <summary>
        /// 从曲线集合构造
        /// </summary>
        /// <param name="curves">曲线集合</param>
        public CurveList(IEnumerable<Curve> curves) { _curves = new List<Curve>(curves); }

        /// <summary>
        /// 获取所有曲线的总长度
        /// </summary>
        public double TotalLength
        {
            get
            {
                double total = 0;
                foreach (var curve in _curves)
                {
                    if (curve != null)
                        total += curve.Length;
                }
                return total;
            }
        }

        /// <summary>
        /// 获取所有闭合曲线
        /// </summary>
        public IEnumerable<Curve> ClosedCurves => _curves.Where(c => c != null && c.IsClosed);

        /// <summary>
        /// 获取所有开放曲线
        /// </summary>
        public IEnumerable<Curve> OpenCurves => _curves.Where(c => c != null && !c.IsClosed);

        /// <summary>
        /// 将所有曲线转换为NurbsCurve
        /// </summary>
        /// <returns>NurbsCurve列表</returns>
        public List<NurbsCurve> ToNurbsCurves()
        {
            var result = new List<NurbsCurve>();
            foreach (var curve in _curves)
            {
                if (curve != null)
                {
                    var nurbs = curve.ToNurbsCurve();
                    if (nurbs != null)
                        result.Add(nurbs);
                }
            }
            return result;
        }

        /// <summary>
        /// 获取所有曲线的合并包围盒
        /// </summary>
        /// <returns>合并包围盒</returns>
        public BoundingBox GetBoundingBox()
        {
            if (_curves.Count == 0)
                return BoundingBox.Empty;

            var bbox = BoundingBox.Empty;
            foreach (var curve in _curves)
            {
                if (curve != null)
                {
                    var curveBbox = curve.GetBoundingBox(true);
                    bbox = bbox.IsValid ? bbox.Union(curveBbox) : curveBbox;
                }
            }
            return bbox;
        }

        /// <summary>
        /// 连接所有曲线
        /// </summary>
        /// <param name="joinTolerance">连接容差</param>
        /// <returns>连接后的曲线数组</returns>
        public Curve[] Join(double joinTolerance = 1e-6)
        {
            return Curve.JoinCurves(_curves, joinTolerance);
        }

        /// <summary>
        /// 按类型筛选曲线
        /// </summary>
        /// <typeparam name="TCurve">曲线类型</typeparam>
        /// <returns>筛选后的曲线列表</returns>
        public List<TCurve> OfType<TCurve>() where TCurve : Curve
        {
            return _curves.OfType<TCurve>().ToList();
        }

        /// <summary>
        /// 按曲线类型筛选
        /// </summary>
        /// <param name="curveType">曲线类型枚举</param>
        /// <returns>筛选后的曲线列表</returns>
        public List<Curve> FilterByType(CurveType curveType)
        {
            return _curves.Where(c => c != null && c.CurveType == curveType).ToList();
        }

        public void Add(Curve item) => _curves.Add(item);
        public void Clear() => _curves.Clear();
        public bool Contains(Curve item) => _curves.Contains(item);
        public void CopyTo(Curve[] array, int arrayIndex) => _curves.CopyTo(array, arrayIndex);
        public int IndexOf(Curve item) => _curves.IndexOf(item);
        public void Insert(int index, Curve item) => _curves.Insert(index, item);
        public bool Remove(Curve item) => _curves.Remove(item);
        public void RemoveAt(int index) => _curves.RemoveAt(index);
        public IEnumerator<Curve> GetEnumerator() => _curves.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _curves.GetEnumerator();
    }
}
