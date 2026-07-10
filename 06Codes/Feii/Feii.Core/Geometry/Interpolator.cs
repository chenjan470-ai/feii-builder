namespace Feii.Core.Geometry
{
    /// <summary>
    /// 插值器
    /// 对标 Rhino.Geometry.Interpolator
    /// 提供多种插值算法，支持线性、三次样条、Akima等插值方式
    /// </summary>
    public class Interpolator
    {
        private readonly List<double> _tValues;
        private readonly List<double> _yValues;
        private InterpolationMethod _method;
        private double _tension;

        /// <summary>插值点数量</summary>
        public int Count => _tValues.Count;

        /// <summary>插值方法</summary>
        public InterpolationMethod Method
        {
            get => _method;
            set => _method = value;
        }

        /// <summary>张力系数（用于张力样条插值，0~1之间）</summary>
        public double Tension
        {
            get => _tension;
            set => _tension = Math.Max(0, Math.Min(1, value));
        }

        /// <summary>参数值列表（只读）</summary>
        public IReadOnlyList<double> TValues => _tValues;

        /// <summary>函数值列表（只读）</summary>
        public IReadOnlyList<double> YValues => _yValues;

        /// <summary>
        /// 默认构造（线性插值）
        /// </summary>
        public Interpolator()
        {
            _tValues = [];
            _yValues = [];
            _method = InterpolationMethod.Linear;
            _tension = 0.0;
        }

        /// <summary>
        /// 指定插值方法构造
        /// </summary>
        /// <param name="method">插值方法</param>
        public Interpolator(InterpolationMethod method)
        {
            _tValues = [];
            _yValues = [];
            _method = method;
            _tension = 0.0;
        }

        /// <summary>
        /// 从参数和函数值数组构造
        /// </summary>
        /// <param name="tValues">参数值数组（必须单调递增）</param>
        /// <param name="yValues">函数值数组</param>
        /// <param name="method">插值方法</param>
        public Interpolator(double[] tValues, double[] yValues, InterpolationMethod method = InterpolationMethod.Linear)
        {
            ArgumentNullException.ThrowIfNull(tValues);
            ArgumentNullException.ThrowIfNull(yValues);
            if (tValues.Length != yValues.Length)
                throw new ArgumentException("参数值和函数值数组长度必须相同");
            _tValues = [.. tValues];
            _yValues = [.. yValues];
            _method = method;
            _tension = 0.0;
        }

        /// <summary>
        /// 添加插值点
        /// </summary>
        /// <param name="t">参数值</param>
        /// <param name="y">函数值</param>
        public void Add(double t, double y)
        {
            if (_tValues.Count > 0 && t <= _tValues[^1])
                throw new ArgumentException("参数值必须严格单调递增");
            _tValues.Add(t);
            _yValues.Add(y);
        }

        /// <summary>
        /// 在指定参数值处进行插值
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>插值结果</returns>
        public double Interpolate(double t)
        {
            if (_tValues.Count == 0)
                throw new InvalidOperationException("没有插值数据点");
            if (_tValues.Count == 1)
                return _yValues[0];

            if (t <= _tValues[0]) return _yValues[0];
            if (t >= _tValues[^1]) return _yValues[^1];

            int idx = FindSegment(t);
            return _method switch
            {
                InterpolationMethod.Linear => LinearInterpolate(idx, t),
                InterpolationMethod.Cubic => CubicInterpolate(idx, t),
                InterpolationMethod.Akima => AkimaInterpolate(idx, t),
                InterpolationMethod.CatmullRom => CatmullRomInterpolate(idx, t),
                _ => LinearInterpolate(idx, t)
            };
        }

        /// <summary>
        /// 批量插值
        /// </summary>
        /// <param name="tValues">参数值数组</param>
        /// <returns>插值结果数组</returns>
        public double[] InterpolateBatch(double[] tValues)
        {
            ArgumentNullException.ThrowIfNull(tValues);
            var result = new double[tValues.Length];
            for (int i = 0; i < tValues.Length; i++)
                result[i] = Interpolate(tValues[i]);
            return result;
        }

        /// <summary>
        /// 查找参数值所在的区间索引
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>区间索引，使得 tValues[i] <= t < tValues[i+1]</returns>
        private int FindSegment(double t)
        {
            int lo = 0, hi = _tValues.Count - 1;
            while (lo < hi - 1)
            {
                int mid = (lo + hi) / 2;
                if (_tValues[mid] <= t)
                    lo = mid;
                else
                    hi = mid;
            }
            return lo;
        }

        /// <summary>
        /// 线性插值
        /// </summary>
        private double LinearInterpolate(int idx, double t)
        {
            double t0 = _tValues[idx], t1 = _tValues[idx + 1];
            double y0 = _yValues[idx], y1 = _yValues[idx + 1];
            double s = (t - t0) / (t1 - t0);
            return y0 + s * (y1 - y0);
        }

        /// <summary>
        /// 三次Hermite插值
        /// </summary>
        private double CubicInterpolate(int idx, double t)
        {
            double t0 = _tValues[idx], t1 = _tValues[idx + 1];
            double y0 = _yValues[idx], y1 = _yValues[idx + 1];
            double dt = t1 - t0;
            double s = (t - t0) / dt;

            double m0 = idx > 0
                ? (y1 - _yValues[idx - 1]) / (_tValues[idx + 1] - _tValues[idx - 1]) * dt
                : (y1 - y0);
            double m1 = idx < _tValues.Count - 2
                ? (_yValues[idx + 2] - y0) / (_tValues[idx + 2] - _tValues[idx]) * dt
                : (y1 - y0);

            double s2 = s * s;
            double s3 = s2 * s;
            double h00 = 2 * s3 - 3 * s2 + 1;
            double h10 = s3 - 2 * s2 + s;
            double h01 = -2 * s3 + 3 * s2;
            double h11 = s3 - s2;

            return h00 * y0 + h10 * m0 + h01 * y1 + h11 * m1;
        }

        /// <summary>
        /// Akima插值（避免过冲的局部插值方法）
        /// </summary>
        private double AkimaInterpolate(int idx, double t)
        {
            int n = _tValues.Count;

            // 计算所有区间的斜率
            double[] slopes = new double[n - 1];
            for (int i = 0; i < n - 1; i++)
                slopes[i] = (_yValues[i + 1] - _yValues[i]) / (_tValues[i + 1] - _tValues[i]);

            // 扩展斜率数组（Akima需要在两端各扩展2个虚拟斜率）
            double[] es = new double[n + 3];
            for (int i = 0; i < n - 1; i++)
                es[i + 2] = slopes[i];
            es[1] = 2.0 * es[2] - es[3];
            es[0] = 2.0 * es[1] - es[2];
            es[n + 1] = 2.0 * es[n] - es[n - 1];
            es[n + 2] = 2.0 * es[n + 1] - es[n];

            // 计算idx和idx+1处的Akima切线
            double t0 = ComputeAkimaTangent(es, idx + 2);
            double t1 = ComputeAkimaTangent(es, idx + 3);

            double dt = _tValues[idx + 1] - _tValues[idx];
            double s = (t - _tValues[idx]) / dt;
            double s2 = s * s;
            double s3 = s2 * s;

            double y0 = _yValues[idx], y1 = _yValues[idx + 1];
            double a = y0;
            double b = t0 * dt;
            double c = 3.0 * (y1 - y0) - 2.0 * t0 * dt - t1 * dt;
            double d = -2.0 * (y1 - y0) + (t0 + t1) * dt;

            return a + b * s + c * s2 + d * s3;
        }

        /// <summary>
        /// 计算Akima切线值（标准Akima权重公式）
        /// </summary>
        private static double ComputeAkimaTangent(double[] extendedSlopes, int i)
        {
            double m0 = extendedSlopes[i - 1];
            double m1 = extendedSlopes[i];
            double m2 = extendedSlopes[i + 1];
            double m3 = extendedSlopes[i + 2];

            double w1 = Math.Abs(m3 - m2);
            double w2 = Math.Abs(m1 - m0);

            if (w1 + w2 > 1e-15)
                return (w1 * m1 + w2 * m2) / (w1 + w2);

            return (m1 + m2) * 0.5;
        }

        /// <summary>
        /// Catmull-Rom样条插值
        /// </summary>
        private double CatmullRomInterpolate(int idx, double t)
        {
            int n = _tValues.Count;
            double y0 = idx > 0 ? _yValues[idx - 1] : 2 * _yValues[idx] - _yValues[idx + 1];
            double y1 = _yValues[idx];
            double y2 = _yValues[idx + 1];
            double y3 = idx < n - 2 ? _yValues[idx + 2] : 2 * _yValues[idx + 1] - _yValues[idx];

            double dt = _tValues[idx + 1] - _tValues[idx];
            double s = (t - _tValues[idx]) / dt;
            double s2 = s * s;
            double s3 = s2 * s;

            double alpha = 1.0 - _tension;
            return 0.5 * (
                (2 * y1) +
                (-y0 + y2) * s * alpha +
                (2 * y0 - 5 * y1 + 4 * y2 - y3) * s2 * alpha +
                (-y0 + 3 * y1 - 3 * y2 + y3) * s3 * alpha);
        }
    }

    /// <summary>
    /// 插值方法枚举
    /// </summary>
    public enum InterpolationMethod
    {
        /// <summary>线性插值</summary>
        Linear = 0,
        /// <summary>三次Hermite插值</summary>
        Cubic = 1,
        /// <summary>Akima插值</summary>
        Akima = 2,
        /// <summary>Catmull-Rom样条插值</summary>
        CatmullRom = 3
    }
}
