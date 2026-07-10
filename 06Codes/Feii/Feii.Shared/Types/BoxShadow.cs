namespace Feii.Shared.Types
{
    public readonly struct BoxShadow : IEquatable<BoxShadow>
    {
        public bool IsEnabled { get; }
        public Color Color { get; }
        public double BlurRadius { get; }
        public double SpreadRadius { get; }
        public double OffsetX { get; }
        public double OffsetY { get; }
        public bool IsInset { get; }

        public BoxShadow(bool enabled = false, Color color = default, double blurRadius = 0, double spreadRadius = 0, double offsetX = 0, double offsetY = 0, bool isInset = false)
        {
            IsEnabled = enabled;
            Color = color;
            BlurRadius = blurRadius;
            SpreadRadius = spreadRadius;
            OffsetX = offsetX;
            OffsetY = offsetY;
            IsInset = isInset;
        }

        public static BoxShadow None => new(false);

        public static BoxShadow Default => new(true, new Color(0, 0, 0, 128), 8, 0, 2, 2);

        public bool Equals(BoxShadow other) =>
            IsEnabled == other.IsEnabled &&
            Color == other.Color &&
            BlurRadius == other.BlurRadius &&
            SpreadRadius == other.SpreadRadius &&
            OffsetX == other.OffsetX &&
            OffsetY == other.OffsetY &&
            IsInset == other.IsInset;

        public override bool Equals(object? obj) => obj is BoxShadow other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(IsEnabled, Color, BlurRadius, SpreadRadius, OffsetX, OffsetY, IsInset);
        public static bool operator ==(BoxShadow left, BoxShadow right) => left.Equals(right);
        public static bool operator !=(BoxShadow left, BoxShadow right) => !left.Equals(right);
    }
}
