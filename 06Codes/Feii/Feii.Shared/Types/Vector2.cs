using System.Diagnostics;

namespace Feii.Shared.Types
{

    [DebuggerDisplay("({X}, {Y})")]
    public readonly struct Vector2 : IEquatable<Vector2>, IComparable<Vector2>, IFormattable
    {
        public double X { get; }
        public double Y { get; }

        public Vector2(double x, double y) { X = x; Y = y; }

        public double Length => Math.Sqrt(X * X + Y * Y);
        public double LengthSquared => X * X + Y * Y;
        public double SquareLength => X * X + Y * Y;
        public Vector2 Normalized => Length > 0 ? this / Length : Zero;
        public bool IsZero => X == 0.0 && Y == 0.0;
        public bool IsUnitVector => Math.Abs(Length - 1.0) <= 1.490116119385e-08;

        public double this[int index]
        {
            get => index switch { 0 => X, 1 => Y, _ => throw new IndexOutOfRangeException() };
        }

        public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.X + b.X, a.Y + b.Y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.X - b.X, a.Y - b.Y);
        public static Vector2 operator -(Vector2 v) => new(-v.X, -v.Y);
        public static Vector2 operator *(Vector2 v, double s) => new(v.X * s, v.Y * s);
        public static Vector2 operator *(double s, Vector2 v) => v * s;
        public static Vector2 operator /(Vector2 v, double s) => new(v.X / s, v.Y / s);
        public static double operator *(Vector2 a, Vector2 b) => a.X * b.X + a.Y * b.Y;
        public static bool operator ==(Vector2 left, Vector2 right) => left.Equals(right);
        public static bool operator !=(Vector2 left, Vector2 right) => !left.Equals(right);
        public static bool operator <(Vector2 left, Vector2 right) => left.CompareTo(right) < 0;
        public static bool operator <=(Vector2 left, Vector2 right) => left.CompareTo(right) <= 0;
        public static bool operator >(Vector2 left, Vector2 right) => left.CompareTo(right) > 0;
        public static bool operator >=(Vector2 left, Vector2 right) => left.CompareTo(right) >= 0;

        public static double DotProduct(Vector2 a, Vector2 b) => a.X * b.X + a.Y * b.Y;
        public static double CrossProduct(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

        public double Dot(Vector2 other) => X * other.X + Y * other.Y;
        public double Cross(Vector2 other) => X * other.Y - Y * other.X;

        public static double VectorAngle(Vector2 a, Vector2 b)
        {
            var aNorm = a.Normalized;
            var bNorm = b.Normalized;
            if (aNorm.IsZero || bNorm.IsZero) return double.NaN;
            double d = Math.Clamp(aNorm * bNorm, -1.0, 1.0);
            return Math.Acos(d);
        }

        public bool Unitize(out Vector2 unitized)
        {
            double len = Length;
            if (len <= 0.0)
            {
                unitized = Zero;
                return false;
            }
            double inv = 1.0 / len;
            unitized = new Vector2(X * inv, Y * inv);
            return true;
        }

        public Vector2 Reverse() => new(-X, -Y);

        public double DistanceTo(Vector2 other) => (this - other).Length;
        public double DistanceToSquared(Vector2 other) => (this - other).LengthSquared;

        public Vector2 Rotate(double angleRadians)
        {
            double cos = Math.Cos(angleRadians);
            double sin = Math.Sin(angleRadians);
            return new Vector2(X * cos - Y * sin, X * sin + Y * cos);
        }

        public Vector2 Perpendicular => new(-Y, X);

        public double MinComponent => Math.Min(X, Y);
        public double MaxComponent => Math.Max(X, Y);
        public double MinimumCoordinate => Math.Min(Math.Abs(X), Math.Abs(Y));
        public double MaximumCoordinate => Math.Max(Math.Abs(X), Math.Abs(Y));

        public int IsParallelTo(Vector2 other, double angleTolerance = Math.PI / 180.0)
        {
            double lenThis = Length, lenOther = other.Length;
            if (lenThis <= 0.0 || lenOther <= 0.0) return 0;
            double d = DotProduct(this, other) / (lenThis * lenOther);
            if (d > 1.0 - Math.Sin(angleTolerance)) return 1;
            if (d < -(1.0 - Math.Sin(angleTolerance))) return -1;
            return 0;
        }

        public bool IsPerpendicularTo(Vector2 other, double angleTolerance = Math.PI / 180.0)
        {
            double lenThis = Length, lenOther = other.Length;
            if (lenThis <= 0.0 || lenOther <= 0.0) return false;
            double d = Math.Abs(DotProduct(this, other)) / (lenThis * lenOther);
            return d <= Math.Sin(angleTolerance);
        }

        public bool EpsilonEquals(Vector2 other, double epsilon) =>
            Math.Abs(X - other.X) <= epsilon && Math.Abs(Y - other.Y) <= epsilon;

        public bool Equals(Vector2 other) => X == other.X && Y == other.Y;
        public override bool Equals(object? obj) => obj is Vector2 other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public int CompareTo(Vector2 other)
        {
            int c = X.CompareTo(other.X);
            return c != 0 ? c : Y.CompareTo(other.Y);
        }
        public override string ToString() => $"{X},{Y}";
        public string ToString(string? format, IFormatProvider? formatProvider) =>
            $"{X.ToString(format, formatProvider)},{Y.ToString(format, formatProvider)}";

        public static readonly Vector2 Zero = new(0, 0);
        public static readonly Vector2 UnitX = new(1, 0);
        public static readonly Vector2 UnitY = new(0, 1);
        public static readonly Vector2 Unset = new(double.NaN, double.NaN);

        public bool IsValid => !double.IsNaN(X) && !double.IsNaN(Y) && !double.IsInfinity(X) && !double.IsInfinity(Y);
        public bool IsUnset => double.IsNaN(X) || double.IsNaN(Y);
    }

}
