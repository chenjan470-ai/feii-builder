namespace Feii.Shared.Types
{
    public class ColorGradient
    {
        private readonly List<ColorStop> _stops = new();

        private static readonly Color[] RainbowColors =
        [
            Color.Red, new Color(255, 255, 0), Color.Green,
            new Color(0, 255, 255), Color.Blue, new Color(255, 0, 255), Color.Red
        ];
        private static readonly Color[] HeatMapColors = [Color.Blue, new Color(0, 255, 255), Color.Green, new Color(255, 255, 0), Color.Red];
        private static readonly double[] HeatMapParams = [0.0, 0.25, 0.5, 0.75, 1.0];
        private static readonly Color[] CoolWarmColors = [Color.Blue, Color.White, Color.Red];
        private static readonly double[] CoolWarmParams = [0.0, 0.5, 1.0];
        private static readonly Color[] GrayscaleColors = [Color.Black, Color.White];
        private static readonly double[] GrayscaleParams = [0.0, 1.0];

        public int StopCount => _stops.Count;
        public IReadOnlyList<ColorStop> Stops => _stops;

        public ColorGradient() { }

        public ColorGradient(Color[] colors)
        {
            if (colors == null || colors.Length == 0)
                return;

            if (colors.Length == 1)
            {
                AddStop(0.0, colors[0]);
                AddStop(1.0, colors[0]);
                return;
            }

            for (int i = 0; i < colors.Length; i++)
            {
                double t = (double)i / (colors.Length - 1);
                AddStop(t, colors[i]);
            }
        }

        public ColorGradient(double[] parameters, Color[] colors)
        {
            if (parameters == null || colors == null)
                throw new ArgumentNullException(parameters == null ? nameof(parameters) : nameof(colors));
            if (parameters.Length != colors.Length)
                throw new ArgumentException("Parameter and color arrays must have the same length");

            for (int i = 0; i < parameters.Length; i++)
                AddStop(parameters[i], colors[i]);
        }

        public void AddStop(double t, Color color)
        {
            t = Math.Clamp(t, 0.0, 1.0);

            for (int i = 0; i < _stops.Count; i++)
            {
                if (Math.Abs(_stops[i].T - t) < 1e-10)
                {
                    _stops[i] = new ColorStop(t, color);
                    return;
                }
                if (_stops[i].T > t)
                {
                    _stops.Insert(i, new ColorStop(t, color));
                    return;
                }
            }

            _stops.Add(new ColorStop(t, color));
        }

        public bool RemoveStop(double t)
        {
            for (int i = 0; i < _stops.Count; i++)
            {
                if (Math.Abs(_stops[i].T - t) < 1e-10)
                {
                    _stops.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public Color SampleLinear(double t)
        {
            if (_stops.Count == 0)
                return Color.Black;
            if (_stops.Count == 1)
                return _stops[0].Color;

            t = Math.Clamp(t, 0.0, 1.0);

            if (t <= _stops[0].T)
                return _stops[0].Color;
            if (t >= _stops[_stops.Count - 1].T)
                return _stops[_stops.Count - 1].Color;

            for (int i = 0; i < _stops.Count - 1; i++)
            {
                if (t >= _stops[i].T && t <= _stops[i + 1].T)
                {
                    double range = _stops[i + 1].T - _stops[i].T;
                    float alpha = range > 1e-10 ? (float)((t - _stops[i].T) / range) : 0f;
                    return LerpColor(_stops[i].Color, _stops[i + 1].Color, alpha);
                }
            }

            return _stops[_stops.Count - 1].Color;
        }

        public Color[] SampleLinear(int count)
        {
            if (count <= 0)
                return Array.Empty<Color>();

            var result = new Color[count];
            for (int i = 0; i < count; i++)
            {
                double t = count == 1 ? 0.0 : (double)i / (count - 1);
                result[i] = SampleLinear(t);
            }
            return result;
        }

        public static ColorGradient CreatePreset(GradientPreset preset)
        {
            return preset switch
            {
                GradientPreset.Rainbow => new ColorGradient(RainbowColors),
                GradientPreset.HeatMap => new ColorGradient(HeatMapParams, HeatMapColors),
                GradientPreset.CoolWarm => new ColorGradient(CoolWarmParams, CoolWarmColors),
                GradientPreset.Grayscale => new ColorGradient(GrayscaleParams, GrayscaleColors),
                _ => new ColorGradient()
            };
        }

        private static Color LerpColor(Color a, Color b, float t)
        {
            return new Color(
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t),
                (byte)(a.A + (b.A - a.A) * t)
            );
        }
    }
}
