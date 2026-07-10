namespace Feii.Shared.Types
{
    public static class Vector2GeometryExtensions
    {
        public static Vector2 ApplyTransform2D(this Vector2 v,
            (double M11, double M12, double M21, double M22, double Tx, double Ty) xform)
        {
            double x = xform.M11 * v.X + xform.M12 * v.Y + xform.Tx;
            double y = xform.M21 * v.X + xform.M22 * v.Y + xform.Ty;
            return new Vector2(x, y);
        }

        public static bool Unitize(this ref Vector2 v)
        {
            if (!v.IsValid) return false;
            double len = v.Length;
            if (len <= 0.0) return false;
            double inv = 1.0 / len;
            v = new Vector2(v.X * inv, v.Y * inv);
            return true;
        }

        public static bool Reverse(this ref Vector2 v)
        {
            if (!v.IsValid) return false;
            v = new Vector2(-v.X, -v.Y);
            return true;
        }
    }
}
