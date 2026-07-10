namespace Feii.Shared.Types
{
    public readonly struct CornerRadius : IEquatable<CornerRadius>
    {
        public double TopLeft { get; }
        public double TopRight { get; }
        public double BottomRight { get; }
        public double BottomLeft { get; }

        public CornerRadius(double uniformRadius)
        {
            TopLeft = uniformRadius;
            TopRight = uniformRadius;
            BottomRight = uniformRadius;
            BottomLeft = uniformRadius;
        }

        public CornerRadius(double topLeft, double topRight, double bottomRight, double bottomLeft)
        {
            TopLeft = topLeft;
            TopRight = topRight;
            BottomRight = bottomRight;
            BottomLeft = bottomLeft;
        }

        public static CornerRadius None => new(0);

        public bool IsUniform => TopLeft == TopRight && TopRight == BottomRight && BottomRight == BottomLeft;

        public bool Equals(CornerRadius other) =>
            TopLeft == other.TopLeft &&
            TopRight == other.TopRight &&
            BottomRight == other.BottomRight &&
            BottomLeft == other.BottomLeft;

        public override bool Equals(object? obj) => obj is CornerRadius other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(TopLeft, TopRight, BottomRight, BottomLeft);
        public static bool operator ==(CornerRadius left, CornerRadius right) => left.Equals(right);
        public static bool operator !=(CornerRadius left, CornerRadius right) => !left.Equals(right);
    }
}
