namespace Feii.Core.Geometry.Planar
{
    public readonly struct BoundingBox2d
    {
        public readonly Point2d Min;
        public readonly Point2d Max;

        public static readonly BoundingBox2d Empty = new(
            new Point2d(double.MaxValue, double.MaxValue),
            new Point2d(double.MinValue, double.MinValue)
        );

        public BoundingBox2d(Point2d min, Point2d max)
        {
            Min = min;
            Max = max;
        }

        public double Width => Max.X - Min.X;

        public double Height => Max.Y - Min.Y;

        public double Area => Width * Height;

        public double Perimeter => 2 * (Width + Height);

        public Point2d Center => new((Min.X + Max.X) / 2, (Min.Y + Max.Y) / 2);

        public bool IsValid => Min.X <= Max.X && Min.Y <= Max.Y;

        public static BoundingBox2d Union(BoundingBox2d a, BoundingBox2d b)
        {
            if (!a.IsValid) return b;
            if (!b.IsValid) return a;

            return new BoundingBox2d(
                new Point2d(Math.Min(a.Min.X, b.Min.X), Math.Min(a.Min.Y, b.Min.Y)),
                new Point2d(Math.Max(a.Max.X, b.Max.X), Math.Max(a.Max.Y, b.Max.Y))
            );
        }

        public bool Contains(Point2d point)
        {
            return point.X >= Min.X && point.X <= Max.X &&
                   point.Y >= Min.Y && point.Y <= Max.Y;
        }

        public bool Intersects(BoundingBox2d other)
        {
            return Min.X <= other.Max.X && Max.X >= other.Min.X &&
                   Min.Y <= other.Max.Y && Max.Y >= other.Min.Y;
        }
    }
}
