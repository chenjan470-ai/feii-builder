namespace Feii.Core.Geometry
{
    /// <summary>
    /// 区间
    /// 对标 Rhino.Geometry.Interval
    /// 表示参数域范围 [T0, T1]
    /// </summary>
    public struct Interval : IEquatable<Interval>
    {
        private double _t0;
        private double _t1;

        /// <summary>未设置值</summary>
        public static Interval Unset => new(GeometryMath.UnsetValue, GeometryMath.UnsetValue);

        /// <summary>空区间</summary>
        public static Interval Empty => new(0.0, 0.0);

        /// <summary>区间起始值</summary>
        public double T0 { get => _t0; set => _t0 = value; }

        /// <summary>区间终止值</summary>
        public double T1 { get => _t1; set => _t1 = value; }

        /// <summary>区间最小值</summary>
        public double Min => Math.Min(_t0, _t1);

        /// <summary>区间最大值</summary>
        public double Max => Math.Max(_t0, _t1);

        /// <summary>区间长度</summary>
        public double Length => Math.Abs(_t1 - _t0);

        /// <summary>区间中点</summary>
        public double Mid => 0.5 * (_t0 + _t1);

        /// <summary>是否递减（T0 > T1）</summary>
        public bool IsDecreasing => _t1 < _t0;

        /// <summary>是否递增（T0 < T1）</summary>
        public bool IsIncreasing => _t0 < _t1;

        /// <summary>是否为单点（T0与T1在容差范围内相等）</summary>
        public bool IsSingleton => Math.Abs(_t1 - _t0) < GeometryMath.Epsilon;

        /// <summary>区间是否有效（端点均为有效double，且T0不超过T1+容差）</summary>
        public bool IsValid => GeometryMath.IsValidDouble(_t0) && GeometryMath.IsValidDouble(_t1) && _t0 <= _t1 + GeometryMath.Epsilon;

        /// <summary>是否为反向区间（T0明显大于T1）</summary>
        public bool IsReverse => _t0 > _t1 + GeometryMath.Epsilon;

        /// <summary>是否未设置</summary>
        public bool IsUnset => !GeometryMath.IsValidDouble(_t0) || !GeometryMath.IsValidDouble(_t1);

        /// <summary>
        /// 从两个端点值构造区间
        /// </summary>
        /// <param name="t0">起始值</param>
        /// <param name="t1">终止值</param>
        public Interval(double t0, double t1) { _t0 = t0; _t1 = t1; }

        /// <summary>
        /// 将参数值归一化到[0,1]
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>归一化参数</returns>
        public double NormalizedParameterAt(double t)
        {
            if (IsSingleton) return 0.0;
            double range = _t1 - _t0;
            if (Math.Abs(range) < GeometryMath.Epsilon) return 0.0;
            return (t - _t0) / range;
        }

        /// <summary>
        /// 从归一化参数[0,1]计算参数值
        /// </summary>
        /// <param name="normalizedParameter">归一化参数</param>
        /// <returns>参数值</returns>
        public double ParameterAt(double normalizedParameter) => _t0 + normalizedParameter * (_t1 - _t0);

        /// <summary>
        /// 判断参数值是否在区间内
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>是否包含</returns>
        public bool Includes(double t) => t >= Min && t <= Max;

        /// <summary>
        /// 判断另一个区间是否完全包含在本区间内
        /// </summary>
        /// <param name="other">另一个区间</param>
        /// <returns>是否包含</returns>
        public bool Includes(Interval other) => other.Min >= Min && other.Max <= Max;

        /// <summary>确保区间递增（T0 &lt;= T1）</summary>
        public void MakeIncreasing() { if (_t0 > _t1) (_t0, _t1) = (_t1, _t0); }

        /// <summary>交换T0和T1</summary>
        public void Swap() => (_t0, _t1) = (_t1, _t0);

        /// <summary>
        /// 计算两个区间的交集
        /// </summary>
        /// <param name="a">第一个区间</param>
        /// <param name="b">第二个区间</param>
        /// <returns>交集区间；若两区间无交集则返回 Empty</returns>
        public static Interval FromIntersection(Interval a, Interval b)
        {
            double min = Math.Max(a.Min, b.Min);
            double max = Math.Min(a.Max, b.Max);
            return min <= max + Precision.Confusion ? new Interval(min, max) : Empty;
        }

        /// <summary>
        /// 计算两个区间的并集（包围区间）
        /// </summary>
        /// <param name="a">第一个区间</param>
        /// <param name="b">第二个区间</param>
        /// <returns>包含两个区间的最小包围区间</returns>
        public static Interval FromUnion(Interval a, Interval b)
        {
            return new Interval(Math.Min(a.Min, b.Min), Math.Max(a.Max, b.Max));
        }

        /// <summary>
        /// 判断参数是否在区间内
        /// </summary>
        /// <param name="t">待判断的参数值</param>
        /// <param name="strict">是否严格比较：true 时不包含端点，false 时包含端点</param>
        /// <returns>参数是否在区间内</returns>
        public bool IncludesParameter(double t, bool strict)
        {
            double min = Min;
            double max = Max;
            double tol = Precision.Confusion;
            return strict
                ? t > min + tol && t < max - tol
                : t >= min - tol && t <= max + tol;
        }

        /// <summary>
        /// 将区间两端各扩展指定量
        /// </summary>
        /// <param name="amount">扩展量（必须为非负值）</param>
        public void Grow(double amount)
        {
            _t0 -= amount;
            _t1 += amount;
        }

        /// <summary>
        /// 将另一个区间映射到当前区间的归一化参数空间
        /// </summary>
        /// <param name="other">待映射的区间</param>
        /// <returns>归一化参数区间 [NormalizedParameterAt(other.T0), NormalizedParameterAt(other.T1)]</returns>
        public Interval NormalizedIntervalAt(Interval other)
        {
            return new Interval(NormalizedParameterAt(other.T0), NormalizedParameterAt(other.T1));
        }

        public static bool operator ==(Interval a, Interval b) => a._t0 == b._t0 && a._t1 == b._t1;
        public static bool operator !=(Interval a, Interval b) => !(a == b);

        public bool Equals(Interval other) => this == other;
        public override bool Equals(object? obj) => obj is Interval i && this == i;
        public override int GetHashCode() => HashCode.Combine(_t0, _t1);
        public override string ToString() => $"[{_t0}, {_t1}]";
    }
}
