using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Breps;

namespace Feii.Core.Geometry.Surfaces
{
    /// <summary>
    /// 挤出体
    /// 对标 Rhino.Geometry.Extrusion
    /// 由截面曲线沿方向挤出生成的曲面
    /// </summary>
    public class Extrusion : Surface
    {
        private Curves.Curve _profileCurve;
        private Vector3d _direction;
        private double _height;
        private bool _isCapped;

        public override ObjectType ObjectType => ObjectType.Extrusion;

        /// <summary>截面曲线</summary>
        public Curves.Curve ProfileCurve { get => _profileCurve; set => _profileCurve = value; }

        /// <summary>挤出方向</summary>
        public Vector3d Direction { get => _direction; set => _direction = value; }

        /// <summary>挤出高度</summary>
        public double Height { get => _height; set => _height = value; }

        /// <summary>是否有端盖</summary>
        public bool IsCapped { get => _isCapped; set => _isCapped = value; }

        public override int DegreeU => (_profileCurve as NurbsCurve)?.Degree ?? 1;
        public override int DegreeV => 1;
        public override bool IsClosedU => _profileCurve?.IsClosed ?? false;
        public override bool IsClosedV => false;
        public override bool IsPeriodicU => _profileCurve?.IsPeriodic ?? false;
        public override bool IsPeriodicV => false;
        public override SurfaceType SurfaceType => SurfaceType.Extrusion;

        public override double Area
        {
            get
            {
                if (_profileCurve == null) return 0;
                double sideArea = _profileCurve.Length * _height;
                return sideArea;
            }
        }

        /// <summary>
        /// 从截面曲线、方向和高度构造挤出体
        /// </summary>
        /// <param name="profileCurve">截面曲线</param>
        /// <param name="direction">挤出方向</param>
        /// <param name="height">挤出高度</param>
        /// <param name="isCapped">是否有端盖</param>
        public Extrusion(Curves.Curve profileCurve, Vector3d direction, double height, bool isCapped = false)
        {
            _profileCurve = profileCurve;
            _direction = direction;
            _height = height;
            _isCapped = isCapped;
        }

        /// <summary>
        /// 计算挤出体上参数(u,v)处的点
        /// </summary>
        /// <param name="u">截面曲线参数</param>
        /// <param name="v">挤出参数（0=底部，1=顶部）</param>
        /// <returns>曲面上的点</returns>
        public override Point3d PointAt(double u, double v)
        {
            if (_profileCurve == null) return Point3d.Unset;
            Point3d profilePoint = _profileCurve.PointAt(u);
            Vector3d offset = _direction * (_height * v);
            return profilePoint + offset;
        }

        /// <summary>
        /// 计算挤出体上参数(u,v)处的法向量
        /// </summary>
        /// <param name="u">截面曲线参数</param>
        /// <param name="v">挤出参数</param>
        /// <returns>单位法向量</returns>
        public override Vector3d NormalAt(double u, double v)
        {
            if (_profileCurve == null) return Vector3d.Unset;
            Vector3d tangent = _profileCurve.TangentAt(u);
            Vector3d normal = Vector3d.CrossProduct(tangent, _direction);
            normal.Unitize();
            return normal;
        }

        public override Vector3d DerivativeAt(double u, double v, int derivativeOrderU, int derivativeOrderV)
        {
            if (_profileCurve == null) return Vector3d.Unset;
            if (derivativeOrderU == 0 && derivativeOrderV == 0) return new Vector3d(PointAt(u, v));
            if (derivativeOrderU > 0 && derivativeOrderV == 0)
            {
                var derivs = _profileCurve.DerivativesAt(u, derivativeOrderU);
                return derivs.Length > derivativeOrderU ? derivs[derivativeOrderU] : Vector3d.Zero;
            }
            if (derivativeOrderU == 0 && derivativeOrderV == 1) return _direction * _height;
            return Vector3d.Zero;
        }

        /// <summary>
        /// 转换为Brep表示
        /// 将挤出体的侧面和端盖转换为Brep面
        /// </summary>
        /// <returns>Brep对象</returns>
        public override Brep? ToBrep()
        {
            if (_profileCurve == null || !_profileCurve.IsValid || Math.Abs(_height) < Precision.ZeroTolerance)
                return null;

            var brep = new Brep();

            var sideSurface = ToNurbsSurface();
            if (sideSurface == null || !sideSurface.IsValid)
                return null;

            var sideFace = brep.AddFace(sideSurface);
            if (sideFace == null)
                return null;

            var domainU = sideSurface.DomainU;
            var domainV = sideSurface.DomainV;

            var loop = brep.AddLoop(sideFace.FaceIndex);
            if (loop == null)
                return null;
            loop.LoopType = BrepLoopType.Outer;

            var bottomCurve = GetProfileCurve(0.0);
            var topCurve = GetProfileCurve(1.0);

            if (bottomCurve != null && topCurve != null)
            {
                var bottomNurbs = bottomCurve.ToNurbsCurve();
                var topNurbs = topCurve.ToNurbsCurve();

                if (bottomNurbs != null)
                {
                    var bottomEdge = brep.AddEdge(bottomNurbs, -1, -1, domainU);
                    if (bottomEdge != null)
                    {
                        var bottomTrim = brep.AddTrim(bottomEdge.EdgeIndex, loop.LoopIndex, null, true);
                    }
                }

                if (topNurbs != null)
                {
                    var topEdge = brep.AddEdge(topNurbs, -1, -1, domainU);
                    if (topEdge != null)
                    {
                        var topTrim = brep.AddTrim(topEdge.EdgeIndex, loop.LoopIndex, null, false);
                    }
                }

                if (!_profileCurve.IsClosed)
                {
                    var startPt = _profileCurve.PointAtStart;
                    var endPt = _profileCurve.PointAtEnd;
                    var topStartPt = startPt + _direction * _height;
                    var topEndPt = endPt + _direction * _height;

                    var leftCurve = CreateLineNurbsCurve(startPt, topStartPt);
                    var rightCurve = CreateLineNurbsCurve(endPt, topEndPt);

                    if (leftCurve != null)
                    {
                        var leftEdge = brep.AddEdge(leftCurve, -1, -1, domainV);
                        if (leftEdge != null)
                        {
                            var leftTrim = brep.AddTrim(leftEdge.EdgeIndex, loop.LoopIndex, null, false);
                        }
                    }

                    if (rightCurve != null)
                    {
                        var rightEdge = brep.AddEdge(rightCurve, -1, -1, domainV);
                        if (rightEdge != null)
                        {
                            var rightTrim = brep.AddTrim(rightEdge.EdgeIndex, loop.LoopIndex, null, true);
                        }
                    }
                }
            }

            if (_isCapped && _profileCurve.IsClosed)
            {
                AddCapFace(brep, 0.0, false);
                AddCapFace(brep, 1.0, true);
            }

            return brep.Faces.Count > 0 ? brep : null;
        }

        private void AddCapFace(Brep brep, double v, bool flipNormal)
        {
            var capCurve = GetProfileCurve(v);
            if (capCurve == null) return;

            var capNurbs = capCurve.ToNurbsCurve();
            if (capNurbs == null) return;

            var capSurface = CreatePlanarSurface(capNurbs);
            if (capSurface == null) return;

            var capFace = brep.AddFace(capSurface);
            if (capFace == null) return;

            var capLoop = brep.AddLoop(capFace.FaceIndex);
            if (capLoop == null) return;
            capLoop.LoopType = BrepLoopType.Outer;

            var capEdge = brep.AddEdge(capNurbs, -1, -1, capNurbs.Domain);
            if (capEdge != null)
            {
                brep.AddTrim(capEdge.EdgeIndex, capLoop.LoopIndex, null, flipNormal);
            }
        }

        private static NurbsSurface? CreatePlanarSurface(NurbsCurve boundary)
        {
            if (boundary == null || !boundary.IsValid) return null;

            var pts = new List<Point3d>();
            int sampleCount = Math.Max(10, boundary.ControlPointCount * 5);
            double tMin = boundary.Domain.T0;
            double tMax = boundary.Domain.T1;
            double step = (tMax - tMin) / sampleCount;

            for (int i = 0; i <= sampleCount; i++)
            {
                pts.Add(boundary.PointAt(tMin + i * step));
            }

            var centroid = Point3d.Origin;
            foreach (var pt in pts) centroid += pt;
            centroid = new Point3d(centroid.X / pts.Count, centroid.Y / pts.Count, centroid.Z / pts.Count);

            var normal = Vector3d.ZAxis;
            if (pts.Count >= 3)
            {
                var v0 = pts[1] - pts[0];
                var v1 = pts[2] - pts[0];
                normal = Vector3d.CrossProduct(v0, v1);
                if (normal.Length > Precision.ZeroTolerance)
                    normal.Unitize();
                else
                    normal = Vector3d.ZAxis;
            }

            var plane = new Plane(centroid, normal);
            var surface = new NurbsSurface(1, 1, 2, 2);

            var p0 = pts[0];
            var p1 = pts[Math.Min(pts.Count / 3, pts.Count - 1)];
            var p2 = pts[Math.Min(2 * pts.Count / 3, pts.Count - 1)];

            surface.SetControlPoint(0, 0, new ControlPoint(p0));
            surface.SetControlPoint(1, 0, new ControlPoint(p1));
            surface.SetControlPoint(0, 1, new ControlPoint(centroid));
            surface.SetControlPoint(1, 1, new ControlPoint(p2));

            surface.KnotsU[0] = 0; surface.KnotsU[1] = 0; surface.KnotsU[2] = 1; surface.KnotsU[3] = 1;
            surface.KnotsV[0] = 0; surface.KnotsV[1] = 0; surface.KnotsV[2] = 1; surface.KnotsV[3] = 1;

            return surface;
        }

        private static NurbsCurve? CreateLineNurbsCurve(Point3d start, Point3d end)
        {
            if (!start.IsValid || !end.IsValid) return null;
            var dir = end - start;
            if (dir.Length < Precision.ZeroTolerance) return null;

            var curve = new NurbsCurve(1, 2);
            curve.ControlPoints.Add(new ControlPoint(start, 1.0));
            curve.ControlPoints.Add(new ControlPoint(end, 1.0));
            curve.Knots.Add(0.0);
            curve.Knots.Add(0.0);
            curve.Knots.Add(1.0);
            curve.Knots.Add(1.0);
            return curve;
        }

        /// <summary>
        /// 获取指定位置的截面曲线
        /// </summary>
        /// <param name="v">挤出参数（0=底部，1=顶部）</param>
        /// <returns>截面曲线</returns>
        public Curves.Curve GetProfileCurve(double v = 0.0)
        {
            if (_profileCurve == null) return _profileCurve!;
            var copy = (Curves.Curve)_profileCurve.Duplicate();
            Vector3d offset = _direction * (_height * v);
            var xform = Feii.Core.Geometry.Transform.Translation(offset);
            copy.Transform(xform);
            return copy;
        }

        public override NurbsSurface ToNurbsSurface()
        {
            if (_profileCurve == null) return new NurbsSurface(1, 1, 2, 2);
            var nurbsCurve = _profileCurve.ToNurbsCurve();
            if (nurbsCurve == null) return new NurbsSurface(1, 1, 2, 2);

            int degreeU = nurbsCurve.Degree;
            int degreeV = 1;
            int cvCountU = nurbsCurve.ControlPointCount;
            int cvCountV = 2;
            var surface = new NurbsSurface(degreeU, degreeV, cvCountU, cvCountV);

            for (int i = 0; i < cvCountU; i++)
            {
                var cp = nurbsCurve.ControlPoints[i];
                surface.SetControlPoint(i, 0, new ControlPoint(cp.Location, cp.Weight));
                Point3d topPoint = cp.Location + _direction * _height;
                surface.SetControlPoint(i, 1, new ControlPoint(topPoint, cp.Weight));
            }

            for (int i = 0; i < nurbsCurve.Knots.Count && i < surface.KnotsU.Count; i++)
                surface.KnotsU[i] = nurbsCurve.Knots[i];
            surface.KnotsV[0] = 0.0; surface.KnotsV[1] = 0.0;
            surface.KnotsV[2] = 1.0; surface.KnotsV[3] = 1.0;

            return surface;
        }

        public override GeometryBase Duplicate() =>
            new Extrusion((Curves.Curve)_profileCurve.Duplicate(), _direction, _height, _isCapped);

        protected override void OnTransform(Transform xform)
        {
            if (_profileCurve != null) _profileCurve.Transform(xform);
            _direction.Transform(xform);
        }

        /// <summary>
        /// 静态工厂：创建挤出体
        /// </summary>
        /// <param name="profileCurve">截面曲线</param>
        /// <param name="direction">挤出方向</param>
        /// <param name="height">挤出高度</param>
        /// <param name="isCapped">是否有端盖</param>
        /// <returns>挤出体</returns>
        public static Extrusion Create(Curves.Curve profileCurve, Vector3d direction, double height, bool isCapped = false) =>
            new(profileCurve, direction, height, isCapped);

        /// <summary>
        /// 静态工厂：从曲线和方向创建挤出体
        /// </summary>
        /// <param name="profileCurve">截面曲线</param>
        /// <param name="direction">挤出方向</param>
        /// <param name="height">挤出高度</param>
        /// <returns>挤出体</returns>
        public static Extrusion CreateFromCurveAndDirection(Curves.Curve profileCurve, Vector3d direction, double height) =>
            new(profileCurve, direction, height);
    }
}
