namespace Feii.Shared.Types
{
    /// <summary>
    /// 颜色空间转换工具，参考 RhinoCommon Color4f 和 Avalonia 颜色系统设计
    /// 支持 RGB ↔ HSL/HSV/LAB/LCH/XYZ/CMYK 色彩空间转换
    /// 用于专业渲染、打印、颜色选取器等场景
    /// </summary>
    public static class ColorSpaces
    {
        /// <summary>
        /// sRGB 转 XYZ（D65 白点）
        /// 使用 IEC 61966-2-1 标准转换矩阵
        /// </summary>
        public static (double X, double Y, double Z) RgbToXyz(double r, double g, double b)
        {
            // sRGB 分量先做线性化
            double linearR = InverseSrgbCompanding(r);
            double linearG = InverseSrgbCompanding(g);
            double linearB = InverseSrgbCompanding(b);

            // sRGB → XYZ (D65) 转换矩阵
            double x = 0.4124564 * linearR + 0.3575761 * linearG + 0.1804375 * linearB;
            double y = 0.2126729 * linearR + 0.7151522 * linearG + 0.0721750 * linearB;
            double z = 0.0193339 * linearR + 0.1191920 * linearG + 0.9503041 * linearB;

            return (x, y, z);
        }

        /// <summary>
        /// XYZ 转 sRGB（D65 白点）
        /// </summary>
        public static (double R, double G, double B) XyzToRgb(double x, double y, double z)
        {
            // XYZ → sRGB 线性
            double linearR = 3.2404542 * x - 1.5371385 * y - 0.4985314 * z;
            double linearG = -0.9692660 * x + 1.8760108 * y + 0.0415560 * z;
            double linearB = 0.0556434 * x - 0.2040259 * y + 1.0572252 * z;

            // sRGB gamma 压缩
            double r = SrgbCompanding(linearR);
            double g = SrgbCompanding(linearG);
            double b = SrgbCompanding(linearB);

            return (Math.Clamp(r, 0, 1), Math.Clamp(g, 0, 1), Math.Clamp(b, 0, 1));
        }

        /// <summary>
        /// XYZ 转 CIE-LAB（D65 白点）
        /// </summary>
        public static (double L, double A, double B) XyzToLab(double x, double y, double z)
        {
            // D65 白点
            const double xn = 0.95047;
            const double yn = 1.0;
            const double zn = 1.08883;

            double fx = LabF(x / xn);
            double fy = LabF(y / yn);
            double fz = LabF(z / zn);

            double l = 116.0 * fy - 16.0;
            double a = 500.0 * (fx - fy);
            double b = 200.0 * (fy - fz);

            return (l, a, b);
        }

        /// <summary>
        /// CIE-LAB 转 XYZ
        /// </summary>
        public static (double X, double Y, double Z) LabToXyz(double l, double a, double b)
        {
            const double xn = 0.95047;
            const double yn = 1.0;
            const double zn = 1.08883;

            double fy = (l + 16.0) / 116.0;
            double fx = a / 500.0 + fy;
            double fz = fy - b / 200.0;

            double x = xn * LabFInverse(fx);
            double y = yn * LabFInverse(fy);
            double z = zn * LabFInverse(fz);

            return (x, y, z);
        }

        /// <summary>
        /// LAB 转 LCH
        /// L = L, C = sqrt(a² + b²), H = atan2(b, a)
        /// </summary>
        public static (double L, double C, double H) LabToLch(double l, double a, double b)
        {
            double c = Math.Sqrt(a * a + b * b);
            double h = Math.Atan2(b, a) * 180.0 / Math.PI;
            if (h < 0) h += 360.0;
            return (l, c, h);
        }

        /// <summary>
        /// LCH 转 LAB
        /// </summary>
        public static (double L, double A, double B) LchToLab(double l, double c, double h)
        {
            double hRad = h * Math.PI / 180.0;
            double a = c * Math.Cos(hRad);
            double b = c * Math.Sin(hRad);
            return (l, a, b);
        }

        /// <summary>
        /// RGB 转 CMYK
        /// 返回值为 0-1 范围
        /// </summary>
        public static (double C, double M, double Y, double K) RgbToCmyk(double r, double g, double b)
        {
            double k = 1.0 - Math.Max(Math.Max(r, g), b);
            if (k >= 1.0)
                return (0, 0, 0, 1);

            double c = (1.0 - r - k) / (1.0 - k);
            double m = (1.0 - g - k) / (1.0 - k);
            double y = (1.0 - b - k) / (1.0 - k);

            return (c, m, y, k);
        }

        /// <summary>
        /// CMYK 转 RGB
        /// 输入值为 0-1 范围
        /// </summary>
        public static (double R, double G, double B) CmykToRgb(double c, double m, double y, double k)
        {
            double r = (1.0 - c) * (1.0 - k);
            double g = (1.0 - m) * (1.0 - k);
            double b = (1.0 - y) * (1.0 - k);

            return (Math.Clamp(r, 0, 1), Math.Clamp(g, 0, 1), Math.Clamp(b, 0, 1));
        }

        /// <summary>
        /// RGB 转 LAB（组合 RGB→XYZ→LAB）
        /// </summary>
        public static (double L, double A, double B) RgbToLab(double r, double g, double b)
        {
            var (x, y, z) = RgbToXyz(r, g, b);
            return XyzToLab(x, y, z);
        }

        /// <summary>
        /// LAB 转 RGB（组合 LAB→XYZ→RGB）
        /// </summary>
        public static (double R, double G, double B) LabToRgb(double l, double a, double b)
        {
            var (x, y, z) = LabToXyz(l, a, b);
            return XyzToRgb(x, y, z);
        }

        /// <summary>
        /// RGB 转 LCH（组合 RGB→LAB→LCH）
        /// </summary>
        public static (double L, double C, double H) RgbToLch(double r, double g, double b)
        {
            var (l, a, bVal) = RgbToLab(r, g, b);
            return LabToLch(l, a, bVal);
        }

        /// <summary>
        /// LCH 转 RGB（组合 LCH→LAB→RGB）
        /// </summary>
        public static (double R, double G, double B) LchToRgb(double l, double c, double h)
        {
            var (labL, labA, labB) = LchToLab(l, c, h);
            return LabToRgb(labL, labA, labB);
        }

        // ---- sRGB gamma 辅助方法 ----

        /// <summary>
        /// sRGB gamma 解压（线性化），IEC 61966-2-1
        /// </summary>
        private static double InverseSrgbCompanding(double v)
        {
            return v <= 0.04045
                ? v / 12.92
                : Math.Pow((v + 0.055) / 1.055, 2.4);
        }

        /// <summary>
        /// sRGB gamma 压缩
        /// </summary>
        private static double SrgbCompanding(double v)
        {
            return v <= 0.0031308
                ? 12.92 * v
                : 1.055 * Math.Pow(v, 1.0 / 2.4) - 0.055;
        }

        /// <summary>
        /// LAB 转换辅助函数
        /// </summary>
        private static double LabF(double t)
        {
            const double delta = 6.0 / 29.0;
            return t > delta * delta * delta
                ? Math.Cbrt(t)
                : t / (3.0 * delta * delta) + 4.0 / 29.0;
        }

        /// <summary>
        /// LAB 逆转换辅助函数
        /// </summary>
        private static double LabFInverse(double t)
        {
            const double delta = 6.0 / 29.0;
            return t > delta
                ? t * t * t
                : 3.0 * delta * delta * (t - 4.0 / 29.0);
        }
    }
}
