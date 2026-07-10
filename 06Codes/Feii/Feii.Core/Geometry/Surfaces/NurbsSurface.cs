using System.Linq;
using Feii.Core.Geometry.Advanced;
using Feii.Core.Geometry.Curves;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Surfaces
{
    /// <summary>
    /// NURBS曲面
    /// 对标 Rhino.Geometry.NurbsSurface
    /// 使用B样条基函数和控制点网格定义的参数曲面
    /// </summary>
    public class NurbsSurface : Surface
    {
        private int _degreeU;
        private int _degreeV;
        private List<double> _knotsU;
        private List<double> _knotsV;
        private ControlPoint[,] _controlPoints;

        public override int DegreeU => _degreeU;
        public override int DegreeV => _degreeV;

        /// <summary>U方向阶数（=DegreeU+1）</summary>
        public int OrderU => _degreeU + 1;

        /// <summary>V方向阶数（=DegreeV+1）</summary>
        public int OrderV => _degreeV + 1;

        /// <summary>是否为有理NURBS曲面</summary>
        public bool IsRational { get; set; }

        /// <summary>U方向控制点数</summary>
        public int ControlPointCountU => _controlPoints.GetLength(0);

        /// <summary>V方向控制点数</summary>
        public int ControlPointCountV => _controlPoints.GetLength(1);

        /// <summary>U方向节点向量</summary>
        public List<double> KnotsU => _knotsU;

        /// <summary>V方向节点向量</summary>
        public List<double> KnotsV => _knotsV;

        /// <summary>控制点网格</summary>
        public ControlPoint[,] ControlPoints => _controlPoints;

        public override bool IsClosedU
        {
            get
            {
                if (_controlPoints == null || ControlPointCountU < 2 || ControlPointCountV < 1)
                    return false;
                double tolerance = GeometryMath.SqrtEpsilon;
                for (int j = 0; j < ControlPointCountV; j++)
                {
                    if (_controlPoints[0, j].Location.DistanceTo(_controlPoints[ControlPointCountU - 1, j].Location) > tolerance)
                        return false;
                }
                return true;
            }
        }

        public override bool IsClosedV
        {
            get
            {
                if (_controlPoints == null || ControlPointCountU < 1 || ControlPointCountV < 2)
                    return false;
                double tolerance = GeometryMath.SqrtEpsilon;
                for (int i = 0; i < ControlPointCountU; i++)
                {
                    if (_controlPoints[i, 0].Location.DistanceTo(_controlPoints[i, ControlPointCountV - 1].Location) > tolerance)
                        return false;
                }
                return true;
            }
        }

        public override bool IsPeriodicU
        {
            get
            {
                if (!IsClosedU || _knotsU == null || _knotsU.Count < 2 * _degreeU + 2)
                    return false;
                double startKnot = _knotsU[0];
                double endKnot = _knotsU[_knotsU.Count - 1];
                for (int i = 0; i < _degreeU; i++)
                {
                    if (Math.Abs(_knotsU[i] - startKnot) > GeometryMath.SqrtEpsilon) return false;
                }
                for (int i = _knotsU.Count - _degreeU; i < _knotsU.Count; i++)
                {
                    if (Math.Abs(_knotsU[i] - endKnot) > GeometryMath.SqrtEpsilon) return false;
                }
                return true;
            }
        }

        public override bool IsPeriodicV
        {
            get
            {
                if (!IsClosedV || _knotsV == null || _knotsV.Count < 2 * _degreeV + 2)
                    return false;
                double startKnot = _knotsV[0];
                double endKnot = _knotsV[_knotsV.Count - 1];
                for (int i = 0; i < _degreeV; i++)
                {
                    if (Math.Abs(_knotsV[i] - startKnot) > GeometryMath.SqrtEpsilon) return false;
                }
                for (int i = _knotsV.Count - _degreeV; i < _knotsV.Count; i++)
                {
                    if (Math.Abs(_knotsV[i] - endKnot) > GeometryMath.SqrtEpsilon) return false;
                }
                return true;
            }
        }

        public override SurfaceType SurfaceType => SurfaceType.NurbsSurface;

        public override double Area => NurbsSurfaceEvaluator.ComputeArea(this);

        /// <summary>
        /// 判断是否为球面NURBS曲面
        /// <para>★ [2026-06-27新增] 标准NURBS球面特征：degreeU=2, degreeV=2, 9×5控制点，V方向两端极点重合</para>
        /// </summary>
        public override bool IsSphere
        {
            get
            {
                if (_degreeU != 2 || _degreeV != 2) return false;
                if (ControlPointCountU != 9 || ControlPointCountV != 5) return false;
                if (!IsRational) return false;

                double tol = GeometryMath.SqrtEpsilon;

                // 检查北极（j=0）所有U控制点重合
                Point3d northPole = _controlPoints[0, 0].Location;
                for (int i = 1; i < 9; i++)
                {
                    if (_controlPoints[i, 0].Location.DistanceTo(northPole) > tol)
                        return false;
                }

                // 检查南极（j=4）所有U控制点重合
                Point3d southPole = _controlPoints[0, 4].Location;
                for (int i = 1; i < 9; i++)
                {
                    if (_controlPoints[i, 4].Location.DistanceTo(southPole) > tol)
                        return false;
                }

                // 南北极不能重合
                if (northPole.DistanceTo(southPole) < tol)
                    return false;

                // 验证中间采样点到球心距离一致
                Point3d center = new Point3d(
                    (northPole.X + southPole.X) * 0.5,
                    (northPole.Y + southPole.Y) * 0.5,
                    (northPole.Z + southPole.Z) * 0.5);
                double radius = northPole.DistanceTo(center);
                if (radius < tol) return false;

                // 验证曲面采样点确实在球面上（NURBS球面中间控制点在切线交点，不在球面上）
                for (int iu = 0; iu <= 4; iu++)
                {
                    double u = DomainU.T0 + (DomainU.T1 - DomainU.T0) * iu / 4.0;
                    for (int jv = 1; jv < 4; jv++)
                    {
                        double v = DomainV.T0 + (DomainV.T1 - DomainV.T0) * jv / 4.0;
                        Point3d pt = PointAt(u, v);
                        double dist = pt.DistanceTo(center);
                        if (Math.Abs(dist - radius) > radius * 1e-6)
                            return false;
                    }
                }

                return true;
            }
        }

        /// <summary>
        /// 判断是否为圆柱面NURBS曲面
        /// <para>★ [2026-06-27新增] 标准NURBS圆柱面特征：degreeU=2, degreeV=1, 9×2控制点，V方向两行等半径圆，母线平行</para>
        /// </summary>
        public override bool IsCylinder
        {
            get
            {
                if (_degreeU != 2 || _degreeV != 1) return false;
                if (ControlPointCountU != 9 || ControlPointCountV != 2) return false;
                if (!IsRational) return false;

                double tol = GeometryMath.SqrtEpsilon;

                // 检查V方向两行控制点：底圆和顶圆
                // 所有母线（同一i值，j=0→j=1）向量必须平行且等长
                Vector3d axis = _controlPoints[0, 1].Location - _controlPoints[0, 0].Location;
                double height = axis.Length;
                if (height < tol) return false;
                axis.Unitize();

                // 计算底面中心：底圆4个轴点的平均
                Point3d p0 = _controlPoints[0, 0].Location;
                Point3d p2 = _controlPoints[2, 0].Location;
                Point3d p4 = _controlPoints[4, 0].Location;
                Point3d p6 = _controlPoints[6, 0].Location;
                Point3d bottomCenter = new Point3d(
                    (p0.X + p2.X + p4.X + p6.X) / 4.0,
                    (p0.Y + p2.Y + p4.Y + p6.Y) / 4.0,
                    (p0.Z + p2.Z + p4.Z + p6.Z) / 4.0);
                double radius = p0.DistanceTo(bottomCenter);
                if (radius < tol) return false;

                // 验证顶面中心到底面中心的向量与轴方向一致
                Point3d q0 = _controlPoints[0, 1].Location;
                Point3d q2 = _controlPoints[2, 1].Location;
                Point3d q4 = _controlPoints[4, 1].Location;
                Point3d q6 = _controlPoints[6, 1].Location;
                Point3d topCenter = new Point3d(
                    (q0.X + q2.X + q4.X + q6.X) / 4.0,
                    (q0.Y + q2.Y + q4.Y + q6.Y) / 4.0,
                    (q0.Z + q2.Z + q4.Z + q6.Z) / 4.0);
                Vector3d centerVec = topCenter - bottomCenter;
                if (Math.Abs(Vector3d.DotProduct(centerVec, axis) - centerVec.Length) > tol * centerVec.Length)
                    return false;

                // 验证曲面采样点到底面中心轴距离一致
                for (int iu = 0; iu <= 4; iu++)
                {
                    double u = DomainU.T0 + (DomainU.T1 - DomainU.T0) * iu / 4.0;
                    for (int jv = 0; jv <= 1; jv++)
                    {
                        double v = DomainV.T0 + (DomainV.T1 - DomainV.T0) * jv;
                        Point3d pt = PointAt(u, v);
                        // 计算点到轴线(bottomCenter, axis)的距离
                        Vector3d toPt = pt - bottomCenter;
                        double alongAxis = Vector3d.DotProduct(toPt, axis);
                        Point3d onAxis = bottomCenter + alongAxis * axis;
                        double dist = pt.DistanceTo(onAxis);
                        if (Math.Abs(dist - radius) > radius * 1e-6)
                            return false;
                    }
                }

                return true;
            }
        }

        /// <summary>
        /// 判断是否为圆锥面NURBS曲面
        /// <para>★ [2026-06-27新增] 标准NURBS圆锥面特征：degreeU=2, degreeV=1, 9×2控制点，V=1行所有控制点重合（锥顶）</para>
        /// </summary>
        public override bool IsCone
        {
            get
            {
                if (_degreeU != 2 || _degreeV != 1) return false;
                if (ControlPointCountU != 9 || ControlPointCountV != 2) return false;
                if (!IsRational) return false;

                double tol = GeometryMath.SqrtEpsilon;

                // 检查V=1行（锥顶行）所有控制点重合
                Point3d apex = _controlPoints[0, 1].Location;
                for (int i = 1; i < 9; i++)
                {
                    if (_controlPoints[i, 1].Location.DistanceTo(apex) > tol)
                        return false;
                }

                // 检查V=0行（底圆）不能是单点
                Point3d b0 = _controlPoints[0, 0].Location;
                Point3d b4 = _controlPoints[4, 0].Location;
                double diameter = b0.DistanceTo(b4);
                if (diameter < tol) return false;

                // 计算底面中心和半径
                Point3d b2 = _controlPoints[2, 0].Location;
                Point3d b6 = _controlPoints[6, 0].Location;
                Point3d bottomCenter = new Point3d(
                    (b0.X + b2.X + b4.X + b6.X) / 4.0,
                    (b0.Y + b2.Y + b4.Y + b6.Y) / 4.0,
                    (b0.Z + b2.Z + b4.Z + b6.Z) / 4.0);
                double radius = b0.DistanceTo(bottomCenter);
                if (radius < tol) return false;

                // 锥顶到底面中心距离即为高度
                double height = apex.DistanceTo(bottomCenter);
                if (height < tol) return false;

                // 验证曲面采样点在圆锥面上（到轴线距离与高度成反比）
                Vector3d axis = apex - bottomCenter;
                axis.Unitize();
                for (int iu = 0; iu <= 4; iu++)
                {
                    double u = DomainU.T0 + (DomainU.T1 - DomainU.T0) * iu / 4.0;
                    for (int jv = 1; jv <= 4; jv++)
                    {
                        double v = DomainV.T0 + (DomainV.T1 - DomainV.T0) * jv / 4.0;
                        Point3d pt = PointAt(u, v);
                        Vector3d toPt = pt - bottomCenter;
                        double alongAxis = Vector3d.DotProduct(toPt, axis);
                        Point3d onAxis = bottomCenter + alongAxis * axis;
                        double dist = pt.DistanceTo(onAxis);
                        double expectedRadius = radius * (1.0 - alongAxis / height);
                        if (Math.Abs(dist - expectedRadius) > radius * 1e-6)
                            return false;
                    }
                }

                return true;
            }
        }

        /// <summary>
        /// 尝试获取球面参数
        /// <para>★ [2026-06-27新增] 从NURBS控制点计算球心和半径</para>
        /// </summary>
        public override Result<Sphere> TryGetSphere()
        {
            if (!IsSphere)
                return Result<Sphere>.Failure("GEOMETRY_NOT_SPHERE", "该NURBS曲面不是球面", "NurbsSurface");

            Point3d northPole = _controlPoints[0, 0].Location;
            Point3d southPole = _controlPoints[0, 4].Location;
            Point3d center = new Point3d(
                (northPole.X + southPole.X) * 0.5,
                (northPole.Y + southPole.Y) * 0.5,
                (northPole.Z + southPole.Z) * 0.5);
            double radius = northPole.DistanceTo(center);

            return Result<Sphere>.Success(new Sphere(center, radius));
        }

        /// <summary>
        /// 尝试获取圆柱面参数
        /// <para>★ [2026-06-27新增] 从NURBS控制点反算圆柱参数</para>
        /// </summary>
        public override Result<Cylinder> TryGetCylinder()
        {
            if (!IsCylinder)
                return Result<Cylinder>.Failure("GEOMETRY_NOT_CYLINDER", "该NURBS曲面不是圆柱面", "NurbsSurface");

            double tol = GeometryMath.SqrtEpsilon;

            Point3d p0 = _controlPoints[0, 0].Location;
            Point3d p2 = _controlPoints[2, 0].Location;
            Point3d p4 = _controlPoints[4, 0].Location;
            Point3d p6 = _controlPoints[6, 0].Location;
            Point3d bottomCenter = new Point3d(
                (p0.X + p2.X + p4.X + p6.X) / 4.0,
                (p0.Y + p2.Y + p4.Y + p6.Y) / 4.0,
                (p0.Z + p2.Z + p4.Z + p6.Z) / 4.0);
            double radius = p0.DistanceTo(bottomCenter);

            Point3d q0 = _controlPoints[0, 1].Location;
            Vector3d axis = q0 - p0;
            double hDir = axis.Length;
            axis.Unitize();

            Vector3d xRef = p0 - bottomCenter;
            xRef.Unitize();
            Vector3d yRef = Vector3d.CrossProduct(axis, xRef);
            yRef.Unitize();
            Plane bottomPlane = new Plane(bottomCenter, xRef, yRef, axis);

            Circle bottomCircle = new Circle(bottomPlane, radius);
            Cylinder cylinder = new Cylinder(bottomCircle, 0, hDir);
            return Result<Cylinder>.Success(cylinder);
        }

        /// <summary>
        /// 判断是否为圆环面NURBS曲面
        /// <para>★ [2026-06-28新增] 标准NURBS圆环面特征：degreeU=2, degreeV=2, 9×9控制点，U/V方向各为闭合NURBS圆</para>
        /// </summary>
        public override bool IsTorus
        {
            get
            {
                if (_degreeU != 2 || _degreeV != 2) return false;
                if (ControlPointCountU != 9 || ControlPointCountV != 9) return false;
                if (!IsRational) return false;

                double tol = GeometryMath.SqrtEpsilon;

                // 提取V=0（外圆）和V=0.5（内圆）处的U方向轴点，拟合两个圆
                var outerCircle = FitCircleFromFourAxisPoints(
                    _controlPoints[0, 0].Location,
                    _controlPoints[2, 0].Location,
                    _controlPoints[4, 0].Location,
                    _controlPoints[6, 0].Location);
                var innerCircle = FitCircleFromFourAxisPoints(
                    _controlPoints[0, 4].Location,
                    _controlPoints[2, 4].Location,
                    _controlPoints[4, 4].Location,
                    _controlPoints[6, 4].Location);

                if (!outerCircle.IsValid || !innerCircle.IsValid) return false;
                if (outerCircle.Radius < tol || innerCircle.Radius < tol) return false;

                // 两圆所在平面必须平行，且圆心在同一条轴线上
                if (Math.Abs(Vector3d.DotProduct(outerCircle.Plane.ZAxis, innerCircle.Plane.ZAxis)) < 1.0 - tol)
                    return false;

                Vector3d centerVec = innerCircle.Plane.Origin - outerCircle.Plane.Origin;
                if (centerVec.Length > tol)
                {
                    Vector3d axis = outerCircle.Plane.ZAxis;
                    axis.Unitize();
                    if (Math.Abs(Vector3d.DotProduct(centerVec, axis) - centerVec.Length) > tol)
                        return false;
                }

                // 主半径为两圆半径平均，次半径为差值的一半
                double majorRadius = (outerCircle.Radius + innerCircle.Radius) * 0.5;
                double minorRadius = Math.Abs(outerCircle.Radius - innerCircle.Radius) * 0.5;
                if (majorRadius < tol || minorRadius < tol || minorRadius >= majorRadius)
                    return false;

                // 验证曲面采样点确实落在拟合圆环上
                var torus = new Torus(outerCircle.Plane, majorRadius, minorRadius);
                for (int iu = 0; iu <= 4; iu++)
                {
                    double u = DomainU.T0 + (DomainU.T1 - DomainU.T0) * iu / 4.0;
                    for (int jv = 0; jv <= 4; jv++)
                    {
                        double v = DomainV.T0 + (DomainV.T1 - DomainV.T0) * jv / 4.0;
                        Point3d pt = PointAt(u, v);
                        Point3d expected = torus.PointAt(u * 2.0 * Math.PI, v * 2.0 * Math.PI);
                        if (pt.DistanceTo(expected) > majorRadius * 1e-6)
                            return false;
                    }
                }

                return true;
            }
        }

        /// <summary>
        /// 尝试获取圆环面参数
        /// <para>★ [2026-06-28新增] 从NURBS控制点反算圆环参数</para>
        /// </summary>
        public override Result<Torus> TryGetTorus()
        {
            if (!IsTorus)
                return Result<Torus>.Failure("GEOMETRY_NOT_TORUS", "该NURBS曲面不是圆环面", "NurbsSurface");

            double tol = GeometryMath.SqrtEpsilon;

            var outerCircle = FitCircleFromFourAxisPoints(
                _controlPoints[0, 0].Location,
                _controlPoints[2, 0].Location,
                _controlPoints[4, 0].Location,
                _controlPoints[6, 0].Location);
            var innerCircle = FitCircleFromFourAxisPoints(
                _controlPoints[0, 4].Location,
                _controlPoints[2, 4].Location,
                _controlPoints[4, 4].Location,
                _controlPoints[6, 4].Location);

            double majorRadius = (outerCircle.Radius + innerCircle.Radius) * 0.5;
            double minorRadius = Math.Abs(outerCircle.Radius - innerCircle.Radius) * 0.5;

            Point3d center = outerCircle.Plane.Origin;
            Vector3d zAxis = outerCircle.Plane.ZAxis;
            zAxis.Unitize();

            // XAxis取u=0方向（从圆心指向controlPoints[0,0]）
            Vector3d xAxis = _controlPoints[0, 0].Location - center;
            xAxis.Unitize();
            if (xAxis.Length < tol)
                return Result<Torus>.Failure("GEOMETRY_NOT_TORUS", "圆环面XAxis退化", "NurbsSurface");

            Vector3d yAxis = Vector3d.CrossProduct(zAxis, xAxis);
            yAxis.Unitize();

            var plane = new Plane(center, xAxis, yAxis, zAxis);
            return Result<Torus>.Success(new Torus(plane, majorRadius, minorRadius));
        }

        /// <summary>
        /// 从圆上四个轴点（0°/90°/180°/270°）拟合圆
        /// </summary>
        private static Circle FitCircleFromFourAxisPoints(Point3d p0, Point3d p2, Point3d p4, Point3d p6)
        {
            double tol = GeometryMath.SqrtEpsilon;

            Point3d center = new Point3d(
                (p0.X + p2.X + p4.X + p6.X) / 4.0,
                (p0.Y + p2.Y + p4.Y + p6.Y) / 4.0,
                (p0.Z + p2.Z + p4.Z + p6.Z) / 4.0);

            double r0 = p0.DistanceTo(center);
            double r2 = p2.DistanceTo(center);
            double r4 = p4.DistanceTo(center);
            double r6 = p6.DistanceTo(center);
            double radius = (r0 + r2 + r4 + r6) / 4.0;
            if (radius < tol) return Circle.Unset;

            // 检查四点共圆（到圆心距离近似相等）
            if (Math.Abs(r0 - radius) > radius * 1e-4 ||
                Math.Abs(r2 - radius) > radius * 1e-4 ||
                Math.Abs(r4 - radius) > radius * 1e-4 ||
                Math.Abs(r6 - radius) > radius * 1e-4)
                return Circle.Unset;

            Vector3d xAxis = p0 - center;
            xAxis.Unitize();
            if (xAxis.Length < tol) return Circle.Unset;

            Vector3d yAxis = p2 - center;
            yAxis.Unitize();
            if (yAxis.Length < tol) return Circle.Unset;

            // 检查xAxis与yAxis近似正交
            if (Math.Abs(Vector3d.DotProduct(xAxis, yAxis)) > 1e-3)
                return Circle.Unset;

            Vector3d zAxis = Vector3d.CrossProduct(xAxis, yAxis);
            zAxis.Unitize();

            var plane = new Plane(center, xAxis, yAxis, zAxis);
            return new Circle(plane, radius);
        }

        /// <summary>
        /// 尝试获取圆锥面参数
        /// <para>★ [2026-06-27新增] 从NURBS控制点反算圆锥参数</para>
        /// </summary>
        public override Result<Cone> TryGetCone()
        {
            if (!IsCone)
                return Result<Cone>.Failure("GEOMETRY_NOT_CONE", "该NURBS曲面不是圆锥面", "NurbsSurface");

            double tol = GeometryMath.SqrtEpsilon;

            Point3d apex = _controlPoints[0, 1].Location;
            Point3d b0 = _controlPoints[0, 0].Location;
            Point3d b2 = _controlPoints[2, 0].Location;
            Point3d b4 = _controlPoints[4, 0].Location;
            Point3d b6 = _controlPoints[6, 0].Location;
            Point3d bottomCenter = new Point3d(
                (b0.X + b2.X + b4.X + b6.X) / 4.0,
                (b0.Y + b2.Y + b4.Y + b6.Y) / 4.0,
                (b0.Z + b2.Z + b4.Z + b6.Z) / 4.0);
            double radius = b0.DistanceTo(bottomCenter);

            Vector3d zAxis = apex - bottomCenter;
            double height = zAxis.Length;
            zAxis.Unitize();

            Vector3d xRef = b0 - bottomCenter;
            xRef.Unitize();
            Vector3d yRef = Vector3d.CrossProduct(zAxis, xRef);
            yRef.Unitize();
            Plane basePlane = new Plane(bottomCenter, xRef, yRef, zAxis);

            Cone cone = new Cone(basePlane, height, radius);
            return Result<Cone>.Success(cone);
        }

        public override int SpanCountU
        {
            get
            {
                int count = 0;
                for (int i = _degreeU + 1; i < _knotsU.Count - _degreeU - 1; i++)
                {
                    if (Math.Abs(_knotsU[i] - _knotsU[i - 1]) > GeometryMath.Epsilon)
                        count++;
                }
                return count + 1;
            }
        }

        public override int SpanCountV
        {
            get
            {
                int count = 0;
                for (int i = _degreeV + 1; i < _knotsV.Count - _degreeV - 1; i++)
                {
                    if (Math.Abs(_knotsV[i] - _knotsV[i - 1]) > GeometryMath.Epsilon)
                        count++;
                }
                return count + 1;
            }
        }

        /// <summary>
        /// 使用阶数和控制点数量构造NURBS曲面
        /// 节点向量初始化为全零，需后续手动设置有效值
        /// </summary>
        /// <param name="degreeU">U方向阶数（必须≥1）</param>
        /// <param name="degreeV">V方向阶数（必须≥1）</param>
        /// <param name="controlPointCountU">U方向控制点数量（必须≥degreeU+1）</param>
        /// <param name="controlPointCountV">V方向控制点数量（必须≥degreeV+1）</param>
        public NurbsSurface(int degreeU, int degreeV, int controlPointCountU, int controlPointCountV)
        {
            if (degreeU < 1) throw new ArgumentException("NURBS曲面U方向阶数必须大于等于1", nameof(degreeU));
            if (degreeV < 1) throw new ArgumentException("NURBS曲面V方向阶数必须大于等于1", nameof(degreeV));
            if (controlPointCountU < degreeU + 1) throw new ArgumentException($"U方向控制点数量({controlPointCountU})必须大于等于阶数+1({degreeU + 1})", nameof(controlPointCountU));
            if (controlPointCountV < degreeV + 1) throw new ArgumentException($"V方向控制点数量({controlPointCountV})必须大于等于阶数+1({degreeV + 1})", nameof(controlPointCountV));

            _degreeU = degreeU;
            _degreeV = degreeV;
            _controlPoints = new ControlPoint[controlPointCountU, controlPointCountV];
            _knotsU = new List<double>(new double[controlPointCountU + degreeU + 1]);
            _knotsV = new List<double>(new double[controlPointCountV + degreeV + 1]);
            for (int i = 0; i < controlPointCountU; i++)
                for (int j = 0; j < controlPointCountV; j++)
                    _controlPoints[i, j] = new ControlPoint();
        }

        /// <summary>
        /// 使用阶数、节点向量和控制点构造NURBS曲面
        /// </summary>
        /// <param name="degreeU">U方向阶数</param>
        /// <param name="degreeV">V方向阶数</param>
        /// <param name="knotsU">U方向节点向量</param>
        /// <param name="knotsV">V方向节点向量</param>
        /// <param name="controlPoints">控制点二维数组</param>
        public NurbsSurface(int degreeU, int degreeV, List<double> knotsU, List<double> knotsV, ControlPoint[,] controlPoints)
        {
            ArgumentNullException.ThrowIfNull(controlPoints);
            ArgumentNullException.ThrowIfNull(knotsU);
            ArgumentNullException.ThrowIfNull(knotsV);
            if (degreeU < 1) throw new ArgumentException("NURBS曲面U方向阶数必须大于等于1", nameof(degreeU));
            if (degreeV < 1) throw new ArgumentException("NURBS曲面V方向阶数必须大于等于1", nameof(degreeV));

            int cpCountU = controlPoints.GetLength(0);
            int cpCountV = controlPoints.GetLength(1);

            if (cpCountU < degreeU + 1) throw new ArgumentException($"U方向控制点数量({cpCountU})不足", nameof(controlPoints));
            if (cpCountV < degreeV + 1) throw new ArgumentException($"V方向控制点数量({cpCountV})不足", nameof(controlPoints));
            if (knotsU.Count != cpCountU + degreeU + 1) throw new ArgumentException($"U方向节点数量({knotsU.Count})不等于控制点数({cpCountU})+阶数({degreeU})+1", nameof(knotsU));
            if (knotsV.Count != cpCountV + degreeV + 1) throw new ArgumentException($"V方向节点数量({knotsV.Count})不等于控制点数({cpCountV})+阶数({degreeV})+1", nameof(knotsV));

            _degreeU = degreeU;
            _degreeV = degreeV;
            _knotsU = new List<double>(knotsU);
            _knotsV = new List<double>(knotsV);
            _controlPoints = new ControlPoint[cpCountU, cpCountV];
            for (int i = 0; i < cpCountU; i++)
                for (int j = 0; j < cpCountV; j++)
                    _controlPoints[i, j] = controlPoints[i, j];
        }

        /// <summary>
        /// 设置指定位置的控制点
        /// </summary>
        /// <param name="i">U方向索引</param>
        /// <param name="j">V方向索引</param>
        /// <param name="controlPoint">控制点</param>
        public void SetControlPoint(int i, int j, ControlPoint controlPoint)
        {
            if (i < 0 || i >= ControlPointCountU) throw new ArgumentOutOfRangeException(nameof(i));
            if (j < 0 || j >= ControlPointCountV) throw new ArgumentOutOfRangeException(nameof(j));
            _controlPoints[i, j] = controlPoint;
        }

        /// <summary>
        /// 获取指定位置的控制点
        /// </summary>
        /// <param name="i">U方向索引</param>
        /// <param name="j">V方向索引</param>
        /// <returns>控制点</returns>
        public ControlPoint GetControlPoint(int i, int j)
        {
            if (i < 0 || i >= ControlPointCountU) throw new ArgumentOutOfRangeException(nameof(i));
            if (j < 0 || j >= ControlPointCountV) throw new ArgumentOutOfRangeException(nameof(j));
            return _controlPoints[i, j];
        }

        /// <summary>
        /// 验证当前NURBS曲面参数的有效性
        /// </summary>
        /// <returns>有效返回true，否则返回false</returns>
        public bool ValidateParameters()
        {
            if (_degreeU < 1 || _degreeV < 1) return false;
            if (_controlPoints == null) return false;
            if (ControlPointCountU < _degreeU + 1 || ControlPointCountV < _degreeV + 1) return false;
            if (_knotsU == null || _knotsU.Count != ControlPointCountU + _degreeU + 1) return false;
            if (_knotsV == null || _knotsV.Count != ControlPointCountV + _degreeV + 1) return false;

            for (int i = 0; i < _knotsU.Count; i++)
            {
                if (!GeometryMath.IsValidDouble(_knotsU[i])) return false;
            }
            for (int i = 0; i < _knotsV.Count; i++)
            {
                if (!GeometryMath.IsValidDouble(_knotsV[i])) return false;
            }

            for (int i = 1; i < _knotsU.Count; i++)
            {
                if (_knotsU[i] < _knotsU[i - 1] - GeometryMath.Epsilon) return false;
            }
            for (int i = 1; i < _knotsV.Count; i++)
            {
                if (_knotsV[i] < _knotsV[i - 1] - GeometryMath.Epsilon) return false;
            }

            return true;
        }

        /// <summary>
        /// 验证U和V方向节点向量的完整有效性
        /// 检查项：非递减、长度正确、端节点重数正确（夹紧曲面）
        /// </summary>
        /// <param name="detailedErrors">详细错误信息列表（可为null）</param>
        /// <returns>验证是否通过</returns>
        public bool ValidateKnotVectors(List<string>? detailedErrors = null)
        {
            bool valid = true;

            // 验证U方向节点向量
            valid &= ValidateKnotVectorDirection(_knotsU, ControlPointCountU, _degreeU, "U", detailedErrors);

            // 验证V方向节点向量
            valid &= ValidateKnotVectorDirection(_knotsV, ControlPointCountV, _degreeV, "V", detailedErrors);

            return valid;
        }

        /// <summary>
        /// 验证单个方向的节点向量有效性
        /// </summary>
        private bool ValidateKnotVectorDirection(List<double> knots, int cpCount, int degree, string direction, List<string>? detailedErrors)
        {
            bool valid = true;

            // 检查1：节点向量非递减
            for (int i = 1; i < knots.Count; i++)
            {
                if (knots[i] < knots[i - 1] - GeometryMath.Epsilon)
                {
                    detailedErrors?.Add($"{direction}方向节点向量非递减：knots[{i}]={knots[i]} < knots[{i - 1}]={knots[i - 1]}");
                    valid = false;
                    break;
                }
            }

            // 检查2：节点向量长度正确（m = n + p + 1）
            int expectedLength = cpCount + degree + 1;
            if (knots.Count != expectedLength)
            {
                detailedErrors?.Add($"{direction}方向节点向量长度({knots.Count})不等于控制点数({cpCount})+度数({degree})+1 = {expectedLength}");
                valid = false;
            }

            // 检查3：端节点重数（夹紧曲面首尾重数应为 degree+1）
            if (knots.Count > degree * 2)
            {
                // 首端重数
                int startMult = 1;
                for (int i = 1; i <= degree && i < knots.Count; i++)
                {
                    if (Math.Abs(knots[i] - knots[0]) < GeometryMath.Epsilon)
                        startMult++;
                    else
                        break;
                }
                if (startMult < degree + 1)
                {
                    detailedErrors?.Add($"{direction}方向首端节点重数({startMult})小于度数+1({degree + 1})，曲面可能未夹紧");
                    // 未夹紧不视为严格无效，仅警告
                }

                // 末端重数
                int endMult = 1;
                double lastKnot = knots[knots.Count - 1];
                for (int i = knots.Count - 2; i >= knots.Count - degree - 1 && i >= 0; i--)
                {
                    if (Math.Abs(knots[i] - lastKnot) < GeometryMath.Epsilon)
                        endMult++;
                    else
                        break;
                }
                if (endMult < degree + 1)
                {
                    detailedErrors?.Add($"{direction}方向末端节点重数({endMult})小于度数+1({degree + 1})，曲面可能未夹紧");
                }
            }

            return valid;
        }

        /// <summary>
        /// 计算曲面在参数(u,v)处的点
        /// 参数范围验证：超出域时钳制到有效范围
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>曲面上的点</returns>
        public override Point3d PointAt(double u, double v)
        {
            // 参数范围验证：超出域时钳制到有效范围
            if (DomainU.IsValid)
            {
                if (u < DomainU.T0 - Precision.Confusion)
                    u = DomainU.T0;
                else if (u > DomainU.T1 + Precision.Confusion)
                    u = DomainU.T1;
            }

            if (DomainV.IsValid)
            {
                if (v < DomainV.T0 - Precision.Confusion)
                    v = DomainV.T0;
                else if (v > DomainV.T1 + Precision.Confusion)
                    v = DomainV.T1;
            }

            return NurbsSurfaceEvaluator.PointAt(this, u, v);
        }

        /// <summary>
        /// 计算曲面在参数(u,v)处的法向量
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>单位法向量</returns>
        public override Vector3d NormalAt(double u, double v)
        {
            var derivatives = NurbsSurfaceEvaluator.ComputeDerivatives(this, u, v, 1);
            Vector3d tangentU = derivatives[1, 0];
            Vector3d tangentV = derivatives[0, 1];
            Vector3d normal = Vector3d.CrossProduct(tangentU, tangentV);
            return normal.Normalized;
        }

        /// <summary>
        /// 计算曲面在参数(u,v)处的偏导数
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <param name="derivativeOrderU">U方向导数阶数</param>
        /// <param name="derivativeOrderV">V方向导数阶数</param>
        /// <returns>导数向量</returns>
        public override Vector3d DerivativeAt(double u, double v, int derivativeOrderU, int derivativeOrderV)
        {
            int maxDerivative = Math.Max(derivativeOrderU, derivativeOrderV);
            var derivatives = NurbsSurfaceEvaluator.ComputeDerivatives(this, u, v, maxDerivative);
            return derivatives[derivativeOrderU, derivativeOrderV];
        }

        /// <summary>
        /// 计算曲面在参数(u,v)处的高斯曲率
        /// 高斯曲率 K = (LN - M²) / (EG - F²)
        /// 其中E,F,G为第一基本形式系数，L,M,N为第二基本形式系数
        /// 参考 RhinoCommon Surface.CurvatureAt 和微分几何教材
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>高斯曲率值</returns>
        public override double GaussianCurvatureAt(double u, double v)
        {
            ComputeFundamentalForms(u, v, out double E, out double F, out double G,
                out double L, out double M, out double N_coeff);
            double denom = E * G - F * F;
            if (Math.Abs(denom) < 1e-30)
                return 0.0;
            return (L * N_coeff - M * M) / denom;
        }

        /// <summary>
        /// 计算曲面在参数(u,v)处的平均曲率
        /// 平均曲率 H = (EN + GL - 2FM) / (2(EG - F²))
        /// 参考 RhinoCommon Surface.MeanCurvatureAt 和微分几何教材
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>平均曲率值</returns>
        public override double MeanCurvatureAt(double u, double v)
        {
            ComputeFundamentalForms(u, v, out double E, out double F, out double G,
                out double L, out double M, out double N_coeff);
            double denom = E * G - F * F;
            if (Math.Abs(denom) < 1e-30)
                return 0.0;
            return (E * N_coeff + G * L - 2.0 * F * M) / (2.0 * denom);
        }

        /// <summary>
        /// 计算曲面在参数(u,v)处的主曲率
        /// 主曲率 κ₁ = H + √(H²-K), κ₂ = H - √(H²-K)
        /// 参考 RhinoCommon Surface.PrincipalCurvaturesAt 和微分几何教材
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <param name="kappa1">最大主曲率</param>
        /// <param name="kappa2">最小主曲率</param>
        public override void PrincipalCurvaturesAt(double u, double v, out double kappa1, out double kappa2)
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
        /// 计算曲面在参数(u,v)处的第一和第二基本形式系数
        /// 第一基本形式：E = Su·Su, F = Su·Sv, G = Sv·Sv
        /// 第二基本形式：L = Suu·N, M = Suv·N, N_coeff = Svv·N
        /// 其中N为单位法向量
        /// </summary>
        private void ComputeFundamentalForms(double u, double v,
            out double E, out double F, out double G,
            out double L, out double M, out double N_coeff)
        {
            var derivatives = NurbsSurfaceEvaluator.ComputeDerivatives(this, u, v, 2);

            Vector3d Su = derivatives[1, 0];   // ∂S/∂u
            Vector3d Sv = derivatives[0, 1];   // ∂S/∂v
            Vector3d Suu = derivatives[2, 0];  // ∂²S/∂u²
            Vector3d Svv = derivatives[0, 2];  // ∂²S/∂v²
            Vector3d Suv = derivatives[1, 1];  // ∂²S/∂u∂v

            // 第一基本形式
            E = Vector3d.DotProduct(Su, Su);
            F = Vector3d.DotProduct(Su, Sv);
            G = Vector3d.DotProduct(Sv, Sv);

            // 单位法向量
            Vector3d normal = Vector3d.CrossProduct(Su, Sv);
            normal.Unitize();

            // 第二基本形式
            L = Vector3d.DotProduct(Suu, normal);
            M = Vector3d.DotProduct(Suv, normal);
            N_coeff = Vector3d.DotProduct(Svv, normal);
        }

        /// <summary>
        /// 求值：计算曲面在参数(u,v)处的点和导数
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <param name="maxDerivative">最大导数阶数</param>
        /// <returns>导数数组</returns>
        public Vector3d[,] Evaluate(double u, double v, int maxDerivative) =>
            NurbsSurfaceEvaluator.ComputeDerivatives(this, u, v, maxDerivative);

        /// <summary>
        /// 在U方向插入节点
        /// </summary>
        /// <param name="u">要插入的U参数值</param>
        /// <param name="multiplicity">插入次数</param>
        /// <returns>插入节点后的新曲面</returns>
        public NurbsSurface InsertKnotU(double u, int multiplicity)
        {
            if (u < DomainU.T0 - GeometryMath.Epsilon || u > DomainU.T1 + GeometryMath.Epsilon)
                return (NurbsSurface)Duplicate();
            if (multiplicity < 1) return (NurbsSurface)Duplicate();
            u = GeometryMath.Clamp(u, DomainU.T0, DomainU.T1);

            var result = (NurbsSurface)Duplicate();
            for (int m = 0; m < multiplicity; m++)
                InsertKnotUDirect(result, u);
            return result;
        }

        private static void InsertKnotUDirect(NurbsSurface surface, double u)
        {
            int degree = surface.DegreeU;
            int cpCountU = surface.ControlPointCountU;
            int cpCountV = surface.ControlPointCountV;
            var knots = surface.KnotsU;
            var cp = surface.ControlPoints;

            int span = BSplineBasis.FindSpan(degree, u, knots);
            if (span < degree || span >= knots.Count - degree - 1) return;

            var newCP = new ControlPoint[cpCountU + 1, cpCountV];
            var newKnots = new List<double>();

            for (int j = 0; j < cpCountV; j++)
            {
                for (int i = 0; i <= span - degree; i++)
                    newCP[i, j] = cp[i, j];

                for (int i = span - degree + 1; i <= span; i++)
                {
                    double alpha = (u - knots[i]) / (knots[i + degree] - knots[i]);
                    double oneMinusAlpha = 1.0 - alpha;
                    var loc = new Point3d(
                        alpha * cp[i, j].Location.X + oneMinusAlpha * cp[i - 1, j].Location.X,
                        alpha * cp[i, j].Location.Y + oneMinusAlpha * cp[i - 1, j].Location.Y,
                        alpha * cp[i, j].Location.Z + oneMinusAlpha * cp[i - 1, j].Location.Z);
                    double w = alpha * cp[i, j].Weight + oneMinusAlpha * cp[i - 1, j].Weight;
                    newCP[i, j] = new ControlPoint(loc, w);
                }

                for (int i = span; i < cpCountU; i++)
                    newCP[i + 1, j] = cp[i, j];
            }

            for (int i = 0; i <= span; i++)
                newKnots.Add(knots[i]);
            newKnots.Add(u);
            for (int i = span + 1; i < knots.Count; i++)
                newKnots.Add(knots[i]);

            surface._controlPoints = newCP;
            surface._knotsU = newKnots;
        }

        /// <summary>
        /// 在V方向插入节点
        /// </summary>
        /// <param name="v">要插入的V参数值</param>
        /// <param name="multiplicity">插入次数</param>
        /// <returns>插入节点后的新曲面</returns>
        public NurbsSurface InsertKnotV(double v, int multiplicity)
        {
            if (v < DomainV.T0 - GeometryMath.Epsilon || v > DomainV.T1 + GeometryMath.Epsilon)
                return (NurbsSurface)Duplicate();
            if (multiplicity < 1) return (NurbsSurface)Duplicate();
            v = GeometryMath.Clamp(v, DomainV.T0, DomainV.T1);

            var result = (NurbsSurface)Duplicate();
            for (int m = 0; m < multiplicity; m++)
                InsertKnotVDirect(result, v);
            return result;
        }

        private static void InsertKnotVDirect(NurbsSurface surface, double v)
        {
            int degree = surface.DegreeV;
            int cpCountU = surface.ControlPointCountU;
            int cpCountV = surface.ControlPointCountV;
            var knots = surface.KnotsV;
            var cp = surface.ControlPoints;

            int span = BSplineBasis.FindSpan(degree, v, knots);
            if (span < degree || span >= knots.Count - degree - 1) return;

            var newCP = new ControlPoint[cpCountU, cpCountV + 1];
            var newKnots = new List<double>();

            for (int i = 0; i < cpCountU; i++)
            {
                for (int j = 0; j <= span - degree; j++)
                    newCP[i, j] = cp[i, j];

                for (int j = span - degree + 1; j <= span; j++)
                {
                    double alpha = (v - knots[j]) / (knots[j + degree] - knots[j]);
                    double oneMinusAlpha = 1.0 - alpha;
                    var loc = new Point3d(
                        alpha * cp[i, j].Location.X + oneMinusAlpha * cp[i, j - 1].Location.X,
                        alpha * cp[i, j].Location.Y + oneMinusAlpha * cp[i, j - 1].Location.Y,
                        alpha * cp[i, j].Location.Z + oneMinusAlpha * cp[i, j - 1].Location.Z);
                    double w = alpha * cp[i, j].Weight + oneMinusAlpha * cp[i, j - 1].Weight;
                    newCP[i, j] = new ControlPoint(loc, w);
                }

                for (int j = span; j < cpCountV; j++)
                    newCP[i, j + 1] = cp[i, j];
            }

            for (int j = 0; j <= span; j++)
                newKnots.Add(knots[j]);
            newKnots.Add(v);
            for (int j = span + 1; j < knots.Count; j++)
                newKnots.Add(knots[j]);

            surface._controlPoints = newCP;
            surface._knotsV = newKnots;
        }

        /// <summary>
        /// 提升U方向阶数
        /// </summary>
        /// <param name="desiredDegree">目标阶数</param>
        /// <returns>是否成功</returns>
        public bool IncreaseDegreeU(int desiredDegree)
        {
            if (desiredDegree <= _degreeU) return false;
            if (_controlPoints == null || ControlPointCountU < _degreeU + 1 || ControlPointCountV < 1)
                return false;

            var knotsU = new List<double>(_knotsU);
            while (_degreeU < desiredDegree)
            {
                int cpCountV = ControlPointCountV;
                var newCP = new ControlPoint[ControlPointCountU + 1, cpCountV];

                for (int j = 0; j < cpCountV; j++)
                {
                    var rowPoints = new List<ControlPoint>();
                    for (int i = 0; i < ControlPointCountU; i++)
                        rowPoints.Add(_controlPoints[i, j]);

                    var tempCurve = new NurbsCurve(_degreeU, new List<double>(_knotsU), rowPoints);
                    tempCurve.IsRational = IsRational;
                    tempCurve.IncreaseDegree(_degreeU + 1);

                    for (int i = 0; i < tempCurve.ControlPointCount && i <= ControlPointCountU; i++)
                        newCP[i, j] = tempCurve.ControlPoints[i];

                    if (j == 0)
                        knotsU = new List<double>(tempCurve.Knots);
                }

                _controlPoints = newCP;
                _knotsU = knotsU;
                _degreeU++;
            }

            DomainU = new Interval(_knotsU[_degreeU], _knotsU[_knotsU.Count - _degreeU - 1]);
            return true;
        }

        public bool IncreaseDegreeV(int desiredDegree)
        {
            if (desiredDegree <= _degreeV) return false;
            if (_controlPoints == null || ControlPointCountU < 1 || ControlPointCountV < _degreeV + 1)
                return false;

            var knotsV = new List<double>(_knotsV);
            while (_degreeV < desiredDegree)
            {
                int cpCountU = ControlPointCountU;
                var newCP = new ControlPoint[cpCountU, ControlPointCountV + 1];

                for (int i = 0; i < cpCountU; i++)
                {
                    var colPoints = new List<ControlPoint>();
                    for (int j = 0; j < ControlPointCountV; j++)
                        colPoints.Add(_controlPoints[i, j]);

                    var tempCurve = new NurbsCurve(_degreeV, new List<double>(_knotsV), colPoints);
                    tempCurve.IsRational = IsRational;
                    tempCurve.IncreaseDegree(_degreeV + 1);

                    for (int j = 0; j < tempCurve.ControlPointCount && j <= ControlPointCountV; j++)
                        newCP[i, j] = tempCurve.ControlPoints[j];

                    if (i == 0)
                        knotsV = new List<double>(tempCurve.Knots);
                }

                _controlPoints = newCP;
                _knotsV = knotsV;
                _degreeV++;
            }

            DomainV = new Interval(_knotsV[_degreeV], _knotsV[_knotsV.Count - _degreeV - 1]);
            return true;
        }

        /// <summary>
        /// 提取等参曲线（direction: 0=沿U方向/固定v, 1=沿V方向/固定u）
        /// <para>★ [2026-06-27修复] 委托给已正确实现的IsoCurve(double,bool)方法，消除重复代码</para>
        /// </summary>
        public NurbsCurve ExtractIsoCurve(double parameter, int direction) =>
            direction == 0 ? IsoCurve(parameter, true) : IsoCurve(parameter, false);

        /// <summary>
        /// 提取U方向等参线（固定U值，沿V方向变化的曲线）
        /// <para>★ [2026-06-27修复] 重写基类方法修正direction语义。基类IsoCurveU(u)错误调用direction=0，</para>
        /// <para>但direction=0语义是"沿U方向/固定v"，与IsoCurveU期望的"固定u/沿V方向"相反。</para>
        /// <para>对标RhinoCommon: IsoCurve(d,0)=固定u沿V，IsoCurve(d,1)=固定v沿U。</para>
        /// </summary>
        public override Curve IsoCurveU(double u) => IsoCurve(u, false);

        /// <summary>
        /// 提取V方向等参线（固定V值，沿U方向变化的曲线）
        /// </summary>
        public override Curve IsoCurveV(double v) => IsoCurve(v, true);

        public override NurbsSurface ToNurbsSurface() => (NurbsSurface)Duplicate();

        public override GeometryBase Duplicate()
        {
            int cpCountU = ControlPointCountU;
            int cpCountV = ControlPointCountV;
            
            var copy = new NurbsSurface(_degreeU, _degreeV, cpCountU, cpCountV);
            copy.IsRational = IsRational;
            
            for (int i = 0; i < _knotsU.Count; i++) copy._knotsU[i] = _knotsU[i];
            for (int i = 0; i < _knotsV.Count; i++) copy._knotsV[i] = _knotsV[i];
            
            for (int i = 0; i < cpCountU; i++)
            {
                for (int j = 0; j < cpCountV; j++)
                {
                    var cp = _controlPoints[i, j];
                    copy._controlPoints[i, j] = new ControlPoint(
                        new Point3d(cp.Location.X, cp.Location.Y, cp.Location.Z),
                        cp.Weight);
                }
            }
            
            copy.DomainU = DomainU;
            copy.DomainV = DomainV;
            return copy;
        }

        public override bool Transform(Transform xform)
        {
            for (int i = 0; i < ControlPointCountU; i++)
                for (int j = 0; j < ControlPointCountV; j++)
                {
                    var loc = _controlPoints[i, j].Location;
                    loc.Transform(xform);
                    _controlPoints[i, j] = new ControlPoint(loc, _controlPoints[i, j].Weight);
                }
            return true;
        }

        protected override void OnTransform(Transform xform)
        {
            for (int i = 0; i < ControlPointCountU; i++)
                for (int j = 0; j < ControlPointCountV; j++)
                {
                    var cp = _controlPoints[i, j];
                    var transformedPoint = xform * cp.Location;
                    _controlPoints[i, j] = new ControlPoint(transformedPoint, cp.Weight);
                }
        }

        public override bool ReverseU()
        {
            for (int j = 0; j < ControlPointCountV; j++)
            {
                int left = 0, right = ControlPointCountU - 1;
                while (left < right)
                {
                    (_controlPoints[left, j], _controlPoints[right, j]) = (_controlPoints[right, j], _controlPoints[left, j]);
                    left++;
                    right--;
                }
            }

            double a = _knotsU[0];
            double b = _knotsU[_knotsU.Count - 1];
            int n = _knotsU.Count;
            for (int i = 0; i < n / 2; i++)
            {
                double front = _knotsU[i];
                double back = _knotsU[n - 1 - i];
                _knotsU[i] = a + b - back;
                _knotsU[n - 1 - i] = a + b - front;
            }
            if (n % 2 == 1) _knotsU[n / 2] = (a + b) / 2.0;

            DomainU = new Interval(_knotsU[_degreeU], _knotsU[_knotsU.Count - _degreeU - 1]);
            return true;
        }

        public override bool ReverseV()
        {
            for (int i = 0; i < ControlPointCountU; i++)
            {
                int left = 0, right = ControlPointCountV - 1;
                while (left < right)
                {
                    (_controlPoints[i, left], _controlPoints[i, right]) = (_controlPoints[i, right], _controlPoints[i, left]);
                    left++;
                    right--;
                }
            }

            double a = _knotsV[0];
            double b = _knotsV[_knotsV.Count - 1];
            int n = _knotsV.Count;
            for (int i = 0; i < n / 2; i++)
            {
                double front = _knotsV[i];
                double back = _knotsV[n - 1 - i];
                _knotsV[i] = a + b - back;
                _knotsV[n - 1 - i] = a + b - front;
            }
            if (n % 2 == 1) _knotsV[n / 2] = (a + b) / 2.0;

            DomainV = new Interval(_knotsV[_degreeV], _knotsV[_knotsV.Count - _degreeV - 1]);
            return true;
        }

        public override bool Transpose()
        {
            int newCPCountU = ControlPointCountV;
            int newCPCountV = ControlPointCountU;
            var newControlPoints = new ControlPoint[newCPCountU, newCPCountV];
            for (int i = 0; i < ControlPointCountU; i++)
                for (int j = 0; j < ControlPointCountV; j++)
                    newControlPoints[j, i] = _controlPoints[i, j];
            (_degreeU, _degreeV) = (_degreeV, _degreeU);
            (_knotsU, _knotsV) = (_knotsV, _knotsU);
            _controlPoints = newControlPoints;
            (DomainU, DomainV) = (DomainV, DomainU);
            return true;
        }

        /// <summary>
        /// 修剪曲面到指定UV参数域
        /// </summary>
        /// <param name="uDomain">U方向目标参数域</param>
        /// <param name="vDomain">V方向目标参数域</param>
        /// <returns>修剪后的曲面，失败返回null</returns>
        public new Surface? Trim(Interval uDomain, Interval vDomain)
        {
            if (!uDomain.IsValid || !vDomain.IsValid) return null;
            var result = (NurbsSurface)Duplicate();

            if (Math.Abs(uDomain.T0 - result.DomainU.T0) > GeometryMath.Epsilon)
                result = result.InsertKnotU(uDomain.T0, result.DegreeU);
            if (Math.Abs(uDomain.T1 - result.DomainU.T1) > GeometryMath.Epsilon)
                result = result.InsertKnotU(uDomain.T1, result.DegreeU);
            if (Math.Abs(vDomain.T0 - result.DomainV.T0) > GeometryMath.Epsilon)
                result = result.InsertKnotV(vDomain.T0, result.DegreeV);
            if (Math.Abs(vDomain.T1 - result.DomainV.T1) > GeometryMath.Epsilon)
                result = result.InsertKnotV(vDomain.T1, result.DegreeV);

            result.DomainU = uDomain;
            result.DomainV = vDomain;
            return result;
        }

        /// <summary>
        /// 延伸曲面
        /// </summary>
        /// <param name="direction">延伸方向（0=U方向，1=V方向）</param>
        /// <param name="length">延伸长度</param>
        /// <param name="smooth">是否平滑延伸</param>
        /// <returns>延伸后的曲面，失败返回null</returns>
        public new Surface? Extend(int direction, double length, bool smooth = true)
        {
            if (length <= 0) return DuplicateSurface();
            var result = (NurbsSurface)Duplicate();
            if (direction == 0)
            {
                double domainSpan = result.DomainU.Length;
                double newT1 = result.DomainU.T1 + domainSpan;
                var lastCol = new ControlPoint[result.ControlPointCountV];
                var secondLastCol = new ControlPoint[result.ControlPointCountV];
                for (int j = 0; j < result.ControlPointCountV; j++)
                {
                    lastCol[j] = result._controlPoints[result.ControlPointCountU - 1, j];
                    secondLastCol[j] = result._controlPoints[result.ControlPointCountU - 2, j];
                }
                var newCP = new ControlPoint[result.ControlPointCountU + 1, result.ControlPointCountV];
                for (int i = 0; i < result.ControlPointCountU; i++)
                    for (int j = 0; j < result.ControlPointCountV; j++)
                        newCP[i, j] = result._controlPoints[i, j];
                for (int j = 0; j < result.ControlPointCountV; j++)
                {
                    if (smooth)
                    {
                        Vector3d tangent = lastCol[j].Location - secondLastCol[j].Location;
                        tangent.Unitize();
                        newCP[result.ControlPointCountU, j] = new ControlPoint(lastCol[j].Location + tangent * length);
                    }
                    else
                    {
                        newCP[result.ControlPointCountU, j] = new ControlPoint(lastCol[j].Location);
                    }
                }
                var newKnotsU = new List<double>(result._knotsU);
                for (int i = 0; i <= _degreeU; i++)
                    newKnotsU.Add(newT1);
                result._controlPoints = newCP;
                result._knotsU = newKnotsU;
                result.DomainU = new Interval(result.DomainU.T0, newT1);
            }
            else if (direction == 1)
            {
                double domainSpan = result.DomainV.Length;
                double newT1 = result.DomainV.T1 + domainSpan;
                var lastRow = new ControlPoint[result.ControlPointCountU];
                var secondLastRow = new ControlPoint[result.ControlPointCountU];
                for (int i = 0; i < result.ControlPointCountU; i++)
                {
                    lastRow[i] = result._controlPoints[i, result.ControlPointCountV - 1];
                    secondLastRow[i] = result._controlPoints[i, result.ControlPointCountV - 2];
                }
                var newCP = new ControlPoint[result.ControlPointCountU, result.ControlPointCountV + 1];
                for (int i = 0; i < result.ControlPointCountU; i++)
                    for (int j = 0; j < result.ControlPointCountV; j++)
                        newCP[i, j] = result._controlPoints[i, j];
                for (int i = 0; i < result.ControlPointCountU; i++)
                {
                    if (smooth)
                    {
                        Vector3d tangent = lastRow[i].Location - secondLastRow[i].Location;
                        tangent.Unitize();
                        newCP[i, result.ControlPointCountV] = new ControlPoint(lastRow[i].Location + tangent * length);
                    }
                    else
                    {
                        newCP[i, result.ControlPointCountV] = new ControlPoint(lastRow[i].Location);
                    }
                }
                var newKnotsV = new List<double>(result._knotsV);
                for (int i = 0; i <= _degreeV; i++)
                    newKnotsV.Add(newT1);
                result._controlPoints = newCP;
                result._knotsV = newKnotsV;
                result.DomainV = new Interval(result.DomainV.T0, newT1);
            }
            return result;
        }

        /// <summary>
        /// 分裂曲面
        /// </summary>
        /// <param name="parameter">分裂参数</param>
        /// <param name="direction">0=U方向, 1=V方向</param>
        /// <returns>分裂后的两个曲面，失败返回null</returns>
        public new NurbsSurface[]? Split(double parameter, int direction)
        {
            if (direction != 0 && direction != 1) return null;
            var domain = direction == 0 ? DomainU : DomainV;
            if (parameter <= domain.T0 + GeometryMath.Epsilon || parameter >= domain.T1 - GeometryMath.Epsilon)
                return null;

            var nurbsCopy = (NurbsSurface)Duplicate();
            if (direction == 0)
                nurbsCopy = nurbsCopy.InsertKnotU(parameter, nurbsCopy.DegreeU);
            else
                nurbsCopy = nurbsCopy.InsertKnotV(parameter, nurbsCopy.DegreeV);

            int splitSpan;
            if (direction == 0)
                splitSpan = BSplineBasis.FindSpan(nurbsCopy.DegreeU, parameter, nurbsCopy.KnotsU);
            else
                splitSpan = BSplineBasis.FindSpan(nurbsCopy.DegreeV, parameter, nurbsCopy.KnotsV);

            if (direction == 0)
            {
                int cpU1 = splitSpan + 1;
                int cpU2 = nurbsCopy.ControlPointCountU - splitSpan;
                var surf1 = ExtractSubSurface(nurbsCopy, 0, 0, cpU1, nurbsCopy.ControlPointCountV, direction, parameter, true);
                var surf2 = ExtractSubSurface(nurbsCopy, splitSpan - nurbsCopy.DegreeU + 1, 0, cpU2, nurbsCopy.ControlPointCountV, direction, parameter, false);
                if (surf1 != null && surf2 != null) return new[] { surf1, surf2 };
            }
            else
            {
                int cpV1 = splitSpan + 1;
                int cpV2 = nurbsCopy.ControlPointCountV - splitSpan;
                var surf1 = ExtractSubSurface(nurbsCopy, 0, 0, nurbsCopy.ControlPointCountU, cpV1, direction, parameter, true);
                var surf2 = ExtractSubSurface(nurbsCopy, 0, splitSpan - nurbsCopy.DegreeV + 1, nurbsCopy.ControlPointCountU, cpV2, direction, parameter, false);
                if (surf1 != null && surf2 != null) return new[] { surf1, surf2 };
            }
            return null;
        }

        private static NurbsSurface? ExtractSubSurface(NurbsSurface source, int startU, int startV, int countU, int countV, int direction, double splitParam, bool isLower)
        {
            if (countU < source.DegreeU + 1 || countV < source.DegreeV + 1) return null;
            if (startU < 0 || startV < 0 || startU + countU > source.ControlPointCountU || startV + countV > source.ControlPointCountV)
                return null;
            var newCP = new ControlPoint[countU, countV];
            for (int i = 0; i < countU; i++)
                for (int j = 0; j < countV; j++)
                    newCP[i, j] = source.ControlPoints[startU + i, startV + j];

            var knotsU = new List<double>();
            var knotsV = new List<double>();
            if (direction == 0)
            {
                for (int i = startU; i < startU + countU + source.DegreeU && i < source.KnotsU.Count; i++)
                {
                    knotsU.Add(source.KnotsU[i]);
                }
                int requiredKnotCountU = countU + source.DegreeU + 1;
                int paddingU = requiredKnotCountU - knotsU.Count;
                if (paddingU < 0)
                    return null;
                for (int i = 0; i < paddingU; i++)
                    knotsU.Add(splitParam);
                knotsV = new List<double>(source.KnotsV);
            }
            else
            {
                knotsU = new List<double>(source.KnotsU);
                for (int i = startV; i < startV + countV + source.DegreeV && i < source.KnotsV.Count; i++)
                {
                    knotsV.Add(source.KnotsV[i]);
                }
                int requiredKnotCountV = countV + source.DegreeV + 1;
                int paddingV = requiredKnotCountV - knotsV.Count;
                if (paddingV < 0)
                    return null;
                for (int i = 0; i < paddingV; i++)
                    knotsV.Add(splitParam);
            }

            return new NurbsSurface(source.DegreeU, source.DegreeV, knotsU, knotsV, newCP);
        }

        #region 静态工厂方法

        /// <summary>
        /// 从插值点创建NURBS曲面
        /// </summary>
        /// <param name="points">插值点网格</param>
        /// <param name="degreeU">U方向阶数</param>
        /// <param name="degreeV">V方向阶数</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateFromPoints(Point3d[,] points, int degreeU = 3, int degreeV = 3)
        {
            int cpCountU = points.GetLength(0);
            int cpCountV = points.GetLength(1);
            var controlPoints = new ControlPoint[cpCountU, cpCountV];
            for (int i = 0; i < cpCountU; i++)
                for (int j = 0; j < cpCountV; j++)
                    controlPoints[i, j] = new ControlPoint(points[i, j]);
            var knotsU = GeometryMath.CreateClampedUniformKnotVector(cpCountU, degreeU);
            var knotsV = GeometryMath.CreateClampedUniformKnotVector(cpCountV, degreeV);
            return new NurbsSurface(degreeU, degreeV, knotsU, knotsV, controlPoints);
        }

        /// <summary>
        /// 从控制点创建NURBS曲面
        /// </summary>
        /// <param name="controlPoints">控制点网格</param>
        /// <param name="degreeU">U方向阶数</param>
        /// <param name="degreeV">V方向阶数</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateFromControlPoints(ControlPoint[,] controlPoints, int degreeU = 3, int degreeV = 3)
        {
            int cpCountU = controlPoints.GetLength(0);
            int cpCountV = controlPoints.GetLength(1);
            var knotsU = GeometryMath.CreateClampedUniformKnotVector(cpCountU, degreeU);
            var knotsV = GeometryMath.CreateClampedUniformKnotVector(cpCountV, degreeV);
            return new NurbsSurface(degreeU, degreeV, knotsU, knotsV, controlPoints);
        }

        /// <summary>
        /// 从圆锥创建NURBS曲面
        /// </summary>
        /// <param name="cone">圆锥</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateFromCone(Cone cone)
        {
            int degreeU = 2, degreeV = 1, cpCountU = 9, cpCountV = 2;
            var surface = new NurbsSurface(degreeU, degreeV, cpCountU, cpCountV);
            double radius = cone.Radius;
            double height = cone.Height;
            Point3d basePoint = cone.BasePoint;
            Vector3d axis = cone.Plane.ZAxis;
            GetPerpendicularAxes(axis, out Vector3d xAxis, out Vector3d yAxis);

            double wArc = Math.Cos(Math.PI / 4);

            double[] knotsU = { 0, 0, 0, 0.25, 0.25, 0.5, 0.5, 0.75, 0.75, 1, 1, 1 };
            for (int i = 0; i < knotsU.Length; i++) surface._knotsU[i] = knotsU[i];
            surface._knotsV[0] = 0.0; surface._knotsV[1] = 0.0;
            surface._knotsV[2] = 1.0; surface._knotsV[3] = 1.0;

            (double sx, double sy, double w)[] uCP = new (double, double, double)[9];
            uCP[0] = ( 1,  0, 1.0);
            uCP[2] = ( 0,  1, 1.0);
            uCP[4] = (-1,  0, 1.0);
            uCP[6] = ( 0, -1, 1.0);
            uCP[8] = ( 1,  0, 1.0);
            uCP[1] = ( 1,  1, wArc);
            uCP[3] = (-1,  1, wArc);
            uCP[5] = (-1, -1, wArc);
            uCP[7] = ( 1, -1, wArc);

            Point3d apexPoint = basePoint + height * axis;

            for (int i = 0; i < 9; i++)
            {
                Vector3d radialDir = uCP[i].sx * xAxis + uCP[i].sy * yAxis;
                Point3d baseCirclePoint = basePoint + radius * radialDir;
                double w = uCP[i].w;
                surface._controlPoints[i, 0] = new ControlPoint(baseCirclePoint, w);
                surface._controlPoints[i, 1] = new ControlPoint(apexPoint, w);
            }

            surface.IsRational = true;
            surface.DomainU = new Interval(0, 1);
            surface.DomainV = new Interval(0, 1);
            return surface;
        }

        /// <summary>
        /// 从圆柱创建NURBS曲面
        /// <para>★ [2026-06-27修复] 正确使用Height1/Height2而非假设height1=0</para>
        /// <para>控制点位于切线交点（非圆弧上），权重cos(π/4)=√2/2，节点向量[0,1]标准化</para>
        /// <para>V方向：V=0对应Height1端圆，V=1对应Height2端圆</para>
        /// </summary>
        /// <param name="cylinder">圆柱</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateFromCylinder(Cylinder cylinder)
        {
            int degreeU = 2, degreeV = 1, cpCountU = 9, cpCountV = 2;
            var surface = new NurbsSurface(degreeU, degreeV, cpCountU, cpCountV);
            double radius = cylinder.Radius;
            Point3d circleCenter = cylinder.Circle.Plane.Origin;
            Vector3d axis = cylinder.Circle.Plane.ZAxis;
            double h1 = cylinder.Height1;
            double h2 = cylinder.Height2;
            GetPerpendicularAxes(axis, out Vector3d xAxis, out Vector3d yAxis);

            double wArc = Math.Cos(Math.PI / 4);

            double[] knotsU = { 0, 0, 0, 0.25, 0.25, 0.5, 0.5, 0.75, 0.75, 1, 1, 1 };
            for (int i = 0; i < knotsU.Length; i++) surface._knotsU[i] = knotsU[i];
            surface._knotsV[0] = 0.0; surface._knotsV[1] = 0.0;
            surface._knotsV[2] = 1.0; surface._knotsV[3] = 1.0;

            (double sx, double sy, double w)[] uCP = new (double, double, double)[9];
            uCP[0] = ( 1,  0, 1.0);
            uCP[2] = ( 0,  1, 1.0);
            uCP[4] = (-1,  0, 1.0);
            uCP[6] = ( 0, -1, 1.0);
            uCP[8] = ( 1,  0, 1.0);
            uCP[1] = ( 1,  1, wArc);
            uCP[3] = (-1,  1, wArc);
            uCP[5] = (-1, -1, wArc);
            uCP[7] = ( 1, -1, wArc);

            for (int i = 0; i < 9; i++)
            {
                Vector3d radialDir = uCP[i].sx * xAxis + uCP[i].sy * yAxis;
                Point3d bottomCirclePoint = circleCenter + h1 * axis + radius * radialDir;
                Point3d topCirclePoint = circleCenter + h2 * axis + radius * radialDir;
                double w = uCP[i].w;
                surface._controlPoints[i, 0] = new ControlPoint(bottomCirclePoint, w);
                surface._controlPoints[i, 1] = new ControlPoint(topCirclePoint, w);
            }

            surface.IsRational = true;
            surface.DomainU = new Interval(0, 1);
            surface.DomainV = new Interval(0, 1);
            return surface;
        }

        /// <summary>
        /// 从球体创建NURBS曲面
        /// </summary>
        /// <param name="sphere">球体</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateFromSphere(Sphere sphere)
        {
            int degreeU = 2, degreeV = 2, cpCountU = 9, cpCountV = 5;
            var surface = new NurbsSurface(degreeU, degreeV, cpCountU, cpCountV);
            double radius = sphere.Radius;
            Point3d center = sphere.Center;

            double wArc = Math.Cos(Math.PI / 4);

            double[] knotsU = { 0, 0, 0, 0.25, 0.25, 0.5, 0.5, 0.75, 0.75, 1, 1, 1 };
            double[] knotsV = { 0, 0, 0, 0.5, 0.5, 1, 1, 1 };
            for (int i = 0; i < knotsU.Length; i++) surface._knotsU[i] = knotsU[i];
            for (int j = 0; j < knotsV.Length; j++) surface._knotsV[j] = knotsV[j];

            (double sx, double sy, double wu)[] uCP = new (double, double, double)[9];
            uCP[0] = ( 1,  0, 1.0);
            uCP[2] = ( 0,  1, 1.0);
            uCP[4] = (-1,  0, 1.0);
            uCP[6] = ( 0, -1, 1.0);
            uCP[8] = ( 1,  0, 1.0);
            uCP[1] = ( 1,  1, wArc);
            uCP[3] = (-1,  1, wArc);
            uCP[5] = (-1, -1, wArc);
            uCP[7] = ( 1, -1, wArc);

            double[] vR = { 0, radius, radius, radius, 0 };
            double[] vZ = { radius, radius, 0, -radius, -radius };
            double[] vW = { 1.0, wArc, 1.0, wArc, 1.0 };

            for (int j = 0; j < 5; j++)
            {
                double r = vR[j];
                double z = vZ[j];
                double wv = vW[j];
                for (int i = 0; i < 9; i++)
                {
                    double x = r * uCP[i].sx;
                    double y = r * uCP[i].sy;
                    double w = uCP[i].wu * wv;
                    Point3d point = center + new Vector3d(x, y, z);
                    surface._controlPoints[i, j] = new ControlPoint(point, w);
                }
            }

            surface.IsRational = true;
            surface.DomainU = new Interval(0, 1);
            surface.DomainV = new Interval(0, 1);
            return surface;
        }

        /// <summary>
        /// 从椭球体创建NURBS曲面
        /// 对标Rhino：椭球体 = 球体 + 非均匀缩放
        /// </summary>
        /// <param name="ellipsoid">椭球体</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateFromEllipsoid(Ellipsoid ellipsoid)
        {
            // 先创建单位球体NURBS曲面，再通过非均匀缩放变换得到椭球
            var sphere = new Sphere(Point3d.Origin, 1.0);
            var surface = CreateFromSphere(sphere);
            var scale = Feii.Core.Geometry.Transform.Diagonal(ellipsoid.RadiusA, ellipsoid.RadiusB, ellipsoid.RadiusC);
            surface.Transform(scale);
            var translation = Feii.Core.Geometry.Transform.Translation(ellipsoid.Center - Point3d.Origin);
            surface.Transform(translation);
            return surface;
        }

        /// <summary>
        /// 从圆环创建NURBS曲面
        /// </summary>
        /// <param name="torus">圆环</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateFromTorus(Torus torus)
        {
            int degreeU = 2, degreeV = 2, cpCountU = 9, cpCountV = 9;
            var surface = new NurbsSurface(degreeU, degreeV, cpCountU, cpCountV);
            double majorRadius = torus.MajorRadius;
            double minorRadius = torus.MinorRadius;
            Point3d center = torus.Center;
            Vector3d axis = torus.Plane.ZAxis;
            GetPerpendicularAxes(axis, out Vector3d xAxis, out Vector3d yAxis);

            double wArc = Math.Cos(Math.PI / 4);

            double[] knots = { 0, 0, 0, 0.25, 0.25, 0.5, 0.5, 0.75, 0.75, 1, 1, 1 };
            for (int i = 0; i < knots.Length; i++) surface._knotsU[i] = knots[i];
            for (int j = 0; j < knots.Length; j++) surface._knotsV[j] = knots[j];

            (double sx, double sy, double wu)[] uCP = new (double, double, double)[9];
            uCP[0] = ( 1,  0, 1.0);
            uCP[2] = ( 0,  1, 1.0);
            uCP[4] = (-1,  0, 1.0);
            uCP[6] = ( 0, -1, 1.0);
            uCP[8] = ( 1,  0, 1.0);
            uCP[1] = ( 1,  1, wArc);
            uCP[3] = (-1,  1, wArc);
            uCP[5] = (-1, -1, wArc);
            uCP[7] = ( 1, -1, wArc);

            (double dx, double dz, double wv)[] vCP = new (double, double, double)[9];
            vCP[0] = ( minorRadius,  0,          1.0);
            vCP[2] = ( 0,           minorRadius, 1.0);
            vCP[4] = (-minorRadius,  0,          1.0);
            vCP[6] = ( 0,          -minorRadius, 1.0);
            vCP[8] = ( minorRadius,  0,          1.0);
            vCP[1] = ( minorRadius,  minorRadius, wArc);
            vCP[3] = (-minorRadius,  minorRadius, wArc);
            vCP[5] = (-minorRadius, -minorRadius, wArc);
            vCP[7] = ( minorRadius, -minorRadius, wArc);

            for (int j = 0; j < 9; j++)
            {
                double rho = majorRadius + vCP[j].dx;
                double z = vCP[j].dz;
                double wv = vCP[j].wv;
                for (int i = 0; i < 9; i++)
                {
                    Vector3d pos = rho * (uCP[i].sx * xAxis + uCP[i].sy * yAxis) + z * axis;
                    Point3d point = center + pos;
                    double w = uCP[i].wu * wv;
                    surface._controlPoints[i, j] = new ControlPoint(point, w);
                }
            }

            surface.IsRational = true;
            surface.DomainU = new Interval(0, 1);
            surface.DomainV = new Interval(0, 1);
            return surface;
        }

        /// <summary>
        /// 从旋转曲线创建NURBS曲面
        /// </summary>
        /// <param name="revoluteCurve">母线</param>
        /// <param name="axis">旋转轴</param>
        /// <param name="angleDomain">旋转角度域</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateFromRevolution(Curves.Curve revoluteCurve, Line axis, Interval angleDomain)
        {
            var revSurface = new RevSurface(revoluteCurve, axis, angleDomain);
            return revSurface.ToNurbsSurface();
        }

        /// <summary>
        /// 创建直纹面
        /// </summary>
        /// <param name="curveA">第一条曲线</param>
        /// <param name="curveB">第二条曲线</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateRuledSurface(Curves.Curve curveA, Curves.Curve curveB)
        {
            var nurbsA = curveA.ToNurbsCurve();
            var nurbsB = curveB.ToNurbsCurve();
            if (nurbsA == null || nurbsB == null)
                throw new ArgumentException("无法将曲线转换为NURBS曲线");

            int degreeV = Math.Max(nurbsA.Degree, nurbsB.Degree);
            int cpCountU = 2;
            int cpCountV = Math.Max(nurbsA.ControlPointCount, nurbsB.ControlPointCount);
            var surface = new NurbsSurface(1, degreeV, cpCountU, cpCountV);

            for (int j = 0; j < nurbsA.ControlPointCount; j++)
                surface._controlPoints[0, j] = nurbsA.ControlPoints[j];
            for (int j = 0; j < nurbsB.ControlPointCount; j++)
                surface._controlPoints[1, j] = nurbsB.ControlPoints[j];

            surface._knotsU[0] = 0.0; surface._knotsU[1] = 0.0;
            surface._knotsU[2] = 1.0; surface._knotsU[3] = 1.0;

            for (int j = 0; j < nurbsA.KnotCount && j < surface._knotsV.Count; j++)
                surface._knotsV[j] = nurbsA.Knots[j];

            return surface;
        }

        /// <summary>
        /// 从2-4条边缘曲线创建曲面（Coons面算法）
        /// 对标 Rhino EdgeSrf 命令
        /// 2条边：直纹面；3条边：退化Coons面；4条边：标准双线性Coons面
        /// </summary>
        /// <param name="edgeCurves">边缘曲线列表，2-4条，必须形成封闭环</param>
        /// <returns>NURBS曲面；失败返回null</returns>
        public static NurbsSurface? CreateFromEdgeCurves(List<Curves.Curve> edgeCurves)
        {
            ArgumentNullException.ThrowIfNull(edgeCurves);
            if (edgeCurves.Count < 2 || edgeCurves.Count > 4)
                return null;

            // 2条边：直纹面
            if (edgeCurves.Count == 2)
                return CreateRuledSurface(edgeCurves[0], edgeCurves[1]);

            // 转换为NURBS曲线
            var nurbsCurves = new List<NurbsCurve>();
            foreach (var curve in edgeCurves)
            {
                var nurbs = curve.ToNurbsCurve();
                if (nurbs is null) return null;
                nurbsCurves.Add(nurbs);
            }

            // 3条边：退化Coons面，第4条边为零长度（退化为点）
            if (edgeCurves.Count == 3)
                return CreateCoonsSurface3(nurbsCurves[0], nurbsCurves[1], nurbsCurves[2]);

            // 4条边：标准双线性Coons面
            return CreateCoonsSurface4(nurbsCurves[0], nurbsCurves[1], nurbsCurves[2], nurbsCurves[3]);
        }

        /// <summary>
        /// 三边退化Coons面
        /// 边排列：C0(u)=底边, C1(u)=顶边(退化), C2(v)=左边, C3(v)=右边
        /// 三角形：C0和C2共享起点，C0和C3共享终点，C2和C3共享终点（三角形顶点）
        /// </summary>
        private static NurbsSurface? CreateCoonsSurface3(NurbsCurve c0, NurbsCurve c2, NurbsCurve c3)
        {
            // 重新参数化所有曲线到[0,1]
            var bottom = ReparameterizeToUnit(c0);
            var left = ReparameterizeToUnit(c2);
            var right = ReparameterizeToUnit(c3);

            if (bottom is null || left is null || right is null) return null;

            // 三角Coons面：顶边退化为一个点（三角形顶点=left终点=right终点）
            var topPoint = left.PointAt(1.0);
            int n = Math.Max(bottom.ControlPointCount, Math.Max(left.ControlPointCount, right.ControlPointCount));

            // 统一曲线度数和控制点数
            int maxDeg = Math.Max(bottom.Degree, Math.Max(left.Degree, right.Degree));
            bottom = ElevateAndRefine(bottom, maxDeg, n);
            left = ElevateAndRefine(left, maxDeg, n);
            right = ElevateAndRefine(right, maxDeg, n);

            if (bottom is null || left is null || right is null) return null;

            // 角点
            var p00 = bottom.PointAt(0.0);  // 底边起点 = 左边起点
            var p10 = bottom.PointAt(1.0);  // 底边终点 = 右边起点
            var p01 = topPoint;              // 顶点 = 左边终点 = 右边终点

            // 构建Coons面控制点
            // S(u,v) = (1-v)*C0(u) + v*Ptop + (1-u)*C2(v) + u*C3(v)
            //          - [(1-u)(1-v)*P00 + u(1-v)*P10 + (1-u)v*P01 + uv*P11]
            // 其中P11=P01（退化角），Ptop=P01
            int cpCount = bottom.ControlPointCount;
            var surface = new NurbsSurface(maxDeg, maxDeg, cpCount, cpCount);

            // 设置U方向节点向量（使用bottom的节点向量）
            for (int i = 0; i < bottom.KnotCount && i < surface._knotsV.Count; i++)
                surface._knotsV[i] = bottom.Knots[i];
            for (int i = 0; i < left.KnotCount && i < surface._knotsU.Count; i++)
                surface._knotsU[i] = left.Knots[i];

            // 计算控制点：Coons面 = L1 + L2 - B
            for (int i = 0; i < cpCount; i++)
            {
                double u = (double)i / (cpCount - 1);
                for (int j = 0; j < cpCount; j++)
                {
                    double v = (double)j / (cpCount - 1);

                    // L1: V方向直纹面 (1-v)*C0(u) + v*Ptop
                    var l1 = (1 - v) * bottom.ControlPoints[i].Location + v * p01;

                    // L2: U方向直纹面 (1-u)*C2(v) + u*C3(v)
                    var l2 = (1 - u) * left.ControlPoints[j].Location + u * right.ControlPoints[j].Location;

                    // B: 双线性修正项
                    var b = (1 - u) * (1 - v) * p00 + u * (1 - v) * p10
                          + (1 - u) * v * p01 + u * v * p01;

                    var pt = l1 + l2 - (Vector3d)b;
                    surface._controlPoints[i, j] = new ControlPoint(pt);
                }
            }

            return surface;
        }

        /// <summary>
        /// 四边标准双线性Coons面
        /// S(u,v) = L1(u,v) + L2(u,v) - B(u,v)
        /// L1 = (1-v)*C0(u) + v*C1(u)  -- V方向直纹面
        /// L2 = (1-u)*C2(v) + u*C3(v)  -- U方向直纹面
        /// B = 双线性插值修正项
        /// </summary>
        private static NurbsSurface? CreateCoonsSurface4(NurbsCurve c0, NurbsCurve c1, NurbsCurve c2, NurbsCurve c3)
        {
            // 重新参数化到[0,1]
            var bottom = ReparameterizeToUnit(c0);
            var top = ReparameterizeToUnit(c1);
            var left = ReparameterizeToUnit(c2);
            var right = ReparameterizeToUnit(c3);

            if (bottom is null || top is null || left is null || right is null) return null;

            // 统一曲线度数和控制点数
            int maxDeg = Math.Max(Math.Max(bottom.Degree, top.Degree), Math.Max(left.Degree, right.Degree));
            int maxCp = Math.Max(Math.Max(bottom.ControlPointCount, top.ControlPointCount),
                Math.Max(left.ControlPointCount, right.ControlPointCount));

            bottom = ElevateAndRefine(bottom, maxDeg, maxCp);
            top = ElevateAndRefine(top, maxDeg, maxCp);
            left = ElevateAndRefine(left, maxDeg, maxCp);
            right = ElevateAndRefine(right, maxDeg, maxCp);

            if (bottom is null || top is null || left is null || right is null) return null;

            // 角点
            var p00 = bottom.PointAt(0.0);  // 底边起点 = 左边起点
            var p10 = bottom.PointAt(1.0);  // 底边终点 = 右边起点
            var p01 = top.PointAt(0.0);     // 顶边起点 = 左边终点
            var p11 = top.PointAt(1.0);     // 顶边终点 = 右边终点

            int cpCount = bottom.ControlPointCount;
            var surface = new NurbsSurface(maxDeg, maxDeg, cpCount, cpCount);

            // 设置节点向量
            for (int i = 0; i < bottom.KnotCount && i < surface._knotsV.Count; i++)
                surface._knotsV[i] = bottom.Knots[i];
            for (int i = 0; i < left.KnotCount && i < surface._knotsU.Count; i++)
                surface._knotsU[i] = left.Knots[i];

            // 计算控制点：Coons面 = L1 + L2 - B
            for (int i = 0; i < cpCount; i++)
            {
                double u = (double)i / (cpCount - 1);
                for (int j = 0; j < cpCount; j++)
                {
                    double v = (double)j / (cpCount - 1);

                    // L1: V方向直纹面 (1-v)*C0(u) + v*C1(u)
                    var l1 = (1 - v) * bottom.ControlPoints[i].Location + v * top.ControlPoints[i].Location;

                    // L2: U方向直纹面 (1-u)*C2(v) + u*C3(v)
                    var l2 = (1 - u) * left.ControlPoints[j].Location + u * right.ControlPoints[j].Location;

                    // B: 双线性修正项
                    var b = (1 - u) * (1 - v) * p00 + u * (1 - v) * p10
                          + (1 - u) * v * p01 + u * v * p11;

                    var pt = l1 + l2 - (Vector3d)b;
                    surface._controlPoints[i, j] = new ControlPoint(pt);
                }
            }

            return surface;
        }

        /// <summary>
        /// 将NURBS曲线重新参数化到[0,1]区间
        /// </summary>
        private static NurbsCurve? ReparameterizeToUnit(NurbsCurve curve)
        {
            var domain = curve.Domain;
            if (Math.Abs(domain.Length) < 1e-10) return null;

            var dup = curve.Duplicate() as NurbsCurve;
            if (dup is null) return null;

            // 缩放节点向量到[0,1]
            double t0 = domain.T0, len = domain.Length;
            for (int i = 0; i < dup.KnotCount; i++)
                dup.Knots[i] = (dup.Knots[i] - t0) / len;

            return dup;
        }

        /// <summary>
        /// 升阶并细化曲线到指定度数和控制点数
        /// </summary>
        private static NurbsCurve? ElevateAndRefine(NurbsCurve curve, int targetDegree, int targetCpCount)
        {
            var result = curve.Duplicate() as NurbsCurve;
            if (result is null) return null;

            // 升阶
            if (result.Degree < targetDegree)
                result.ElevateDegree(targetDegree);

            // 如果控制点数不足，通过节点插入增加控制点
            int currentCp = result.ControlPointCount;
            if (currentCp < targetCpCount)
            {
                int knotsToInsert = targetCpCount - currentCp;
                var domain = result.Domain;
                for (int i = 1; i <= knotsToInsert; i++)
                {
                    double t = domain.T0 + (domain.Length * i) / (knotsToInsert + 1);
                    result.InsertKnot(t, 1);
                }
            }

            return result;
        }

        /// <summary>
        /// 创建放样曲面
        /// </summary>
        /// <param name="curves">截面曲线列表</param>
        /// <param name="loftType">放样类型</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateLoftedSurface(List<Curves.Curve> curves, LoftType loftType = LoftType.Normal)
        {
            return CreateLoftedSurface(curves, new LoftOptions { Type = loftType });
        }

        /// <summary>
        /// 使用高级选项创建放样曲面
        /// 支持三种放样类型：
        /// - Normal: 三次NURBS插值，曲面精确通过所有截面曲线，U方向度数为3
        /// - Loose: 直接使用截面曲线控制点作为曲面控制点，U方向度数为curveCount-1
        /// - Tight: 五次NURBS插值，更紧密的拟合，U方向度数为5
        /// </summary>
        /// <param name="curves">截面曲线列表</param>
        /// <param name="options">放样选项</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateLoftedSurface(List<Curves.Curve> curves, LoftOptions options)
        {
            ArgumentNullException.ThrowIfNull(curves);
            ArgumentNullException.ThrowIfNull(options);
            if (curves.Count < 2)
                throw new ArgumentException("放样至少需要2条截面曲线");

            // 容差保护：Tolerance必须为正值，否则回退到 Precision.Confusion
            double tolerance = options.Tolerance > 0 ? options.Tolerance : Precision.Confusion;

            int curveCount = curves.Count;

            // 转换所有曲线为NURBS曲线
            var nurbsCurves = new List<NurbsCurve>();
            foreach (var curve in curves)
            {
                var nc = curve.ToNurbsCurve();
                if (nc is null) throw new ArgumentException("无法将曲线转换为NURBS曲线");
                nurbsCurves.Add(nc);
            }

            // 退化检查：相邻截面曲线起点距离小于容差视为重合，会产生退化曲面
            // 参考 OCCT GeomAPI_PointsToBSpline 的退化点检测
            for (int i = 1; i < curveCount; i++)
            {
                var prevStart = nurbsCurves[i - 1].PointAt(nurbsCurves[i - 1].Domain.T0);
                var currStart = nurbsCurves[i].PointAt(nurbsCurves[i].Domain.T0);
                if (prevStart.DistanceTo(currStart) < tolerance)
                    throw new ArgumentException(
                        $"第{i}条截面曲线起点与前一条过于接近（距离<{tolerance}），将产生退化放样曲面");
            }

            // 曲线方向对齐：确保所有截面曲线方向一致
            if (options.AlignCurves)
                AlignCurveDirections(nurbsCurves, tolerance);

            // 统一V方向：将所有曲线提升到相同度数并统一节点向量
            UnifyCurvesVDirection(nurbsCurves, tolerance, out int degreeV, out int cpCountV, out List<double> knotsV);

            // 根据放样类型选择U方向构建方式
            return options.Type switch
            {
                LoftType.Loose => CreateLoftedSurfaceLoose(nurbsCurves, degreeV, cpCountV, knotsV),
                LoftType.Tight => CreateLoftedSurfaceInterpolated(nurbsCurves, degreeV, cpCountV, knotsV, degreeU: 5),
                _ => CreateLoftedSurfaceInterpolated(nurbsCurves, degreeV, cpCountV, knotsV, degreeU: 3)
            };
        }

        /// <summary>
        /// 对齐截面曲线方向
        /// 确保所有曲线的参数方向一致，避免产生扭曲曲面
        /// 以第一条曲线为基准，翻转方向相反的曲线
        /// <param name="tolerance">方向判断容差：起点-起点距离与起点-终点距离之差小于此值时不翻转</param>
        /// </summary>
        private static void AlignCurveDirections(List<NurbsCurve> curves, double tolerance)
        {
            if (curves.Count < 2) return;

            // 获取基准曲线的起点和终点
            var refStart = curves[0].PointAt(curves[0].Domain.T0);
            var refEnd = curves[0].PointAt(curves[0].Domain.T1);

            for (int i = 1; i < curves.Count; i++)
            {
                var curveStart = curves[i].PointAt(curves[i].Domain.T0);
                var curveEnd = curves[i].PointAt(curves[i].Domain.T1);

                // 比较起点与起点、终点与终点的距离
                // 如果起点离终点更近，说明方向相反，需要翻转
                double startToStartDist = curveStart.DistanceTo(refStart);
                double startToEndDist = curveStart.DistanceTo(refEnd);

                // 距离差小于容差时不翻转，避免微小数值差导致错误翻转
                if (startToEndDist < startToStartDist - tolerance)
                    curves[i].Reverse();
            }
        }

        /// <summary>
        /// 统一所有截面曲线的V方向（度数和节点向量）
        /// 将所有曲线提升到最高度数，并插入节点使节点向量一致
        /// <param name="tolerance">节点相等判断容差，替代 GeometryMath.Epsilon</param>
        /// </summary>
        private static void UnifyCurvesVDirection(List<NurbsCurve> nurbsCurves, double tolerance,
            out int degreeV, out int cpCountV, out List<double> knotsV)
        {
            // 提升到统一度数
            int maxDegree = nurbsCurves.Max(c => c.Degree);
            foreach (var nc in nurbsCurves)
            {
                if (nc.Degree < maxDegree)
                    nc.IncreaseDegree(maxDegree);
            }

            // 合并所有节点向量
            var unifiedKnots = new List<double>();
            foreach (var nc in nurbsCurves)
            {
                foreach (var k in nc.Knots)
                {
                    bool exists = false;
                    foreach (var uk in unifiedKnots)
                    {
                        if (Math.Abs(k - uk) < tolerance)
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (!exists)
                        unifiedKnots.Add(k);
                }
            }
            unifiedKnots.Sort();

            // 插入缺失的节点
            foreach (var nc in nurbsCurves)
            {
                foreach (var k in unifiedKnots)
                {
                    if (k > nc.Domain.T0 + tolerance && k < nc.Domain.T1 - tolerance)
                    {
                        int currentMult = GetKnotMultiplicity(nc.Knots, k);
                        int targetMult = GetKnotMultiplicity(unifiedKnots, k);
                        if (targetMult > currentMult)
                            nc.InsertKnot(k, targetMult - currentMult);
                    }
                }
            }

            degreeV = maxDegree;
            cpCountV = nurbsCurves[0].ControlPointCount;
            knotsV = new List<double>(nurbsCurves[0].Knots);
        }

        /// <summary>
        /// 创建Loose类型放样曲面
        /// 直接使用截面曲线的控制点作为曲面控制点
        /// U方向度数为curveCount-1，曲面不保证通过中间截面
        /// </summary>
        private static NurbsSurface CreateLoftedSurfaceLoose(
            List<NurbsCurve> nurbsCurves, int degreeV, int cpCountV, List<double> knotsV)
        {
            int curveCount = nurbsCurves.Count;
            int degreeU = curveCount - 1;
            int cpCountU = curveCount;

            var surface = new NurbsSurface(degreeU, degreeV, cpCountU, cpCountV);
            for (int i = 0; i < curveCount; i++)
                for (int j = 0; j < cpCountV; j++)
                    surface._controlPoints[i, j] = nurbsCurves[i].ControlPoints[j];

            var knotsU = GeometryMath.CreateClampedUniformKnotVector(cpCountU, degreeU);
            for (int i = 0; i < knotsU.Count; i++) surface._knotsU[i] = knotsU[i];
            for (int j = 0; j < knotsV.Count && j < surface._knotsV.Count; j++)
                surface._knotsV[j] = knotsV[j];

            return surface;
        }

        /// <summary>
        /// 创建插值类型放样曲面（Normal/Tight）
        /// 使用NURBS曲面插值算法，曲面精确通过所有截面曲线
        /// 参考《The NURBS Book》Section 10.3 曲面插值理论
        ///
        /// 算法步骤：
        /// 1. 计算截面曲线质心的弦长参数化
        /// 2. 构建U方向三次/五次节点向量
        /// 3. 对每行控制点（V方向），求解NURBS插值系统得到曲面控制点
        /// </summary>
        private static NurbsSurface CreateLoftedSurfaceInterpolated(
            List<NurbsCurve> nurbsCurves, int degreeV, int cpCountV,
            List<double> knotsV, int degreeU)
        {
            int curveCount = nurbsCurves.Count;

            // 当截面数不足时，降低度数
            if (curveCount <= degreeU)
                degreeU = curveCount - 1;

            // 步骤1：计算截面质心的弦长参数化
            var centroids = new List<Point3d>();
            foreach (var nc in nurbsCurves)
                centroids.Add(ComputeCurveCentroid(nc));

            var uParameters = ComputeChordLengthParameters(centroids);

            // 步骤2：构建U方向节点向量
            var knotsU = ComputeInterpolationKnotVector(uParameters, degreeU, curveCount);

            // 步骤3：对每行控制点进行U方向插值
            // 曲面控制点数U方向 = curveCount（插值点数 = 截面数）
            int cpCountU = curveCount;
            var surfaceControlPoints = new ControlPoint[cpCountU, cpCountV];

            for (int j = 0; j < cpCountV; j++)
            {
                // 收集第j行控制点（来自每条截面曲线的第j个控制点）
                var rowPoints = new List<Point3d>();
                for (int i = 0; i < curveCount; i++)
                    rowPoints.Add(nurbsCurves[i].ControlPoints[j].Location);

                // 求解插值系统得到曲面U方向控制点
                var interpolatedCps = SolveSurfaceInterpolation(rowPoints, uParameters, knotsU, degreeU);

                for (int i = 0; i < cpCountU; i++)
                    surfaceControlPoints[i, j] = interpolatedCps[i];
            }

            return new NurbsSurface(degreeU, degreeV, knotsU, knotsV, surfaceControlPoints);
        }

        /// <summary>
        /// 计算NURBS曲线的质心（控制点的加权平均）
        /// </summary>
        private static Point3d ComputeCurveCentroid(NurbsCurve curve)
        {
            double x = 0, y = 0, z = 0;
            int count = curve.ControlPointCount;
            for (int i = 0; i < count; i++)
            {
                var cp = curve.ControlPoints[i];
                x += cp.Location.X;
                y += cp.Location.Y;
                z += cp.Location.Z;
            }
            return new Point3d(x / count, y / count, z / count);
        }

        /// <summary>
        /// 计算弦长参数化
        /// 基于截面质心之间的距离分配参数值
        /// 参考《The NURBS Book》Eq 9.4
        /// </summary>
        private static List<double> ComputeChordLengthParameters(List<Point3d> points)
        {
            int n = points.Count;
            var parameters = new List<double>(n) { 0.0 };

            // 计算累积弦长
            double totalLength = 0;
            var chordLengths = new double[n];
            for (int i = 1; i < n; i++)
            {
                chordLengths[i] = points[i].DistanceTo(points[i - 1]);
                totalLength += chordLengths[i];
            }

            // 防止总长度为零（所有质心重合）
            if (totalLength < GeometryMath.Epsilon)
            {
                for (int i = 1; i < n - 1; i++)
                    parameters.Add((double)i / (n - 1));
                parameters.Add(1.0);
                return parameters;
            }

            // 归一化到[0,1]
            double cumulative = 0;
            for (int i = 1; i < n - 1; i++)
            {
                cumulative += chordLengths[i];
                parameters.Add(cumulative / totalLength);
            }
            parameters.Add(1.0);

            return parameters;
        }

        /// <summary>
        /// 计算插值用的节点向量
        /// 使用平均参数化方法（The NURBS Book Eq 9.8）
        /// </summary>
        private static List<double> ComputeInterpolationKnotVector(
            List<double> parameters, int degree, int pointCount)
        {
            var knots = new List<double>();

            // 起始端重复degree+1次
            for (int i = 0; i <= degree; i++)
                knots.Add(0.0);

            // 内部节点：使用平均参数化
            // 每个内部节点的值 = degree个连续参数的平均值
            int interiorCount = pointCount - degree - 1;
            for (int j = 1; j <= interiorCount; j++)
            {
                double sum = 0;
                for (int i = j; i < j + degree; i++)
                    sum += parameters[i];
                knots.Add(sum / degree);
            }

            // 末端重复degree+1次
            for (int i = 0; i <= degree; i++)
                knots.Add(1.0);

            return knots;
        }

        /// <summary>
        /// 求解曲面U方向插值系统
        /// 给定插值点和参数，求解NURBS控制点使曲线通过所有插值点
        /// 使用B样条基函数系数矩阵 + LU分解求解
        /// </summary>
        private static List<ControlPoint> SolveSurfaceInterpolation(
            List<Point3d> points, List<double> parameters,
            List<double> knots, int degree)
        {
            int n = points.Count;

            // 构建基函数系数矩阵 N_{i,p}(t_j)
            var coeffMatrix = new double[n, n];
            for (int row = 0; row < n; row++)
            {
                double u = parameters[row];
                int span = FindKnotSpan(knots, degree, u);
                var basisValues = EvaluateBasisFunctions(knots, degree, span, u);

                int colStart = span - degree;
                for (int k = 0; k <= degree; k++)
                {
                    int col = colStart + k;
                    if (col >= 0 && col < n)
                        coeffMatrix[row, col] = basisValues[k];
                }
            }

            // LU分解求解
            var (lu, perm) = LUDecompose(coeffMatrix);

            // 对每个坐标分量独立求解
            var result = new List<ControlPoint>(n);
            for (int i = 0; i < n; i++)
                result.Add(new ControlPoint(Point3d.Origin));

            for (int dim = 0; dim < 3; dim++)
            {
                var rhs = new double[n];
                for (int i = 0; i < n; i++)
                    rhs[i] = dim switch
                    {
                        0 => points[i].X,
                        1 => points[i].Y,
                        _ => points[i].Z
                    };

                var solution = LUSolve(lu, perm, rhs);

                for (int i = 0; i < n; i++)
                {
                    var loc = result[i].Location;
                    if (dim == 0)
                        result[i] = new ControlPoint(new Point3d(solution[i], loc.Y, loc.Z));
                    else if (dim == 1)
                        result[i] = new ControlPoint(new Point3d(loc.X, solution[i], loc.Z));
                    else
                        result[i] = new ControlPoint(new Point3d(loc.X, loc.Y, solution[i]));
                }
            }

            return result;
        }

        /// <summary>
        /// 查找参数所在的节点区间
        /// 参考 The NURBS Book Algorithm A2.1
        /// </summary>
        private static int FindKnotSpan(List<double> knots, int degree, double parameter)
        {
            int n = knots.Count - degree - 2;
            if (parameter >= knots[n + 1])
                return n;
            if (parameter <= knots[degree])
                return degree;

            int low = degree;
            int high = n + 1;
            int mid = (low + high) / 2;

            while (parameter < knots[mid] || parameter >= knots[mid + 1])
            {
                if (parameter < knots[mid])
                    high = mid;
                else
                    low = mid;
                mid = (low + high) / 2;
            }

            return mid;
        }

        /// <summary>
        /// 求跨度内所有B样条基函数值
        /// 使用Cox-de Boor递推公式的迭代版本
        /// 返回degree+1个基函数值
        /// </summary>
        private static double[] EvaluateBasisFunctions(List<double> knots, int degree, int span, double parameter)
        {
            var basis = new double[degree + 1];
            basis[0] = 1.0;

            var left = new double[degree + 1];
            var right = new double[degree + 1];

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
        /// LU分解（带部分主元选取）
        /// </summary>
        private static (double[,] lu, int[] perm) LUDecompose(double[,] matrix)
        {
            int n = matrix.GetLength(0);
            int m = matrix.GetLength(1);
            if (n != m) throw new ArgumentException("矩阵必须是方阵", nameof(matrix));

            var lu = new double[n, n];
            Array.Copy(matrix, lu, n * n);
            var perm = new int[n];
            for (int i = 0; i < n; i++) perm[i] = i;

            for (int k = 0; k < n; k++)
            {
                // 部分主元选取
                int maxRow = k;
                double maxAbs = Math.Abs(lu[k, k]);
                for (int row = k + 1; row < n; row++)
                {
                    if (Math.Abs(lu[row, k]) > maxAbs)
                    {
                        maxAbs = Math.Abs(lu[row, k]);
                        maxRow = row;
                    }
                }

                if (maxRow != k)
                {
                    (perm[k], perm[maxRow]) = (perm[maxRow], perm[k]);
                    for (int col = 0; col < n; col++)
                        (lu[k, col], lu[maxRow, col]) = (lu[maxRow, col], lu[k, col]);
                }

                if (Math.Abs(lu[k, k]) < 1e-15) continue;

                // 消元
                for (int row = k + 1; row < n; row++)
                {
                    lu[row, k] /= lu[k, k];
                    for (int col = k + 1; col < n; col++)
                        lu[row, col] -= lu[row, k] * lu[k, col];
                }
            }

            return (lu, perm);
        }

        /// <summary>
        /// 使用LU分解结果求解线性方程组
        /// 先前代（Ly=b），再回代（Ux=y）
        /// </summary>
        private static double[] LUSolve(double[,] lu, int[] permutation, double[] rhs)
        {
            int n = lu.GetLength(0);
            var y = new double[n];

            // 前代
            for (int i = 0; i < n; i++)
            {
                y[i] = rhs[permutation[i]];
                for (int j = 0; j < i; j++)
                    y[i] -= lu[i, j] * y[j];
            }

            // 回代
            var x = new double[n];
            for (int i = n - 1; i >= 0; i--)
            {
                x[i] = y[i];
                for (int j = i + 1; j < n; j++)
                    x[i] -= lu[i, j] * x[j];
                x[i] /= lu[i, i];
            }

            return x;
        }

        private static int GetKnotMultiplicity(IReadOnlyList<double> knots, double u)
        {
            int mult = 0;
            foreach (var k in knots)
            {
                if (Math.Abs(k - u) < GeometryMath.Epsilon)
                    mult++;
            }
            return mult;
        }

        /// <summary>
        /// 从平面创建NURBS曲面
        /// </summary>
        /// <param name="plane">平面</param>
        /// <param name="uDomain">U方向参数域</param>
        /// <param name="vDomain">V方向参数域</param>
        /// <returns>NURBS曲面</returns>
        public static NurbsSurface CreateFromPlane(Plane plane, Interval uDomain, Interval vDomain)
        {
            var surface = new NurbsSurface(1, 1, 2, 2);
            Point3d origin = plane.Origin;
            Vector3d xAxis = plane.XAxis;
            Vector3d yAxis = plane.YAxis;
            surface._controlPoints[0, 0] = new ControlPoint(origin + uDomain.T0 * xAxis + vDomain.T0 * yAxis);
            surface._controlPoints[1, 0] = new ControlPoint(origin + uDomain.T1 * xAxis + vDomain.T0 * yAxis);
            surface._controlPoints[0, 1] = new ControlPoint(origin + uDomain.T0 * xAxis + vDomain.T1 * yAxis);
            surface._controlPoints[1, 1] = new ControlPoint(origin + uDomain.T1 * xAxis + vDomain.T1 * yAxis);
            surface._knotsU[0] = uDomain.T0; surface._knotsU[1] = uDomain.T0;
            surface._knotsU[2] = uDomain.T1; surface._knotsU[3] = uDomain.T1;
            surface._knotsV[0] = vDomain.T0; surface._knotsV[1] = vDomain.T0;
            surface._knotsV[2] = vDomain.T1; surface._knotsV[3] = vDomain.T1;
            return surface;
        }

        private static double[] BuildClampedKnotVector(int degree, int cpCount)
        {
            int knotCount = cpCount + degree + 1;
            var knots = new double[knotCount];
            for (int i = 0; i <= degree; i++) knots[i] = 0.0;
            for (int i = knotCount - degree - 1; i < knotCount; i++) knots[i] = 1.0;
            int interiorCount = cpCount - degree - 1;
            for (int i = 1; i <= interiorCount; i++)
                knots[degree + i] = (double)i / (interiorCount + 1);
            return knots;
        }

        private static void GetPerpendicularAxes(Vector3d axis, out Vector3d xAxis, out Vector3d yAxis)
        {
            axis.Unitize();
            Vector3d temp = Math.Abs(axis.X) > 0.5 ? Vector3d.YAxis : Vector3d.XAxis;
            yAxis = Vector3d.CrossProduct(axis, temp);
            yAxis.Unitize();
            xAxis = Vector3d.CrossProduct(yAxis, axis);
            xAxis.Unitize();
        }

        #endregion

        #region 曲面重构

        /// <summary>
        /// 从点云拟合NURBS曲面
        /// 参考OCCT GeomAPI_PointsToBSplineSurface和GShark的SurfaceFitting
        /// 使用双向最小二乘拟合：先沿V方向拟合等参曲线，再沿U方向拟合控制点
        /// </summary>
        /// <param name="points">点云网格（二维数组，第一维U方向，第二维V方向）</param>
        /// <param name="degreeU">U方向阶数</param>
        /// <param name="degreeV">V方向阶数</param>
        /// <param name="knotParameterization">节点参数化方法（0=均匀，1=弦长，2=向心）</param>
        /// <returns>拟合后的NURBS曲面</returns>
        public static NurbsSurface CreateFromPointCloud(Point3d[,] points, int degreeU = 3, int degreeV = 3, int knotParameterization = 1)
        {
            ArgumentNullException.ThrowIfNull(points);
            int numU = points.GetLength(0);
            int numV = points.GetLength(1);
            if (numU < degreeU + 1)
                throw new ArgumentException($"U方向点数({numU})不足，至少需要{degreeU + 1}", nameof(points));
            if (numV < degreeV + 1)
                throw new ArgumentException($"V方向点数({numV})不足，至少需要{degreeV + 1}", nameof(points));

            bool centripetal = knotParameterization == 2;

            // 第一步：沿V方向对每一行点拟合NURBS曲线，得到控制点
            var vCurves = new NurbsCurve[numU];
            for (int i = 0; i < numU; i++)
            {
                var rowPoints = new List<Point3d>(numV);
                for (int j = 0; j < numV; j++)
                    rowPoints.Add(points[i, j]);
                vCurves[i] = CurveFitting.Interpolate(rowPoints, degreeV, centripetal);
            }

            // 收集所有V方向曲线的节点并合并
            var mergedKnotsV = MergeKnotVectors(vCurves.Select(c => c.Knots.ToList()).ToList(), degreeV);

            // 将所有V方向曲线细化到统一节点向量
            foreach (var curve in vCurves)
            {
                foreach (var knot in mergedKnotsV)
                {
                    if (knot > curve.Domain.T0 + GeometryMath.Epsilon &&
                        knot < curve.Domain.T1 - GeometryMath.Epsilon)
                    {
                        int currentMult = GetKnotMultiplicity(curve.Knots, knot);
                        int targetMult = GetKnotMultiplicity(mergedKnotsV, knot);
                        if (targetMult > currentMult)
                            curve.InsertKnot(knot, targetMult - currentMult);
                    }
                }
            }

            int cpCountV = vCurves[0].ControlPointCount;

            // 第二步：将每条V方向曲线的控制点作为新数据点，沿U方向拟合
            var uFittedControlPoints = new List<List<ControlPoint>>(cpCountV);
            var mergedKnotsU = (List<double>?)null;

            for (int j = 0; j < cpCountV; j++)
            {
                var colPoints = new List<Point3d>(numU);
                for (int i = 0; i < numU; i++)
                    colPoints.Add(vCurves[i].ControlPoints[j].Location);

                var uCurve = CurveFitting.Interpolate(colPoints, degreeU, centripetal);
                var uControlPoints = new List<ControlPoint>(uCurve.ControlPointCount);
                foreach (var cp in uCurve.ControlPoints)
                    uControlPoints.Add(cp);

                uFittedControlPoints.Add(uControlPoints);

                if (mergedKnotsU == null)
                    mergedKnotsU = new List<double>(uCurve.Knots);
            }

            int cpCountU = uFittedControlPoints[0].Count;

            // 第三步：构建最终控制点网格
            var controlPoints = new ControlPoint[cpCountU, cpCountV];
            for (int i = 0; i < cpCountU; i++)
                for (int j = 0; j < cpCountV; j++)
                    controlPoints[i, j] = uFittedControlPoints[j][i];

            var surface = new NurbsSurface(degreeU, degreeV, mergedKnotsU!, mergedKnotsV, controlPoints);
            return surface;
        }

        /// <summary>
        /// 简化NURBS曲面，移除冗余节点
        /// 参考OCCT的BSplSLib::RemoveKnot
        /// 逐步尝试移除节点，检查偏差是否在容差范围内
        /// </summary>
        /// <param name="tolerance">简化容差</param>
        /// <returns>简化后的曲面</returns>
        public NurbsSurface Simplify(double tolerance = 1e-6)
        {
            var result = (NurbsSurface)Duplicate();

            // 尝试移除U方向内部节点
            result = SimplifyKnotsDirection(result, 0, tolerance);

            // 尝试移除V方向内部节点
            result = SimplifyKnotsDirection(result, 1, tolerance);

            return result;
        }

        private static NurbsSurface SimplifyKnotsDirection(NurbsSurface surface, int direction, double tolerance)
        {
            var result = surface;
            var knots = direction == 0 ? result.KnotsU : result.KnotsV;
            int degree = direction == 0 ? result.DegreeU : result.DegreeV;

            // 收集内部节点（跳过两端重复degree+1次的端节点）
            var interiorKnots = new List<double>();
            for (int i = degree + 1; i < knots.Count - degree - 1; i++)
            {
                if (Math.Abs(knots[i] - knots[i - 1]) > GeometryMath.Epsilon)
                    interiorKnots.Add(knots[i]);
            }

            // 尝试移除每个内部节点
            foreach (var knot in interiorKnots)
            {
                var candidate = TryRemoveKnot(result, direction, knot, tolerance);
                if (candidate != null)
                    result = candidate;
            }

            return result;
        }

        private static NurbsSurface? TryRemoveKnot(NurbsSurface surface, int direction, double knot, double tolerance)
        {
            var candidate = (NurbsSurface)surface.Duplicate();

            if (direction == 0)
            {
                int span = BSplineBasis.FindSpan(candidate.DegreeU, knot, candidate.KnotsU);
                if (span < candidate.DegreeU || span >= candidate.KnotsU.Count - candidate.DegreeU - 1)
                    return null;

                int mult = GetKnotMultiplicity(candidate.KnotsU, knot);
                if (mult <= 0) return null;

                // 尝试降低重复度1次
                var newKnotsU = new List<double>(candidate.KnotsU);
                int removeIndex = -1;
                for (int i = 0; i < newKnotsU.Count; i++)
                {
                    if (Math.Abs(newKnotsU[i] - knot) < GeometryMath.Epsilon)
                    {
                        removeIndex = i;
                        break;
                    }
                }
                if (removeIndex < 0) return null;
                newKnotsU.RemoveAt(removeIndex);

                int newCPCountU = candidate.ControlPointCountU - 1;
                if (newCPCountU < candidate.DegreeU + 1) return null;

                // 重新计算控制点：使用节点移除算法
                var newCP = new ControlPoint[newCPCountU, candidate.ControlPointCountV];
                int p = candidate.DegreeU;
                int k = removeIndex;

                for (int j = 0; j < candidate.ControlPointCountV; j++)
                {
                    // 复制不变的控制点
                    for (int i = 0; i <= k - p - 1; i++)
                        newCP[i, j] = candidate.ControlPoints[i, j];

                    for (int i = k - p; i <= k - 1; i++)
                    {
                        double alpha = (knot - candidate.KnotsU[i]) /
                                       (candidate.KnotsU[i + p + 1] - candidate.KnotsU[i]);
                        if (!double.IsFinite(alpha)) alpha = 0.0;
                        var loc = new Point3d(
                            alpha * candidate.ControlPoints[i, j].Location.X +
                            (1 - alpha) * candidate.ControlPoints[i + 1, j].Location.X,
                            alpha * candidate.ControlPoints[i, j].Location.Y +
                            (1 - alpha) * candidate.ControlPoints[i + 1, j].Location.Y,
                            alpha * candidate.ControlPoints[i, j].Location.Z +
                            (1 - alpha) * candidate.ControlPoints[i + 1, j].Location.Z);
                        double w = alpha * candidate.ControlPoints[i, j].Weight +
                                   (1 - alpha) * candidate.ControlPoints[i + 1, j].Weight;
                        newCP[i, j] = new ControlPoint(loc, w);
                    }

                    for (int i = k; i < newCPCountU; i++)
                        newCP[i, j] = candidate.ControlPoints[i + 1, j];
                }

                var simplified = new NurbsSurface(candidate.DegreeU, candidate.DegreeV,
                    newKnotsU, new List<double>(candidate.KnotsV), newCP);

                // 检查偏差是否在容差内
                if (ComputeMaxDeviation(candidate, simplified) <= tolerance)
                    return simplified;
            }
            else
            {
                int span = BSplineBasis.FindSpan(candidate.DegreeV, knot, candidate.KnotsV);
                if (span < candidate.DegreeV || span >= candidate.KnotsV.Count - candidate.DegreeV - 1)
                    return null;

                int mult = GetKnotMultiplicity(candidate.KnotsV, knot);
                if (mult <= 0) return null;

                var newKnotsV = new List<double>(candidate.KnotsV);
                int removeIndex = -1;
                for (int i = 0; i < newKnotsV.Count; i++)
                {
                    if (Math.Abs(newKnotsV[i] - knot) < GeometryMath.Epsilon)
                    {
                        removeIndex = i;
                        break;
                    }
                }
                if (removeIndex < 0) return null;
                newKnotsV.RemoveAt(removeIndex);

                int newCPCountV = candidate.ControlPointCountV - 1;
                if (newCPCountV < candidate.DegreeV + 1) return null;

                var newCP = new ControlPoint[candidate.ControlPointCountU, newCPCountV];
                int p = candidate.DegreeV;
                int k = removeIndex;

                for (int i = 0; i < candidate.ControlPointCountU; i++)
                {
                    for (int j = 0; j <= k - p - 1; j++)
                        newCP[i, j] = candidate.ControlPoints[i, j];

                    for (int j = k - p; j <= k - 1; j++)
                    {
                        double alpha = (knot - candidate.KnotsV[j]) /
                                       (candidate.KnotsV[j + p + 1] - candidate.KnotsV[j]);
                        if (!double.IsFinite(alpha)) alpha = 0.0;
                        var loc = new Point3d(
                            alpha * candidate.ControlPoints[i, j].Location.X +
                            (1 - alpha) * candidate.ControlPoints[i, j + 1].Location.X,
                            alpha * candidate.ControlPoints[i, j].Location.Y +
                            (1 - alpha) * candidate.ControlPoints[i, j + 1].Location.Y,
                            alpha * candidate.ControlPoints[i, j].Location.Z +
                            (1 - alpha) * candidate.ControlPoints[i, j + 1].Location.Z);
                        double w = alpha * candidate.ControlPoints[i, j].Weight +
                                   (1 - alpha) * candidate.ControlPoints[i, j + 1].Weight;
                        newCP[i, j] = new ControlPoint(loc, w);
                    }

                    for (int j = k; j < newCPCountV; j++)
                        newCP[i, j] = candidate.ControlPoints[i, j + 1];
                }

                var simplified = new NurbsSurface(candidate.DegreeU, candidate.DegreeV,
                    new List<double>(candidate.KnotsU), newKnotsV, newCP);

                if (ComputeMaxDeviation(candidate, simplified) <= tolerance)
                    return simplified;
            }

            return null;
        }

        /// <summary>
        /// 计算两个曲面之间的最大偏差
        /// 在参数域上均匀采样比较
        /// </summary>
        private static double ComputeMaxDeviation(NurbsSurface original, NurbsSurface simplified, int sampleCount = 20)
        {
            double maxDev = 0;
            for (int i = 0; i <= sampleCount; i++)
            {
                double u = original.DomainU.ParameterAt((double)i / sampleCount);
                for (int j = 0; j <= sampleCount; j++)
                {
                    double v = original.DomainV.ParameterAt((double)j / sampleCount);
                    Point3d p1 = original.PointAt(u, v);
                    Point3d p2 = simplified.PointAt(u, v);
                    double dist = p1.DistanceTo(p2);
                    if (dist > maxDev) maxDev = dist;
                }
            }
            return maxDev;
        }

        /// <summary>
        /// 自适应细化NURBS曲面
        /// 在偏差最大的区域插入节点，直到满足容差
        /// 参考OCCT的AdaptiveApproximation
        /// </summary>
        /// <param name="targetSurface">目标曲面</param>
        /// <param name="tolerance">容差</param>
        /// <param name="maxInsertions">最大插入次数</param>
        /// <returns>细化后的曲面</returns>
        public NurbsSurface AdaptiveRefine(Surface targetSurface, double tolerance = 1e-6, int maxInsertions = 50)
        {
            ArgumentNullException.ThrowIfNull(targetSurface);
            if (tolerance <= 0) throw new ArgumentException("容差必须大于0", nameof(tolerance));

            var result = (NurbsSurface)Duplicate();
            int sampleCount = 16;

            for (int iteration = 0; iteration < maxInsertions; iteration++)
            {
                double maxDev = 0;
                double maxU = DomainU.Mid;
                double maxV = DomainV.Mid;

                // 采样找到最大偏差位置
                for (int i = 0; i <= sampleCount; i++)
                {
                    double u = DomainU.ParameterAt((double)i / sampleCount);
                    for (int j = 0; j <= sampleCount; j++)
                    {
                        double v = DomainV.ParameterAt((double)j / sampleCount);
                        Point3d p1 = targetSurface.PointAt(u, v);
                        Point3d p2 = result.PointAt(u, v);
                        double dist = p1.DistanceTo(p2);
                        if (dist > maxDev)
                        {
                            maxDev = dist;
                            maxU = u;
                            maxV = v;
                        }
                    }
                }

                if (maxDev <= tolerance)
                    break;

                // 在最大偏差位置插入节点
                result = result.InsertKnotU(maxU, 1);
                result = result.InsertKnotV(maxV, 1);

                // 重新拟合控制点以逼近目标曲面
                RefitControlPoints(result, targetSurface);
            }

            return result;
        }

        /// <summary>
        /// 重新拟合控制点使曲面逼近目标曲面
        /// 通过最小二乘法在采样点处匹配目标曲面
        /// </summary>
        private static void RefitControlPoints(NurbsSurface surface, Surface target)
        {
            int cpU = surface.ControlPointCountU;
            int cpV = surface.ControlPointCountV;
            int degreeU = surface.DegreeU;
            int degreeV = surface.DegreeV;

            // 在参数域上生成采样点
            int sampleU = Math.Max(cpU, 10);
            int sampleV = Math.Max(cpV, 10);

            var sampleParamsU = new double[sampleU];
            var sampleParamsV = new double[sampleV];
            for (int i = 0; i < sampleU; i++)
                sampleParamsU[i] = surface.DomainU.ParameterAt((double)i / (sampleU - 1));
            for (int j = 0; j < sampleV; j++)
                sampleParamsV[j] = surface.DomainV.ParameterAt((double)j / (sampleV - 1));

            // 构建U方向基函数矩阵和V方向基函数矩阵
            // 使用张量积分解：N_uv = N_u ⊗ N_v
            var basisU = new double[sampleU, cpU];
            for (int i = 0; i < sampleU; i++)
            {
                int span = BSplineBasis.FindSpan(degreeU, sampleParamsU[i], surface.KnotsU);
                var N = BSplineBasis.BasisFunctions(span, sampleParamsU[i], degreeU, surface.KnotsU);
                for (int k = 0; k <= degreeU; k++)
                {
                    int col = span - degreeU + k;
                    if (col >= 0 && col < cpU)
                        basisU[i, col] = N[k];
                }
            }

            var basisV = new double[sampleV, cpV];
            for (int j = 0; j < sampleV; j++)
            {
                int span = BSplineBasis.FindSpan(degreeV, sampleParamsV[j], surface.KnotsV);
                var N = BSplineBasis.BasisFunctions(span, sampleParamsV[j], degreeV, surface.KnotsV);
                for (int k = 0; k <= degreeV; k++)
                {
                    int col = span - degreeV + k;
                    if (col >= 0 && col < cpV)
                        basisV[j, col] = N[k];
                }
            }

            // 计算目标曲面上的采样点
            var targetPoints = new double[sampleU, sampleV, 3];
            for (int i = 0; i < sampleU; i++)
            {
                for (int j = 0; j < sampleV; j++)
                {
                    var pt = target.PointAt(sampleParamsU[i], sampleParamsV[j]);
                    targetPoints[i, j, 0] = pt.X;
                    targetPoints[i, j, 1] = pt.Y;
                    targetPoints[i, j, 2] = pt.Z;
                }
            }

            // 逐行逐列求解控制点
            // 先沿V方向对每一行采样点拟合控制点，再沿U方向拟合
            var tempControlPoints = new double[sampleU, cpV, 3];
            for (int i = 0; i < sampleU; i++)
            {
                // 对第i行，求解 basisV * cpV_row = targetPoints[i, :, :]
                var rhs = new double[3][];
                for (int dim = 0; dim < 3; dim++)
                {
                    rhs[dim] = new double[sampleV];
                    for (int j = 0; j < sampleV; j++)
                        rhs[dim][j] = targetPoints[i, j, dim];
                }

                var solution = GeometryMath.SolveLeastSquares(
                    ConvertTo2DArray(basisV, sampleV, cpV), rhs);

                for (int dim = 0; dim < 3; dim++)
                    for (int j = 0; j < cpV; j++)
                        tempControlPoints[i, j, dim] = solution[dim][j];
            }

            // 再沿U方向对每一列拟合
            var finalControlPoints = new double[cpU, cpV, 3];
            for (int j = 0; j < cpV; j++)
            {
                var rhs = new double[3][];
                for (int dim = 0; dim < 3; dim++)
                {
                    rhs[dim] = new double[sampleU];
                    for (int i = 0; i < sampleU; i++)
                        rhs[dim][i] = tempControlPoints[i, j, dim];
                }

                var solution = GeometryMath.SolveLeastSquares(
                    ConvertTo2DArray(basisU, sampleU, cpU), rhs);

                for (int dim = 0; dim < 3; dim++)
                    for (int i = 0; i < cpU; i++)
                        finalControlPoints[i, j, dim] = solution[dim][i];
            }

            // 更新曲面控制点
            for (int i = 0; i < cpU; i++)
                for (int j = 0; j < cpV; j++)
                    surface.SetControlPoint(i, j, new ControlPoint(
                        new Point3d(finalControlPoints[i, j, 0],
                                    finalControlPoints[i, j, 1],
                                    finalControlPoints[i, j, 2])));
        }

        private static double[,] ConvertTo2DArray(double[,] source, int rows, int cols)
        {
            var result = new double[rows, cols];
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                    result[i, j] = source[i, j];
            return result;
        }

        /// <summary>
        /// 从采样点重构NURBS曲面
        /// 先对曲面进行均匀采样，再用点云拟合重建
        /// 可用于降低曲面复杂度或改变阶数
        /// </summary>
        /// <param name="source">源曲面</param>
        /// <param name="degreeU">目标U方向阶数</param>
        /// <param name="degreeV">目标V方向阶数</param>
        /// <param name="sampleCountU">U方向采样数</param>
        /// <param name="sampleCountV">V方向采样数</param>
        /// <param name="tolerance">重构容差</param>
        /// <returns>重构后的NURBS曲面</returns>
        public static NurbsSurface Reconstruct(Surface source, int degreeU, int degreeV, int sampleCountU, int sampleCountV, double tolerance = 1e-6)
        {
            ArgumentNullException.ThrowIfNull(source);
            if (degreeU < 1) throw new ArgumentException("U方向阶数必须大于等于1", nameof(degreeU));
            if (degreeV < 1) throw new ArgumentException("V方向阶数必须大于等于1", nameof(degreeV));
            if (sampleCountU < degreeU + 1)
                throw new ArgumentException($"U方向采样数({sampleCountU})不足，至少需要{degreeU + 1}", nameof(sampleCountU));
            if (sampleCountV < degreeV + 1)
                throw new ArgumentException($"V方向采样数({sampleCountV})不足，至少需要{degreeV + 1}", nameof(sampleCountV));

            // 第一步：对源曲面均匀采样
            var samplePoints = new Point3d[sampleCountU, sampleCountV];
            for (int i = 0; i < sampleCountU; i++)
            {
                double u = source.DomainU.ParameterAt((double)i / (sampleCountU - 1));
                for (int j = 0; j < sampleCountV; j++)
                {
                    double v = source.DomainV.ParameterAt((double)j / (sampleCountV - 1));
                    samplePoints[i, j] = source.PointAt(u, v);
                }
            }

            // 第二步：使用点云拟合重建
            var result = CreateFromPointCloud(samplePoints, degreeU, degreeV);

            // 第三步：如果偏差超过容差，使用自适应细化
            double maxDev = ComputeMaxDeviationFromSurface(result, source);
            if (maxDev > tolerance)
            {
                result = result.AdaptiveRefine(source, tolerance, 50);
            }

            return result;
        }

        /// <summary>
        /// 计算NURBS曲面与目标曲面之间的最大偏差
        /// </summary>
        private static double ComputeMaxDeviationFromSurface(NurbsSurface surface, Surface target, int sampleCount = 20)
        {
            double maxDev = 0;
            for (int i = 0; i <= sampleCount; i++)
            {
                double u = surface.DomainU.ParameterAt((double)i / sampleCount);
                for (int j = 0; j <= sampleCount; j++)
                {
                    double v = surface.DomainV.ParameterAt((double)j / sampleCount);
                    Point3d p1 = surface.PointAt(u, v);
                    Point3d p2 = target.PointAt(u, v);
                    double dist = p1.DistanceTo(p2);
                    if (dist > maxDev) maxDev = dist;
                }
            }
            return maxDev;
        }

        /// <summary>
        /// 合并多条曲线的节点向量
        /// 收集所有不重复的节点值并排序
        /// </summary>
        private static List<double> MergeKnotVectors(List<List<double>> knotVectors, int degree)
        {
            var merged = new SortedSet<double>();
            foreach (var knots in knotVectors)
            {
                foreach (var k in knots)
                {
                    bool found = false;
                    foreach (var mk in merged)
                    {
                        if (Math.Abs(k - mk) < GeometryMath.Epsilon)
                        {
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                        merged.Add(k);
                }
            }
            return new List<double>(merged);
        }

        #endregion

        #region 边界提取

        /// <summary>
        /// 获取曲面的四条边界曲线
        /// </summary>
        /// <returns>包含四条边界曲线的数组 [U_min, U_max, V_min, V_max]</returns>
        public NurbsCurve[] GetBoundaryEdges()
        {
            var boundaries = new NurbsCurve[4];
            
            boundaries[0] = IsoCurve(DomainU.T0, true);
            boundaries[1] = IsoCurve(DomainU.T1, true);
            boundaries[2] = IsoCurve(DomainV.T0, false);
            boundaries[3] = IsoCurve(DomainV.T1, false);
            
            return boundaries;
        }

        /// <summary>
        /// 提取等参曲线
        /// </summary>
        /// <param name="parameter">参数值</param>
        /// <param name="isUDirection">是否为U方向（true=固定U，返回V方向曲线；false=固定V，返回U方向曲线）</param>
        /// <returns>等参曲线</returns>
        public NurbsCurve IsoCurve(double parameter, bool isUDirection)
        {
            if (isUDirection)
            {
                int spanV = BSplineBasis.FindSpan(_degreeV, parameter, _knotsV);
                var basisV = BSplineBasis.BasisFunctions(spanV, parameter, _degreeV, _knotsV);
                
                var controlPoints = new List<ControlPoint>(ControlPointCountU);
                for (int i = 0; i < ControlPointCountU; i++)
                {
                    double x = 0, y = 0, z = 0, w = 0;
                    for (int j = 0; j <= _degreeV; j++)
                    {
                        int cpIdxV = spanV - _degreeV + j;
                        if (cpIdxV >= 0 && cpIdxV < ControlPointCountV)
                        {
                            var cp = _controlPoints[i, cpIdxV];
                            double b = basisV[j];
                            x += b * cp.Location.X * cp.Weight;
                            y += b * cp.Location.Y * cp.Weight;
                            z += b * cp.Location.Z * cp.Weight;
                            w += b * cp.Weight;
                        }
                    }
                    if (Math.Abs(w) > 1e-15)
                        controlPoints.Add(new ControlPoint(new Point3d(x/w, y/w, z/w), w));
                    else
                        controlPoints.Add(new ControlPoint(new Point3d(x, y, z), 1.0));
                }
                
                return new NurbsCurve(_degreeU, new List<double>(_knotsU), controlPoints);
            }
            else
            {
                int spanU = BSplineBasis.FindSpan(_degreeU, parameter, _knotsU);
                var basisU = BSplineBasis.BasisFunctions(spanU, parameter, _degreeU, _knotsU);
                
                var controlPoints = new List<ControlPoint>(ControlPointCountV);
                for (int j = 0; j < ControlPointCountV; j++)
                {
                    double x = 0, y = 0, z = 0, w = 0;
                    for (int i = 0; i <= _degreeU; i++)
                    {
                        int cpIdxU = spanU - _degreeU + i;
                        if (cpIdxU >= 0 && cpIdxU < ControlPointCountU)
                        {
                            var cp = _controlPoints[cpIdxU, j];
                            double b = basisU[i];
                            x += b * cp.Location.X * cp.Weight;
                            y += b * cp.Location.Y * cp.Weight;
                            z += b * cp.Location.Z * cp.Weight;
                            w += b * cp.Weight;
                        }
                    }
                    if (Math.Abs(w) > 1e-15)
                        controlPoints.Add(new ControlPoint(new Point3d(x/w, y/w, z/w), w));
                    else
                        controlPoints.Add(new ControlPoint(new Point3d(x, y, z), 1.0));
                }
                
                return new NurbsCurve(_degreeV, new List<double>(_knotsV), controlPoints);
            }
        }

        #endregion
    }
}
