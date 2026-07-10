namespace Feii.Shared.Types
{

    public readonly struct Color : IEquatable<Color>
    {
        public byte R { get; }
        public byte G { get; }
        public byte B { get; }
        public byte A { get; }

        public Color(byte r, byte g, byte b, byte a = 255)
        {
            R = r; G = g; B = b; A = a;
        }

        public Color(float r, float g, float b, float a = 1.0f)
        {
            R = (byte)(Math.Clamp(r, 0f, 1f) * 255);
            G = (byte)(Math.Clamp(g, 0f, 1f) * 255);
            B = (byte)(Math.Clamp(b, 0f, 1f) * 255);
            A = (byte)(Math.Clamp(a, 0f, 1f) * 255);
        }

        public static Color FromArgb(byte a, byte r, byte g, byte b) => new(r, g, b, a);

        public static Color FromArgb(int a, int r, int g, int b) => new((byte)r, (byte)g, (byte)b, (byte)a);

        public static Color FromArgb(int r, int g, int b) => new((byte)r, (byte)g, (byte)b, 255);

        public static Color FromArgb(uint argb) => new(
            (byte)((argb >> 16) & 0xFF),
            (byte)((argb >> 8) & 0xFF),
            (byte)(argb & 0xFF),
            (byte)((argb >> 24) & 0xFF));

        public static Color FromRgb(byte r, byte g, byte b) => new(r, g, b);

        public static Color FromRgb(uint rgb) => new(
            (byte)((rgb >> 16) & 0xFF),
            (byte)((rgb >> 8) & 0xFF),
            (byte)(rgb & 0xFF),
            255);

        public static Color FromRgba(float r, float g, float b, float a = 1.0f) => new(r, g, b, a);

        public static Color FromFloat(float r, float g, float b, float a = 1.0f) =>
            new((byte)(Math.Clamp(r, 0f, 1f) * 255),
                (byte)(Math.Clamp(g, 0f, 1f) * 255),
                (byte)(Math.Clamp(b, 0f, 1f) * 255),
                (byte)(Math.Clamp(a, 0f, 1f) * 255));

        public static Color FromHex(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
                throw new ArgumentException("Hex string cannot be empty", nameof(hex));

            var span = hex.AsSpan().Trim();
            if (span.StartsWith("#"))
                span = span.Slice(1);

            return span.Length switch
            {
                3 => new Color(
                    ParseHexByte(span[0], span[0]),
                    ParseHexByte(span[1], span[1]),
                    ParseHexByte(span[2], span[2]),
                    255),
                4 => new Color(
                    ParseHexByte(span[0], span[0]),
                    ParseHexByte(span[1], span[1]),
                    ParseHexByte(span[2], span[2]),
                    ParseHexByte(span[3], span[3])),
                6 => new Color(
                    ParseHexByte(span[0], span[1]),
                    ParseHexByte(span[2], span[3]),
                    ParseHexByte(span[4], span[5]),
                    255),
                8 => new Color(
                    ParseHexByte(span[0], span[1]),
                    ParseHexByte(span[2], span[3]),
                    ParseHexByte(span[4], span[5]),
                    ParseHexByte(span[6], span[7])),
                _ => throw new ArgumentException($"Invalid hex color format: {hex}", nameof(hex))
            };
        }

        public static bool TryFromHex(string hex, out Color color)
        {
            try
            {
                color = FromHex(hex);
                return true;
            }
            catch
            {
                color = default;
                return false;
            }
        }

        private static byte ParseHexByte(char c1, char c2) =>
            (byte)((HexCharToInt(c1) << 4) | HexCharToInt(c2));

        private static int HexCharToInt(char c) => c switch
        {
            >= '0' and <= '9' => c - '0',
            >= 'a' and <= 'f' => c - 'a' + 10,
            >= 'A' and <= 'F' => c - 'A' + 10,
            _ => throw new ArgumentException($"Invalid hex character: {c}")
        };

        public static Color FromHsl(float h, float s, float l, float a = 1f)
        {
            h = ((h % 360f) + 360f) % 360f;
            s = Math.Clamp(s, 0f, 1f);
            l = Math.Clamp(l, 0f, 1f);

            if (s == 0)
                return new Color(l, l, l, a);

            float HueToRgb(float p, float q, float t)
            {
                if (t < 0) t += 1;
                if (t > 1) t -= 1;
                if (t < 1f / 6f) return p + (q - p) * 6f * t;
                if (t < 1f / 2f) return q;
                if (t < 2f / 3f) return p + (q - p) * (2f / 3f - t) * 6f;
                return p;
            }

            var q = l < 0.5f ? l * (1 + s) : l + s - l * s;
            var p = 2 * l - q;

            var r = HueToRgb(p, q, h / 360f + 1f / 3f);
            var g = HueToRgb(p, q, h / 360f);
            var b = HueToRgb(p, q, h / 360f - 1f / 3f);

            return new Color(r, g, b, a);
        }

        public static Color FromHsv(float h, float s, float v, float a = 1f)
        {
            h = ((h % 360f) + 360f) % 360f;
            s = Math.Clamp(s, 0f, 1f);
            v = Math.Clamp(v, 0f, 1f);

            var c = v * s;
            var x = c * (1 - Math.Abs((h / 60f) % 2 - 1));
            var m = v - c;

            float r, g, b;
            if (h < 60) { r = c; g = x; b = 0; }
            else if (h < 120) { r = x; g = c; b = 0; }
            else if (h < 180) { r = 0; g = c; b = x; }
            else if (h < 240) { r = 0; g = x; b = c; }
            else if (h < 300) { r = x; g = 0; b = c; }
            else { r = c; g = 0; b = x; }

            return new Color(r + m, g + m, b + m, a);
        }

        public uint ToArgb() => (uint)(A << 24 | R << 16 | G << 8 | B);

        public (float R, float G, float B, float A) ToRgba() => (R / 255f, G / 255f, B / 255f, A / 255f);

        public string ToHex(bool includeAlpha = false) => includeAlpha
            ? $"#{R:X2}{G:X2}{B:X2}{A:X2}"
            : $"#{R:X2}{G:X2}{B:X2}";

        public (float H, float S, float L) ToHsl()
        {
            var r = R / 255f;
            var g = G / 255f;
            var b = B / 255f;

            var max = Math.Max(Math.Max(r, g), b);
            var min = Math.Min(Math.Min(r, g), b);
            var l = (max + min) / 2f;

            if (max == min)
                return (0f, 0f, l);

            var d = max - min;
            var s = l > 0.5f ? d / (2f - max - min) : d / (max + min);

            float h;
            if (max == r)
                h = (g - b) / d + (g < b ? 6f : 0f);
            else if (max == g)
                h = (b - r) / d + 2f;
            else
                h = (r - g) / d + 4f;

            h *= 60f;
            return (h, s, l);
        }

        public (float H, float S, float V) ToHsv()
        {
            var r = R / 255f;
            var g = G / 255f;
            var b = B / 255f;

            var max = Math.Max(Math.Max(r, g), b);
            var min = Math.Min(Math.Min(r, g), b);
            var d = max - min;

            var v = max;
            var s = max == 0 ? 0f : d / max;

            float h;
            if (d == 0)
                h = 0f;
            else if (max == r)
                h = (g - b) / d + (g < b ? 6f : 0f);
            else if (max == g)
                h = (b - r) / d + 2f;
            else
                h = (r - g) / d + 4f;

            h *= 60f;
            return (h, s, v);
        }

        public Color WithAlpha(byte a) => new(R, G, B, a);

        public Color WithAlpha(float a) => new(R, G, B, (byte)(Math.Clamp(a, 0f, 1f) * 255));

        public Color WithRed(byte r) => new(r, G, B, A);

        public Color WithGreen(byte g) => new(R, g, B, A);

        public Color WithBlue(byte b) => new(R, G, b, A);

        public Color Lerp(Color target, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return new Color(
                (byte)(R + (target.R - R) * t),
                (byte)(G + (target.G - G) * t),
                (byte)(B + (target.B - B) * t),
                (byte)(A + (target.A - A) * t));
        }

        public static Color Lerp(Color a, Color b, float t) => a.Lerp(b, t);

        public Color AdjustBrightness(float factor)
        {
            factor = Math.Clamp(factor, -1f, 1f);

            if (factor >= 0)
            {
                return new Color(
                    (byte)(R + (255 - R) * factor),
                    (byte)(G + (255 - G) * factor),
                    (byte)(B + (255 - B) * factor),
                    A);
            }
            else
            {
                factor = 1 + factor;
                return new Color(
                    (byte)(R * factor),
                    (byte)(G * factor),
                    (byte)(B * factor),
                    A);
            }
        }

        public bool Equals(Color other) => R == other.R && G == other.G && B == other.B && A == other.A;
        public override bool Equals(object? obj) => obj is Color other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(R, G, B, A);
        public override string ToString() => A == 255 ? $"#{R:X2}{G:X2}{B:X2}" : $"#{A:X2}{R:X2}{G:X2}{B:X2}";

        public static bool operator ==(Color left, Color right) => left.Equals(right);
        public static bool operator !=(Color left, Color right) => !left.Equals(right);

        public static readonly Color Transparent = new(0, 0, 0, 0);
        public static readonly Color Black = new(0, 0, 0);
        public static readonly Color White = new(255, 255, 255);
        public static readonly Color Red = new(255, 0, 0);
        public static readonly Color Green = new(0, 255, 0);
        public static readonly Color Blue = new(0, 0, 255);
        public static readonly Color Yellow = new(255, 255, 0);
        public static readonly Color Cyan = new(0, 255, 255);
        public static readonly Color Magenta = new(255, 0, 255);
        public static readonly Color Gray = new(128, 128, 128);
        public static readonly Color LightGray = new(192, 192, 192);
        public static readonly Color DarkGray = new(64, 64, 64);
        public static readonly Color Orange = new(255, 165, 0);
        public static readonly Color Pink = new(255, 192, 203);
        public static readonly Color Purple = new(128, 0, 128);
        public static readonly Color Brown = new(139, 69, 19);
        public static readonly Color Lime = new(0, 255, 0);
        public static readonly Color Navy = new(0, 0, 128);
        public static readonly Color Teal = new(0, 128, 128);
        public static readonly Color Maroon = new(128, 0, 0);
        public static readonly Color Olive = new(128, 128, 0);
        public static readonly Color Aqua = new(0, 255, 255);
        public static readonly Color Silver = new(192, 192, 192);
        public static readonly Color Fuchsia = new(255, 0, 255);
        public static readonly Color Coral = new(255, 127, 80);
        public static readonly Color Gold = new(255, 215, 0);
        public static readonly Color Indigo = new(75, 0, 130);
        public static readonly Color Violet = new(238, 130, 238);
        public static readonly Color Khaki = new(240, 230, 140);
        public static readonly Color Salmon = new(250, 128, 114);
        public static readonly Color Tan = new(210, 180, 140);
        public static readonly Color Turquoise = new(64, 224, 208);
    }

}
