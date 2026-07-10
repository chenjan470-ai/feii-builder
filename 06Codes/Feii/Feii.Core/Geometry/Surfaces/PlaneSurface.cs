using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Surfaces
{
    /// <summary>
    /// 平面曲面
    /// 对标 Rhino.Geometry.PlaneSurface
    /// 由平面和UV方向范围定义的矩形平面区域
    /// </summary>
    public class PlaneSurface : Surface
    {
        private Plane _plane;

        /// <summary>底面平面</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        /// <summary>U方向范围</summary>
        public Interval ExtentsU => DomainU;

        /// <summary>V方向范围</summary>
        public Interval ExtentsV => DomainV;

        public override int DegreeU => 1;
        public override int DegreeV => 1;
        public override bool IsClosedU => false;
        public override bool IsClosedV => false;
        public override bool IsPeriodicU => false;
        public override bool IsPeriodicV => false;
        public override SurfaceType SurfaceType => SurfaceType.PlaneSurface;
        public override double Area => DomainU.Length * DomainV.Length;

        public override bool IsSphere => false;
        public override bool IsCylinder => false;
        public override bool IsCone => false;
        public override bool IsTorus => false;

        /// <summary>
        /// 从平面和UV参数域构造平面曲面
        /// </summary>
        /// <param name="plane">底面平面</param>
        /// <param name="uDomain">U方向参数域</param>
        /// <param name="vDomain">V方向参数域</param>
        public PlaneSurface(Plane plane, Interval uDomain, Interval vDomain)
        {
            _plane = plane;
            DomainU = uDomain;
            DomainV = vDomain;
        }

        /// <summary>
        /// 计算平面曲面上参数(u,v)处的点
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>曲面上的点</returns>
        public override Point3d PointAt(double u, double v) => _plane.PointAt(u, v);

        /// <summary>
        /// 计算平面曲面上参数(u,v)处的法向量
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>平面法向量</returns>
        public override Vector3d NormalAt(double u, double v) => _plane.ZAxis;

        public override Vector3d DerivativeAt(double u, double v, int derivativeOrderU, int derivativeOrderV)
        {
            if (derivativeOrderU == 0 && derivativeOrderV == 0) return new Vector3d(PointAt(u, v));
            if (derivativeOrderU == 1 && derivativeOrderV == 0) return _plane.XAxis;
            if (derivativeOrderU == 0 && derivativeOrderV == 1) return _plane.YAxis;
            return Vector3d.Zero;
        }

        public override bool Transform(Transform xform) { _plane.Transform(xform); return true; }

        public override NurbsSurface ToNurbsSurface() =>
            NurbsSurface.CreateFromPlane(_plane, DomainU, DomainV);

        public override GeometryBase Duplicate() =>
            new PlaneSurface(_plane, DomainU, DomainV);

        /// <summary>
        /// 平面偏移：沿法线方向平移平面
        /// 精确实现，无需NURBS近似
        /// </summary>
        public override Surface? Offset(double distance, double tolerance = 1e-6)
        {
            // 平面偏移是精确操作：沿法线方向平移
            var offsetOrigin = _plane.Origin + _plane.ZAxis * distance;
            return new PlaneSurface(new Plane(offsetOrigin, _plane.XAxis, _plane.YAxis, _plane.ZAxis),
                DomainU, DomainV);
        }

        /// <summary>
        /// 尝试获取平面参数
        /// </summary>
        /// <returns>成功返回平面参数</returns>
        public override Result<Plane> TryGetPlane() => Result<Plane>.Success(_plane);
    }
}
