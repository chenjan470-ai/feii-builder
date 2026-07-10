namespace Feii.Shared.Types
{
    public readonly struct ColorHSV : IEquatable<ColorHSV>
    {
        public readonly float H;
        public readonly float S;
        public readonly float V;
        public readonly float A;

        public ColorHSV(float h, float s, float v, float a = 1.0f)
        {
            H = ((h % 360f) + 360f) % 360f;
            S = Math.Clamp(s, 0f, 1f);
            V = Math.Clamp(v, 0f, 1f);
            A = Math.Clamp(a, 0f, 1f);
        }

        public ColorHSV(Color rgb)
        {
            float r = rgb.R / 255f;
            float g = rgb.G / 255f;
            float b = rgb.B / 255f;

            float max = Math.Max(Math.Max(r, g), b);
            float min = Math.Min(Math.Min(r, g), b);
            float delta = max - min;

            float h;
            if (delta < 1e-6f)
                h = 0f;
            else if (max == r)
                h = 60f * (((g - b) / delta) % 6f);
            else if (max == g)
                h = 60f * (((b - r) / delta) + 2f);
            else
                h = 60f * (((r - g) / delta) + 4f);

            if (h < 0f) h += 360f;

            float s = max < 1e-6f ? 0f : delta / max;

            H = h;
            S = s;
            V = max;
            A = rgb.A / 255f;
        }

        public Color ToColor()
        {
            float c = V * S;
            float x = c * (1f - Math.Abs((H / 60f) % 2f - 1f));
            float m = V - c;

            float r, g, b;
            if (H < 60f) { r = c; g = x; b = 0f; }
            else if (H < 120f) { r = x; g = c; b = 0f; }
            else if (H < 180f) { r = 0f; g = c; b = x; }
            else if (H < 240f) { r = 0f; g = x; b = c; }
            else if (H < 300f) { r = x; g = 0f; b = c; }
            else { r = c; g = 0f; b = x; }

            return new Color(
                (byte)Math.Round((r + m) * 255f),
                (byte)Math.Round((g + m) * 255f),
                (byte)Math.Round((b + m) * 255f),
                (byte)Math.Round(A * 255f)
            );
        }

        public static ColorHSV FromColor(Color rgb)
        {
            return new ColorHSV(rgb);
        }

        public ColorHSV Lerp(ColorHSV target, float t)
        {
            t = Math.Clamp(t, 0f, 1f);

            float hDiff = target.H - H;
            if (hDiff > 180f) hDiff -= 360f;
            if (hDiff < -180f) hDiff += 360f;

            return new ColorHSV(
                H + hDiff * t,
                S + (target.S - S) * t,
                V + (target.V - V) * t,
                A + (target.A - A) * t
            );
        }

        public bool Equals(ColorHSV other)
        {
            return Math.Abs(H - other.H) < 0.01f &&
                   Math.Abs(S - other.S) < 0.001f &&
                   Math.Abs(V - other.V) < 0.001f &&
                   Math.Abs(A - other.A) < 0.001f;
        }

        public override bool Equals(object? obj) => obj is ColorHSV other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(H, S, V, A);
        public static bool operator ==(ColorHSV left, ColorHSV right) => left.Equals(right);
        public static bool operator !=(ColorHSV left, ColorHSV right) => !left.Equals(right);
        public override string ToString() => $"HSV({H:F1}°, {S:P0}, {V:P0}, {A:F2})";
    }
}
