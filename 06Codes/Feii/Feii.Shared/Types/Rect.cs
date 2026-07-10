namespace Feii.Shared.Types
{

    public readonly struct Rect : IEquatable<Rect>
    {
        public double X { get; }
        public double Y { get; }
        public double Width { get; }
        public double Height { get; }

        public static readonly Rect Empty = new(0, 0, 0, 0);

        public Rect(double x, double y, double width, double height)
        {
            X = x; Y = y; Width = width; Height = height;
        }

        public Rect(Vector2 position, Size size)
        {
            X = position.X;
            Y = position.Y;
            Width = size.Width;
            Height = size.Height;
        }

        public Rect(Size size)
        {
            X = 0; Y = 0;
            Width = size.Width;
            Height = size.Height;
        }

        public double Left => X;
        public double Top => Y;
        public double Right => X + Width;
        public double Bottom => Y + Height;
        public bool IsEmpty => Width <= 0 || Height <= 0;
        public Size Size => new(Width, Height);
        public Vector2 Position => new(X, Y);
        public Vector2 Center => new(X + Width / 2, Y + Height / 2);

        public bool Contains(double x, double y) =>
            x >= X && x < Right && y >= Y && y < Bottom;

        public bool Contains(Vector2 point) =>
            point.X >= X && point.X < Right && point.Y >= Y && point.Y < Bottom;

        public bool Contains(Rect rect) =>
            rect.X >= X && rect.Y >= Y && rect.Right <= Right && rect.Bottom <= Bottom;

        public bool Intersects(Rect other) =>
            !IsEmpty && !other.IsEmpty &&
            X < other.Right && Right > other.X &&
            Y < other.Bottom && Bottom > other.Y;

        public Rect Intersect(Rect other)
        {
            var x = Math.Max(X, other.X);
            var y = Math.Max(Y, other.Y);
            var right = Math.Min(Right, other.Right);
            var bottom = Math.Min(Bottom, other.Bottom);

            if (x < right && y < bottom)
                return new Rect(x, y, right - x, bottom - y);

            return Empty;
        }

        public Rect Union(Rect other)
        {
            if (IsEmpty) return other;
            if (other.IsEmpty) return this;

            var x = Math.Min(X, other.X);
            var y = Math.Min(Y, other.Y);
            var right = Math.Max(Right, other.Right);
            var bottom = Math.Max(Bottom, other.Bottom);

            return new Rect(x, y, right - x, bottom - y);
        }

        public Rect Inflate(double amount) =>
            new(X - amount, Y - amount, Width + amount * 2, Height + amount * 2);

        public Rect Inflate(double horizontal, double vertical) =>
            new(X - horizontal, Y - vertical, Width + horizontal * 2, Height + vertical * 2);

        public Rect Offset(double offsetX, double offsetY) =>
            new(X + offsetX, Y + offsetY, Width, Height);

        public Rect Offset(Vector2 offset) => Offset(offset.X, offset.Y);

        public Rect Deflate(double amount) =>
            new(X + amount, Y + amount, Width - amount * 2, Height - amount * 2);

        public Rect Deflate(double horizontal, double vertical) =>
            new(X + horizontal, Y + vertical, Width - horizontal * 2, Height - vertical * 2);

        public bool Equals(Rect other) => X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;
        public override bool Equals(object? obj) => obj is Rect other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y, Width, Height);
        public override string ToString() => $"{{X={X}, Y={Y}, W={Width}, H={Height}}}";

        public static bool operator ==(Rect left, Rect right) => left.Equals(right);
        public static bool operator !=(Rect left, Rect right) => !left.Equals(right);
    }

}
