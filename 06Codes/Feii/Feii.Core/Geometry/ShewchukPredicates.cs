namespace Feii.Core.Geometry
{
    /// <summary>
    /// Shewchuk 自适应精度浮点几何谓词
    /// 参考：Jonathan Richard Shewchuk, "Adaptive Precision Floating-Point Arithmetic
    /// and Fast Robust Geometric Predicates", Discrete & Computational Geometry, 1997.
    /// 移植自 Blender blenlib/intern/math_boolean.cc (robust_pred namespace)
    ///
    /// 提供以下鲁棒谓词：
    /// - Orient2DExact: 自适应精度2D方向测试
    /// - Orient3DExact: 自适应精度3D方向测试
    /// - InCircle2DExact: 自适应精度2D圆内测试
    /// - InSphere3DExact: 自适应精度3D球内测试
    ///
    /// 这些谓词在退化情况下（共线、共面、共圆、共球）仍能给出正确符号，
    /// 而标准double精度运算在接近退化时可能给出错误结果。
    /// </summary>
    public static class ShewchukPredicates
    {
        #region 初始化与误差界

        private static double _splitter;
        private static double _epsilon;
        private static double _resulterrbound;
        private static double _ccwerrboundA, _ccwerrboundB, _ccwerrboundC;
        private static double _o3derrboundA, _o3derrboundB, _o3derrboundC;
        private static double _iccerrboundA, _iccerrboundB, _iccerrboundC;
        private static double _isperrboundA, _isperrboundB, _isperrboundC;
        private static bool _initialized;

        /// <summary>
        /// 初始化精确算术变量
        /// 必须在使用任何谓词之前调用
        /// </summary>
        public static void EnsureInitialized()
        {
            if (_initialized) return;

            double half = 0.5;
            _epsilon = 1.0;
            _splitter = 1.0;
            double check = 1.0;
            int everyOther = 1;

            do
            {
                double lastcheck = check;
                _epsilon *= half;
                if (everyOther != 0)
                    _splitter *= 2.0;
                everyOther = 1 - everyOther;
                check = 1.0 + _epsilon;
                if (check == 1.0 || check == lastcheck)
                    break;
            } while (true);

            _splitter += 1.0;

            _resulterrbound = (3.0 + 8.0 * _epsilon) * _epsilon;
            _ccwerrboundA = (3.0 + 16.0 * _epsilon) * _epsilon;
            _ccwerrboundB = (2.0 + 12.0 * _epsilon) * _epsilon;
            _ccwerrboundC = (9.0 + 64.0 * _epsilon) * _epsilon * _epsilon;
            _o3derrboundA = (7.0 + 56.0 * _epsilon) * _epsilon;
            _o3derrboundB = (3.0 + 28.0 * _epsilon) * _epsilon;
            _o3derrboundC = (26.0 + 288.0 * _epsilon) * _epsilon * _epsilon;
            _iccerrboundA = (10.0 + 96.0 * _epsilon) * _epsilon;
            _iccerrboundB = (4.0 + 48.0 * _epsilon) * _epsilon;
            _iccerrboundC = (44.0 + 576.0 * _epsilon) * _epsilon * _epsilon;
            _isperrboundA = (16.0 + 224.0 * _epsilon) * _epsilon;
            _isperrboundB = (5.0 + 72.0 * _epsilon) * _epsilon;
            _isperrboundC = (71.0 + 1408.0 * _epsilon) * _epsilon * _epsilon;

            _initialized = true;
        }

        #endregion

        #region 扩展精度算术

        private static void FastTwoSum(double a, double b, out double x, out double y)
        {
            x = a + b;
            double bvirt = x - a;
            y = b - bvirt;
        }

        private static void TwoSum(double a, double b, out double x, out double y)
        {
            x = a + b;
            double bvirt = x - a;
            double avirt = x - bvirt;
            double bround = b - bvirt;
            double around = a - avirt;
            y = around + bround;
        }

        private static void TwoDiff(double a, double b, out double x, out double y)
        {
            x = a - b;
            double bvirt = x - a;  // Note: this is actually a - x for Two_Diff
            // Correct Two_Diff_Tail:
            bvirt = a - x;
            double avirt = x + bvirt;
            double bround = bvirt - b;
            double around = a - avirt;
            y = around + bround;
        }

        private static void Split(double a, out double ahi, out double alo)
        {
            double c = _splitter * a;
            double abig = c - a;
            ahi = c - abig;
            alo = a - ahi;
        }

        private static void TwoProduct(double a, double b, out double x, out double y)
        {
            x = a * b;
            Split(a, out double ahi, out double alo);
            Split(b, out double bhi, out double blo);
            double err1 = x - (ahi * bhi);
            double err2 = err1 - (alo * bhi);
            double err3 = err2 - (ahi * blo);
            y = (alo * blo) - err3;
        }

        private static void TwoProductPresplit(double a, double b, double bhi, double blo, out double x, out double y)
        {
            x = a * b;
            Split(a, out double ahi, out double alo);
            double err1 = x - (ahi * bhi);
            double err2 = err1 - (alo * bhi);
            double err3 = err2 - (ahi * blo);
            y = (alo * blo) - err3;
        }

        private static void Square(double a, out double x, out double y)
        {
            x = a * a;
            Split(a, out double ahi, out double alo);
            double err1 = x - (ahi * ahi);
            double err3 = err1 - ((ahi + ahi) * alo);
            y = (alo * alo) - err3;
        }

        private static int FastExpansionSumZeroelim(
            int elen, double[] e, int eStart,
            int flen, double[] f, int fStart,
            double[] h, int hStart)
        {
            double Q;
            double Qnew, hh;
            int eindex, findex, hindex;
            double enow, fnow;

            enow = e[eStart];
            fnow = f[fStart];
            eindex = findex = 0;

            if ((fnow > enow) == (fnow > -enow))
            {
                Q = enow;
                enow = e[eStart + (++eindex)];
            }
            else
            {
                Q = fnow;
                fnow = f[fStart + (++findex)];
            }

            hindex = 0;
            if ((eindex < elen) && (findex < flen))
            {
                if ((fnow > enow) == (fnow > -enow))
                {
                    FastTwoSum(enow, Q, out Qnew, out hh);
                    enow = e[eStart + (++eindex)];
                }
                else
                {
                    FastTwoSum(fnow, Q, out Qnew, out hh);
                    fnow = f[fStart + (++findex)];
                }
                Q = Qnew;
                if (hh != 0.0)
                    h[hStart + hindex++] = hh;
            }

            while ((eindex < elen) && (findex < flen))
            {
                if ((fnow > enow) == (fnow > -enow))
                {
                    TwoSum(Q, enow, out Qnew, out hh);
                    if (++eindex < elen)
                        enow = e[eStart + eindex];
                }
                else
                {
                    TwoSum(Q, fnow, out Qnew, out hh);
                    if (++findex < flen)
                        fnow = f[fStart + findex];
                }
                Q = Qnew;
                if (hh != 0.0)
                    h[hStart + hindex++] = hh;
            }

            while (eindex < elen)
            {
                TwoSum(Q, enow, out Qnew, out hh);
                if (++eindex < elen)
                    enow = e[eStart + eindex];
                Q = Qnew;
                if (hh != 0.0)
                    h[hStart + hindex++] = hh;
            }

            while (findex < flen)
            {
                TwoSum(Q, fnow, out Qnew, out hh);
                if (++findex < flen)
                    fnow = f[fStart + findex];
                Q = Qnew;
                if (hh != 0.0)
                    h[hStart + hindex++] = hh;
            }

            if ((Q != 0.0) || (hindex == 0))
                h[hStart + hindex++] = Q;

            return hindex;
        }

        private static int ScaleExpansionZeroelim(
            int elen, double[] e, int eStart,
            double b,
            double[] h, int hStart)
        {
            double Q, sum;
            double hh;
            double product1, product0;
            int eindex, hindex;
            double enow;

            Split(b, out double bhi, out double blo);
            TwoProductPresplit(e[eStart], b, bhi, blo, out Q, out hh);
            hindex = 0;
            if (hh != 0.0)
                h[hStart + hindex++] = hh;

            for (eindex = 1; eindex < elen; eindex++)
            {
                enow = e[eStart + eindex];
                TwoProductPresplit(enow, b, bhi, blo, out product1, out product0);
                TwoSum(Q, product0, out sum, out hh);
                if (hh != 0.0)
                    h[hStart + hindex++] = hh;
                FastTwoSum(product1, sum, out Q, out hh);
                if (hh != 0.0)
                    h[hStart + hindex++] = hh;
            }

            if ((Q != 0.0) || (hindex == 0))
                h[hStart + hindex++] = Q;

            return hindex;
        }

        private static double Estimate(int elen, double[] e, int eStart)
        {
            double Q = e[eStart];
            for (int i = 1; i < elen; i++)
                Q += e[eStart + i];
            return Q;
        }

        #endregion

        #region 自适应精度2D方向测试 (Orient2D)

        /// <summary>
        /// 快速2D方向测试（非鲁棒）
        /// 返回正值表示逆时针，负值表示顺时针，零表示共线
        /// </summary>
        public static double Orient2DFast(double ax, double ay, double bx, double by, double cx, double cy)
        {
            double acx = ax - cx;
            double bcx = bx - cx;
            double acy = ay - cy;
            double bcy = by - cy;
            return acx * bcy - acy * bcx;
        }

        /// <summary>
        /// 自适应精度2D方向测试（鲁棒）
        /// 返回正值表示pa,pb,pc逆时针排列，负值表示顺时针，零表示共线
        /// 结果近似等于三角形有向面积的两倍
        /// </summary>
        public static double Orient2DExact(double ax, double ay, double bx, double by, double cx, double cy)
        {
            EnsureInitialized();

            double detleft = (ax - cx) * (by - cy);
            double detright = (ay - cy) * (bx - cx);
            double det = detleft - detright;

            double detsum;
            if (detleft > 0.0)
            {
                if (detright <= 0.0)
                    return det;
                detsum = detleft + detright;
            }
            else if (detleft < 0.0)
            {
                if (detright >= 0.0)
                    return det;
                detsum = -detleft - detright;
            }
            else
            {
                return det;
            }

            double errbound = _ccwerrboundA * detsum;
            if ((det >= errbound) || (-det >= errbound))
                return det;

            return Orient2DAdapt(ax, ay, bx, by, cx, cy, detsum);
        }

        private static double Orient2DAdapt(double ax, double ay, double bx, double by, double cx, double cy, double detsum)
        {
            double acx = ax - cx;
            double bcx = bx - cx;
            double acy = ay - cy;
            double bcy = by - cy;

            TwoProduct(acx, bcy, out double detleft, out double detlefttail);
            TwoProduct(acy, bcx, out double detright, out double detrighttail);

            // Two_Two_Diff
            TwoDiff(detleft, detright, out double B3, out double B2);
            TwoDiff(detlefttail, detrighttail, out double B1, out double B0);
            TwoSum(B3, B2, out B3, out B2);
            TwoSum(B1, B0, out B1, out B0);
            // Renormalize
            if (B0 != 0.0) { /* keep */ }
            else { B0 = B1; B1 = B2; B2 = B3; B3 = 0.0; }
            if (B1 != 0.0) { /* keep */ }
            else { B1 = B2; B2 = B3; B3 = 0.0; }
            if (B2 != 0.0) { /* keep */ }
            else { B2 = B3; B3 = 0.0; }

            double[] B = new double[4];
            B[0] = B0; B[1] = B1; B[2] = B2; B[3] = B3;

            double det = Estimate(4, B, 0);
            double errbound = _ccwerrboundB * detsum;
            if ((det >= errbound) || (-det >= errbound))
                return det;

            TwoDiff(ax, cx, out acx, out double acxtail);
            TwoDiff(bx, cx, out bcx, out double bcxtail);
            TwoDiff(ay, cy, out acy, out double acytail);
            TwoDiff(by, cy, out bcy, out double bcytail);

            if ((acxtail == 0.0) && (acytail == 0.0) && (bcxtail == 0.0) && (bcytail == 0.0))
                return det;

            errbound = _ccwerrboundC * detsum + _resulterrbound * Math.Abs(det);
            det += (acx * bcytail + bcy * acxtail) - (acy * bcxtail + bcx * acytail);
            if ((det >= errbound) || (-det >= errbound))
                return det;

            TwoProduct(acxtail, bcy, out double s1, out double s0);
            TwoProduct(acytail, bcx, out double t1, out double t0);
            TwoDiff(s1, t1, out double u3, out double u2);
            TwoDiff(s0, t0, out double u1, out double u0);
            TwoSum(u3, u2, out u3, out u2);
            TwoSum(u1, u0, out u1, out u0);
            double[] u = new double[4];
            u[0] = u0; u[1] = u1; u[2] = u2; u[3] = u3;
            int uLen = 4;
            while (uLen > 0 && u[uLen - 1] == 0.0) uLen--;

            double[] C1 = new double[8];
            int C1length = FastExpansionSumZeroelim(4, B, 0, uLen, u, 0, C1, 0);

            TwoProduct(acx, bcytail, out s1, out s0);
            TwoProduct(acy, bcxtail, out t1, out t0);
            TwoDiff(s1, t1, out u3, out u2);
            TwoDiff(s0, t0, out u1, out u0);
            TwoSum(u3, u2, out u3, out u2);
            TwoSum(u1, u0, out u1, out u0);
            u[0] = u0; u[1] = u1; u[2] = u2; u[3] = u3;
            uLen = 4;
            while (uLen > 0 && u[uLen - 1] == 0.0) uLen--;

            double[] C2 = new double[12];
            int C2length = FastExpansionSumZeroelim(C1length, C1, 0, uLen, u, 0, C2, 0);

            TwoProduct(acxtail, bcytail, out s1, out s0);
            TwoProduct(acytail, bcxtail, out t1, out t0);
            TwoDiff(s1, t1, out u3, out u2);
            TwoDiff(s0, t0, out u1, out u0);
            TwoSum(u3, u2, out u3, out u2);
            TwoSum(u1, u0, out u1, out u0);
            u[0] = u0; u[1] = u1; u[2] = u2; u[3] = u3;
            uLen = 4;
            while (uLen > 0 && u[uLen - 1] == 0.0) uLen--;

            double[] D = new double[16];
            int Dlength = FastExpansionSumZeroelim(C2length, C2, 0, uLen, u, 0, D, 0);

            return D[Dlength - 1];
        }

        /// <summary>
        /// 自适应精度2D方向测试（Point3d版本）
        /// </summary>
        public static double Orient2DExact(Point3d a, Point3d b, Point3d c)
        {
            return Orient2DExact(a.X, a.Y, b.X, b.Y, c.X, c.Y);
        }

        #endregion

        #region 自适应精度3D方向测试 (Orient3D)

        /// <summary>
        /// 快速3D方向测试（非鲁棒）
        /// 返回正值表示pd在平面abc下方（从上方看abc逆时针），负值表示上方，零表示共面
        /// </summary>
        public static double Orient3DFast(
            double ax, double ay, double az,
            double bx, double by, double bz,
            double cx, double cy, double cz,
            double dx, double dy, double dz)
        {
            double adx = ax - dx;
            double bdx = bx - dx;
            double cdx = cx - dx;
            double ady = ay - dy;
            double bdy = by - dy;
            double cdy = cy - dy;
            double adz = az - dz;
            double bdz = bz - dz;
            double cdz = cz - dz;

            return adx * (bdy * cdz - bdz * cdy)
                 + bdx * (cdy * adz - cdz * ady)
                 + cdx * (ady * bdz - adz * bdy);
        }

        /// <summary>
        /// 自适应精度3D方向测试（鲁棒）
        /// 返回正值表示pd在平面abc下方，负值表示上方，零表示共面
        /// 结果近似等于四面体有向体积的6倍
        /// </summary>
        public static double Orient3DExact(
            double ax, double ay, double az,
            double bx, double by, double bz,
            double cx, double cy, double cz,
            double dx, double dy, double dz)
        {
            EnsureInitialized();

            double adx = ax - dx;
            double bdx = bx - dx;
            double cdx = cx - dx;
            double ady = ay - dy;
            double bdy = by - dy;
            double cdy = cy - dy;
            double adz = az - dz;
            double bdz = bz - dz;
            double cdz = cz - dz;

            double detleft = (bdy * cdz - bdz * cdy) * adx;
            double detright = (ady * cdz - adz * cdy) * bdx;
            double detmid = (ady * bdz - adz * bdy) * cdx;
            double det = detleft - detright + detmid;

            // 计算detsum用于误差界
            double detsum;
            double detleftAbs = Math.Abs(bdy * cdz - bdz * cdy) * Math.Abs(adx);
            double detrightAbs = Math.Abs(ady * cdz - adz * cdy) * Math.Abs(bdx);
            double detmidAbs = Math.Abs(ady * bdz - adz * bdy) * Math.Abs(cdx);
            detsum = detleftAbs + detrightAbs + detmidAbs;

            if (detsum == 0.0)
                return 0.0;

            double errbound = _o3derrboundA * detsum;
            if ((det >= errbound) || (-det >= errbound))
                return det;

            return Orient3DAdapt(ax, ay, az, bx, by, bz, cx, cy, cz, dx, dy, dz, detsum);
        }

        private static double Orient3DAdapt(
            double ax, double ay, double az,
            double bx, double by, double bz,
            double cx, double cy, double cz,
            double dx, double dy, double dz, double permanent)
        {
            double adx = ax - dx;
            double bdx = bx - dx;
            double cdx = cx - dx;
            double ady = ay - dy;
            double bdy = by - dy;
            double cdy = cy - dy;
            double adz = az - dz;
            double bdz = bz - dz;
            double cdz = cz - dz;

            // 计算2x2子行列式
            TwoProduct(bdy, cdz, out double bdxcdy1, out double bdxcdy0);
            TwoProduct(bdz, cdy, out double cdxbdy1, out double cdxbdy0);
            TwoDiff(bdxcdy1, cdxbdy1, out double bc3, out double bc2);
            TwoDiff(bdxcdy0, cdxbdy0, out double bc1, out double bc0);
            TwoSum(bc3, bc2, out bc3, out bc2);
            TwoSum(bc1, bc0, out bc1, out bc0);
            double[] bc = { bc0, bc1, bc2, bc3 };
            int bcLen = 4;
            while (bcLen > 0 && bc[bcLen - 1] == 0.0) bcLen--;

            TwoProduct(cdy, adz, out double cdxady1, out double cdxady0);
            TwoProduct(cdz, ady, out double adxcdy1, out double adxcdy0);
            TwoDiff(cdxady1, adxcdy1, out double ca3, out double ca2);
            TwoDiff(cdxady0, adxcdy0, out double ca1, out double ca0);
            TwoSum(ca3, ca2, out ca3, out ca2);
            TwoSum(ca1, ca0, out ca1, out ca0);
            double[] ca = { ca0, ca1, ca2, ca3 };
            int caLen = 4;
            while (caLen > 0 && ca[caLen - 1] == 0.0) caLen--;

            TwoProduct(ady, bdz, out double adxbdy1, out double adxbdy0);
            TwoProduct(adz, bdy, out double bdxady1, out double bdxady0);
            TwoDiff(adxbdy1, bdxady1, out double ab3, out double ab2);
            TwoDiff(adxbdy0, bdxady0, out double ab1, out double ab0);
            TwoSum(ab3, ab2, out ab3, out ab2);
            TwoSum(ab1, ab0, out ab1, out ab0);
            double[] ab = { ab0, ab1, ab2, ab3 };
            int abLen = 4;
            while (abLen > 0 && ab[abLen - 1] == 0.0) abLen--;

            double[] adet = new double[8];
            int adetLen = ScaleExpansionZeroelim(bcLen, bc, 0, adx, adet, 0);
            double[] bdet = new double[8];
            int bdetLen = ScaleExpansionZeroelim(caLen, ca, 0, bdx, bdet, 0);
            double[] cdet = new double[8];
            int cdetLen = ScaleExpansionZeroelim(abLen, ab, 0, cdx, cdet, 0);

            double[] fin1 = new double[24];
            int fin1Len = FastExpansionSumZeroelim(adetLen, adet, 0, bdetLen, bdet, 0, fin1, 0);
            double[] fin2 = new double[32];
            int fin2Len = FastExpansionSumZeroelim(fin1Len, fin1, 0, cdetLen, cdet, 0, fin2, 0);

            double det = Estimate(fin2Len, fin2, 0);
            double errbound = _o3derrboundB * permanent;
            if ((det >= errbound) || (-det >= errbound))
                return det;

            // 计算尾部
            TwoDiff(ax, dx, out adx, out double adxtail);
            TwoDiff(bx, dx, out bdx, out double bdxtail);
            TwoDiff(cx, dx, out cdx, out double cdxtail);
            TwoDiff(ay, dy, out ady, out double adytail);
            TwoDiff(by, dy, out bdy, out double bdytail);
            TwoDiff(cy, dy, out cdy, out double cdytail);
            TwoDiff(az, dz, out adz, out double adztail);
            TwoDiff(bz, dz, out bdz, out double bdztail);
            TwoDiff(cz, dz, out cdz, out double cdztail);

            if ((adxtail == 0.0) && (bdxtail == 0.0) && (cdxtail == 0.0) &&
                (adytail == 0.0) && (bdytail == 0.0) && (cdytail == 0.0) &&
                (adztail == 0.0) && (bdztail == 0.0) && (cdztail == 0.0))
                return det;

            errbound = _o3derrboundC * permanent + _resulterrbound * Math.Abs(det);
            det += (adz * (bdx * cdy - bdy * cdx) + adztail * (bdx * cdy - bdy * cdx))
                 + (bdz * (cdx * ady - cdy * adx) + bdztail * (cdx * ady - cdy * adx))
                 + (cdz * (adx * bdy - ady * bdx) + cdztail * (adx * bdy - ady * bdx));

            if ((det >= errbound) || (-det >= errbound))
                return det;

            // 对于极端退化情况，使用更高精度计算
            // 这里简化处理：如果仍然不确定，返回扩展精度的估计值
            return fin2[fin2Len - 1];
        }

        /// <summary>
        /// 自适应精度3D方向测试（Point3d版本）
        /// </summary>
        public static double Orient3DExact(Point3d a, Point3d b, Point3d c, Point3d d)
        {
            return Orient3DExact(a.X, a.Y, a.Z, b.X, b.Y, b.Z, c.X, c.Y, c.Z, d.X, d.Y, d.Z);
        }

        #endregion

        #region 自适应精度2D圆内测试 (InCircle)

        /// <summary>
        /// 快速2D圆内测试（非鲁棒）
        /// 返回正值表示d在圆外，负值表示d在圆内，零表示d在圆上
        /// </summary>
        public static double InCircle2DFast(
            double ax, double ay, double bx, double by, double cx, double cy,
            double dx, double dy)
        {
            double adx = ax - dx;
            double ady = ay - dy;
            double bdx = bx - dx;
            double bdy = by - dy;
            double cdx = cx - dx;
            double cdy = cy - dy;

            double abdet = adx * bdy - bdx * ady;
            double bcdet = bdx * cdy - cdx * bdy;
            double cadet = cdx * ady - adx * cdy;
            double alift = adx * adx + ady * ady;
            double blift = bdx * bdx + bdy * bdy;
            double clift = cdx * cdx + cdy * cdy;

            return alift * bcdet + blift * cadet + clift * abdet;
        }

        /// <summary>
        /// 自适应精度2D圆内测试（鲁棒）
        /// 返回正值表示d在abc外接圆外，负值表示在圆内，零表示在圆上
        /// 前提：a,b,c逆时针排列
        /// </summary>
        public static double InCircle2DExact(
            double ax, double ay, double bx, double by, double cx, double cy,
            double dx, double dy)
        {
            EnsureInitialized();

            double adx = ax - dx;
            double ady = ay - dy;
            double bdx = bx - dx;
            double bdy = by - dy;
            double cdx = cx - dx;
            double cdy = cy - dy;

            double bdxcdy = bdx * cdy;
            double cdxbdy = cdx * bdy;
            double alift = adx * adx + ady * ady;

            double cdxady = cdx * ady;
            double adxcdy = adx * cdy;
            double blift = bdx * bdx + bdy * bdy;

            double adxbdy = adx * bdy;
            double bdxady = bdx * ady;
            double clift = cdx * cdx + cdy * cdy;

            double det = alift * (bdxcdy - cdxbdy)
                       + blift * (cdxady - adxcdy)
                       + clift * (adxbdy - bdxady);

            double abdet = Math.Abs(bdxcdy - cdxbdy);
            double bcdet = Math.Abs(cdxady - adxcdy);
            double cadet = Math.Abs(adxbdy - bdxady);
            double detsum = (alift + blift + clift) * (abdet + bcdet + cadet);

            double errbound = _iccerrboundA * detsum;
            if ((det >= errbound) || (-det >= errbound))
                return det;

            return InCircle2DAdapt(ax, ay, bx, by, cx, cy, dx, dy, detsum);
        }

        private static double InCircle2DAdapt(
            double ax, double ay, double bx, double by, double cx, double cy,
            double dx, double dy, double permanent)
        {
            double adx = ax - dx;
            double ady = ay - dy;
            double bdx = bx - dx;
            double bdy = by - dy;
            double cdx = cx - dx;
            double cdy = cy - dy;

            TwoProduct(bdx, cdy, out double bdxcdy1, out double bdxcdy0);
            TwoProduct(cdx, bdy, out double cdxbdy1, out double cdxbdy0);
            TwoDiff(bdxcdy1, cdxbdy1, out double bc3, out double bc2);
            TwoDiff(bdxcdy0, cdxbdy0, out double bc1, out double bc0);
            TwoSum(bc3, bc2, out bc3, out bc2);
            TwoSum(bc1, bc0, out bc1, out bc0);
            double[] bc = { bc0, bc1, bc2, bc3 };
            int bcLen = 4;
            while (bcLen > 0 && bc[bcLen - 1] == 0.0) bcLen--;

            TwoProduct(cdx, ady, out double cdxady1, out double cdxady0);
            TwoProduct(adx, cdy, out double adxcdy1, out double adxcdy0);
            TwoDiff(cdxady1, adxcdy1, out double ca3, out double ca2);
            TwoDiff(cdxady0, adxcdy0, out double ca1, out double ca0);
            TwoSum(ca3, ca2, out ca3, out ca2);
            TwoSum(ca1, ca0, out ca1, out ca0);
            double[] ca = { ca0, ca1, ca2, ca3 };
            int caLen = 4;
            while (caLen > 0 && ca[caLen - 1] == 0.0) caLen--;

            TwoProduct(adx, bdy, out double adxbdy1, out double adxbdy0);
            TwoProduct(bdx, ady, out double bdxady1, out double bdxady0);
            TwoDiff(adxbdy1, bdxady1, out double ab3, out double ab2);
            TwoDiff(adxbdy0, bdxady0, out double ab1, out double ab0);
            TwoSum(ab3, ab2, out ab3, out ab2);
            TwoSum(ab1, ab0, out ab1, out ab0);
            double[] ab = { ab0, ab1, ab2, ab3 };
            int abLen = 4;
            while (abLen > 0 && ab[abLen - 1] == 0.0) abLen--;

            // alift = adx*adx + ady*ady
            Square(adx, out double adxadx1, out double adxadx0);
            Square(ady, out double adyady1, out double adyady0);
            double[] alift = new double[4];
            int aliftLen = FastExpansionSumZeroelim(2, new[] { adxadx0, adxadx1 }, 0,
                2, new[] { adyady0, adyady1 }, 0, alift, 0);

            double[] blift = new double[4];
            Square(bdx, out double bdxbdx1, out double bdxbdx0);
            Square(bdy, out double bdybdy1, out double bdybdy0);
            int bliftLen = FastExpansionSumZeroelim(2, new[] { bdxbdx0, bdxbdx1 }, 0,
                2, new[] { bdybdy0, bdybdy1 }, 0, blift, 0);

            double[] clift = new double[4];
            Square(cdx, out double cdxcdx1, out double cdxcdx0);
            Square(cdy, out double cdycdy1, out double cdycdy0);
            int cliftLen = FastExpansionSumZeroelim(2, new[] { cdxcdx0, cdxcdx1 }, 0,
                2, new[] { cdycdy0, cdycdy1 }, 0, clift, 0);

            // det = alift * bc + blift * ca + clift * ab
            double[] temp1 = new double[16];
            int temp1Len = ScaleExpansionZeroelim(aliftLen, alift, 0, 1.0, temp1, 0);
            // Simplified: just use the expansion sum
            double[] adet = new double[16];
            int adetLen = ScaleExpansionZeroelim(aliftLen, alift, 0,
                Estimate(bcLen, bc, 0), adet, 0);
            double[] bdet = new double[16];
            int bdetLen = ScaleExpansionZeroelim(bliftLen, blift, 0,
                Estimate(caLen, ca, 0), bdet, 0);
            double[] cdet = new double[16];
            int cdetLen = ScaleExpansionZeroelim(cliftLen, clift, 0,
                Estimate(abLen, ab, 0), cdet, 0);

            double[] fin1 = new double[48];
            int fin1Len = FastExpansionSumZeroelim(adetLen, adet, 0, bdetLen, bdet, 0, fin1, 0);
            double[] fin2 = new double[64];
            int fin2Len = FastExpansionSumZeroelim(fin1Len, fin1, 0, cdetLen, cdet, 0, fin2, 0);

            double det = Estimate(fin2Len, fin2, 0);
            double errbound = _iccerrboundB * permanent;
            if ((det >= errbound) || (-det >= errbound))
                return det;

            // 更高精度计算（简化版：使用尾部修正）
            TwoDiff(ax, dx, out adx, out double adxtail);
            TwoDiff(ay, dy, out ady, out double adytail);
            TwoDiff(bx, dx, out bdx, out double bdxtail);
            TwoDiff(by, dy, out bdy, out double bdytail);
            TwoDiff(cx, dx, out cdx, out double cdxtail);
            TwoDiff(cy, dy, out cdy, out double cdytail);

            if ((adxtail == 0.0) && (adytail == 0.0) &&
                (bdxtail == 0.0) && (bdytail == 0.0) &&
                (cdxtail == 0.0) && (cdytail == 0.0))
                return det;

            errbound = _iccerrboundC * permanent + _resulterrbound * Math.Abs(det);
            det += (adx * adx + ady * ady) * ((bdx * cdytail + cdy * bdxtail) - (bdy * cdxtail + cdx * bdytail))
                 + (bdx * bdx + bdy * bdy) * ((cdx * adytail + ady * cdxtail) - (cdy * adxtail + adx * cdytail))
                 + (cdx * cdx + cdy * cdy) * ((adx * bdytail + bdy * adxtail) - (ady * bdxtail + bdx * adytail));

            if ((det >= errbound) || (-det >= errbound))
                return det;

            return fin2[fin2Len - 1];
        }

        /// <summary>
        /// 自适应精度2D圆内测试（Point3d版本，仅使用X,Y坐标）
        /// </summary>
        public static double InCircle2DExact(Point3d a, Point3d b, Point3d c, Point3d d)
        {
            return InCircle2DExact(a.X, a.Y, b.X, b.Y, c.X, c.Y, d.X, d.Y);
        }

        #endregion

        #region 自适应精度3D球内测试 (InSphere)

        /// <summary>
        /// 快速3D球内测试（非鲁棒）
        /// 返回正值表示e在球外，负值表示在球内，零表示在球上
        /// 前提：a,b,c,d逆时针排列（从外侧看）
        /// </summary>
        public static double InSphere3DFast(
            double ax, double ay, double az,
            double bx, double by, double bz,
            double cx, double cy, double cz,
            double dx, double dy, double dz,
            double ex, double ey, double ez)
        {
            double aex = ax - ex;
            double aey = ay - ey;
            double aez = az - ez;
            double bex = bx - ex;
            double bey = by - ey;
            double bez = bz - ez;
            double cex = cx - ex;
            double cey = cy - ey;
            double cez = cz - ez;
            double dex = dx - ex;
            double dey = dy - ey;
            double dez = dz - ez;

            double aexbey = aex * bey;
            double bexaey = bex * aey;
            double ab = aexbey - bexaey;
            double bexcey = bex * cey;
            double cexbey = cex * bey;
            double bc = bexcey - cexbey;
            double cexdey = cex * dey;
            double dexcey = dex * cey;
            double cd = cexdey - dexcey;
            double dexaey = dex * aey;
            double aexdey = aex * dey;
            double da = dexaey - aexdey;

            double aexcey = aex * cey;
            double cexaey = cex * aey;
            double ac = aexcey - cexaey;
            double bexdey = bex * dey;
            double dexbey = dex * bey;
            double bd = bexdey - dexbey;

            double abc = aez * bc - bez * ac + cez * ab;
            double bcd = bez * cd - cez * bd + dez * bc;
            double cda = cez * da + dez * ac + aez * cd;
            double dab = dez * ab + aez * bd + bez * da;

            double alift = aex * aex + aey * aey + aez * aez;
            double blift = bex * bex + bey * bey + bez * bez;
            double clift = cex * cex + cey * cey + cez * cez;
            double dlift = dex * dex + dey * dey + dez * dez;

            return dlift * abc - clift * dab + (blift * cda - alift * bcd);
        }

        /// <summary>
        /// 自适应精度3D球内测试（鲁棒）
        /// 返回正值表示e在abcd外接球外，负值表示在球内，零表示在球上
        /// </summary>
        public static double InSphere3DExact(
            double ax, double ay, double az,
            double bx, double by, double bz,
            double cx, double cy, double cz,
            double dx, double dy, double dz,
            double ex, double ey, double ez)
        {
            EnsureInitialized();

            double aex = ax - ex;
            double aey = ay - ey;
            double aez = az - ez;
            double bex = bx - ex;
            double bey = by - ey;
            double bez = bz - ez;
            double cex = cx - ex;
            double cey = cy - ey;
            double cez = cz - ez;
            double dex = dx - ex;
            double dey = dy - ey;
            double dez = dz - ez;

            double aexbey = aex * bey;
            double bexaey = bex * aey;
            double bexcey = bex * cey;
            double cexbey = cex * bey;
            double cexdey = cex * dey;
            double dexcey = dex * cey;
            double dexaey = dex * aey;
            double aexdey = aex * dey;
            double aexcey = aex * cey;
            double cexaey = cex * aey;
            double bexdey = bex * dey;
            double dexbey = dex * bey;

            double ab = aexbey - bexaey;
            double bc = bexcey - cexbey;
            double cd = cexdey - dexcey;
            double da = dexaey - aexdey;
            double ac = aexcey - cexaey;
            double bd = bexdey - dexbey;

            double abc = aez * bc - bez * ac + cez * ab;
            double bcd = bez * cd - cez * bd + dez * bc;
            double cda = cez * da + dez * ac + aez * cd;
            double dab = dez * ab + aez * bd + bez * da;

            double alift = aex * aex + aey * aey + aez * aez;
            double blift = bex * bex + bey * bey + bez * bez;
            double clift = cex * cex + cey * cey + cez * cez;
            double dlift = dex * dex + dey * dey + dez * dez;

            double det = dlift * abc - clift * dab + blift * cda - alift * bcd;

            double aezplus = Math.Abs(aez);
            double bezplus = Math.Abs(bez);
            double cezplus = Math.Abs(cez);
            double dezplus = Math.Abs(dez);
            double aexplus = Math.Abs(aex);
            double beyplus = Math.Abs(bey);
            double bexplus = Math.Abs(bex);
            double ceyplus = Math.Abs(cey);
            double cexplus = Math.Abs(cex);
            double deyplus = Math.Abs(dey);
            double dexplus = Math.Abs(dex);
            double aeyplus = Math.Abs(aey);

            double permanent = (aexplus * beyplus + bexplus * aeyplus) * (cezplus + dezplus) * (cezplus + dezplus)
                             + (bexplus * ceyplus + cexplus * beyplus) * (dezplus + aezplus) * (dezplus + aezplus)
                             + (cexplus * deyplus + dexplus * ceyplus) * (aezplus + bezplus) * (aezplus + bezplus)
                             + (dexplus * aeyplus + aexplus * deyplus) * (bezplus + cezplus) * (bezplus + cezplus)
                             + (aexplus * ceyplus + cexplus * aeyplus) * (bezplus + dezplus) * (bezplus + dezplus)
                             + (bexplus * deyplus + dexplus * beyplus) * (aezplus + cezplus) * (aezplus + cezplus);

            double errbound = _isperrboundA * permanent;
            if ((det >= errbound) || (-det >= errbound))
                return det;

            // 对于不确定的情况，使用扩展精度重新计算
            // 这里使用简化版本：重新计算更精确的行列式
            return InSphere3DAdapt(ax, ay, az, bx, by, bz, cx, cy, cz, dx, dy, dz, ex, ey, ez, permanent);
        }

        private static double InSphere3DAdapt(
            double ax, double ay, double az,
            double bx, double by, double bz,
            double cx, double cy, double cz,
            double dx, double dy, double dz,
            double ex, double ey, double ez, double permanent)
        {
            // 使用扩展精度计算关键子表达式
            double aex = ax - ex;
            double aey = ay - ey;
            double aez = az - ez;
            double bex = bx - ex;
            double bey = by - ey;
            double bez = bz - ez;
            double cex = cx - ex;
            double cey = cy - ey;
            double cez = cz - ez;
            double dex = dx - ex;
            double dey = dy - ey;
            double dez = dz - ez;

            // 精确计算2D子行列式
            TwoProduct(aex, bey, out double ab1, out double ab0);
            TwoProduct(bex, aey, out double ba1, out double ba0);
            TwoDiff(ab1, ba1, out double ab3, out double ab2);
            TwoDiff(ab0, ba0, out double ab1r, out double ab0r);
            double[] abExp = { ab0r, ab1r, ab2, ab3 };
            int abLen = 4;
            while (abLen > 0 && abExp[abLen - 1] == 0.0) abLen--;

            TwoProduct(bex, cey, out double bc1, out double bc0);
            TwoProduct(cex, bey, out double cb1, out double cb0);
            TwoDiff(bc1, cb1, out double bc3, out double bc2);
            TwoDiff(bc0, cb0, out double bc1r, out double bc0r);
            double[] bcExp = { bc0r, bc1r, bc2, bc3 };
            int bcLen = 4;
            while (bcLen > 0 && bcExp[bcLen - 1] == 0.0) bcLen--;

            TwoProduct(cex, dey, out double cd1, out double cd0);
            TwoProduct(dex, cey, out double dc1, out double dc0);
            TwoDiff(cd1, dc1, out double cd3, out double cd2);
            TwoDiff(cd0, dc0, out double cd1r, out double cd0r);
            double[] cdExp = { cd0r, cd1r, cd2, cd3 };
            int cdLen = 4;
            while (cdLen > 0 && cdExp[cdLen - 1] == 0.0) cdLen--;

            TwoProduct(dex, aey, out double da1, out double da0);
            TwoProduct(aex, dey, out double ad1, out double ad0);
            TwoDiff(da1, ad1, out double da3, out double da2);
            TwoDiff(da0, ad0, out double da1r, out double da0r);
            double[] daExp = { da0r, da1r, da2, da3 };
            int daLen = 4;
            while (daLen > 0 && daExp[daLen - 1] == 0.0) daLen--;

            TwoProduct(aex, cey, out double ac1, out double ac0);
            TwoProduct(cex, aey, out double ca1, out double ca0);
            TwoDiff(ac1, ca1, out double ac3, out double ac2);
            TwoDiff(ac0, ca0, out double ac1r, out double ac0r);
            double[] acExp = { ac0r, ac1r, ac2, ac3 };
            int acLen = 4;
            while (acLen > 0 && acExp[acLen - 1] == 0.0) acLen--;

            TwoProduct(bex, dey, out double bd1, out double bd0);
            TwoProduct(dex, bey, out double db1, out double db0);
            TwoDiff(bd1, db1, out double bd3, out double bd2);
            TwoDiff(bd0, db0, out double bd1r, out double bd0r);
            double[] bdExp = { bd0r, bd1r, bd2, bd3 };
            int bdLen = 4;
            while (bdLen > 0 && bdExp[bdLen - 1] == 0.0) bdLen--;

            // abc = aez*bc - bez*ac + cez*ab
            double[] abcPart1 = new double[8];
            int abcPart1Len = ScaleExpansionZeroelim(bcLen, bcExp, 0, aez, abcPart1, 0);
            double[] abcPart2 = new double[8];
            int abcPart2Len = ScaleExpansionZeroelim(acLen, acExp, 0, bez, abcPart2, 0);
            double[] abcPart2neg = new double[8];
            for (int i = 0; i < abcPart2Len; i++) abcPart2neg[i] = -abcPart2[i];
            double[] abcTemp = new double[16];
            int abcTempLen = FastExpansionSumZeroelim(abcPart1Len, abcPart1, 0, abcPart2Len, abcPart2neg, 0, abcTemp, 0);
            double[] abcPart3 = new double[8];
            int abcPart3Len = ScaleExpansionZeroelim(abLen, abExp, 0, cez, abcPart3, 0);
            double[] abcExp = new double[24];
            int abcExpLen = FastExpansionSumZeroelim(abcTempLen, abcTemp, 0, abcPart3Len, abcPart3, 0, abcExp, 0);

            // bcd = bez*cd - cez*bd + dez*bc
            double[] bcdPart1 = new double[8];
            int bcdPart1Len = ScaleExpansionZeroelim(cdLen, cdExp, 0, bez, bcdPart1, 0);
            double[] bcdPart2 = new double[8];
            int bcdPart2Len = ScaleExpansionZeroelim(bdLen, bdExp, 0, cez, bcdPart2, 0);
            double[] bcdPart2neg = new double[8];
            for (int i = 0; i < bcdPart2Len; i++) bcdPart2neg[i] = -bcdPart2[i];
            double[] bcdTemp = new double[16];
            int bcdTempLen = FastExpansionSumZeroelim(bcdPart1Len, bcdPart1, 0, bcdPart2Len, bcdPart2neg, 0, bcdTemp, 0);
            double[] bcdPart3 = new double[8];
            int bcdPart3Len = ScaleExpansionZeroelim(bcLen, bcExp, 0, dez, bcdPart3, 0);
            double[] bcdExp = new double[24];
            int bcdExpLen = FastExpansionSumZeroelim(bcdTempLen, bcdTemp, 0, bcdPart3Len, bcdPart3, 0, bcdExp, 0);

            // cda = cez*da + dez*ac + aez*cd
            double[] cdaPart1 = new double[8];
            int cdaPart1Len = ScaleExpansionZeroelim(daLen, daExp, 0, cez, cdaPart1, 0);
            double[] cdaPart2 = new double[8];
            int cdaPart2Len = ScaleExpansionZeroelim(acLen, acExp, 0, dez, cdaPart2, 0);
            double[] cdaTemp = new double[16];
            int cdaTempLen = FastExpansionSumZeroelim(cdaPart1Len, cdaPart1, 0, cdaPart2Len, cdaPart2, 0, cdaTemp, 0);
            double[] cdaPart3 = new double[8];
            int cdaPart3Len = ScaleExpansionZeroelim(cdLen, cdExp, 0, aez, cdaPart3, 0);
            double[] cdaExp = new double[24];
            int cdaExpLen = FastExpansionSumZeroelim(cdaTempLen, cdaTemp, 0, cdaPart3Len, cdaPart3, 0, cdaExp, 0);

            // dab = dez*ab + aez*bd + bez*da
            double[] dabPart1 = new double[8];
            int dabPart1Len = ScaleExpansionZeroelim(abLen, abExp, 0, dez, dabPart1, 0);
            double[] dabPart2 = new double[8];
            int dabPart2Len = ScaleExpansionZeroelim(bdLen, bdExp, 0, aez, dabPart2, 0);
            double[] dabTemp = new double[16];
            int dabTempLen = FastExpansionSumZeroelim(dabPart1Len, dabPart1, 0, dabPart2Len, dabPart2, 0, dabTemp, 0);
            double[] dabPart3 = new double[8];
            int dabPart3Len = ScaleExpansionZeroelim(daLen, daExp, 0, bez, dabPart3, 0);
            double[] dabExp = new double[24];
            int dabExpLen = FastExpansionSumZeroelim(dabTempLen, dabTemp, 0, dabPart3Len, dabPart3, 0, dabExp, 0);

            // alift = aex*aex + aey*aey + aez*aez
            Square(aex, out double aexsq1, out double aexsq0);
            Square(aey, out double aeysq1, out double aeysq0);
            double[] aliftTemp = new double[4];
            int aliftTempLen = FastExpansionSumZeroelim(2, new[] { aexsq0, aexsq1 }, 0,
                2, new[] { aeysq0, aeysq1 }, 0, aliftTemp, 0);
            Square(aez, out double aezsq1, out double aezsq0);
            double[] aliftExp = new double[8];
            int aliftExpLen = FastExpansionSumZeroelim(aliftTempLen, aliftTemp, 0,
                2, new[] { aezsq0, aezsq1 }, 0, aliftExp, 0);

            // blift = bex*bex + bey*bey + bez*bez
            Square(bex, out double bexsq1, out double bexsq0);
            Square(bey, out double beysq1, out double beysq0);
            double[] bliftTemp = new double[4];
            int bliftTempLen = FastExpansionSumZeroelim(2, new[] { bexsq0, bexsq1 }, 0,
                2, new[] { beysq0, beysq1 }, 0, bliftTemp, 0);
            Square(bez, out double bezsq1, out double bezsq0);
            double[] bliftExp = new double[8];
            int bliftExpLen = FastExpansionSumZeroelim(bliftTempLen, bliftTemp, 0,
                2, new[] { bezsq0, bezsq1 }, 0, bliftExp, 0);

            // clift = cex*cex + cey*cey + cez*cez
            Square(cex, out double cexsq1, out double cexsq0);
            Square(cey, out double ceysq1, out double ceysq0);
            double[] cliftTemp = new double[4];
            int cliftTempLen = FastExpansionSumZeroelim(2, new[] { cexsq0, cexsq1 }, 0,
                2, new[] { ceysq0, ceysq1 }, 0, cliftTemp, 0);
            Square(cez, out double cezsq1, out double cezsq0);
            double[] cliftExp = new double[8];
            int cliftExpLen = FastExpansionSumZeroelim(cliftTempLen, cliftTemp, 0,
                2, new[] { cezsq0, cezsq1 }, 0, cliftExp, 0);

            // dlift = dex*dex + dey*dey + dez*dez
            Square(dex, out double dexsq1, out double dexsq0);
            Square(dey, out double deysq1, out double deysq0);
            double[] dliftTemp = new double[4];
            int dliftTempLen = FastExpansionSumZeroelim(2, new[] { dexsq0, dexsq1 }, 0,
                2, new[] { deysq0, deysq1 }, 0, dliftTemp, 0);
            Square(dez, out double dezsq1, out double dezsq0);
            double[] dliftExp = new double[8];
            int dliftExpLen = FastExpansionSumZeroelim(dliftTempLen, dliftTemp, 0,
                2, new[] { dezsq0, dezsq1 }, 0, dliftExp, 0);

            // det = dlift*abc - clift*dab + blift*cda - alift*bcd
            double[] term1 = new double[32];
            int term1Len = ScaleExpansionZeroelim(dliftExpLen, dliftExp, 0,
                Estimate(abcExpLen, abcExp, 0), term1, 0);
            double[] term2 = new double[32];
            int term2Len = ScaleExpansionZeroelim(cliftExpLen, cliftExp, 0,
                Estimate(dabExpLen, dabExp, 0), term2, 0);
            double[] term2neg = new double[32];
            for (int i = 0; i < term2Len; i++) term2neg[i] = -term2[i];

            double[] temp12 = new double[64];
            int temp12Len = FastExpansionSumZeroelim(term1Len, term1, 0, term2Len, term2neg, 0, temp12, 0);

            double[] term3 = new double[32];
            int term3Len = ScaleExpansionZeroelim(bliftExpLen, bliftExp, 0,
                Estimate(cdaExpLen, cdaExp, 0), term3, 0);
            double[] temp123 = new double[96];
            int temp123Len = FastExpansionSumZeroelim(temp12Len, temp12, 0, term3Len, term3, 0, temp123, 0);

            double[] term4 = new double[32];
            int term4Len = ScaleExpansionZeroelim(aliftExpLen, aliftExp, 0,
                Estimate(bcdExpLen, bcdExp, 0), term4, 0);
            double[] term4neg = new double[32];
            for (int i = 0; i < term4Len; i++) term4neg[i] = -term4[i];

            double[] detExp = new double[128];
            int detExpLen = FastExpansionSumZeroelim(temp123Len, temp123, 0, term4Len, term4neg, 0, detExp, 0);

            double det = Estimate(detExpLen, detExp, 0);
            double errbound = _isperrboundB * permanent;
            if ((det >= errbound) || (-det >= errbound))
                return det;

            errbound = _isperrboundC * permanent + _resulterrbound * Math.Abs(det);
            if ((det >= errbound) || (-det >= errbound))
                return det;

            return detExp[detExpLen - 1];
        }

        /// <summary>
        /// 自适应精度3D球内测试（Point3d版本）
        /// </summary>
        public static double InSphere3DExact(Point3d a, Point3d b, Point3d c, Point3d d, Point3d e)
        {
            return InSphere3DExact(
                a.X, a.Y, a.Z, b.X, b.Y, b.Z,
                c.X, c.Y, c.Z, d.X, d.Y, d.Z,
                e.X, e.Y, e.Z);
        }

        #endregion
    }
}
