using System.Numerics;

namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// 精确有理数结构体，使用分子/分母表示，支持精确算术运算。
    /// 参考 Blender GMP 有理数实现思路，使用 long 类型避免外部依赖。
    /// 用于布尔运算的退化情况处理，保证精确性。
    /// </summary>
    public readonly struct Rational : IEquatable<Rational>
    {
        private readonly long _numerator;
        private readonly long _denominator;

        /// <summary>分子</summary>
        public long Numerator => _numerator;

        /// <summary>分母（始终为正数）</summary>
        public long Denominator => _denominator;

        /// <summary>是否为零</summary>
        public bool IsZero => _numerator == 0;

        /// <summary>是否为整数（分母为1）</summary>
        public bool IsInteger => _denominator == 1;

        /// <summary>是否为正数</summary>
        public bool IsPositive => _numerator > 0;

        /// <summary>是否为负数</summary>
        public bool IsNegative => _numerator < 0;

        /// <summary>转换为 double（可能丢失精度）</summary>
        public double DoubleValue => (double)_numerator / _denominator;

        /// <summary>零</summary>
        public static Rational Zero => new(0);

        /// <summary>一</summary>
        public static Rational One => new(1);

        /// <summary>
        /// 从分子和分母构造有理数，自动约分和规范化。
        /// 分母始终为正数，负号移到分子。
        /// </summary>
        /// <param name="numerator">分子</param>
        /// <param name="denominator">分母（不能为零）</param>
        /// <exception cref="DivideByZeroException">分母为零时抛出</exception>
        /// <exception cref="OverflowException">分子或分母为 long.MinValue 时抛出（取反溢出）</exception>
        public Rational(long numerator, long denominator)
        {
            if (denominator == 0)
                throw new DivideByZeroException("有理数的分母不能为零。");

            // 规范化：分母始终为正，负号移到分子
            // 注意：long.MinValue 取反会溢出，需要检测
            if (denominator < 0)
            {
                if (denominator == long.MinValue)
                    throw new OverflowException($"分母 long.MinValue ({long.MinValue}) 取反超出 long 范围。");
                if (numerator == long.MinValue)
                    throw new OverflowException($"分子 long.MinValue ({long.MinValue}) 取反超出 long 范围。");

                numerator = -numerator;
                denominator = -denominator;
            }

            // 零的规范表示：0/1
            if (numerator == 0)
            {
                _numerator = 0;
                _denominator = 1;
                return;
            }

            // 约分：除以最大公约数
            long gcd = Gcd(AbsLong(numerator), denominator);
            _numerator = numerator / gcd;
            _denominator = denominator / gcd;
        }

        /// <summary>
        /// 从整数构造有理数
        /// </summary>
        /// <param name="value">整数值</param>
        public Rational(long value)
        {
            _numerator = value;
            _denominator = 1;
        }

        #region 运算符重载

        /// <summary>加法运算，结果自动约分</summary>
        public static Rational operator +(Rational a, Rational b)
        {
            // 使用 BigInteger 中间结果防止溢出
            // a/b + c/d = (a*d + c*b) / (b*d)
            BigInteger num = (BigInteger)a._numerator * b._denominator
                           + (BigInteger)b._numerator * a._denominator;
            BigInteger den = (BigInteger)a._denominator * b._denominator;

            return FromBigInteger(num, den);
        }

        /// <summary>减法运算，结果自动约分</summary>
        public static Rational operator -(Rational a, Rational b)
        {
            // a/b - c/d = (a*d - c*b) / (b*d)
            BigInteger num = (BigInteger)a._numerator * b._denominator
                           - (BigInteger)b._numerator * a._denominator;
            BigInteger den = (BigInteger)a._denominator * b._denominator;

            return FromBigInteger(num, den);
        }

        /// <summary>乘法运算，结果自动约分</summary>
        public static Rational operator *(Rational a, Rational b)
        {
            // 先交叉约分以减少溢出风险：a/b * c/d = (a/g1 * c/g2) / (b/g2 * d/g1)
            // g1 = gcd(a, d), g2 = gcd(b, c)
            long gcd1 = Gcd(AbsLong(a._numerator), b._denominator);
            long gcd2 = Gcd(AbsLong(b._numerator), a._denominator);

            BigInteger num = (BigInteger)(a._numerator / gcd1) * (b._numerator / gcd2);
            BigInteger den = (BigInteger)(a._denominator / gcd2) * (b._denominator / gcd1);

            return FromBigInteger(num, den);
        }

        /// <summary>除法运算，结果自动约分</summary>
        /// <exception cref="DivideByZeroException">除数为零时抛出</exception>
        public static Rational operator /(Rational a, Rational b)
        {
            if (b._numerator == 0)
                throw new DivideByZeroException("不能除以零。");

            // a/b / c/d = a/b * d/c
            // 先交叉约分：g1 = gcd(a, c), g2 = gcd(b, d)
            long gcd1 = Gcd(AbsLong(a._numerator), AbsLong(b._numerator));
            long gcd2 = Gcd(a._denominator, b._denominator);

            BigInteger num = (BigInteger)(a._numerator / gcd1) * (b._denominator / gcd2);
            BigInteger den = (BigInteger)(a._denominator / gcd2) * (AbsLong(b._numerator) / gcd1);

            // 保持分母为正：如果 b 的分子为负，需要翻转符号到分子
            if (b._numerator < 0)
                num = -num;

            return FromBigInteger(num, den);
        }

        /// <summary>一元取反运算</summary>
        /// <exception cref="OverflowException">分子为 long.MinValue 时抛出（取反溢出）</exception>
        public static Rational operator -(Rational r)
        {
            if (r._numerator == long.MinValue)
                throw new OverflowException($"分子 long.MinValue ({long.MinValue}) 取反超出 long 范围。");

            return new Rational(-r._numerator, r._denominator, skipNormalize: true);
        }

        /// <summary>相等比较</summary>
        public static bool operator ==(Rational a, Rational b)
        {
            // 约分后可直接比较分子分母
            return a._numerator == b._numerator && a._denominator == b._denominator;
        }

        /// <summary>不等比较</summary>
        public static bool operator !=(Rational a, Rational b)
        {
            return !(a == b);
        }

        /// <summary>小于比较</summary>
        public static bool operator <(Rational a, Rational b)
        {
            // a/b < c/d 等价于 a*d < c*b（分母均为正）
            return (BigInteger)a._numerator * b._denominator < (BigInteger)b._numerator * a._denominator;
        }

        /// <summary>大于比较</summary>
        public static bool operator >(Rational a, Rational b)
        {
            return b < a;
        }

        /// <summary>小于等于比较</summary>
        public static bool operator <=(Rational a, Rational b)
        {
            return !(a > b);
        }

        /// <summary>大于等于比较</summary>
        public static bool operator >=(Rational a, Rational b)
        {
            return !(a < b);
        }

        /// <summary>long 隐式转换为 Rational</summary>
        public static implicit operator Rational(long value)
        {
            return new Rational(value);
        }

        /// <summary>Rational 显式转换为 double</summary>
        public static explicit operator double(Rational r)
        {
            return r.DoubleValue;
        }

        #endregion

        #region 静态方法

        /// <summary>绝对值</summary>
        /// <exception cref="OverflowException">分子为 long.MinValue 时抛出（取反溢出）</exception>
        public static Rational Abs(Rational r)
        {
            return r._numerator >= 0 ? r : -r;
        }

        /// <summary>取反</summary>
        /// <exception cref="OverflowException">分子为 long.MinValue 时抛出（取反溢出）</exception>
        public static Rational Negate(Rational r)
        {
            return -r;
        }

        /// <summary>倒数</summary>
        /// <exception cref="DivideByZeroException">有理数为零时抛出</exception>
        /// <exception cref="OverflowException">分子为 long.MinValue 时抛出（构造时取反溢出）</exception>
        public static Rational Reciprocal(Rational r)
        {
            if (r._numerator == 0)
                throw new DivideByZeroException("零没有倒数。");

            // 倒数：d/n，构造函数会处理负分母的情况
            // 如果 n = long.MinValue，构造函数会抛出 OverflowException
            return new Rational(r._denominator, r._numerator);
        }

        /// <summary>最大值</summary>
        public static Rational Max(Rational a, Rational b)
        {
            return a >= b ? a : b;
        }

        /// <summary>最小值</summary>
        public static Rational Min(Rational a, Rational b)
        {
            return a <= b ? a : b;
        }

        /// <summary>
        /// 最大公约数（欧几里得算法）
        /// 输入值取绝对值后计算，始终返回非负结果。
        /// </summary>
        /// <param name="a">第一个数</param>
        /// <param name="b">第二个数</param>
        /// <returns>a 和 b 的最大公约数</returns>
        public static long Gcd(long a, long b)
        {
            // 取绝对值处理
            a = AbsLong(a);
            b = AbsLong(b);

            // 欧几里得算法
            while (b != 0)
            {
                long temp = b;
                b = a % b;
                a = temp;
            }

            return a;
        }

        /// <summary>
        /// 最小公倍数
        /// lcm(a, b) = |a * b| / gcd(a, b)
        /// 使用 BigInteger 防止中间结果溢出。
        /// </summary>
        /// <param name="a">第一个数</param>
        /// <param name="b">第二个数</param>
        /// <returns>a 和 b 的最小公倍数</returns>
        /// <exception cref="OverflowException">结果超出 long 范围时抛出</exception>
        public static long Lcm(long a, long b)
        {
            if (a == 0 || b == 0)
                return 0;

            long gcd = Gcd(a, b);
            // 先除后乘，减少溢出风险
            BigInteger result = (BigInteger)AbsLong(a) / gcd * AbsLong(b);

            if (result > long.MaxValue || result < long.MinValue)
                throw new OverflowException($"最小公倍数超出 long 范围：{result}");

            return (long)result;
        }

        #endregion

        #region 实例方法

        /// <summary>
        /// 幂运算
        /// 支持正整数和负整数指数。负指数返回倒数幂。
        /// </summary>
        /// <param name="exponent">指数</param>
        /// <returns>当前有理数的 exponent 次幂</returns>
        /// <exception cref="DivideByZeroException">零的负指数幂时抛出</exception>
        /// <exception cref="OverflowException">结果超出 long 范围时抛出</exception>
        public Rational Power(int exponent)
        {
            if (exponent == 0)
                return One;

            if (_numerator == 0)
            {
                if (exponent < 0)
                    throw new DivideByZeroException("零的负指数幂未定义。");
                return Zero;
            }

            if (exponent < 0)
            {
                // a^(-n) = (1/a)^n
                return Reciprocal(this).Power(-exponent);
            }

            // 正指数：使用快速幂算法
            BigInteger num = 1;
            BigInteger den = 1;
            BigInteger baseNum = _numerator;
            BigInteger baseDen = _denominator;
            int exp = exponent;

            while (exp > 0)
            {
                if ((exp & 1) == 1)
                {
                    num *= baseNum;
                    den *= baseDen;
                }

                baseNum *= baseNum;
                baseDen *= baseDen;
                exp >>= 1;
            }

            return FromBigInteger(num, den);
        }

        /// <summary>
        /// 格式化输出
        /// 整数形式输出 "numerator"，分数形式输出 "numerator/denominator"
        /// </summary>
        public override string ToString()
        {
            return _denominator == 1
                ? _numerator.ToString()
                : $"{_numerator}/{_denominator}";
        }

        /// <summary>精确比较</summary>
        public bool Equals(Rational other)
        {
            return _numerator == other._numerator && _denominator == other._denominator;
        }

        /// <summary>重写 Equals，支持与 object 类型比较</summary>
        public override bool Equals(object? obj)
        {
            return obj is Rational other && Equals(other);
        }

        /// <summary>哈希码，基于分子和分母</summary>
        public override int GetHashCode()
        {
            return HashCode.Combine(_numerator, _denominator);
        }

        #endregion

        #region 私有辅助方法

        /// <summary>
        /// 从 BigInteger 分子和分母构造 Rational，自动约分和规范化。
        /// 如果最终结果超出 long 范围，抛出 OverflowException。
        /// </summary>
        private static Rational FromBigInteger(BigInteger num, BigInteger den)
        {
            if (den == 0)
                throw new DivideByZeroException("有理数的分母不能为零。");

            // 规范化：分母始终为正
            if (den < 0)
            {
                num = -num;
                den = -den;
            }

            // 零的规范表示
            if (num == 0)
                return Zero;

            // 约分
            BigInteger gcd = BigInteger.GreatestCommonDivisor(BigInteger.Abs(num), den);
            num /= gcd;
            den /= gcd;

            // 溢出检测
            if (num > long.MaxValue || num < long.MinValue || den > long.MaxValue)
                throw new OverflowException($"有理数运算结果超出 long 范围：{num}/{den}");

            return new Rational((long)num, (long)den, skipNormalize: true);
        }

        /// <summary>
        /// 内部构造函数，跳过约分和规范化（用于已经规范化的数据）
        /// </summary>
        private Rational(long numerator, long denominator, bool skipNormalize)
        {
            _numerator = numerator;
            _denominator = denominator;
        }

        /// <summary>
        /// long 类型取绝对值，处理 long.MinValue 的边界情况
        /// </summary>
        private static long AbsLong(long value)
        {
            // long.MinValue 的绝对值超出 long 范围，需要特殊处理
            // 这里选择保守处理：返回 long.MaxValue 作为近似
            // 在实际有理数运算中，long.MinValue 作为分子或分母的场景极为罕见
            if (value == long.MinValue)
                throw new OverflowException($"long.MinValue ({long.MinValue}) 的绝对值超出 long 范围。");

            return value >= 0 ? value : -value;
        }

        #endregion
    }
}
