using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Shared.Errors;
using System.Text.Json.Serialization;

namespace Feii.Core.Geometry.Surfaces
{
    [JsonDerivedType(typeof(NurbsSurface), "NurbsSurface")]
    [JsonDerivedType(typeof(BezierSurface), "BezierSurface")]
    [JsonDerivedType(typeof(RevSurface), "RevSurface")]
    [JsonDerivedType(typeof(PlaneSurface), "PlaneSurface")]
    [JsonDerivedType(typeof(HermiteSurface), "HermiteSurface")]
    public abstract class Surface : GeometryBase
    {
        private Interval _domainU = new(0.0, 1.0);
        private Interval _domainV = new(0.0, 1.0);

        public override ObjectType ObjectType => ObjectType.Surface;

        /// <summary>U方向参数域</summary>
        public Interval DomainU { get => _domainU; set => _domainU = value; }

        /// <summary>V方向参数域</summary>
        public Interval DomainV { get => _domainV; set => _domainV = value; }

        /// <summary>U方向阶数</summary>
        public abstract int DegreeU { get; }

        /// <summary>V方向阶数</summary>
        public abstract int DegreeV { get; }

        /// <summary>U方向是否闭合</summary>
        public abstract bool IsClosedU { get; }

        /// <summary>V方向是否闭合</summary>
        public abstract bool IsClosedV { get; }

        /// <summary>U方向是否周期</summary>
        public abstract bool IsPeriodicU { get; }

        /// <summary>V方向是否周期</summary>
        public abstract bool IsPeriodicV { get; }

        /// <summary>U方向跨度数</summary>
        public virtual int SpanCountU => 1;

        /// <summary>V方向跨度数</summary>
        public virtual int SpanCountV => 1;

        /// <summary>曲面类型</summary>
        public abstract SurfaceType SurfaceType { get; }

        public override bool IsDeformable => true;
        public override bool HasBrepForm => true;

        /// <summary>曲面面积</summary>
        public abstract double Area { get; }

        /// <summary>
        /// 计算曲面在参数(u,v)处的点
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>曲面上的点</returns>
        public abstract Point3d PointAt(double u, double v);

        /// <summary>
        /// 计算曲面在参数(u,v)处的法向量
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>单位法向量</returns>
        public abstract Vector3d NormalAt(double u, double v);

        /// <summary>
        /// 计算曲面在参数(u,v)处U方向的切向量
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>U方向切向量</returns>
        public Vector3d TangentAtU(double u, double v) => DerivativeAt(u, v, 1, 0);

        /// <summary>
        /// 计算曲面在参数(u,v)处V方向的切向量
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>V方向切向量</returns>
        public Vector3d TangentAtV(double u, double v) => DerivativeAt(u, v, 0, 1);

        /// <summary>
        /// 计算曲面在参数(u,v)处的曲率
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>曲率向量</returns>
        public virtual Vector3d CurvatureAt(double u, double v)
        {
            var d2 = DerivativeAt(u, v, 2, 0);
            var d1 = DerivativeAt(u, v, 1, 0);
            double len1 = d1.Length;
            if (len1 < GeometryMath.Epsilon) return Vector3d.Zero;
            return d2 / (len1 * len1);
        }

        /// <summary>
        /// 计算曲面在参数(u,v)处的高斯曲率
        /// 高斯曲率 K = κ₁·κ₂，反映曲面的内蕴弯曲程度
        /// K > 0: 椭圆点(凸/凹), K = 0: 抛物点, K < 0: 双曲点(鞍点)
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>高斯曲率值</returns>
        public virtual double GaussianCurvatureAt(double u, double v)
        {
            var Su = DerivativeAt(u, v, 1, 0);
            var Sv = DerivativeAt(u, v, 0, 1);
            var Suu = DerivativeAt(u, v, 2, 0);
            var Svv = DerivativeAt(u, v, 0, 2);
            var Suv = DerivativeAt(u, v, 1, 1);

            double E = Vector3d.DotProduct(Su, Su);
            double F = Vector3d.DotProduct(Su, Sv);
            double G = Vector3d.DotProduct(Sv, Sv);

            Vector3d normal = Vector3d.CrossProduct(Su, Sv);
            normal.Unitize();

            double L = Vector3d.DotProduct(Suu, normal);
            double M = Vector3d.DotProduct(Suv, normal);
            double N_coeff = Vector3d.DotProduct(Svv, normal);

            double denom = E * G - F * F;
            if (Math.Abs(denom) < 1e-30) return 0.0;
            return (L * N_coeff - M * M) / denom;
        }

        /// <summary>
        /// 计算曲面在参数(u,v)处的平均曲率
        /// 平均曲率 H = (κ₁ + κ₂) / 2，反映曲面的外蕴弯曲程度
        /// H = 0: 极小曲面, H ≠ 0: 非极小曲面
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>平均曲率值</returns>
        public virtual double MeanCurvatureAt(double u, double v)
        {
            var Su = DerivativeAt(u, v, 1, 0);
            var Sv = DerivativeAt(u, v, 0, 1);
            var Suu = DerivativeAt(u, v, 2, 0);
            var Svv = DerivativeAt(u, v, 0, 2);
            var Suv = DerivativeAt(u, v, 1, 1);

            double E = Vector3d.DotProduct(Su, Su);
            double F = Vector3d.DotProduct(Su, Sv);
            double G = Vector3d.DotProduct(Sv, Sv);

            Vector3d normal = Vector3d.CrossProduct(Su, Sv);
            normal.Unitize();

            double L = Vector3d.DotProduct(Suu, normal);
            double M = Vector3d.DotProduct(Suv, normal);
            double N_coeff = Vector3d.DotProduct(Svv, normal);

            double denom = E * G - F * F;
            if (Math.Abs(denom) < 1e-30) return 0.0;
            return (E * N_coeff + G * L - 2.0 * F * M) / (2.0 * denom);
        }

        /// <summary>
        /// 计算曲面在参数(u,v)处的主曲率
        /// 主曲率是法曲率的极值，κ₁ ≥ κ₂
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <param name="kappa1">最大主曲率</param>
        /// <param name="kappa2">最小主曲率</param>
        public virtual void PrincipalCurvaturesAt(double u, double v, out double kappa1, out double kappa2)
        {
            double K = GaussianCurvatureAt(u, v);
            double H = MeanCurvatureAt(u, v);
            double discriminant = H * H - K;
            if (discriminant < 0) discriminant = 0;
            double sqrtDisc = Math.Sqrt(discriminant);
            kappa1 = H + sqrtDisc;
            kappa2 = H - sqrtDisc;
        }

        /// <summary>
        /// 计算曲面在参数(u,v)处的偏导数
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <param name="derivativeOrderU">U方向导数阶数</param>
        /// <param name="derivativeOrderV">V方向导数阶数</param>
        /// <returns>导数向量</returns>
        public abstract Vector3d DerivativeAt(double u, double v, int derivativeOrderU, int derivativeOrderV);

        /// <summary>
        /// 设置U方向参数域
        /// </summary>
        /// <param name="domain">U方向参数域</param>
        /// <returns>是否成功</returns>
        public virtual bool SetDomainU(Interval domain) { _domainU = domain; return true; }

        /// <summary>
        /// 设置V方向参数域
        /// </summary>
        /// <param name="domain">V方向参数域</param>
        /// <returns>是否成功</returns>
        public virtual bool SetDomainV(Interval domain) { _domainV = domain; return true; }

        /// <summary>
        /// 提取等参曲线
        /// </summary>
        /// <param name="parameter">参数值</param>
        /// <param name="direction">方向（0=U方向，1=V方向）</param>
        /// <returns>等参曲线</returns>
        public virtual Curve IsoCurve(double parameter, int direction)
        {
            var nurbsSurface = ToNurbsSurface();
            return nurbsSurface?.ExtractIsoCurve(parameter, direction) ?? throw new InvalidOperationException("无法提取等参曲线");
        }

        /// <summary>
        /// 提取U方向等参曲线
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <returns>等参曲线</returns>
        public virtual Curve IsoCurveU(double u) => IsoCurve(u, 0);

        /// <summary>
        /// 提取V方向等参曲线
        /// </summary>
        /// <param name="v">V参数值</param>
        /// <returns>等参曲线</returns>
        public virtual Curve IsoCurveV(double v) => IsoCurve(v, 1);

        /// <summary>
        /// 反转U方向
        /// </summary>
        /// <returns>是否成功</returns>
        public virtual bool ReverseU() { _domainU = new Interval(_domainU.T1, _domainU.T0); return true; }

        /// <summary>
        /// 反转V方向
        /// </summary>
        /// <returns>是否成功</returns>
        public virtual bool ReverseV() { _domainV = new Interval(_domainV.T1, _domainV.T0); return true; }

        /// <summary>
        /// 反转曲面（反转U方向）
        /// </summary>
        /// <returns>反转后的曲面</returns>
        public virtual Surface Reverse() { ReverseU(); return this; }

        /// <summary>
        /// 转置曲面（交换U和V方向）
        /// </summary>
        /// <returns>是否成功</returns>
        public virtual bool Transpose() { (_domainU, _domainV) = (_domainV, _domainU); return true; }

        /// <summary>
        /// 转换为NURBS曲面
        /// </summary>
        /// <returns>NURBS曲面</returns>
        public abstract NurbsSurface ToNurbsSurface();

        /// <summary>
        /// 深拷贝曲面
        /// </summary>
        /// <returns>复制的曲面</returns>
        public virtual Surface DuplicateSurface() => (Surface)Duplicate();

        public override BoundingBox GetBoundingBox(bool accurate)
        {
            const int samples = 16;
            var points = new List<Point3d>();
            for (int i = 0; i <= samples; i++)
                for (int j = 0; j <= samples; j++)
                    points.Add(PointAt(_domainU.ParameterAt((double)i / samples), _domainV.ParameterAt((double)j / samples)));
            return new BoundingBox(points.ToArray().AsSpan());
        }

        public override bool Transform(Transform xform)
        {
            if (!xform.IsValid) return false;
            OnTransform(xform);
            return true;
        }

        /// <summary>
        /// 变换操作的虚方法，派生类可重写
        /// </summary>
        /// <param name="xform">变换矩阵</param>
        protected virtual void OnTransform(Transform xform) { }

        /// <summary>
        /// 在曲面上查找距离给定点最近的参数(u,v)
        /// 基类提供默认实现：均匀采样获取初始猜测 + 牛顿迭代精化
        /// </summary>
        /// <param name="point">目标点</param>
        /// <param name="u">输出U参数</param>
        /// <param name="v">输出V参数</param>
        /// <param name="tolerance">容差</param>
        /// <returns>是否找到最近点</returns>
        public virtual bool ClosestPointTo(Point3d point, out double u, out double v, double tolerance)
        {
            u = (_domainU.T0 + _domainU.T1) * 0.5;
            v = (_domainV.T0 + _domainV.T1) * 0.5;

            // 多起点策略：在UV域均匀采样5x5=25个起点，分别做牛顿迭代，取最优结果
            const int multiSampleU = 5, multiSampleV = 5;
            double bestU = u, bestV = v;
            double bestObj = double.MaxValue;

            for (int mi = 0; mi <= multiSampleU; mi++)
            {
                for (int mj = 0; mj <= multiSampleV; mj++)
                {
                    double startU = _domainU.T0 + (_domainU.T1 - _domainU.T0) * mi / multiSampleU;
                    double startV = _domainV.T0 + (_domainV.T1 - _domainV.T0) * mj / multiSampleV;

                    // 从当前起点执行牛顿迭代
                    NewtonRefine(point, ref startU, ref startV, tolerance, out double objValue);

                    if (objValue < bestObj)
                    {
                        bestObj = objValue;
                        bestU = startU;
                        bestV = startV;
                    }
                }
            }

            u = bestU;
            v = bestV;
            return true;
        }

        /// <summary>
        /// 牛顿迭代精化最近点参数
        /// </summary>
        private void NewtonRefine(Point3d point, ref double u, ref double v, double tolerance, out double objValue)
        {
            objValue = double.MaxValue;

            double domainULength = _domainU.Length;
            double domainVLength = _domainV.Length;
            double maxStepU = domainULength * 0.25;
            double maxStepV = domainVLength * 0.25;
            double relativeTolerance = Math.Max(GeometryMath.Epsilon, GeometryMath.Epsilon * Math.Max(domainULength, domainVLength));

            for (int iter = 0; iter < 30; iter++)
            {
                Point3d S = PointAt(u, v);
                Vector3d diff = S - point;
                Vector3d Su = DerivativeAt(u, v, 1, 0);
                Vector3d Sv = DerivativeAt(u, v, 0, 1);
                Vector3d Suu = DerivativeAt(u, v, 2, 0);
                Vector3d Svv = DerivativeAt(u, v, 0, 2);
                Vector3d Suv = DerivativeAt(u, v, 1, 1);

                double f = Vector3d.DotProduct(Su, diff);
                double g = Vector3d.DotProduct(Sv, diff);

                if (Math.Sqrt(f * f + g * g) < tolerance)
                {
                    objValue = diff.SquareLength;
                    return;
                }

                double a11 = Vector3d.DotProduct(Su, Su) + Vector3d.DotProduct(Suu, diff);
                double a12 = Vector3d.DotProduct(Su, Sv) + Vector3d.DotProduct(Suv, diff);
                double a22 = Vector3d.DotProduct(Sv, Sv) + Vector3d.DotProduct(Svv, diff);

                double det = a11 * a22 - a12 * a12;
                if (Math.Abs(det) < 1e-20)
                {
                    objValue = diff.SquareLength;
                    return;
                }

                double du = (g * a12 - f * a22) / det;
                double dv = (f * a12 - g * a11) / det;

                double damping = 1.0;
                if (Math.Abs(du) > maxStepU) damping = Math.Min(damping, maxStepU / Math.Abs(du));
                if (Math.Abs(dv) > maxStepV) damping = Math.Min(damping, maxStepV / Math.Abs(dv));

                du *= damping;
                dv *= damping;

                double newU = u + du;
                double newV = v + dv;

                // 归一化参数域[0,1]边界钳位，防止迭代发散
                newU = Math.Clamp(newU, 0, 1);
                newV = Math.Clamp(newV, 0, 1);

                newU = Math.Clamp(newU, _domainU.T0, _domainU.T1);
                newV = Math.Clamp(newV, _domainV.T0, _domainV.T1);

                if (Math.Abs(newU - u) < relativeTolerance && Math.Abs(newV - v) < relativeTolerance)
                {
                    objValue = diff.SquareLength;
                    return;
                }

                u = newU;
                v = newV;
            }

            // 迭代结束，计算最终目标函数值
            {
                Point3d S = PointAt(u, v);
                Vector3d diff = S - point;
                objValue = diff.SquareLength;
            }
        }

        /// <summary>
        /// 分裂曲面
        /// </summary>
        /// <param name="parameter">分裂参数</param>
        /// <param name="direction">0=U方向, 1=V方向</param>
        /// <returns>分裂后的两个曲面，失败返回null</returns>
        public virtual NurbsSurface[]? Split(double parameter, int direction)
        {
            var nurbsSurface = ToNurbsSurface();
            if (nurbsSurface == null) return null;
            return nurbsSurface.Split(parameter, direction);
        }

        /// <summary>
        /// 修剪曲面到指定UV参数域
        /// </summary>
        /// <param name="uDomain">U方向目标参数域</param>
        /// <param name="vDomain">V方向目标参数域</param>
        /// <returns>修剪后的曲面，失败返回null</returns>
        public virtual Surface? Trim(Interval uDomain, Interval vDomain)
        {
            if (!uDomain.IsValid || !vDomain.IsValid) return null;
            var nurbsSurface = ToNurbsSurface();
            if (nurbsSurface == null) return null;
            return nurbsSurface.Trim(uDomain, vDomain);
        }

        /// <summary>
        /// 延伸曲面
        /// </summary>
        /// <param name="direction">延伸方向（0=U方向，1=V方向）</param>
        /// <param name="length">延伸长度</param>
        /// <param name="smooth">是否平滑延伸</param>
        /// <returns>延伸后的曲面，失败返回null</returns>
        public virtual Surface? Extend(int direction, double length, bool smooth = true)
        {
            if (length <= 0) return DuplicateSurface();
            var nurbsSurface = ToNurbsSurface();
            if (nurbsSurface == null) return null;
            return nurbsSurface.Extend(direction, length, smooth);
        }

        /// <summary>
        /// 沿法线方向偏移曲面
        /// 对标 RhinoCommon Surface.Offset 和 OCCT BRepOffsetAPI_MakeOffsetShape
        /// 默认实现：将曲面转为NurbsSurface后沿控制点法线偏移
        /// </summary>
        /// <param name="distance">偏移距离（正值为法线方向，负值为反方向）</param>
        /// <param name="tolerance">拟合容差</param>
        /// <returns>偏移后的曲面，失败返回null</returns>
        public virtual Surface? Offset(double distance, double tolerance = 1e-6)
        {
            // 默认实现：转为NURBS后偏移
            var nurbs = ToNurbsSurface();
            if (nurbs is null) return null;
            return OffsetNurbsSurface(nurbs, distance, tolerance);
        }

        /// <summary>
        /// NURBS曲面偏移核心算法
        /// 沿控制点法线方向偏移控制点网格
        /// 参考 OCCT BRepOffsetAPI 和 RhinoCommon OffsetSurface 实现
        /// </summary>
        private static NurbsSurface? OffsetNurbsSurface(NurbsSurface nurbs, double distance, double tolerance)
        {
            // 深拷贝NURBS曲面
            var offset = nurbs.Duplicate() as NurbsSurface;
            if (offset is null) return null;

            int uCount = offset.ControlPointCountU;
            int vCount = offset.ControlPointCountV;

            // 对每个控制点，计算曲面法线并沿法线方向偏移
            for (int i = 0; i < uCount; i++)
            {
                for (int j = 0; j < vCount; j++)
                {
                    Point3d cv = offset.GetControlPoint(i, j).Location;

                    // 计算该控制点对应的参数值
                    double u = nurbs.DomainU.T0 + (nurbs.DomainU.T1 - nurbs.DomainU.T0) * i / Math.Max(1, uCount - 1);
                    double v = nurbs.DomainV.T0 + (nurbs.DomainV.T1 - nurbs.DomainV.T0) * j / Math.Max(1, vCount - 1);

                    // 计算曲面法线
                    Vector3d normal = nurbs.NormalAt(u, v);
                    if (!normal.Unitize())
                    {
                        // 法线无法单位化（退化点），使用相邻点的法线估计
                        normal = EstimateNormalAt(nurbs, u, v);
                        if (!normal.Unitize()) continue;
                    }

                    // 沿法线方向偏移控制点
                    Point3d offsetCv = cv + normal * distance;
                    double w = offset.GetControlPoint(i, j).Weight;
                    offset.SetControlPoint(i, j, new ControlPoint(offsetCv, w));
                }
            }

            return offset;
        }

        /// <summary>
        /// 估计退化点处的法线方向
        /// 使用相邻参数点的法线加权平均
        /// </summary>
        private static Vector3d EstimateNormalAt(NurbsSurface nurbs, double u, double v)
        {
            var normals = new List<Vector3d>();
            double du = (nurbs.DomainU.T1 - nurbs.DomainU.T0) * 0.01;
            double dv = (nurbs.DomainV.T1 - nurbs.DomainV.T0) * 0.01;

            double[][] offsets = [[du, 0], [-du, 0], [0, dv], [0, -dv], [du, dv], [-du, -dv]];

            foreach (var off in offsets)
            {
                double nu = u + off[0];
                double nv = v + off[1];
                if (nu >= nurbs.DomainU.T0 && nu <= nurbs.DomainU.T1 &&
                    nv >= nurbs.DomainV.T0 && nv <= nurbs.DomainV.T1)
                {
                    Vector3d n = nurbs.NormalAt(nu, nv);
                    if (n.Unitize())
                        normals.Add(n);
                }
            }

            if (normals.Count == 0) return Vector3d.Unset;

            // 加权平均法线（距离越近权重越大）
            Vector3d avg = Vector3d.Zero;
            foreach (var n in normals)
                avg += n;
            return avg;
        }

        /// <summary>
        /// 判断曲面是否为平面
        /// </summary>
        public virtual bool IsPlanar => false;

        /// <summary>
        /// 尝试获取平面参数
        /// </summary>
        /// <param name="plane">输出平面</param>
        /// <param name="tolerance">容差</param>
        /// <returns>是否成功</returns>
        public virtual bool TryGetPlane(out Plane plane, double tolerance = 1e-6)
        {
            plane = default;
            return false;
        }

        /// <summary>
        /// 判断曲面是否为球面
        /// </summary>
        public virtual bool IsSphere => false;

        /// <summary>
        /// 判断曲面是否为圆柱面
        /// </summary>
        public virtual bool IsCylinder => false;

        /// <summary>
        /// 判断曲面是否为圆锥面
        /// </summary>
        public virtual bool IsCone => false;

        /// <summary>
        /// 判断曲面是否为圆环面
        /// </summary>
        public virtual bool IsTorus => false;

        /// <summary>
        /// 尝试获取球面参数
        /// </summary>
        /// <returns>成功返回球面参数，失败返回错误信息</returns>
        public virtual Result<Sphere> TryGetSphere() =>
            Result<Sphere>.Failure("GEOMETRY_NOT_SPHERE", "该曲面不是球面", "Surface");

        /// <summary>
        /// 尝试获取圆柱面参数
        /// </summary>
        /// <returns>成功返回圆柱面参数，失败返回错误信息</returns>
        public virtual Result<Cylinder> TryGetCylinder() =>
            Result<Cylinder>.Failure("GEOMETRY_NOT_CYLINDER", "该曲面不是圆柱面", "Surface");

        /// <summary>
        /// 尝试获取圆锥面参数
        /// </summary>
        /// <returns>成功返回圆锥面参数，失败返回错误信息</returns>
        public virtual Result<Cone> TryGetCone() =>
            Result<Cone>.Failure("GEOMETRY_NOT_CONE", "该曲面不是圆锥面", "Surface");

        /// <summary>
        /// 尝试获取圆环面参数
        /// </summary>
        /// <returns>成功返回圆环面参数，失败返回错误信息</returns>
        public virtual Result<Torus> TryGetTorus() =>
            Result<Torus>.Failure("GEOMETRY_NOT_TORUS", "该曲面不是圆环面", "Surface");

        /// <summary>
        /// 尝试获取平面参数
        /// </summary>
        /// <returns>成功返回平面参数，失败返回错误信息</returns>
        public virtual Result<Plane> TryGetPlane() =>
            Result<Plane>.Failure("GEOMETRY_NOT_PLANE", "该曲面不是平面", "Surface");

        /// <summary>
        /// 将曲面转换为Brep表示
        /// 对标 Rhino.Geometry.Surface.ToBrep()
        /// 默认实现通过Brep.CreateFromSurface创建单面Brep
        /// 子类可重写此方法提供更精确的Brep表示
        /// </summary>
        /// <returns>Brep对象；转换失败返回null</returns>
        public virtual Brep? ToBrep()
        {
            return Brep.CreateFromSurface(this);
        }

        /// <summary>
        /// 重建曲面
        /// </summary>
        /// <param name="degreeU">新的U方向阶数</param>
        /// <param name="degreeV">新的V方向阶数</param>
        /// <param name="controlPointCountU">新的U方向控制点数</param>
        /// <param name="controlPointCountV">新的V方向控制点数</param>
        /// <returns>重建后的曲面</returns>
        public virtual NurbsSurface Rebuild(int degreeU, int degreeV, int controlPointCountU, int controlPointCountV)
        {
            degreeU = Math.Max(1, degreeU);
            degreeV = Math.Max(1, degreeV);
            controlPointCountU = Math.Max(degreeU + 1, controlPointCountU);
            controlPointCountV = Math.Max(degreeV + 1, controlPointCountV);

            var samplePoints = new Point3d[controlPointCountU, controlPointCountV];
            for (int i = 0; i < controlPointCountU; i++)
            {
                double u = _domainU.ParameterAt((double)i / (controlPointCountU - 1));
                for (int j = 0; j < controlPointCountV; j++)
                {
                    double v = _domainV.ParameterAt((double)j / (controlPointCountV - 1));
                    samplePoints[i, j] = PointAt(u, v);
                }
            }

            var knotsU = GeometryMath.CreateClampedUniformKnotVector(controlPointCountU, degreeU);
            var knotsV = GeometryMath.CreateClampedUniformKnotVector(controlPointCountV, degreeV);

            var controlPoints = new ControlPoint[controlPointCountU, controlPointCountV];
            for (int i = 0; i < controlPointCountU; i++)
                for (int j = 0; j < controlPointCountV; j++)
                    controlPoints[i, j] = new ControlPoint(samplePoints[i, j]);

            var result = new NurbsSurface(degreeU, degreeV, knotsU, knotsV, controlPoints);
            result.DomainU = new Interval(_domainU.T0, _domainU.T1);
            result.DomainV = new Interval(_domainV.T0, _domainV.T1);
            return result;
        }

        /// <summary>
        /// 在曲面上查找距离给定点最近的点
        /// </summary>
        /// <param name="testPoint">测试点</param>
        /// <param name="tolerance">容差</param>
        /// <returns>曲面上最近的点</returns>
        public Point3d ClosestPoint(Point3d testPoint, double tolerance)
        {
            if (ClosestPointTo(testPoint, out double u, out double v, tolerance))
                return PointAt(u, v);
            return PointAt(_domainU.Mid, _domainV.Mid);
        }
    }
}
