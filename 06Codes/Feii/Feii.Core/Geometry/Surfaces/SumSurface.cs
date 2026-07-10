using Feii.Core.Geometry.Curves;

namespace Feii.Core.Geometry.Surfaces
{
    /// <summary>
    /// 和曲面
    /// 对标 Rhino.Geometry.SumSurface
    /// 通过两条曲线的和运算生成的曲面
    /// S(u,v) = CurveA(u) + Direction * CurveB(v)
    /// </summary>
    /// <remarks>
    /// 从两条曲线和方向向量构造和曲面
    /// </remarks>
    /// <param name="curveA">第一条曲线</param>
    /// <param name="curveB">第二条曲线</param>
    /// <param name="direction">方向向量</param>
    public class SumSurface(Curves.Curve curveA, Curves.Curve curveB, Vector3d direction) : Surface
    {
        private Curves.Curve _curveA = curveA;
        private Curves.Curve _curveB = curveB;
        private Vector3d _direction = direction;

        /// <summary>第一条曲线</summary>
        public Curves.Curve CurveA { get => _curveA; set => _curveA = value; }

        /// <summary>第二条曲线</summary>
        public Curves.Curve CurveB { get => _curveB; set => _curveB = value; }

        public override int DegreeU => (_curveA as NurbsCurve)?.Degree ?? 1;
        public override int DegreeV => (_curveB as NurbsCurve)?.Degree ?? 1;
        public override bool IsClosedU => _curveA?.IsClosed ?? false;
        public override bool IsClosedV => _curveB?.IsClosed ?? false;
        public override bool IsPeriodicU => _curveA?.IsPeriodic ?? false;
        public override bool IsPeriodicV => _curveB?.IsPeriodic ?? false;
        public override SurfaceType SurfaceType => SurfaceType.SumSurface;

        public override double Area
        {
            get
            {
                if (_curveA == null || _curveB == null) return 0;
                return _curveA.Length * _curveB.Length;
            }
        }

        /// <summary>
        /// 创建和曲面
        /// </summary>
        /// <param name="curveA">第一条曲线</param>
        /// <param name="curveB">第二条曲线</param>
        /// <param name="direction">方向向量</param>
        /// <returns>和曲面</returns>
        public static SumSurface Create(Curves.Curve curveA, Curves.Curve curveB, Vector3d direction) =>
            new(curveA, curveB, direction);

        /// <summary>
        /// 计算和曲面上参数(u,v)处的点
        /// </summary>
        /// <param name="u">U参数值（对应CurveA）</param>
        /// <param name="v">V参数值（对应CurveB）</param>
        /// <returns>曲面上的点</returns>
        public override Point3d PointAt(double u, double v)
        {
            if (_curveA == null || _curveB == null) return Point3d.Unset;
            Point3d ptA = _curveA.PointAt(u);
            Point3d ptB = _curveB.PointAt(v);
            return ptA + new Vector3d(ptB.X * _direction.X, ptB.Y * _direction.Y, ptB.Z * _direction.Z);
        }

        /// <summary>
        /// 计算和曲面上参数(u,v)处的法向量
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>单位法向量</returns>
        public override Vector3d NormalAt(double u, double v)
        {
            if (_curveA == null || _curveB == null) return Vector3d.Unset;
            Vector3d derivA = _curveA.TangentAt(u);
            Vector3d derivB = _curveB.TangentAt(v);
            Vector3d normal = Vector3d.CrossProduct(derivA, derivB);
            normal.Unitize();
            return normal;
        }

        public override Vector3d DerivativeAt(double u, double v, int derivativeOrderU, int derivativeOrderV)
        {
            if (_curveA == null || _curveB == null) return Vector3d.Unset;
            if (derivativeOrderU > 0 && derivativeOrderV == 0)
            {
                var derivs = _curveA.DerivativesAt(u, derivativeOrderU);
                return derivs.Length > derivativeOrderU ? derivs[derivativeOrderU] : Vector3d.Zero;
            }
            else if (derivativeOrderU == 0 && derivativeOrderV > 0)
            {
                var derivs = _curveB.DerivativesAt(v, derivativeOrderV);
                var derivB = derivs.Length > derivativeOrderV ? derivs[derivativeOrderV] : Vector3d.Zero;
                return new Vector3d(derivB.X * _direction.X, derivB.Y * _direction.Y, derivB.Z * _direction.Z);
            }
            return Vector3d.Zero;
        }

        public override NurbsSurface ToNurbsSurface()
        {
            if (_curveA == null || _curveB == null) return new NurbsSurface(1, 1, 2, 2);
            var nurbsA = _curveA.ToNurbsCurve();
            var nurbsB = _curveB.ToNurbsCurve();
            if (nurbsA == null || nurbsB == null) return new NurbsSurface(1, 1, 2, 2);

            int degreeU = nurbsA.Degree;
            int degreeV = nurbsB.Degree;
            int cvCountU = nurbsA.ControlPointCount;
            int cvCountV = nurbsB.ControlPointCount;
            var surface = new NurbsSurface(degreeU, degreeV, cvCountU, cvCountV);

            for (int i = 0; i < cvCountU; i++)
            {
                Point3d ptA = nurbsA.ControlPointLocation(i);
                for (int j = 0; j < cvCountV; j++)
                {
                    Point3d ptB = nurbsB.ControlPointLocation(j);
                    Point3d sumPt = ptA + new Vector3d(ptB.X * _direction.X, ptB.Y * _direction.Y, ptB.Z * _direction.Z);
                    surface.SetControlPoint(i, j, new ControlPoint(sumPt));
                }
            }

            for (int i = 0; i < nurbsA.Knots.Count && i < surface.KnotsU.Count; i++)
                surface.KnotsU[i] = nurbsA.Knots[i];
            for (int j = 0; j < nurbsB.Knots.Count && j < surface.KnotsV.Count; j++)
                surface.KnotsV[j] = nurbsB.Knots[j];

            return surface;
        }

        public override GeometryBase Duplicate() =>
            new SumSurface((Curves.Curve)_curveA!.Duplicate()!, (Curves.Curve)_curveB!.Duplicate()!, _direction);

        protected override void OnTransform(Transform xform)
        {
            _curveA?.Transform(xform);
            _curveB?.Transform(xform);
            _direction.Transform(xform);
        }
    }
}
