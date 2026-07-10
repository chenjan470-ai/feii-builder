namespace Feii.Shared.Types
{
    public readonly struct ColorStop : IEquatable<ColorStop>
    {
        public double T { get; }
        public Color Color { get; }

        public ColorStop(double t, Color color)
        {
            T = Math.Clamp(t, 0.0, 1.0);
            Color = color;
        }

        public bool Equals(ColorStop other) =>
            Math.Abs(T - other.T) < 1e-10 && Color == other.Color;

        public override bool Equals(object? obj) => obj is ColorStop other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(T, Color);
        public static bool operator ==(ColorStop left, ColorStop right) => left.Equals(right);
        public static bool operator !=(ColorStop left, ColorStop right) => !left.Equals(right);
    }
}
