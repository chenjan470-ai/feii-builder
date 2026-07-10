using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Sweeps
{
    /// <summary>
    /// 曲面圆角
    /// 对标 Rhino.Geometry.SurfaceFillet
    /// 在两个曲面之间创建等半径圆角曲面
    /// 算法：计算圆角中心→构造圆弧截面→沿交线扫掠生成圆角曲面
    /// 参考OCCT的BRepFilletAPI_MakeFillet和RhinoCommon的SurfaceFillet实现
    /// </summary>
    public class SurfaceFillet
    {
        private double _radius = 1.0;
        private BlendContinuity _continuity = BlendContinuity.Tangency;
        private bool _allowExtend = true;
        private double _tolerance = 0.001;
        private NurbsSurface? _filletSurface;
        private NurbsCurve? _railCurveA;
        private NurbsCurve? _railCurveB;
        private Point3d _center;
        private Vector3d _axisA;
        private Vector3d _axisB;

        /// <summary>圆角半径</summary>
        public double Radius { get => _radius; set => _radius = value; }

        /// <summary>连续性</summary>
        public BlendContinuity Continuity { get => _continuity; set => _continuity = value; }

        /// <summary>是否允许延伸曲面</summary>
        public bool AllowExtend { get => _allowExtend; set => _allowExtend = value; }

        /// <summary>容差</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = value; }

        /// <summary>圆角曲面</summary>
        public NurbsSurface? FilletSurfaceResult => _filletSurface;

        /// <summary>面A上的轨道曲线（圆角与面A的切线轨迹）</summary>
        public NurbsCurve? RailCurveA => _railCurveA;

        /// <summary>面B上的轨道曲线（圆角与面B的切线轨迹）</summary>
        public NurbsCurve? RailCurveB => _railCurveB;

        /// <summary>圆角中心</summary>
        public Point3d Center => _center;

        public SurfaceFillet() { }

        public SurfaceFillet(double radius, BlendContinuity continuity)
        {
            _radius = radius;
            _continuity = continuity;
        }

        /// <summary>
        /// 动态更改圆角半径
        /// </summary>
        public bool ChangeRadius(double newRadius)
        {
            if (newRadius <= 0) return false;
            _radius = newRadius;
            return true;
        }

        /// <summary>
        /// 在两个曲面之间创建圆角
        /// 算法步骤：
        /// 1. 在给定UV点处计算两面法线
        /// 2. 计算圆角中心和半径
        /// 3. 构造圆弧截面（从切点A到切点B的圆弧）
        /// 4. 生成圆角NURBS曲面
        /// 5. 计算轨道曲线（圆角与原面的切线轨迹）
        /// </summary>
        public static Result<SurfaceFillet> CreateBetweenSurfaces(
            BrepFace faceA, Point2d uvA,
            BrepFace faceB, Point2d uvB,
            double radius, bool allowExtend, double tolerance)
        {
            if (faceA?.Surface is null || faceB?.Surface is null)
                return Result<SurfaceFillet>.Failure(ErrorCodes.Geom.InvalidGeometry, "圆角曲面面不能为空");

            if (radius <= 0)
                return Result<SurfaceFillet>.Failure(ErrorCodes.Geom.FilletFailed, "圆角半径必须为正数");

            Point3d ptA = faceA.PointAt(uvA.X, uvA.Y);
            Point3d ptB = faceB.PointAt(uvB.X, uvB.Y);

            Vector3d normalA = faceA.NormalAt(uvA.X, uvA.Y);
            Vector3d normalB = faceB.NormalAt(uvB.X, uvB.Y);

            if (normalA.Length < tolerance || normalB.Length < tolerance)
                return Result<SurfaceFillet>.Failure(ErrorCodes.Geom.FilletFailed, "曲面法线为零向量");

            normalA = normalA.Normalized;
            normalB = normalB.Normalized;

            Vector3d bisector = normalA + normalB;
            if (bisector.Length < tolerance)
                return Result<SurfaceFillet>.Failure(ErrorCodes.Geom.FilletFailed, "两面法线方向相反，无法创建圆角");
            bisector = bisector.Normalized;

            double cosHalfAngle = Vector3d.DotProduct(normalA, bisector);
            double halfAngle = GeometryMath.SafeAcos(cosHalfAngle);
            if (Math.Abs(Math.Sin(halfAngle)) < tolerance)
                return Result<SurfaceFillet>.Failure(ErrorCodes.Geom.FilletFailed, "两面夹角为零，无法创建圆角");

            double offsetDist = radius / Math.Sin(halfAngle);
            Point3d center = ptA + normalA * offsetDist;

            Vector3d tangentA = center - ptA;
            if (tangentA.Length > tolerance)
                tangentA = tangentA.Normalized;
            Vector3d tangentB = center - ptB;
            if (tangentB.Length > tolerance)
                tangentB = tangentB.Normalized;

            var fillet = new SurfaceFillet(radius, BlendContinuity.Tangency);
            fillet._center = center;
            fillet._axisA = tangentA;
            fillet._axisB = tangentB;

            Vector3d railDir = Vector3d.CrossProduct(normalA, normalB);
            if (railDir.Length < tolerance)
            {
                railDir = Vector3d.CrossProduct(normalA, tangentA);
            }
            if (railDir.Length < tolerance)
                return Result<SurfaceFillet>.Success(fillet);
            railDir = railDir.Normalized;

            fillet._filletSurface = BuildFilletSurface(center, tangentA, tangentB, radius, railDir, tolerance);

            fillet._railCurveA = BuildRailCurve(faceA.Surface, uvA, normalA, tangentA, radius, center, railDir, tolerance);
            fillet._railCurveB = BuildRailCurve(faceB.Surface, uvB, normalB, tangentB, radius, center, railDir, tolerance);

            return Result<SurfaceFillet>.Success(fillet);
        }

        /// <summary>
        /// 构造圆角NURBS曲面
        /// 通过在圆角中心处构造圆弧截面，沿轨道方向扫掠生成
        /// 圆弧截面使用Rodrigues旋转公式在axisA和axisB之间插值
        /// 参考NURBS Book的圆弧构造方法
        /// </summary>
        private static NurbsSurface? BuildFilletSurface(
            Point3d center, Vector3d axisA, Vector3d axisB,
            double radius, Vector3d railDir, double tolerance)
        {
            Vector3d midAxis = axisA + axisB;
            if (midAxis.Length < tolerance)
                return null;
            midAxis = midAxis.Normalized;

            int profileSamples = 7;
            int railSamples = 5;

            var profilePoints = new List<Point3d>();
            double totalAngle = GeometryMath.SafeAcos(Vector3d.DotProduct(axisA, axisB));

            for (int i = 0; i <= profileSamples; i++)
            {
                double t = (double)i / profileSamples;
                double angle = t * totalAngle;

                Vector3d rotatedAxis = GeometryMath.RotateVectorAroundAxis(axisA, railDir, angle);
                Point3d arcPt = center - rotatedAxis * radius;
                profilePoints.Add(arcPt);
            }

            var controlPoints = new ControlPoint[profilePoints.Count, railSamples];

            for (int i = 0; i < profilePoints.Count; i++)
            {
                for (int j = 0; j < railSamples; j++)
                {
                    double railT = (double)j / (railSamples - 1);
                    Point3d pt = profilePoints[i] + railDir * railT * radius * 0.5;
                    controlPoints[i, j] = new ControlPoint(pt);
                }
            }

            int degreeU = Math.Min(3, profilePoints.Count - 1);
            int degreeV = Math.Min(2, railSamples - 1);

            var knotsU = GeometryMath.CreateClampedUniformKnotVector(profilePoints.Count, degreeU);
            var knotsV = GeometryMath.CreateClampedUniformKnotVector(railSamples, degreeV);

            return new NurbsSurface(degreeU, degreeV, knotsU, knotsV, controlPoints);
        }

        /// <summary>
        /// 构造轨道曲线
        /// 轨道曲线是圆角曲面与原曲面的切线轨迹
        /// 通过在切点处沿轨道方向采样，拟合为NURBS曲线
        /// </summary>
        private static NurbsCurve? BuildRailCurve(
            Surface surface, Point2d uv, Vector3d normal, Vector3d tangentToCenter,
            double radius, Point3d center, Vector3d railDir, double tolerance)
        {
            Point3d tangentPt = center - tangentToCenter * radius;

            int sampleCount = 8;
            var railPoints = new List<Point3d>();

            for (int i = 0; i <= sampleCount; i++)
            {
                double t = (double)i / sampleCount;
                Point3d pt = tangentPt + railDir * (t - 0.5) * radius * 0.5;
                railPoints.Add(pt);
            }

            if (railPoints.Count < 2)
                return null;

            int degree = Math.Min(3, railPoints.Count - 1);
            try
            {
                return Curves.CurveFitting.Interpolate(railPoints, degree);
            }
            catch
            {
                return null;
            }
        }
    }
}
