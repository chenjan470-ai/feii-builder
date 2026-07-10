namespace Feii.Shared.Types
{
    public readonly struct Vector2F : IEquatable<Vector2F>
    {
        public readonly float X;
        public readonly float Y;

        public static readonly Vector2F Zero = new(0, 0);
        public static readonly Vector2F XAxis = new(1, 0);
        public static readonly Vector2F YAxis = new(0, 1);

        public Vector2F(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public float SquareLength => X * X + Y * Y;
        public bool IsZero => X == 0 && Y == 0;

        public Vector2F Normalized
        {
            get
            {
                float len = Length;
                if (len <= 0) return Zero;
                float inv = 1.0f / len;
                return new Vector2F(X * inv, Y * inv);
            }
        }

        public static Vector2F operator +(Vector2F a, Vector2F b) => new(a.X + b.X, a.Y + b.Y);
        public static Vector2F operator -(Vector2F a, Vector2F b) => new(a.X - b.X, a.Y - b.Y);
        public static Vector2F operator -(Vector2F v) => new(-v.X, -v.Y);
        public static Vector2F operator *(Vector2F v, float t) => new(v.X * t, v.Y * t);
        public static Vector2F operator *(float t, Vector2F v) => new(v.X * t, v.Y * t);
        public static Vector2F operator /(Vector2F v, float t) => new(v.X / t, v.Y / t);
        public static float operator *(Vector2F a, Vector2F b) => a.X * b.X + a.Y * b.Y;
        public static bool operator ==(Vector2F a, Vector2F b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Vector2F a, Vector2F b) => !(a == b);

        public bool Equals(Vector2F other) => X == other.X && Y == other.Y;
        public override bool Equals(object? obj) => obj is Vector2F v && this == v;
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X}, {Y})";
    }

    public readonly struct Vector3F : IEquatable<Vector3F>
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;

        public static readonly Vector3F Zero = new(0, 0, 0);
        public static readonly Vector3F XAxis = new(1, 0, 0);
        public static readonly Vector3F YAxis = new(0, 1, 0);
        public static readonly Vector3F ZAxis = new(0, 0, 1);

        public Vector3F(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);
        public float SquareLength => X * X + Y * Y + Z * Z;
        public bool IsZero => X == 0 && Y == 0 && Z == 0;

        public Vector3F Normalized
        {
            get
            {
                float len = Length;
                if (len <= 0) return Zero;
                float inv = 1.0f / len;
                return new Vector3F(X * inv, Y * inv, Z * inv);
            }
        }

        public static Vector3F operator +(Vector3F a, Vector3F b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vector3F operator -(Vector3F a, Vector3F b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vector3F operator -(Vector3F v) => new(-v.X, -v.Y, -v.Z);
        public static Vector3F operator *(Vector3F v, float t) => new(v.X * t, v.Y * t, v.Z * t);
        public static Vector3F operator *(float t, Vector3F v) => new(v.X * t, v.Y * t, v.Z * t);
        public static Vector3F operator /(Vector3F v, float t) => new(v.X / t, v.Y / t, v.Z / t);
        public static float operator *(Vector3F a, Vector3F b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static bool operator ==(Vector3F a, Vector3F b) => a.X == b.X && a.Y == b.Y && a.Z == b.Z;
        public static bool operator !=(Vector3F a, Vector3F b) => !(a == b);

        public bool Equals(Vector3F other) => X == other.X && Y == other.Y && Z == other.Z;
        public override bool Equals(object? obj) => obj is Vector3F v && this == v;
        public override int GetHashCode() => HashCode.Combine(X, Y, Z);
        public override string ToString() => $"({X}, {Y}, {Z})";
    }

    public readonly struct Vector4F : IEquatable<Vector4F>
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;
        public readonly float W;

        public static readonly Vector4F Zero = new(0, 0, 0, 0);

        public Vector4F(float x, float y, float z, float w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        public float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z + W * W);
        public float SquareLength => X * X + Y * Y + Z * Z + W * W;
        public bool IsZero => X == 0 && Y == 0 && Z == 0 && W == 0;

        public Vector4F Normalized
        {
            get
            {
                float len = Length;
                if (len <= 0) return Zero;
                float inv = 1.0f / len;
                return new Vector4F(X * inv, Y * inv, Z * inv, W * inv);
            }
        }

        public static Vector4F operator +(Vector4F a, Vector4F b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z, a.W + b.W);
        public static Vector4F operator -(Vector4F a, Vector4F b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z, a.W - b.W);
        public static Vector4F operator -(Vector4F v) => new(-v.X, -v.Y, -v.Z, -v.W);
        public static Vector4F operator *(Vector4F v, float t) => new(v.X * t, v.Y * t, v.Z * t, v.W * t);
        public static Vector4F operator *(float t, Vector4F v) => new(v.X * t, v.Y * t, v.Z * t, v.W * t);
        public static Vector4F operator /(Vector4F v, float t) => new(v.X / t, v.Y / t, v.Z / t, v.W / t);
        public static bool operator ==(Vector4F a, Vector4F b) => a.X == b.X && a.Y == b.Y && a.Z == b.Z && a.W == b.W;
        public static bool operator !=(Vector4F a, Vector4F b) => !(a == b);

        public bool Equals(Vector4F other) => X == other.X && Y == other.Y && Z == other.Z && W == other.W;
        public override bool Equals(object? obj) => obj is Vector4F v && this == v;
        public override int GetHashCode() => HashCode.Combine(X, Y, Z, W);
        public override string ToString() => $"({X}, {Y}, {Z}, {W})";
    }
}
