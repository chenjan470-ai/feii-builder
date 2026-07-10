namespace Feii.Core.Geometry.Surfaces
{
    /// <summary>
    /// 曲面导数结果结构体
    /// 栈上分配，避免堆分配
    /// SKL[k,l] 表示对 u 的 k 阶、v 的 l 阶偏导数
    /// </summary>
    public struct SurfaceDerivatives
    {
        private readonly int _maxDerivative;
        private readonly Vector3d[] _data;

        public SurfaceDerivatives(int maxDerivative)
        {
            _maxDerivative = maxDerivative;
            _data = new Vector3d[(maxDerivative + 1) * (maxDerivative + 1)];
        }

        public Vector3d this[int k, int l]
        {
            readonly get => _data[k * (_maxDerivative + 1) + l];
            set => _data[k * (_maxDerivative + 1) + l] = value;
        }

        public readonly int MaxDerivative => _maxDerivative;

        /// <summary>位置（0阶导数）</summary>
        public readonly Vector3d Point => _data[0];

        /// <summary>U方向切向量</summary>
        public readonly Vector3d Du => _data[_maxDerivative + 1];

        /// <summary>V方向切向量</summary>
        public readonly Vector3d Dv => _data[1];

        /// <summary>法向量</summary>
        public readonly Vector3d Normal
        {
            get
            {
                var n = Vector3d.CrossProduct(Du, Dv);
                n.Unitize();
                return n;
            }
        }
    }

    /// <summary>
    /// NURBS曲面求值算法
    /// 参考The NURBS Book by Piegl and Tiller
    /// </summary>
    internal static class NurbsSurfaceEvaluator
    {
        /// <summary>
        /// 计算B样条基函数值
        /// 算法A2.2 from The NURBS Book
        /// </summary>
        /// <param name="degree">次数</param>
        /// <param name="knots">节点向量</param>
        /// <param name="span">节点区间索引</param>
        /// <param name="parameter">参数值</param>
        /// <returns>基函数值数组</returns>
        public static double[] BasisFunction(int degree, IList<double> knots, int span, double parameter)
        {
            double[] basis = new double[degree + 1];
            double[] left = new double[degree + 1];
            double[] right = new double[degree + 1];
            basis[0] = 1.0;
            for (int j = 1; j <= degree; j++)
            {
                left[j] = parameter - knots[span + 1 - j];
                right[j] = knots[span + j] - parameter;
                double saved = 0.0;
                for (int r = 0; r < j; r++)
                {
                    double temp = basis[r] / (right[r + 1] + left[j - r]);
                    basis[r] = saved + right[r + 1] * temp;
                    saved = left[j - r] * temp;
                }
                basis[j] = saved;
            }
            return basis;
        }

        /// <summary>
        /// 计算B样条基函数值（Span版本，避免堆分配）
        /// 算法A2.2 from The NURBS Book
        /// </summary>
        /// <param name="degree">次数</param>
        /// <param name="knots">节点向量</param>
        /// <param name="span">节点区间索引</param>
        /// <param name="parameter">参数值</param>
        /// <param name="basis">基函数值缓冲区（长度至少 degree+1）</param>
        private static void BasisFunctionSpan(int degree, IList<double> knots, int span, double parameter, Span<double> basis)
        {
            Span<double> left = stackalloc double[degree + 1];
            Span<double> right = stackalloc double[degree + 1];

            basis[0] = 1.0;
            for (int j = 1; j <= degree; j++)
            {
                left[j] = parameter - knots[span + 1 - j];
                right[j] = knots[span + j] - parameter;
                double saved = 0.0;
                for (int r = 0; r < j; r++)
                {
                    double temp = basis[r] / (right[r + 1] + left[j - r]);
                    basis[r] = saved + right[r + 1] * temp;
                    saved = left[j - r] * temp;
                }
                basis[j] = saved;
            }
        }

        /// <summary>
        /// 查找参数所在的节点区间
        /// 算法A2.1 from The NURBS Book
        /// </summary>
        /// <param name="degree">次数</param>
        /// <param name="knots">节点向量</param>
        /// <param name="parameter">参数值</param>
        /// <returns>节点区间索引</returns>
        public static int FindSpan(int degree, IList<double> knots, double parameter)
        {
            int n = knots.Count - degree - 2;
            if (Math.Abs(parameter - knots[n + 1]) < GeometryMath.Epsilon) return n;
            int low = degree, high = n + 1;
            int mid = (low + high) / 2;
            while (parameter < knots[mid] || parameter >= knots[mid + 1])
            {
                if (parameter < knots[mid]) high = mid;
                else low = mid;
                mid = (low + high) / 2;
            }
            return mid;
        }

        /// <summary>
        /// 计算NURBS曲面上的点
        /// 算法4.3 from The NURBS Book
        /// </summary>
        /// <param name="surface">NURBS曲面</param>
        /// <param name="u">U参数</param>
        /// <param name="v">V参数</param>
        /// <returns>曲面上的点</returns>
        public static Point3d PointAt(NurbsSurface surface, double u, double v)
        {
            PointAt(surface, u, v, out Point3d result);
            return result;
        }

        /// <summary>
        /// 计算NURBS曲面上的点（预分配缓冲区版本，减少GC压力）
        /// 算法4.3 from The NURBS Book
        /// </summary>
        /// <param name="surface">NURBS曲面</param>
        /// <param name="u">U参数</param>
        /// <param name="v">V参数</param>
        /// <param name="result">曲面上的点</param>
        public static void PointAt(NurbsSurface surface, double u, double v, out Point3d result)
        {
            int degreeU = surface.DegreeU;
            int degreeV = surface.DegreeV;
            var knotsU = surface.KnotsU;
            var knotsV = surface.KnotsV;
            var controlPoints = surface.ControlPoints;

            int spanU = FindSpan(degreeU, knotsU, u);
            int spanV = FindSpan(degreeV, knotsV, v);

            // 使用栈分配缓冲区
            Span<double> basisUBuf = stackalloc double[degreeU + 1];
            Span<double> basisVBuf = stackalloc double[degreeV + 1];

            BasisFunctionSpan(degreeU, knotsU, spanU, u, basisUBuf);
            BasisFunctionSpan(degreeV, knotsV, spanV, v, basisVBuf);

            int uStart = spanU - degreeU;
            int vStart = spanV - degreeV;

            double x = 0.0, y = 0.0, z = 0.0, w = 0.0;
            for (int i = 0; i <= degreeV; i++)
            {
                double tempX = 0.0, tempY = 0.0, tempZ = 0.0, tempW = 0.0;
                int vIndex = vStart + i;
                for (int j = 0; j <= degreeU; j++)
                {
                    int uIndex = uStart + j;
                    var cp = controlPoints[uIndex, vIndex];
                    double basis = basisUBuf[j];
                    tempX += basis * cp.Location.X * cp.Weight;
                    tempY += basis * cp.Location.Y * cp.Weight;
                    tempZ += basis * cp.Location.Z * cp.Weight;
                    tempW += basis * cp.Weight;
                }
                x += basisVBuf[i] * tempX;
                y += basisVBuf[i] * tempY;
                z += basisVBuf[i] * tempZ;
                w += basisVBuf[i] * tempW;
            }

            if (Math.Abs(w) < GeometryMath.Epsilon)
                result = Point3d.Unset;
            else
                result = new Point3d(x / w, y / w, z / w);
        }

        /// <summary>
        /// 计算NURBS曲面的导数
        /// 算法4.4 from The NURBS Book
        /// </summary>
        /// <param name="surface">NURBS曲面</param>
        /// <param name="u">U参数</param>
        /// <param name="v">V参数</param>
        /// <param name="maxDerivative">最大导数阶数</param>
        /// <returns>导数数组</returns>
        public static Vector3d[,] ComputeDerivatives(NurbsSurface surface, double u, double v, int maxDerivative)
        {
            var result = new SurfaceDerivatives(maxDerivative);
            ComputeDerivatives(surface, u, v, maxDerivative, result);

            // 转换为二维数组（兼容性）
            var array = new Vector3d[maxDerivative + 1, maxDerivative + 1];
            for (int k = 0; k <= maxDerivative; k++)
                for (int l = 0; l <= maxDerivative - k; l++)
                    array[k, l] = result[k, l];
            return array;
        }

        /// <summary>
        /// 计算NURBS曲面的导数（预分配缓冲区版本，减少GC压力）
        /// 使用 SurfaceDerivatives 结构体替代二维数组返回值
        /// 算法4.4 from The NURBS Book
        /// </summary>
        /// <param name="surface">NURBS曲面</param>
        /// <param name="u">U参数</param>
        /// <param name="v">V参数</param>
        /// <param name="maxDerivative">最大导数阶数</param>
        /// <param name="result">导数结果（调用方预分配）</param>
        public static void ComputeDerivatives(NurbsSurface surface, double u, double v, int maxDerivative, SurfaceDerivatives result)
        {
            int degreeU = surface.DegreeU;
            int degreeV = surface.DegreeV;
            var knotsU = surface.KnotsU;
            var knotsV = surface.KnotsV;
            var controlPoints = surface.ControlPoints;

            int du = Math.Min(maxDerivative, degreeU);
            int dv = Math.Min(maxDerivative, degreeV);

            int spanU = FindSpan(degreeU, knotsU, u);
            int spanV = FindSpan(degreeV, knotsV, v);

            // 使用栈分配计算基函数导数
            int uSize = (du + 1) * (degreeU + 1);
            int vSize = (dv + 1) * (degreeV + 1);
            Span<double> basisDerivsUSpan = uSize <= 256 ? stackalloc double[uSize] : new double[uSize];
            Span<double> basisDerivsVSpan = vSize <= 256 ? stackalloc double[vSize] : new double[vSize];

            ComputeBasisDerivativesSpan(degreeU, knotsU, spanU, u, du, basisDerivsUSpan);
            ComputeBasisDerivativesSpan(degreeV, knotsV, spanV, v, dv, basisDerivsVSpan);

            int uStart = spanU - degreeU;
            int vStart = spanV - degreeV;

            // SKLw 临时数组（加权导数）
            int sklwSize = (maxDerivative + 1) * (maxDerivative + 1);
            Span<Vector4d> SKLw = sklwSize <= 64 ? stackalloc Vector4d[sklwSize] : new Vector4d[sklwSize];
            Span<Vector4d> temp = stackalloc Vector4d[degreeV + 1];

            int degreeUPlus1 = degreeU + 1;

            for (int k = 0; k <= du; k++)
            {
                for (int s = 0; s <= degreeV; s++)
                {
                    temp[s] = Vector4d.Zero;
                    for (int r = 0; r <= degreeU; r++)
                    {
                        int uIndex = uStart + r;
                        int vIndex = vStart + s;
                        var cp = controlPoints[uIndex, vIndex];
                        double weight = cp.Weight;
                        double basis = basisDerivsUSpan[k * degreeUPlus1 + r];
                        temp[s] = new Vector4d(
                            temp[s].X + basis * cp.Location.X * weight,
                            temp[s].Y + basis * cp.Location.Y * weight,
                            temp[s].Z + basis * cp.Location.Z * weight,
                            temp[s].W + basis * weight
                        );
                    }
                }

                int dd = Math.Min(maxDerivative - k, dv);
                int degreeVPlus1 = degreeV + 1;
                for (int l = 0; l <= dd; l++)
                {
                    int sklwIdx = k * (maxDerivative + 1) + l;
                    SKLw[sklwIdx] = Vector4d.Zero;
                    for (int s = 0; s <= degreeV; s++)
                    {
                        double basis = basisDerivsVSpan[l * degreeVPlus1 + s];
                        SKLw[sklwIdx] = new Vector4d(
                            SKLw[sklwIdx].X + basis * temp[s].X,
                            SKLw[sklwIdx].Y + basis * temp[s].Y,
                            SKLw[sklwIdx].Z + basis * temp[s].Z,
                            SKLw[sklwIdx].W + basis * temp[s].W
                        );
                    }
                }
            }

            // 计算最终导数（去权重）
            for (int k = 0; k <= maxDerivative; k++)
            {
                for (int l = 0; l <= maxDerivative - k; l++)
                {
                    int sklwIdx = k * (maxDerivative + 1) + l;
                    var vec4 = SKLw[sklwIdx];
                    Vector3d t = new Vector3d(vec4.X, vec4.Y, vec4.Z);

                    for (int j = 1; j <= l; j++)
                    {
                        var prev = result[k, l - j];
                        double binomial = GetBinomial(l, j);
                        int wIdx = j * (maxDerivative + 1);
                        double weightDeriv = SKLw[wIdx].W;
                        t = t - binomial * weightDeriv * prev;
                    }

                    for (int i = 1; i <= k; i++)
                    {
                        var prev = result[k - i, l];
                        double binomial = GetBinomial(k, i);
                        int wIdx = i * (maxDerivative + 1);
                        double weightDeriv = SKLw[wIdx].W;
                        t = t - binomial * weightDeriv * prev;

                        Vector3d t2 = Vector3d.Zero;
                        for (int j = 1; j <= l; j++)
                        {
                            var prev2 = result[k - i, l - j];
                            double binomial2 = GetBinomial(l, j);
                            int wIdx2 = i * (maxDerivative + 1) + j;
                            double weightDeriv2 = SKLw[wIdx2].W;
                            t2 = t2 + binomial2 * weightDeriv2 * prev2;
                        }
                        t = t - GetBinomial(k, i) * t2;
                    }

                    double weight = SKLw[0].W;
                    if (Math.Abs(weight) > GeometryMath.Epsilon)
                        result[k, l] = t / weight;
                    else
                        result[k, l] = Vector3d.Zero;
                }
            }
        }

        private static double[,] ComputeBasisDerivatives(int degree, IList<double> knots, int span, double parameter, int numDerivatives)
        {
            double[,] ders = new double[numDerivatives + 1, degree + 1];
            double[,] ndu = new double[degree + 1, degree + 1];
            double[] left = new double[degree + 1];
            double[] right = new double[degree + 1];
            ndu[0, 0] = 1.0;

            for (int j = 1; j <= degree; j++)
            {
                left[j] = parameter - knots[span + 1 - j];
                right[j] = knots[span + j] - parameter;
                double saved = 0.0;
                for (int r = 0; r < j; r++)
                {
                    ndu[j, r] = right[r + 1] + left[j - r];
                    double temp = ndu[r, j - 1] / ndu[j, r];
                    ndu[r, j] = saved + right[r + 1] * temp;
                    saved = left[j - r] * temp;
                }
                ndu[j, j] = saved;
            }

            for (int j = 0; j <= degree; j++)
                ders[0, j] = ndu[j, degree];

            double[,] a = new double[2, degree + 1];
            for (int r = 0; r <= degree; r++)
            {
                int s1 = 0, s2 = 1;
                a[0, 0] = 1.0;
                for (int k = 1; k <= numDerivatives; k++)
                {
                    double d = 0.0;
                    int rk = r - k;
                    int pk = degree - k;
                    if (r >= k)
                    {
                        a[s2, 0] = a[s1, 0] / ndu[pk + 1, rk];
                        d = a[s2, 0] * ndu[rk, pk];
                    }
                    int j1 = rk >= -1 ? 1 : -rk;
                    int j2 = r - 1 <= pk ? k - 1 : degree - r;
                    for (int j = j1; j <= j2; j++)
                    {
                        a[s2, j] = (a[s1, j] - a[s1, j - 1]) / ndu[pk + 1, rk + j];
                        d += a[s2, j] * ndu[rk + j, pk];
                    }
                    if (r <= pk)
                    {
                        a[s2, k] = -a[s1, k - 1] / ndu[pk + 1, r];
                        d += a[s2, k] * ndu[r, pk];
                    }
                    ders[k, r] = d;
                    int tempSwap = s1;
                    s1 = s2;
                    s2 = tempSwap;
                }
            }

            int factorial = degree;
            for (int k = 1; k <= numDerivatives; k++)
            {
                for (int j = 0; j <= degree; j++)
                    ders[k, j] *= factorial;
                factorial *= (degree - k);
            }

            return ders;
        }

        /// <summary>
        /// 计算基函数导数（Span版本，避免堆分配）
        /// 结果存储在扁平化 Span 中：ders[k * (degree+1) + j]
        /// </summary>
        /// <param name="degree">次数</param>
        /// <param name="knots">节点向量</param>
        /// <param name="span">节点区间索引</param>
        /// <param name="parameter">参数值</param>
        /// <param name="numDerivatives">导数阶数</param>
        /// <param name="ders">导数结果缓冲区（长度至少 (numDerivatives+1)*(degree+1)）</param>
        private static void ComputeBasisDerivativesSpan(int degree, IList<double> knots, int span, double parameter, int numDerivatives, Span<double> ders)
        {
            int degreePlus1 = degree + 1;

            // NDU 矩阵（扁平化）
            Span<double> ndu = stackalloc double[degreePlus1 * degreePlus1];
            Span<double> left = stackalloc double[degreePlus1];
            Span<double> right = stackalloc double[degreePlus1];

            ndu[0] = 1.0;
            for (int j = 1; j <= degree; j++)
            {
                left[j] = parameter - knots[span + 1 - j];
                right[j] = knots[span + j] - parameter;
                double saved = 0.0;
                for (int r = 0; r < j; r++)
                {
                    ndu[j * degreePlus1 + r] = right[r + 1] + left[j - r];
                    double temp = ndu[r * degreePlus1 + (j - 1)] / ndu[j * degreePlus1 + r];
                    ndu[r * degreePlus1 + j] = saved + right[r + 1] * temp;
                    saved = left[j - r] * temp;
                }
                ndu[j * degreePlus1 + j] = saved;
            }

            for (int j = 0; j <= degree; j++)
                ders[j] = ndu[j * degreePlus1 + degree];

            Span<double> a0 = stackalloc double[degreePlus1];
            Span<double> a1 = stackalloc double[degreePlus1];

            for (int r = 0; r <= degree; r++)
            {
                a0[0] = 1.0;
                for (int k = 1; k <= numDerivatives; k++)
                {
                    double d = 0.0;
                    int rk = r - k;
                    int pk = degree - k;
                    if (r >= k)
                    {
                        double denom = ndu[(pk + 1) * degreePlus1 + rk];
                        a1[0] = Math.Abs(denom) > 1e-12 ? a0[0] / denom : 0.0;
                        d = a1[0] * ndu[rk * degreePlus1 + pk];
                    }
                    int j1 = rk >= -1 ? 1 : -rk;
                    int j2 = r - 1 <= pk ? k - 1 : degree - r;
                    for (int j = j1; j <= j2; j++)
                    {
                        double denom = ndu[(pk + 1) * degreePlus1 + rk + j];
                        a1[j] = Math.Abs(denom) > 1e-12 ? (a0[j] - a0[j - 1]) / denom : 0.0;
                        d += a1[j] * ndu[(rk + j) * degreePlus1 + pk];
                    }
                    if (r <= pk)
                    {
                        double denom = ndu[(pk + 1) * degreePlus1 + r];
                        a1[k] = Math.Abs(denom) > 1e-12 ? -a0[k - 1] / denom : 0.0;
                        d += a1[k] * ndu[r * degreePlus1 + pk];
                    }
                    ders[k * degreePlus1 + r] = d;
                    var tmp = a0; a0 = a1; a1 = tmp;
                }
            }

            int factorial = degree;
            for (int k = 1; k <= numDerivatives; k++)
            {
                for (int j = 0; j <= degree; j++)
                    ders[k * degreePlus1 + j] *= factorial;
                factorial *= (degree - k);
            }
        }

        private static double GetBinomial(int n, int k)
        {
            if (k < 0 || k > n) return 0.0;
            if (k == 0 || k == n) return 1.0;
            double result = 1.0;
            for (int i = 0; i < k; i++)
                result = result * (n - i) / (i + 1);
            return result;
        }

        /// <summary>
        /// 计算NURBS曲面的面积
        /// 使用高斯积分法
        /// </summary>
        /// <param name="surface">NURBS曲面</param>
        /// <param name="uDivisions">U方向采样点数</param>
        /// <param name="vDivisions">V方向采样点数</param>
        /// <returns>曲面面积</returns>
        public static double ComputeArea(NurbsSurface surface, int uDivisions = 50, int vDivisions = 50)
        {
            double uMin = surface.KnotsU[0];
            double uMax = surface.KnotsU[surface.KnotsU.Count - 1];
            double vMin = surface.KnotsV[0];
            double vMax = surface.KnotsV[surface.KnotsV.Count - 1];
            double du = (uMax - uMin) / uDivisions;
            double dv = (vMax - vMin) / vDivisions;
            double area = 0.0;
            for (int i = 0; i < uDivisions; i++)
            {
                for (int j = 0; j < vDivisions; j++)
                {
                    double u0 = uMin + i * du;
                    double u1 = u0 + du;
                    double v0 = vMin + j * dv;
                    double v1 = v0 + dv;
                    area += ComputePatchArea(surface, u0, u1, v0, v1);
                }
            }
            return area;
        }

        private static double ComputePatchArea(NurbsSurface surface, double u0, double u1, double v0, double v1)
        {
            double[,] gaussPoints = {
                { -0.861136311594053, 0.347854845137454 },
                { -0.339981043584856, 0.652145154862546 },
                {  0.339981043584856, 0.652145154862546 },
                {  0.861136311594053, 0.347854845137454 }
            };
            double area = 0.0;
            double uRange = (u1 - u0) / 2.0;
            double uMid = (u1 + u0) / 2.0;
            double vRange = (v1 - v0) / 2.0;
            double vMid = (v1 + v0) / 2.0;

            // 预分配导数结构体，避免每次循环分配
            var derivs = new SurfaceDerivatives(1);

            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    double u = uMid + uRange * gaussPoints[i, 0];
                    double v = vMid + vRange * gaussPoints[j, 0];
                    double weight = gaussPoints[i, 1] * gaussPoints[j, 1];
                    ComputeDerivatives(surface, u, v, 1, derivs);
                    Vector3d tangentU = derivs[1, 0];
                    Vector3d tangentV = derivs[0, 1];
                    Vector3d normal = Vector3d.CrossProduct(tangentU, tangentV);
                    area += weight * normal.Length;
                }
            }
            return area * uRange * vRange;
        }
    }
}
