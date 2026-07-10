namespace Feii.Shared.Types
{

    public readonly struct Size : IEquatable<Size>
    {
        public double Width { get; }
        public double Height { get; }

        public static readonly Size Empty = new(-1, -1);
        public static readonly Size Zero = new(0, 0);

        public Size(double width, double height) { Width = width; Height = height; }

        public Size(double uniform) { Width = uniform; Height = uniform; }

        public bool IsEmpty => Width < 0 || Height <= 0;
        public double AspectRatio => Height != 0 ? Width / Height : 0;

        public Size Deflate(double width, double height) => new(Width - width, Height - height);

        public Size Deflate(Size size) => new(Width - size.Width, Height - size.Height);

        public Size Inflate(double width, double height) => new(Width + width, Height + height);

        public Size Inflate(Size size) => new(Width + size.Width, Height + size.Height);

        public bool Contains(Size size) => size.Width <= Width && size.Height <= Height;

        public Size Constrain(Size constraint) => new(
            Math.Min(Width, constraint.Width),
            Math.Min(Height, constraint.Height));

        public bool Equals(Size other) => Width == other.Width && Height == other.Height;
        public override bool Equals(object? obj) => obj is Size other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Width, Height);
        public override string ToString() => $"{{W={Width}, H={Height}}}";

        public static Size operator +(Size left, Size right) => new(left.Width + right.Width, left.Height + right.Height);
        public static Size operator -(Size left, Size right) => new(left.Width - right.Width, left.Height - right.Height);
        public static bool operator ==(Size left, Size right) => left.Equals(right);
        public static bool operator !=(Size left, Size right) => !left.Equals(right);
    }

}
