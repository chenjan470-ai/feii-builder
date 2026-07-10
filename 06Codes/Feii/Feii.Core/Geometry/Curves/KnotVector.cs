namespace Feii.Core.Geometry.Curves
{
    public class KnotVector : List<double>, IValidable
    {
        private int _degree;
#pragma warning disable CS0414 // 字段在Normalize方法中赋值，用于缓存状态
        private bool _isNormalized;
#pragma warning restore CS0414

        public int Degree
        {
            get => _degree;
            set
            {
                _degree = value;
                _cachedDomain = null;
            }
        }

        public bool IsValid => Count > 0 && Validate();

        public bool IsUnset => Count == 0;

        public bool IsClamped => CheckClamped();

        public bool IsPeriodic => CheckPeriodic();

        public Interval Domain
        {
            get
            {
                if (_cachedDomain == null && Count > _degree && _degree >= 0)
                {
                    _cachedDomain = new Interval(this[_degree], this[Count - _degree - 1]);
                }
                return _cachedDomain ?? Interval.Unset;
            }
        }

        private Interval? _cachedDomain;

        public KnotVector() : base() { _degree = 0; }

        public KnotVector(int degree, int capacity) : base(capacity)
        {
            _degree = degree;
        }

        public KnotVector(int degree, IEnumerable<double> knots) : base(knots)
        {
            _degree = degree;
        }

        public static KnotVector CreateClampedUniform(int degree, int controlPointCount)
        {
            int knotCount = controlPointCount + degree + 1;
            var knots = new KnotVector(degree, knotCount);

            for (int i = 0; i <= degree; i++)
                knots.Add(0.0);

            int internalKnots = controlPointCount - degree - 1;
            for (int i = 1; i <= internalKnots; i++)
                knots.Add((double)i / (internalKnots + 1));

            for (int i = 0; i <= degree; i++)
                knots.Add(1.0);

            return knots;
        }

        public static KnotVector CreatePeriodicUniform(int degree, int controlPointCount)
        {
            int knotCount = controlPointCount + degree + 1;
            var knots = new KnotVector(degree, knotCount);

            double step = 1.0 / controlPointCount;
            for (int i = 0; i < knotCount; i++)
                knots.Add((i - degree) * step);

            return knots;
        }

        public bool Validate()
        {
            if (Count < 2 * (_degree + 1)) return false;

            for (int i = 1; i < Count; i++)
            {
                if (this[i] < this[i - 1] - GeometryMath.Epsilon)
                    return false;
            }

            return true;
        }

        private bool CheckClamped()
        {
            if (Count < 2 * (_degree + 1)) return false;

            double startKnot = this[0];
            double endKnot = this[Count - 1];

            for (int i = 0; i <= _degree; i++)
            {
                if (Math.Abs(this[i] - startKnot) > GeometryMath.Epsilon)
                    return false;
                if (Math.Abs(this[Count - 1 - i] - endKnot) > GeometryMath.Epsilon)
                    return false;
            }

            return true;
        }

        private bool CheckPeriodic()
        {
            if (Count < 2 * (_degree + 1)) return false;

            int n = Count - 2 * _degree - 1;
            if (n <= 0) return false;

            double period = Domain.Length / n;

            for (int i = 0; i < Count - 1; i++)
            {
                double expectedNext = this[i] + period;
                int mult = GetMultiplicity(i);
                for (int j = 1; j < mult; j++)
                {
                    if (i + j >= Count) return false;
                    if (Math.Abs(this[i + j] - this[i]) > GeometryMath.Epsilon)
                        return false;
                }
            }

            return true;
        }

        public int GetMultiplicity(int index)
        {
            if (index < 0 || index >= Count) return 0;

            double knot = this[index];
            int mult = 1;

            for (int i = index - 1; i >= 0; i--)
            {
                if (Math.Abs(this[i] - knot) < GeometryMath.Epsilon)
                    mult++;
                else
                    break;
            }

            for (int i = index + 1; i < Count; i++)
            {
                if (Math.Abs(this[i] - knot) < GeometryMath.Epsilon)
                    mult++;
                else
                    break;
            }

            return mult;
        }

        public int GetMultiplicity(double u)
        {
            int mult = 0;
            foreach (var k in this)
            {
                if (Math.Abs(k - u) < GeometryMath.Epsilon)
                    mult++;
            }
            return mult;
        }

        public KnotVector Normalize()
        {
            if (Count < 2) return this;

            double min = this[0];
            double max = this[Count - 1];
            double range = max - min;

            if (range < GeometryMath.Epsilon) return this;

            for (int i = 0; i < Count; i++)
                this[i] = (this[i] - min) / range;

            _cachedDomain = new Interval(0.0, 1.0);
            _isNormalized = true;

            return this;
        }

        public new KnotVector Reverse()
        {
            if (Count < 2) return this;

            double a = this[0];
            double b = this[Count - 1];

            for (int i = 0; i < Count; i++)
                this[i] = a + b - this[i];

            ReverseInternal();

            _cachedDomain = new Interval(a, b);

            return this;
        }

        private void ReverseInternal()
        {
            int left = 0, right = Count - 1;
            while (left < right)
            {
                (this[left], this[right]) = (this[right], this[left]);
                left++;
                right--;
            }
        }

        public KnotVector Refine(IReadOnlyList<double> newKnots)
        {
            foreach (var u in newKnots)
            {
                if (u > Domain.T0 + GeometryMath.Epsilon && u < Domain.T1 - GeometryMath.Epsilon)
                {
                    int mult = GetMultiplicity(u);
                    if (mult < _degree)
                        InsertKnot(u);
                }
            }
            return this;
        }

        private void InsertKnot(double u)
        {
            int span = FindSpan(u);
            if (span < 0) return;

            for (int i = Count; i > span + 1; i--)
            {
                if (i <= Capacity)
                    this[i - 1] = this[i - 2];
            }

            if (span + 1 < Count)
                this[span + 1] = u;
            else
                Add(u);

            _cachedDomain = null;
        }

        public int FindSpan(double u)
        {
            if (Count <= _degree + 1) return _degree;

            if (Math.Abs(u - this[Count - _degree - 1]) < GeometryMath.Epsilon)
                return Count - _degree - 2;

            int low = _degree;
            int high = Count - _degree - 1;
            int mid = (low + high) / 2;

            while (u < this[mid] || u >= this[mid + 1])
            {
                if (u < this[mid])
                    high = mid;
                else
                    low = mid;
                mid = (low + high) / 2;
            }

            return mid;
        }

        public KnotVector Clone()
        {
            return new KnotVector(_degree, this);
        }

        public new double[] ToArray()
        {
            return base.ToArray();
        }
    }
}
