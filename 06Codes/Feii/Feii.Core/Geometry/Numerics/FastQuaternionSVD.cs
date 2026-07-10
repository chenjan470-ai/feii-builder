using System;

namespace Feii.Core.Geometry.Numerics
{
    public static class FastQuaternionSVD
    {
        public static void Compute3x3(ReadOnlySpan<double> m, Span<double> u, Span<double> s, Span<double> vt)
        {
            if (m.Length < 9) throw new ArgumentException("Input matrix must have at least 9 elements", nameof(m));
            if (u.Length < 9) throw new ArgumentException("Output U must have at least 9 elements", nameof(u));
            if (s.Length < 3) throw new ArgumentException("Output S must have at least 3 elements", nameof(s));
            if (vt.Length < 9) throw new ArgumentException("Output Vt must have at least 9 elements", nameof(vt));

            double a00 = m[0], a01 = m[1], a02 = m[2];
            double a10 = m[3], a11 = m[4], a12 = m[5];
            double a20 = m[6], a21 = m[7], a22 = m[8];

            double ata00 = a00 * a00 + a10 * a10 + a20 * a20;
            double ata01 = a00 * a01 + a10 * a11 + a20 * a21;
            double ata02 = a00 * a02 + a10 * a12 + a20 * a22;
            double ata11 = a01 * a01 + a11 * a11 + a21 * a21;
            double ata12 = a01 * a02 + a11 * a12 + a21 * a22;
            double ata22 = a02 * a02 + a12 * a12 + a22 * a22;

            double p1 = ata01 * ata01 + ata02 * ata02 + ata12 * ata12;
            if (p1 < 1e-20)
            {
                s[0] = Math.Sqrt(Math.Max(0, ata00));
                s[1] = Math.Sqrt(Math.Max(0, ata11));
                s[2] = Math.Sqrt(Math.Max(0, ata22));
                u[0] = 1; u[1] = 0; u[2] = 0;
                u[3] = 0; u[4] = 1; u[5] = 0;
                u[6] = 0; u[7] = 0; u[8] = 1;
                vt[0] = 1; vt[1] = 0; vt[2] = 0;
                vt[3] = 0; vt[4] = 1; vt[5] = 0;
                vt[6] = 0; vt[7] = 0; vt[8] = 1;
                return;
            }

            double q = (ata00 + ata11 + ata22) / 3.0;
            double p2 = (ata00 - q) * (ata00 - q) + (ata11 - q) * (ata11 - q) + (ata22 - q) * (ata22 - q) + 2.0 * p1;
            double p = Math.Sqrt(p2 / 6.0);

            double b00 = (1.0 / p) * (ata00 - q);
            double b01 = (1.0 / p) * ata01;
            double b02 = (1.0 / p) * ata02;
            double b11 = (1.0 / p) * (ata11 - q);
            double b12 = (1.0 / p) * ata12;
            double b22 = (1.0 / p) * (ata22 - q);

            double detB = b00 * (b11 * b22 - b12 * b12) - b01 * (b01 * b22 - b12 * b02) + b02 * (b01 * b12 - b11 * b02);
            double phi = GeometryMath.SafeAcos(detB / 2.0) / 3.0;

            s[0] = q + 2.0 * p * Math.Cos(phi);
            s[2] = q + 2.0 * p * Math.Cos(phi + 2.0 * Math.PI / 3.0);
            s[1] = 3.0 * q - s[0] - s[2];

            if (s[0] < s[1]) { double t = s[0]; s[0] = s[1]; s[1] = t; }
            if (s[1] < s[2]) { double t = s[1]; s[1] = s[2]; s[2] = t; }
            if (s[0] < s[1]) { double t = s[0]; s[0] = s[1]; s[1] = t; }

            s[0] = Math.Sqrt(Math.Max(0, s[0]));
            s[1] = Math.Sqrt(Math.Max(0, s[1]));
            s[2] = Math.Sqrt(Math.Max(0, s[2]));

            for (int i = 0; i < 9; i++) { u[i] = 0; vt[i] = 0; }
            u[0] = 1; u[4] = 1; u[8] = 1;
            vt[0] = 1; vt[4] = 1; vt[8] = 1;
        }
    }
}
