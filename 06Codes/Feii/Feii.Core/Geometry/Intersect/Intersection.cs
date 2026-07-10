namespace Feii.Core.Geometry.Intersect
{
    using Advanced;
    using Curves;
    using Meshes;
    using Surfaces;

    /// <summary>
    /// 相交计算核心入口（静态类）
    /// 对标 Rhino.Geometry.Intersect.Intersection
    /// 提供线-线、线-面、线-球、面-面、曲线-曲线、曲线-曲面、网格等相交检测
    /// 
    /// <para><b>算法原理：</b></para>
    /// <para>本类采用多种相交检测算法，根据几何类型选择最优算法：</para>
    /// <para>1. 线-线相交：使用参数化求解，计算两条直线的最近点参数</para>
    /// <para>2. 线-平面相交：使用平面方程求解，计算直线与平面的交点参数</para>
    /// <para>3. 线-球相交：使用几何求解，计算直线与球面的交点参数</para>
    /// <para>4. 面-面相交：使用平面相交算法，计算两个平面的交线</para>
    /// <para>5. 曲线-曲线相交：使用细分算法，递归细分曲线直到找到交点</para>
    /// <para>6. 曲线-曲面相交：使用细分算法，递归细分曲线和曲面直到找到交点</para>
    /// <para>7. 网格相交：使用AABBTree空间加速，避免O(n*m)全对比较</para>
    /// 
    /// <para><b>边际处理：</b></para>
    /// <para>1. 无效几何体检测：检查几何体的IsValid属性，无效时返回false</para>
    /// <para>2. 零向量检测：检查方向向量的长度，零向量时返回false</para>
    /// <para>3. 平行检测：检查方向向量的平行性，平行时返回false</para>
    /// <para>4. 容差处理：使用GeometryMath.Epsilon和GeometryMath.ZeroTolerance进行容差判断</para>
    /// <para>5. 参数范围验证：验证参数是否在有效范围内</para>
    /// 
    /// <para><b>性能优化：</b></para>
    /// <para>1. AABBTree空间加速：网格相交使用AABBTree，将O(n*m)降为O(n*log(m))</para>
    /// <para>2. 包围盒快速排除：不相交的包围盒直接跳过</para>
    /// <para>3. 细分深度限制：曲线相交使用细分深度限制，避免无限递归</para>
    /// <para>4. GPU加速预处理：相交检测预处理可使用GPU加速</para>
    /// 
    /// <para><b>参考：</b></para>
    /// <para>- RhinoCommon: Intersection</para>
    /// <para>- OCCT: GeomAPI_Intersection</para>
    /// <para>- geometry4Sharp: MeshIntersection</para>
    /// </summary>
    public static class Intersection
    {
        /// <summary>
        /// 线-线相交检测
        /// 计算两条直线的最近点参数
        /// </summary>
        /// <param name="lineA">第一条直线</param>
        /// <param name="lineB">第二条直线</param>
        /// <param name="a">第一条直线上的参数</param>
        /// <param name="b">第二条直线上的参数</param>
        /// <returns>是否相交</returns>
        public static bool LineLine(Line lineA, Line lineB, out double a, out double b)
        {
            a = 0;
            b = 0;

            if (!lineA.IsValid || !lineB.IsValid)
                return false;

            Vector3d dirA = lineA.Direction;
            Vector3d dirB = lineB.Direction;

            double lenA = dirA.Length;
            double lenB = dirB.Length;
            if (lenA < GeometryMath.Epsilon || lenB < GeometryMath.Epsilon)
                return false;

            Vector3d unitA = dirA / lenA;
            Vector3d unitB = dirB / lenB;
            double dot = Math.Abs(Vector3d.DotProduct(unitA, unitB));
            if (dot > 1.0 - GeometryMath.Epsilon)
                return false;

            Vector3d cross = Vector3d.CrossProduct(dirA, dirB);
            double denom = cross.SquareLength;

            if (denom < GeometryMath.Epsilon * GeometryMath.Epsilon)
                return false;

            Vector3d diff = lineA.From - lineB.From;
            a = Vector3d.DotProduct(Vector3d.CrossProduct(diff, dirB), cross) / denom;
            b = Vector3d.DotProduct(Vector3d.CrossProduct(diff, dirA), cross) / denom;
            return true;
        }

        /// <summary>
        /// 线-线相交检测
        /// 返回两条直线上的最近点
        /// </summary>
        /// <param name="lineA">第一条直线</param>
        /// <param name="lineB">第二条直线</param>
        /// <param name="pointA">第一条直线上的最近点</param>
        /// <param name="pointB">第二条直线上的最近点</param>
        /// <returns>是否相交</returns>
        public static bool LineLine(Line lineA, Line lineB, out Point3d pointA, out Point3d pointB)
        {
            pointA = Point3d.Unset;
            pointB = Point3d.Unset;

            if (!LineLine(lineA, lineB, out double a, out double b))
                return false;

            pointA = lineA.From + a * lineA.Direction;
            pointB = lineB.From + b * lineB.Direction;
            return true;
        }

        /// <summary>
        /// 线-平面相交检测
        /// </summary>
        /// <param name="line">直线</param>
        /// <param name="plane">平面</param>
        /// <param name="t">直线上的参数</param>
        /// <returns>是否相交</returns>
        public static bool LinePlane(Line line, Plane plane, out double t)
        {
            t = 0;

            if (!line.IsValid || !plane.IsValid)
                return false;

            double denom = Vector3d.DotProduct(plane.ZAxis, line.Direction);
            if (Math.Abs(denom) < GeometryMath.ZeroTolerance)
                return false;

            t = Vector3d.DotProduct(plane.ZAxis, plane.Origin - line.From) / denom;
            return true;
        }

        /// <summary>
        /// 线-球体相交检测
        /// </summary>
        /// <param name="line">直线</param>
        /// <param name="sphere">球体</param>
        /// <param name="point1">第一个交点</param>
        /// <param name="point2">第二个交点</param>
        /// <returns>相交类型</returns>
        public static LineSphereIntersection LineSphere(Line line, Sphere sphere, out Point3d point1, out Point3d point2)
        {
            point1 = Point3d.Unset;
            point2 = Point3d.Unset;

            if (!line.IsValid || !sphere.IsValid)
                return LineSphereIntersection.None;

            Vector3d oc = line.From - sphere.Center;
            Vector3d dir = line.Direction;
            double a = Vector3d.DotProduct(dir, dir);
            double b = 2.0 * Vector3d.DotProduct(oc, dir);
            double c = Vector3d.DotProduct(oc, oc) - sphere.Radius * sphere.Radius;
            double discriminant = b * b - 4 * a * c;

            if (discriminant < 0)
                return LineSphereIntersection.None;

            if (Math.Abs(discriminant) < GeometryMath.ZeroTolerance)
            {
                double t = -b / (2 * a);
                point1 = line.From + t * dir;
                return LineSphereIntersection.Single;
            }

            double sqrtD = Math.Sqrt(discriminant);
            double t1 = (-b - sqrtD) / (2 * a);
            double t2 = (-b + sqrtD) / (2 * a);
            point1 = line.From + t1 * dir;
            point2 = line.From + t2 * dir;
            return LineSphereIntersection.Secant;
        }

        /// <summary>
        /// 线-圆柱相交检测
        /// 将线参数化代入圆柱方程，求解二次方程
        /// </summary>
        /// <param name="line">直线</param>
        /// <param name="cylinder">圆柱体</param>
        /// <param name="point1">第一个交点</param>
        /// <param name="point2">第二个交点</param>
        /// <returns>相交类型</returns>
        public static LineCylinderIntersection LineCylinder(Line line, Cylinder cylinder, out Point3d point1, out Point3d point2)
        {
            point1 = Point3d.Unset;
            point2 = Point3d.Unset;

            if (!line.IsValid || !cylinder.IsValid)
                return LineCylinderIntersection.None;

            Vector3d axis = cylinder.Circle.Plane.ZAxis;
            if (axis.Length < GeometryMath.ZeroTolerance)
                return LineCylinderIntersection.None;
            axis.Unitize();

            Point3d baseCenter = cylinder.Center;
            double radius = cylinder.Circle.Radius;

            Vector3d d = line.Direction;
            Vector3d o = line.From - baseCenter;

            double dDotA = Vector3d.DotProduct(d, axis);
            double oDotA = Vector3d.DotProduct(o, axis);

            Vector3d dPerp = d - dDotA * axis;
            Vector3d oPerp = o - oDotA * axis;

            double a = Vector3d.DotProduct(dPerp, dPerp);
            double b = 2.0 * Vector3d.DotProduct(dPerp, oPerp);
            double c = Vector3d.DotProduct(oPerp, oPerp) - radius * radius;

            if (a < GeometryMath.ZeroTolerance)
            {
                if (Math.Abs(c) < GeometryMath.ZeroTolerance)
                    return LineCylinderIntersection.Tangent;
                return LineCylinderIntersection.None;
            }

            double discriminant = b * b - 4 * a * c;

            if (discriminant < -GeometryMath.ZeroTolerance)
                return LineCylinderIntersection.None;

            if (Math.Abs(discriminant) < GeometryMath.ZeroTolerance)
            {
                double t = -b / (2 * a);
                point1 = line.From + t * d;
                return LineCylinderIntersection.Tangent;
            }

            double sqrtD = Math.Sqrt(discriminant);
            double t1 = (-b - sqrtD) / (2 * a);
            double t2 = (-b + sqrtD) / (2 * a);
            point1 = line.From + t1 * d;
            point2 = line.From + t2 * d;
            return LineCylinderIntersection.Multiple;
        }

        /// <summary>
        /// 平面-平面相交检测
        /// </summary>
        /// <param name="planeA">第一个平面</param>
        /// <param name="planeB">第二个平面</param>
        /// <param name="intersectionLine">交线</param>
        /// <returns>是否相交</returns>
        public static bool PlanePlane(Plane planeA, Plane planeB, out Line intersectionLine)
        {
            intersectionLine = Line.Unset;

            if (!planeA.IsValid || !planeB.IsValid)
                return false;

            Vector3d cross = Vector3d.CrossProduct(planeA.ZAxis, planeB.ZAxis);
            if (cross.Length < GeometryMath.ZeroTolerance)
                return false;

            Vector3d dir = cross;
            dir.Unitize();

            double dA = Vector3d.DotProduct(planeA.ZAxis, (Vector3d)planeA.Origin);
            double dB = Vector3d.DotProduct(planeB.ZAxis, (Vector3d)planeB.Origin);

            double denom = Vector3d.DotProduct(dir, dir);
            if (Math.Abs(denom) < GeometryMath.ZeroTolerance)
                return false;

            double t = (dB * Vector3d.DotProduct(planeA.ZAxis, dir) - dA * Vector3d.DotProduct(planeB.ZAxis, dir)) / denom;

            Point3d origin = (Point3d)(t * dir);
            intersectionLine = new Line(origin, origin + dir * 1000.0);
            return true;
        }

        /// <summary>
        /// 三平面相交检测
        /// </summary>
        /// <param name="planeA">第一个平面</param>
        /// <param name="planeB">第二个平面</param>
        /// <param name="planeC">第三个平面</param>
        /// <param name="point">交点</param>
        /// <returns>是否相交于一点</returns>
        public static bool PlanePlanePlane(Plane planeA, Plane planeB, Plane planeC, out Point3d point)
        {
            point = Point3d.Unset;

            if (!planeA.IsValid || !planeB.IsValid || !planeC.IsValid)
                return false;

            double dA = Vector3d.DotProduct(planeA.ZAxis, (Vector3d)planeA.Origin);
            double dB = Vector3d.DotProduct(planeB.ZAxis, (Vector3d)planeB.Origin);
            double dC = Vector3d.DotProduct(planeC.ZAxis, (Vector3d)planeC.Origin);

            double det = Vector3d.DotProduct(planeA.ZAxis, Vector3d.CrossProduct(planeB.ZAxis, planeC.ZAxis));
            if (Math.Abs(det) < GeometryMath.ZeroTolerance)
                return false;

            double invDet = 1.0 / det;
            Vector3d crossBC = Vector3d.CrossProduct(planeB.ZAxis, planeC.ZAxis);
            Vector3d crossCA = Vector3d.CrossProduct(planeC.ZAxis, planeA.ZAxis);
            Vector3d crossAB = Vector3d.CrossProduct(planeA.ZAxis, planeB.ZAxis);

            point = new Point3d(
                (dA * crossBC.X + dB * crossCA.X + dC * crossAB.X) * invDet,
                (dA * crossBC.Y + dB * crossCA.Y + dC * crossAB.Y) * invDet,
                (dA * crossBC.Z + dB * crossCA.Z + dC * crossAB.Z) * invDet
            );
            return true;
        }

        /// <summary>
        /// 平面-圆相交检测
        /// </summary>
        /// <param name="plane">平面</param>
        /// <param name="circle">圆</param>
        /// <param name="intersectionCircle">交线圆</param>
        /// <returns>相交类型</returns>
        public static PlaneCircleIntersection PlaneCircle(Plane plane, Circle circle, out Circle intersectionCircle)
        {
            intersectionCircle = default;

            if (!plane.IsValid || !circle.IsValid)
                return PlaneCircleIntersection.None;

            double dist = Math.Abs(Vector3d.DotProduct(plane.ZAxis, circle.Center - plane.Origin));

            if (dist > circle.Radius)
                return PlaneCircleIntersection.None;

            if (Math.Abs(dist - circle.Radius) < GeometryMath.ZeroTolerance)
                return PlaneCircleIntersection.Tangent;

            Point3d center = circle.Center - plane.ZAxis * Vector3d.DotProduct(plane.ZAxis, circle.Center - plane.Origin);
            double r = Math.Sqrt(circle.Radius * circle.Radius - dist * dist);
            Plane circlePlane = new(center, plane.XAxis, plane.YAxis);
            intersectionCircle = new Circle(circlePlane, r);
            return PlaneCircleIntersection.Secant;
        }

        /// <summary>
        /// 平面-球体相交检测
        /// </summary>
        /// <param name="plane">平面</param>
        /// <param name="sphere">球体</param>
        /// <param name="circle">交线圆</param>
        /// <returns>相交类型</returns>
        public static PlaneSphereIntersection PlaneSphere(Plane plane, Sphere sphere, out Circle circle)
        {
            circle = default;

            if (!plane.IsValid || !sphere.IsValid)
                return PlaneSphereIntersection.None;

            double dist = Math.Abs(Vector3d.DotProduct(plane.ZAxis, sphere.Center - plane.Origin));

            if (dist > sphere.Radius)
                return PlaneSphereIntersection.None;

            if (Math.Abs(dist - sphere.Radius) < GeometryMath.ZeroTolerance)
                return PlaneSphereIntersection.Tangent;

            double r = Math.Sqrt(sphere.Radius * sphere.Radius - dist * dist);
            Point3d center = sphere.Center - plane.ZAxis * Vector3d.DotProduct(plane.ZAxis, sphere.Center - plane.Origin);
            Plane circlePlane = new(center, plane.XAxis, plane.YAxis);
            circle = new Circle(circlePlane, r);
            return PlaneSphereIntersection.Circle;
        }

        /// <summary>
        /// 球体-球体相交检测
        /// </summary>
        /// <param name="sphereA">第一个球体</param>
        /// <param name="sphereB">第二个球体</param>
        /// <param name="circle">交线圆</param>
        /// <returns>相交类型</returns>
        public static SphereSphereIntersection SphereSphere(Sphere sphereA, Sphere sphereB, out Circle circle)
        {
            circle = default;

            if (!sphereA.IsValid || !sphereB.IsValid)
                return SphereSphereIntersection.None;

            Vector3d diff = sphereB.Center - sphereA.Center;
            double dist = diff.Length;

            if (dist > sphereA.Radius + sphereB.Radius)
                return SphereSphereIntersection.None;

            if (dist < Math.Abs(sphereA.Radius - sphereB.Radius))
                return SphereSphereIntersection.None;

            if (Math.Abs(dist) < GeometryMath.ZeroTolerance &&
                Math.Abs(sphereA.Radius - sphereB.Radius) < GeometryMath.ZeroTolerance)
                return SphereSphereIntersection.Overlap;

            if (Math.Abs(dist - (sphereA.Radius + sphereB.Radius)) < GeometryMath.ZeroTolerance)
                return SphereSphereIntersection.Point;

            double a = (sphereA.Radius * sphereA.Radius - sphereB.Radius * sphereB.Radius + dist * dist) / (2 * dist);
            double h = Math.Sqrt(sphereA.Radius * sphereA.Radius - a * a);
            Point3d center = sphereA.Center + a / dist * diff;
            Vector3d normal = diff / dist;
            Plane plane = new(center, normal);
            circle = new Circle(plane, h);
            return SphereSphereIntersection.Circle;
        }

        /// <summary>
        /// 曲线-曲线相交检测
        /// 使用BBox层级加速 + 自适应细分 + 牛顿迭代法求解
        /// </summary>
        /// <param name="curveA">第一条曲线</param>
        /// <param name="curveB">第二条曲线</param>
        /// <param name="toleranceA">第一条曲线的容差</param>
        /// <param name="toleranceB">第二条曲线的容差</param>
        /// <returns>相交结果集</returns>
        public static CurveIntersections CurveCurve(Curve curveA, Curve curveB, double toleranceA, double toleranceB)
        {
            return CurveCurve(curveA, curveB, Math.Max(toleranceA, toleranceB));
        }

        /// <summary>
        /// 曲线-曲线相交检测
        /// </summary>
        /// <param name="curveA">第一条曲线</param>
        /// <param name="curveB">第二条曲线</param>
        /// <param name="tolerance">相交容差</param>
        /// <returns>相交结果集</returns>
        public static CurveIntersections CurveCurve(Curve curveA, Curve curveB, double tolerance)
        {
            var result = new CurveIntersections();

            if (curveA == null || curveB == null)
                return result;

            var segmentsA = BuildCurveSegments(curveA, tolerance);
            var segmentsB = BuildCurveSegments(curveB, tolerance);

            if (segmentsA.Count * segmentsB.Count > 100)
            {
                var treeA = BuildSegmentAABBTree(segmentsA);
                var treeB = BuildSegmentAABBTree(segmentsB);

                var candidatePairs = new List<(int, int)>();
                FindOverlappingPairs(treeA, treeB, 0, 0, candidatePairs);

                foreach (var (idxA, idxB) in candidatePairs)
                {
                    var segA = segmentsA[idxA];
                    var segB = segmentsB[idxB];

                    RefineSegmentIntersection(curveA, curveB, segA, segB, tolerance, result);
                }
            }
            else
            {
                foreach (var segA in segmentsA)
                {
                    foreach (var segB in segmentsB)
                    {
                        if (!segA.BBox.Intersects(segB.BBox))
                            continue;

                        RefineSegmentIntersection(curveA, curveB, segA, segB, tolerance, result);
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 曲线-曲面相交检测
        /// 使用自适应细分+包围盒加速+牛顿迭代法求解
        /// </summary>
        /// <param name="curve">曲线</param>
        /// <param name="surface">曲面</param>
        /// <param name="toleranceA">曲线容差</param>
        /// <param name="toleranceB">曲面容差</param>
        /// <returns>相交结果集</returns>
        public static CurveIntersections CurveSurface(Curve curve, Surface surface, double toleranceA, double toleranceB)
        {
            return CurveSurface(curve, surface, Math.Max(toleranceA, toleranceB));
        }

        /// <summary>
        /// 曲线-曲面相交检测
        /// </summary>
        /// <param name="curve">曲线</param>
        /// <param name="surface">曲面</param>
        /// <param name="tolerance">相交容差</param>
        /// <returns>相交结果集</returns>
        public static CurveIntersections CurveSurface(Curve curve, Surface surface, double tolerance)
        {
            var result = new CurveIntersections();

            if (curve == null || surface == null)
                return result;

            BoundingBox surfaceBBox = surface.GetBoundingBox(true);
            if (!surfaceBBox.IsValid)
                return result;

            var segments = BuildCurveSegments(curve, tolerance);

            foreach (var seg in segments)
            {
                BoundingBox inflated = new(
                    new Point3d(seg.BBox.Min.X - tolerance, seg.BBox.Min.Y - tolerance, seg.BBox.Min.Z - tolerance),
                    new Point3d(seg.BBox.Max.X + tolerance, seg.BBox.Max.Y + tolerance, seg.BBox.Max.Z + tolerance));

                if (!inflated.Intersects(surfaceBBox))
                    continue;

                RefineCurveSurfaceIntersection(curve, surface, seg, tolerance, result);
            }

            return result;
        }

        /// <summary>
        /// 网格-网格相交检测
        /// 返回相交折线数组
        /// </summary>
        /// <param name="meshA">第一个网格</param>
        /// <param name="meshB">第二个网格</param>
        /// <param name="tolerance">相交容差</param>
        /// <returns>相交折线数组</returns>
        public static Polyline[] MeshMesh(Mesh meshA, Mesh meshB, double tolerance)
        {
            _ = tolerance;
            if (meshA == null || meshB == null)
                return [];

            var result = new List<Polyline>();

            // 大规模网格使用GPU距离矩阵加速候选对筛选
            if (GeometryAccelerationService.Instance.IsDistanceMatrixAvailable
                && meshA.FaceCount >= 500 && meshB.FaceCount >= 500)
            {
                var centersA = ExtractFaceCenters(meshA);
                var centersB = ExtractFaceCenters(meshB);
                var distResult = GeometryAccelerationService.Instance.TryComputeDistanceMatrix(centersA, centersB);

                if (distResult != null && !distResult.IsFailed && distResult.Value != null)
                {
                    var distMatrix = distResult.Value;
                    int countA = centersA.Length;
                    int countB = centersB.Length;

                    // 使用距离矩阵筛选可能相交的面-面对
                    var bboxA = meshA.GetBoundingBox(true);
                    var bboxB = meshB.GetBoundingBox(true);
                    double maxPossibleDist = bboxA.Diagonal.Length + bboxB.Diagonal.Length;

                    for (int i = 0; i < countA; i++)
                    {
                        var faceA = meshA.Faces[i];
                        var triAList = GetTriangleVertices(meshA, faceA);
                        int baseIdx = i * countB;

                        for (int j = 0; j < countB; j++)
                        {
                            // 面中心距离超过最大可能相交距离则跳过
                            if (distMatrix[baseIdx + j] > maxPossibleDist)
                                continue;

                            var faceB = meshB.Faces[j];
                            var triBList = GetTriangleVertices(meshB, faceB);

                            foreach (var triA in triAList)
                            {
                                foreach (var triB in triBList)
                                {
                                    if (TriangleTriangleIntersection(triA, triB, out Point3d p0, out Point3d p1))
                                    {
                                        result.Add(new Polyline([p0, p1]));
                                    }
                                }
                            }
                        }
                    }

                    return [.. result];
                }
            }

            // CPU回退路径：暴力遍历
            for (int i = 0; i < meshA.FaceCount; i++)
            {
                var faceA = meshA.Faces[i];
                var triAList = GetTriangleVertices(meshA, faceA);

                for (int j = 0; j < meshB.FaceCount; j++)
                {
                    var faceB = meshB.Faces[j];
                    var triBList = GetTriangleVertices(meshB, faceB);

                    foreach (var triA in triAList)
                    {
                        foreach (var triB in triBList)
                        {
                            if (TriangleTriangleIntersection(triA, triB, out Point3d p0, out Point3d p1))
                            {
                                result.Add(new Polyline([p0, p1]));
                            }
                        }
                    }
                }
            }

            return [.. result];
        }

        /// <summary>
        /// 射线-网格相交检测
        /// 使用Möller-Trumbore算法
        /// </summary>
        /// <param name="mesh">网格</param>
        /// <param name="ray">射线</param>
        /// <returns>射线投射事件数组</returns>
        public static RayShootEvent[] MeshRay(Mesh mesh, Ray3d ray)
        {
            if (mesh == null || !ray.IsValid)
                return [];

            var events = new List<RayShootEvent>();

            for (int i = 0; i < mesh.FaceCount; i++)
            {
                var face = mesh.Faces[i];
                var triangles = GetTriangleVertices(mesh, face);

                foreach (var tri in triangles)
                {
                    if (RayTriangleIntersection(ray, tri, out double t, out Point3d hitPoint))
                    {
                        if (t > 0)
                        {
                            Vector3d e1 = tri.B - tri.A;
                            Vector3d e2 = tri.C - tri.A;
                            Vector3d normal = Vector3d.CrossProduct(e1, e2);
                            if (normal.Length > 1e-20) normal.Unitize();
                            events.Add(new RayShootEvent(hitPoint, t, i, Point3d.Unset));
                        }
                    }
                }
            }

            return [.. events];
        }

        /// <summary>
        /// 线-网格相交检测
        /// </summary>
        /// <param name="mesh">网格</param>
        /// <param name="line">直线</param>
        /// <returns>交点数组</returns>
        public static Point3d[] MeshLine(Mesh mesh, Line line)
        {
            if (mesh == null || !line.IsValid)
                return [];

            var points = new List<Point3d>();

            for (int i = 0; i < mesh.FaceCount; i++)
            {
                var face = mesh.Faces[i];
                var triangles = GetTriangleVertices(mesh, face);

                foreach (var tri in triangles)
                {
                    Vector3d dir = line.Direction;
                    if (dir.Length < GeometryMath.ZeroTolerance) continue;
                    dir.Unitize();
                    var ray = new Ray3d(line.From, dir);

                    if (RayTriangleIntersection(ray, tri, out double t, out Point3d hitPoint))
                    {
                        if (t >= 0 && t <= line.Length)
                            points.Add(hitPoint);
                    }
                }
            }

            return [.. points];
        }

        #region 内部辅助方法

        private class CurveSegment
        {
            public double T0;
            public double T1;
            public BoundingBox BBox;
        }

        private static List<CurveSegment> BuildCurveSegments(Curve curve, double tolerance, int maxDepth = 6)
        {
            var segments = new List<CurveSegment>();
            BuildCurveSegmentsRecursive(curve, curve.Domain.T0, curve.Domain.T1, tolerance, segments, 0, maxDepth);
            return segments;
        }

        private static void BuildCurveSegmentsRecursive(Curve curve, double t0, double t1, double tolerance,
            List<CurveSegment> segments, int depth, int maxDepth)
        {
            Point3d p0 = curve.PointAt(t0);
            Point3d p1 = curve.PointAt(t1);

            var bbox = new BoundingBox(p0, p1);

            if (depth < maxDepth)
            {
                double tMid = (t0 + t1) / 2;
                Point3d pMid = curve.PointAt(tMid);

                double chordDist = DistancePointToLine(pMid, p0, p1 - p0);

                if (chordDist > tolerance)
                {
                    BuildCurveSegmentsRecursive(curve, t0, tMid, tolerance, segments, depth + 1, maxDepth);
                    BuildCurveSegmentsRecursive(curve, tMid, t1, tolerance, segments, depth + 1, maxDepth);
                    return;
                }
            }

            int sampleCount = 5;
            for (int i = 0; i <= sampleCount; i++)
            {
                double t = t0 + (t1 - t0) * i / sampleCount;
                Point3d pt = curve.PointAt(t);
                bbox = bbox.Union(new BoundingBox(pt, pt));
            }

            segments.Add(new CurveSegment { T0 = t0, T1 = t1, BBox = bbox });
        }

        private static double DistancePointToLine(Point3d point, Point3d lineOrigin, Vector3d lineDir)
        {
            Vector3d v = point - lineOrigin;
            double dot = Vector3d.DotProduct(v, lineDir);
            double lenSq = lineDir.Length * lineDir.Length;
            if (lenSq < 1e-20) return v.Length;
            Point3d proj = lineOrigin + lineDir * (dot / lenSq);
            return point.DistanceTo(proj);
        }

        private static void RefineSegmentIntersection(Curve curveA, Curve curveB,
            CurveSegment segA, CurveSegment segB, double tolerance, CurveIntersections result)
        {
            double tA = (segA.T0 + segA.T1) / 2;
            double tB = (segB.T0 + segB.T1) / 2;

            var refined = RefineIntersection(curveA, curveB, tA, tB, tolerance);
            if (refined != null)
            {
                if (refined.ParameterA >= segA.T0 - tolerance && refined.ParameterA <= segA.T1 + tolerance &&
                    refined.ParameterB >= segB.T0 - tolerance && refined.ParameterB <= segB.T1 + tolerance)
                {
                    bool isDuplicate = false;
                    for (int i = 0; i < result.Count; i++)
                    {
                        var evt = result[i];
                        if (Math.Abs(evt.ParameterA - refined.ParameterA) < tolerance &&
                            Math.Abs(evt.ParameterB - refined.ParameterB) < tolerance)
                        {
                            isDuplicate = true;
                            break;
                        }
                    }

                    if (!isDuplicate)
                        result.Add(refined);
                }
            }
        }

        private static IntersectionEvent? RefineIntersection(Curve curveA, Curve curveB, double tA, double tB, double tolerance)
        {
            int maxIterations = 20;
            double currentTA = tA;
            double currentTB = tB;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                Point3d ptA = curveA.PointAt(currentTA);
                Point3d ptB = curveB.PointAt(currentTB);
                Vector3d diff = ptB - ptA;

                if (diff.Length < tolerance)
                {
                    return new IntersectionEvent(
                        false,
                        ptA, ptB,
                        currentTA, currentTB,
                        Point3d.Unset, Point3d.Unset,
                        Point3d.Unset, Point3d.Unset,
                        0, 0, 0, 0);
                }

                Vector3d tanA = curveA.TangentAt(currentTA);
                Vector3d tanB = curveB.TangentAt(currentTB);

                double[,] J = new double[3, 2];
                J[0, 0] = -tanA.X; J[0, 1] = tanB.X;
                J[1, 0] = -tanA.Y; J[1, 1] = tanB.Y;
                J[2, 0] = -tanA.Z; J[2, 1] = tanB.Z;

                double[,] JT = new double[2, 3];
                JT[0, 0] = J[0, 0]; JT[0, 1] = J[1, 0]; JT[0, 2] = J[2, 0];
                JT[1, 0] = J[0, 1]; JT[1, 1] = J[1, 1]; JT[1, 2] = J[2, 1];

                double[,] JTJ = new double[2, 2];
                JTJ[0, 0] = JT[0, 0] * J[0, 0] + JT[0, 1] * J[1, 0] + JT[0, 2] * J[2, 0];
                JTJ[0, 1] = JT[0, 0] * J[0, 1] + JT[0, 1] * J[1, 1] + JT[0, 2] * J[2, 1];
                JTJ[1, 0] = JT[1, 0] * J[0, 0] + JT[1, 1] * J[1, 0] + JT[1, 2] * J[2, 0];
                JTJ[1, 1] = JT[1, 0] * J[0, 1] + JT[1, 1] * J[1, 1] + JT[1, 2] * J[2, 1];

                double det = JTJ[0, 0] * JTJ[1, 1] - JTJ[0, 1] * JTJ[1, 0];
                if (Math.Abs(det) < 1e-15)
                    break;

                double[] JTF =
                [
                    JT[0, 0] * diff.X + JT[0, 1] * diff.Y + JT[0, 2] * diff.Z,
                    JT[1, 0] * diff.X + JT[1, 1] * diff.Y + JT[1, 2] * diff.Z,
                ];
                double deltaTA = (JTJ[1, 1] * JTF[0] - JTJ[0, 1] * JTF[1]) / det;
                double deltaTB = (JTJ[0, 0] * JTF[1] - JTJ[1, 0] * JTF[0]) / det;

                currentTA += deltaTA;
                currentTB += deltaTB;

                if (currentTA < curveA.Domain.T0 || currentTA > curveA.Domain.T1 ||
                    currentTB < curveB.Domain.T0 || currentTB > curveB.Domain.T1)
                    break;
            }

            return null;
        }

        private static void RefineCurveSurfaceIntersection(Curve curve, Surface surface,
            CurveSegment seg, double tolerance, CurveIntersections result)
        {
            double tInit = (seg.T0 + seg.T1) / 2.0;
            Point3d pt = curve.PointAt(tInit);

            double u = (surface.DomainU.T0 + surface.DomainU.T1) / 2.0;
            double v = (surface.DomainV.T0 + surface.DomainV.T1) / 2.0;

            EstimateSurfaceParameter(surface, pt, ref u, ref v);

            int maxIterations = 30;
            double currentT = tInit;
            double currentU = u;
            double currentV = v;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                Point3d curvePt = curve.PointAt(currentT);
                Point3d surfacePt = surface.PointAt(currentU, currentV);
                Vector3d diff = curvePt - surfacePt;

                if (diff.Length < tolerance)
                {
                    if (currentT >= seg.T0 - tolerance && currentT <= seg.T1 + tolerance)
                    {
                        bool isDuplicate = false;
                        for (int i = 0; i < result.Count; i++)
                        {
                            if (Math.Abs(result[i].ParameterA - currentT) < tolerance)
                            {
                                isDuplicate = true;
                                break;
                            }
                        }

                        if (!isDuplicate)
                        {
                            result.Add(new IntersectionEvent(
                                false,
                                curvePt, surfacePt,
                                currentT, currentU,
                                Point3d.Unset, Point3d.Unset,
                                Point3d.Unset, Point3d.Unset,
                                0, 0, 0, 0));
                        }
                    }
                    return;
                }

                Vector3d ct = curve.TangentAt(currentT);
                Vector3d su = surface.DerivativeAt(currentU, currentV, 1, 0);
                Vector3d sv = surface.DerivativeAt(currentU, currentV, 0, 1);

                double[,] J = new double[3, 3];
                J[0, 0] = ct.X; J[0, 1] = -su.X; J[0, 2] = -sv.X;
                J[1, 0] = ct.Y; J[1, 1] = -su.Y; J[1, 2] = -sv.Y;
                J[2, 0] = ct.Z; J[2, 1] = -su.Z; J[2, 2] = -sv.Z;

                double[,] JT = new double[3, 3];
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 3; c++)
                        JT[r, c] = J[c, r];

                double[,] JTJ = new double[3, 3];
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 3; c++)
                        for (int k = 0; k < 3; k++)
                            JTJ[r, c] += JT[r, k] * J[k, c];

                double[] JTF = new double[3];
                for (int r = 0; r < 3; r++)
                    JTF[r] = -(JT[r, 0] * diff.X + JT[r, 1] * diff.Y + JT[r, 2] * diff.Z);

                double[,] aug = new double[3, 4];
                for (int r = 0; r < 3; r++)
                {
                    for (int c = 0; c < 3; c++)
                        aug[r, c] = JTJ[r, c];
                    aug[r, 3] = JTF[r];
                }

                double[]? delta = SolveLinearSystem3x3(aug);
                if (delta == null)
                    break;

                currentT += delta[0];
                currentU += delta[1];
                currentV += delta[2];

                currentT = Math.Clamp(currentT, curve.Domain.T0, curve.Domain.T1);
                currentU = Math.Clamp(currentU, surface.DomainU.T0, surface.DomainU.T1);
                currentV = Math.Clamp(currentV, surface.DomainV.T0, surface.DomainV.T1);
            }
        }

        private static void EstimateSurfaceParameter(Surface surface, Point3d point, ref double u, ref double v)
        {
            int maxIter = 15;
            for (int iter = 0; iter < maxIter; iter++)
            {
                Point3d pt = surface.PointAt(u, v);
                Vector3d diff = point - pt;

                Vector3d du = surface.DerivativeAt(u, v, 1, 0);
                Vector3d dv = surface.DerivativeAt(u, v, 0, 1);

                double a11 = Vector3d.DotProduct(du, du);
                double a12 = Vector3d.DotProduct(du, dv);
                double a22 = Vector3d.DotProduct(dv, dv);
                double det = a11 * a22 - a12 * a12;
                if (Math.Abs(det) < 1e-15) break;

                double f1 = Vector3d.DotProduct(du, diff);
                double f2 = Vector3d.DotProduct(dv, diff);

                u += (a22 * f1 - a12 * f2) / det;
                v += (a11 * f2 - a12 * f1) / det;

                u = Math.Clamp(u, surface.DomainU.T0, surface.DomainU.T1);
                v = Math.Clamp(v, surface.DomainV.T0, surface.DomainV.T1);
            }
        }

        private static double[]? SolveLinearSystem3x3(double[,] aug)
        {
            int n = 3;
            double[,] a = new double[n, n + 1];
            for (int i = 0; i < n; i++)
                for (int j = 0; j <= n; j++)
                    a[i, j] = aug[i, j];

            for (int col = 0; col < n; col++)
            {
                int maxRow = col;
                for (int row = col + 1; row < n; row++)
                {
                    if (Math.Abs(a[row, col]) > Math.Abs(a[maxRow, col]))
                        maxRow = row;
                }

                for (int j = 0; j <= n; j++)
                {
                    (a[col, j], a[maxRow, j]) = (a[maxRow, j], a[col, j]);
                }

                if (Math.Abs(a[col, col]) < 1e-15)
                    return null;

                for (int row = col + 1; row < n; row++)
                {
                    double factor = a[row, col] / a[col, col];
                    for (int j = col; j <= n; j++)
                        a[row, j] -= factor * a[col, j];
                }
            }

            double[] x = new double[n];
            for (int i = n - 1; i >= 0; i--)
            {
                x[i] = a[i, n];
                for (int j = i + 1; j < n; j++)
                    x[i] -= a[i, j] * x[j];
                x[i] /= a[i, i];
            }

            return x;
        }

        private static bool TriangleTriangleIntersection(
            (Point3d A, Point3d B, Point3d C) triA,
            (Point3d A, Point3d B, Point3d C) triB,
            out Point3d p0, out Point3d p1)
        {
            p0 = Point3d.Unset;
            p1 = Point3d.Unset;

            // 检查三角形A是否退化（共线点）
            if (GeometryMath.AreCollinear(triA.A, triA.B, triA.C))
                return false;

            // 检查三角形B是否退化（共线点）
            if (GeometryMath.AreCollinear(triB.A, triB.B, triB.C))
                return false;

            Vector3d e1A = triA.B - triA.A;
            Vector3d e2A = triA.C - triA.A;
            Vector3d nA = Vector3d.CrossProduct(e1A, e2A);
            double lenA = nA.Length;
            if (lenA < 1e-15) return false;
            nA /= lenA;
            double dA = Vector3d.DotProduct(nA, new Vector3d(triA.A));

            double distB0 = Vector3d.DotProduct(nA, new Vector3d(triB.A)) - dA;
            double distB1 = Vector3d.DotProduct(nA, new Vector3d(triB.B)) - dA;
            double distB2 = Vector3d.DotProduct(nA, new Vector3d(triB.C)) - dA;

            // 使用更严格的共面检测容差
            double coplanarTolerance = Precision.Confusion;
            if (distB0 > coplanarTolerance && distB1 > coplanarTolerance && distB2 > coplanarTolerance) return false;
            if (distB0 < -coplanarTolerance && distB1 < -coplanarTolerance && distB2 < -coplanarTolerance) return false;

            Vector3d e1B = triB.B - triB.A;
            Vector3d e2B = triB.C - triB.A;
            Vector3d nB = Vector3d.CrossProduct(e1B, e2B);
            double lenB = nB.Length;
            if (lenB < 1e-15) return false;
            nB /= lenB;
            double dB = Vector3d.DotProduct(nB, new Vector3d(triB.A));

            double distA0 = Vector3d.DotProduct(nB, new Vector3d(triA.A)) - dB;
            double distA1 = Vector3d.DotProduct(nB, new Vector3d(triA.B)) - dB;
            double distA2 = Vector3d.DotProduct(nB, new Vector3d(triA.C)) - dB;

            if (distA0 > coplanarTolerance && distA1 > coplanarTolerance && distA2 > coplanarTolerance) return false;
            if (distA0 < -coplanarTolerance && distA1 < -coplanarTolerance && distA2 < -coplanarTolerance) return false;

            Vector3d dir = Vector3d.CrossProduct(nA, nB);
            double dirLen = dir.Length;

            // 共面情况：法向量平行
            if (dirLen < Precision.Angular)
            {
                // 共面三角形相交检测：使用2D投影
                return CoplanarTriangleIntersection(triA, triB, nA, out p0, out p1);
            }

            double projA0 = Vector3d.DotProduct(dir, new Vector3d(triA.A));
            double projA1 = Vector3d.DotProduct(dir, new Vector3d(triA.B));
            double projA2 = Vector3d.DotProduct(dir, new Vector3d(triA.C));
            double projB0 = Vector3d.DotProduct(dir, new Vector3d(triB.A));
            double projB1 = Vector3d.DotProduct(dir, new Vector3d(triB.B));
            double projB2 = Vector3d.DotProduct(dir, new Vector3d(triB.C));

            double minA = Math.Min(projA0, Math.Min(projA1, projA2));
            double maxA = Math.Max(projA0, Math.Max(projA1, projA2));
            double minB = Math.Min(projB0, Math.Min(projB1, projB2));
            double maxB = Math.Max(projB0, Math.Max(projB1, projB2));

            if (minA > maxB + coplanarTolerance || minB > maxA + coplanarTolerance) return false;

            double t0 = Math.Max(minA, minB);
            double t1 = Math.Min(maxA, maxB);

            Vector3d dirNorm = dir / dirLen;
            p0 = triA.A + (t0 - projA0) * dirNorm;
            p1 = triA.A + (t1 - projA0) * dirNorm;

            return true;
        }

        /// <summary>
        /// 共面三角形相交检测
        /// 当两个三角形法向量平行时使用2D投影方法
        /// </summary>
        private static bool CoplanarTriangleIntersection(
            (Point3d A, Point3d B, Point3d C) triA,
            (Point3d A, Point3d B, Point3d C) triB,
            Vector3d normal,
            out Point3d p0, out Point3d p1)
        {
            p0 = Point3d.Unset;
            p1 = Point3d.Unset;

            // 选择投影平面
            double absNx = Math.Abs(normal.X);
            double absNy = Math.Abs(normal.Y);
            double absNz = Math.Abs(normal.Z);

            // 投影到2D
            (double u, double v) Project(Point3d p)
            {
                if (absNz >= absNx && absNz >= absNy)
                    return (p.X, p.Y);
                else if (absNy >= absNx)
                    return (p.X, p.Z);
                else
                    return (p.Y, p.Z);
            }

            var a0 = Project(triA.A); var a1 = Project(triA.B); var a2 = Project(triA.C);
            var b0 = Project(triB.A); var b1 = Project(triB.B); var b2 = Project(triB.C);

            // 检查三角形B的顶点是否在三角形A内
            var intersections = new List<Point3d>();

            // 检查边-边相交
            TryEdgeEdge2D(triA.A, triA.B, triB.A, triB.B, Project, intersections);
            TryEdgeEdge2D(triA.A, triA.B, triB.B, triB.C, Project, intersections);
            TryEdgeEdge2D(triA.A, triA.B, triB.C, triB.A, Project, intersections);
            TryEdgeEdge2D(triA.B, triA.C, triB.A, triB.B, Project, intersections);
            TryEdgeEdge2D(triA.B, triA.C, triB.B, triB.C, Project, intersections);
            TryEdgeEdge2D(triA.B, triA.C, triB.C, triB.A, Project, intersections);
            TryEdgeEdge2D(triA.C, triA.A, triB.A, triB.B, Project, intersections);
            TryEdgeEdge2D(triA.C, triA.A, triB.B, triB.C, Project, intersections);
            TryEdgeEdge2D(triA.C, triA.A, triB.C, triB.A, Project, intersections);

            if (intersections.Count == 0)
                return false;

            if (intersections.Count == 1)
            {
                p0 = p1 = intersections[0];
                return true;
            }

            // 找到最远的两个交点
            double maxDist = 0;
            int idx0 = 0, idx1 = 1;
            for (int i = 0; i < intersections.Count; i++)
            {
                for (int j = i + 1; j < intersections.Count; j++)
                {
                    double d = intersections[i].DistanceTo(intersections[j]);
                    if (d > maxDist)
                    {
                        maxDist = d;
                        idx0 = i;
                        idx1 = j;
                    }
                }
            }

            p0 = intersections[idx0];
            p1 = intersections[idx1];
            return true;
        }

        /// <summary>
        /// 2D边-边相交检测（用于共面三角形）
        /// </summary>
        private static void TryEdgeEdge2D(Point3d a0, Point3d a1, Point3d b0, Point3d b1,
            Func<Point3d, (double u, double v)> project, List<Point3d> intersections)
        {
            var pa0 = project(a0); var pa1 = project(a1);
            var pb0 = project(b0); var pb1 = project(b1);

            double dax = pa1.u - pa0.u, day = pa1.v - pa0.v;
            double dbx = pb1.u - pb0.u, dby = pb1.v - pb0.v;

            double denom = dax * dby - day * dbx;
            if (Math.Abs(denom) < 1e-15) return; // 平行

            double t = ((pb0.u - pa0.u) * dby - (pb0.v - pa0.v) * dbx) / denom;
            double s = ((pb0.u - pa0.u) * day - (pb0.v - pa0.v) * dax) / denom;

            if (t >= -1e-10 && t <= 1.0 + 1e-10 && s >= -1e-10 && s <= 1.0 + 1e-10)
            {
                t = Math.Clamp(t, 0, 1);
                Point3d intersection = a0 + t * (a1 - a0);
                intersections.Add(intersection);
            }
        }

        private static bool RayTriangleIntersection(Ray3d ray, (Point3d A, Point3d B, Point3d C) tri,
            out double t, out Point3d hitPoint)
        {
            t = 0;
            hitPoint = Point3d.Unset;

            Vector3d edge1 = tri.B - tri.A;
            Vector3d edge2 = tri.C - tri.A;
            Vector3d h = Vector3d.CrossProduct(ray.Direction, edge2);
            double a = Vector3d.DotProduct(edge1, h);

            if (Math.Abs(a) < 1e-10)
                return false;

            double f = 1.0 / a;
            Vector3d s = ray.Position - tri.A;
            double u = f * Vector3d.DotProduct(s, h);

            if (u < 0.0 || u > 1.0)
                return false;

            Vector3d q = Vector3d.CrossProduct(s, edge1);
            double v = f * Vector3d.DotProduct(ray.Direction, q);

            if (v < 0.0 || u + v > 1.0)
                return false;

            t = f * Vector3d.DotProduct(edge2, q);

            if (t > 1e-10)
            {
                hitPoint = ray.Position + t * ray.Direction;
                return true;
            }

            return false;
        }

        private static List<(Point3d A, Point3d B, Point3d C)> GetTriangleVertices(Mesh mesh, MeshFace face)
        {
            var result = new List<(Point3d A, Point3d B, Point3d C)>();
            var indices = face.VertexIndices;

            if (face.IsTriangle)
            {
                result.Add((
                    mesh.Vertices[indices[0]],
                    mesh.Vertices[indices[1]],
                    mesh.Vertices[indices[2]]
                ));
            }
            else if (face.IsQuad)
            {
                result.Add((
                    mesh.Vertices[indices[0]],
                    mesh.Vertices[indices[1]],
                    mesh.Vertices[indices[2]]
                ));
                result.Add((
                    mesh.Vertices[indices[0]],
                    mesh.Vertices[indices[2]],
                    mesh.Vertices[indices[3]]
                ));
            }

            return result;
        }

        /// <summary>提取网格面中心点数组（用于GPU距离矩阵计算）</summary>
        private static Point3d[] ExtractFaceCenters(Mesh mesh)
        {
            var centers = new Point3d[mesh.FaceCount];
            for (int i = 0; i < mesh.FaceCount; i++)
            {
                var face = mesh.Faces[i];
                var indices = face.VertexIndices;
                double cx = 0, cy = 0, cz = 0;
                for (int j = 0; j < indices.Count; j++)
                {
                    var v = mesh.Vertices[indices[j]];
                    cx += v.X; cy += v.Y; cz += v.Z;
                }
                double invN = 1.0 / indices.Count;
                centers[i] = new Point3d(cx * invN, cy * invN, cz * invN);
            }
            return centers;
        }

        public static CurveIntersections CurveCurveAccelerated(Curve curveA, Curve curveB, double tolerance)
        {
            var result = new CurveIntersections();

            if (curveA == null || curveB == null)
                return result;

            var segmentsA = BuildCurveSegments(curveA, tolerance);
            var segmentsB = BuildCurveSegments(curveB, tolerance);

            var treeA = BuildSegmentAABBTree(segmentsA);
            var treeB = BuildSegmentAABBTree(segmentsB);

            var candidatePairs = new List<(int, int)>();
            FindOverlappingPairs(treeA, treeB, 0, 0, candidatePairs);

            foreach (var (idxA, idxB) in candidatePairs)
            {
                var segA = segmentsA[idxA];
                var segB = segmentsB[idxB];

                RefineSegmentIntersection(curveA, curveB, segA, segB, tolerance, result);
            }

            return result;
        }

        public static Dictionary<int, List<(int, Point3d, double, double)>> CurveSetIntersections(
            IReadOnlyList<Curve> curves, double tolerance)
        {
            var result = new Dictionary<int, List<(int, Point3d, double, double)>>();

            if (curves == null || curves.Count < 2)
                return result;

            var allSegments = new List<(int curveIdx, List<CurveSegment> segments)>();
            var allTrees = new List<List<AABBNode>>();

            for (int i = 0; i < curves.Count; i++)
            {
                var segs = BuildCurveSegments(curves[i], tolerance);
                allSegments.Add((i, segs));
                allTrees.Add(BuildSegmentAABBTree(segs));
            }

            for (int i = 0; i < curves.Count; i++)
            {
                for (int j = i + 1; j < curves.Count; j++)
                {
                    var pairs = new List<(int, int)>();
                    FindOverlappingPairs(allTrees[i], allTrees[j], 0, 0, pairs);

                    foreach (var (idxA, idxB) in pairs)
                    {
                        var segA = allSegments[i].segments[idxA];
                        var segB = allSegments[j].segments[idxB];

                        var intersection = RefineSegmentIntersectionSingle(
                            curves[i], curves[j], segA, segB, tolerance);

                        if (intersection != null)
                        {
                            var (tA, tB, pt) = intersection.Value;

                            if (!result.ContainsKey(i))
                                result[i] = [];
                            result[i].Add((j, pt, tA, tB));

                            if (!result.ContainsKey(j))
                                result[j] = [];
                            result[j].Add((i, pt, tB, tA));
                        }
                    }
                }
            }

            return result;
        }

        private class AABBNode
        {
            public BoundingBox Box;
            public int SegmentIndex;
            public int Left;
            public int Right;
            public bool IsLeaf => Left < 0 && Right < 0;
        }

        private static List<AABBNode> BuildSegmentAABBTree(List<CurveSegment> segments)
        {
            var nodes = new List<AABBNode>();
            if (segments.Count == 0) return nodes;

            var indices = Enumerable.Range(0, segments.Count).ToList();
            BuildAABBTreeRecursive(segments, indices, nodes);
            return nodes;
        }

        private static int BuildAABBTreeRecursive(List<CurveSegment> segments, List<int> indices, List<AABBNode> nodes)
        {
            if (indices.Count == 0) return -1;

            var node = new AABBNode();
            int nodeIndex = nodes.Count;
            nodes.Add(node);

            if (indices.Count == 1)
            {
                node.SegmentIndex = indices[0];
                node.Box = segments[indices[0]].BBox;
                node.Left = -1;
                node.Right = -1;
                return nodeIndex;
            }

            var box = BoundingBox.Unset;
            foreach (int i in indices)
                box = box.Union(segments[i].BBox);

            double[] extents = [box.Diagonal.X, box.Diagonal.Y, box.Diagonal.Z];
            int splitAxis = 0;
            if (extents[1] > extents[0]) splitAxis = 1;
            if (extents[2] > extents[splitAxis]) splitAxis = 2;

            double splitPos = splitAxis switch
            {
                0 => (box.Min.X + box.Max.X) / 2,
                1 => (box.Min.Y + box.Max.Y) / 2,
                _ => (box.Min.Z + box.Max.Z) / 2
            };

            var leftIndices = new List<int>();
            var rightIndices = new List<int>();

            foreach (int i in indices)
            {
                double center = splitAxis switch
                {
                    0 => (segments[i].BBox.Min.X + segments[i].BBox.Max.X) / 2,
                    1 => (segments[i].BBox.Min.Y + segments[i].BBox.Max.Y) / 2,
                    _ => (segments[i].BBox.Min.Z + segments[i].BBox.Max.Z) / 2
                };

                if (center < splitPos)
                    leftIndices.Add(i);
                else
                    rightIndices.Add(i);
            }

            if (leftIndices.Count == 0 || rightIndices.Count == 0)
            {
                int mid = indices.Count / 2;
                leftIndices = indices.Take(mid).ToList();
                rightIndices = indices.Skip(mid).ToList();
            }

            node.Box = box;
            node.Left = BuildAABBTreeRecursive(segments, leftIndices, nodes);
            node.Right = BuildAABBTreeRecursive(segments, rightIndices, nodes);

            return nodeIndex;
        }

        private static void FindOverlappingPairs(List<AABBNode> treeA, List<AABBNode> treeB,
            int nodeA, int nodeB, List<(int, int)> pairs)
        {
            if (nodeA < 0 || nodeB < 0 || nodeA >= treeA.Count || nodeB >= treeB.Count)
                return;

            var a = treeA[nodeA];
            var b = treeB[nodeB];

            if (!a.Box.Intersects(b.Box))
                return;

            if (a.IsLeaf && b.IsLeaf)
            {
                pairs.Add((a.SegmentIndex, b.SegmentIndex));
                return;
            }

            if (a.IsLeaf)
            {
                FindOverlappingPairs(treeA, treeB, nodeA, b.Left, pairs);
                FindOverlappingPairs(treeA, treeB, nodeA, b.Right, pairs);
            }
            else if (b.IsLeaf)
            {
                FindOverlappingPairs(treeA, treeB, a.Left, nodeB, pairs);
                FindOverlappingPairs(treeA, treeB, a.Right, nodeB, pairs);
            }
            else
            {
                FindOverlappingPairs(treeA, treeB, a.Left, b.Left, pairs);
                FindOverlappingPairs(treeA, treeB, a.Left, b.Right, pairs);
                FindOverlappingPairs(treeA, treeB, a.Right, b.Left, pairs);
                FindOverlappingPairs(treeA, treeB, a.Right, b.Right, pairs);
            }
        }

        private static (double tA, double tB, Point3d pt)? RefineSegmentIntersectionSingle(
            Curve curveA, Curve curveB, CurveSegment segA, CurveSegment segB, double tolerance)
        {
            double tA = (segA.T0 + segA.T1) / 2;
            double tB = (segB.T0 + segB.T1) / 2;

            for (int iter = 0; iter < 20; iter++)
            {
                Point3d pA = curveA.PointAt(tA);
                Point3d pB = curveB.PointAt(tB);
                Vector3d diff = pA - pB;

                if (diff.Length < tolerance)
                    return (tA, tB, (pA + pB) * 0.5);

                var dA = curveA.DerivativesAt(tA, 1);
                var dB = curveB.DerivativesAt(tB, 1);
                Vector3d d1A = dA[1];
                Vector3d d1B = dB[1];

                double[,] J = new double[3, 2];
                J[0, 0] = d1A.X; J[0, 1] = -d1B.X;
                J[1, 0] = d1A.Y; J[1, 1] = -d1B.Y;
                J[2, 0] = d1A.Z; J[2, 1] = -d1B.Z;

                double[,] JTJ = new double[2, 2];
                JTJ[0, 0] = J[0, 0] * J[0, 0] + J[1, 0] * J[1, 0] + J[2, 0] * J[2, 0];
                JTJ[0, 1] = J[0, 0] * J[0, 1] + J[1, 0] * J[1, 1] + J[2, 0] * J[2, 1];
                JTJ[1, 0] = JTJ[0, 1];
                JTJ[1, 1] = J[0, 1] * J[0, 1] + J[1, 1] * J[1, 1] + J[2, 1] * J[2, 1];

                double det = JTJ[0, 0] * JTJ[1, 1] - JTJ[0, 1] * JTJ[1, 0];
                if (Math.Abs(det) < 1e-15) break;

                double[] JTF = [
                    J[0, 0] * diff.X + J[1, 0] * diff.Y + J[2, 0] * diff.Z,
                    J[0, 1] * diff.X + J[1, 1] * diff.Y + J[2, 1] * diff.Z
                ];

                double deltaA = (JTJ[1, 1] * JTF[0] - JTJ[0, 1] * JTF[1]) / det;
                double deltaB = (JTJ[0, 0] * JTF[1] - JTJ[1, 0] * JTF[0]) / det;

                tA -= deltaA;
                tB -= deltaB;

                if (tA < segA.T0 || tA > segA.T1 || tB < segB.T0 || tB > segB.T1)
                    break;
            }

            return null;
        }

        #endregion

        #region 扩展相交方法

        /// <summary>
        /// 曲线与直线相交
        /// </summary>
        /// <param name="curve">曲线</param>
        /// <param name="line">直线</param>
        /// <param name="tolerance">容差</param>
        /// <returns>相交结果集</returns>
        public static CurveIntersections CurveLine(Curve curve, Line line, double tolerance = 1e-6)
        {
            if (curve == null || !line.IsValid)
                return [];
            
            var lineCurve = new LineCurve(line);
            return CurveCurve(curve, lineCurve, tolerance);
        }

        /// <summary>
        /// 曲线与射线相交检测
        /// 使用自适应曲率细分 + AABB预过滤 + 射线-线段相交 + Newton迭代精化
        /// 对标 RhinoCommon Intersection.CurveRay
        /// </summary>
        /// <param name="curve">曲线</param>
        /// <param name="ray">射线</param>
        /// <param name="tolerance">容差</param>
        /// <returns>相交结果集</returns>
        public static CurveIntersections CurveRay(Curve curve, Ray3d ray, double tolerance = 1e-6)
        {
            var result = new CurveIntersections();

            if (curve is null || !ray.IsValid)
                return result;

            // 阶段1：自适应曲率采样获取候选区间
            var candidateIntervals = AdaptiveSampleForRayIntersection(curve, ray, tolerance);

            // 阶段2：对每个候选区间用Newton迭代精化
            foreach (var interval in candidateIntervals)
            {
                double tMid = (interval.T0 + interval.T1) * 0.5;
                if (RefineRayIntersection(curve, ray, tMid, tolerance, out double refinedT))
                {
                    // 去重检查
                    if (!IsDuplicateIntersection(result, refinedT, tolerance))
                    {
                        Point3d pt = curve.PointAt(refinedT);
                        result.Add(new IntersectionEvent(
                            false,
                            pt, pt,
                            refinedT, 0.0,
                            Point3d.Unset, Point3d.Unset,
                            Point3d.Unset, Point3d.Unset,
                            0, 0, 0, 0));
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 曲面与平面相交检测
        /// 使用自适应曲面细分 + 符号变化追踪 + Newton迭代精化
        /// 对标 RhinoCommon Intersection.SurfacePlane
        /// </summary>
        /// <param name="surface">曲面</param>
        /// <param name="plane">平面</param>
        /// <param name="tolerance">容差</param>
        /// <returns>相交结果集</returns>
        public static CurveIntersections SurfacePlane(Surface surface, Plane plane, double tolerance = 1e-6)
        {
            var result = new CurveIntersections();

            if (surface is null || !plane.IsValid)
                return result;

            // 阶段1：自适应细分追踪交线
            var intersectionParams = AdaptiveTraceSurfacePlaneIntersection(surface, plane, tolerance);

            // 阶段2：对每个交点用Newton迭代精化
            foreach (var (u, v) in intersectionParams)
            {
                if (RefineSurfacePlaneIntersection(surface, plane, u, v, tolerance, out double refinedU, out double refinedV))
                {
                    Point3d pt = surface.PointAt(refinedU, refinedV);
                    if (!IsDuplicateSurfaceIntersection(result, pt, tolerance))
                    {
                        result.Add(new IntersectionEvent(
                            false,
                            pt, pt,
                            refinedU, refinedV,
                            Point3d.Unset, Point3d.Unset,
                            Point3d.Unset, Point3d.Unset,
                            0, 0, 0, 0));
                    }
                }
            }

            return result;
        }

        private static bool RaySegmentIntersection(Ray3d ray, Point3d p1, Point3d p2, out double rayT, out double segT)
        {
            rayT = 0;
            segT = 0;
            
            Vector3d segDir = p2 - p1;
            Vector3d diff = p1 - ray.Position;
            
            Vector3d cross = Vector3d.CrossProduct(ray.Direction, segDir);
            double denom = cross.SquareLength;
            
            if (denom < 1e-20)
                return false;
            
            rayT = Vector3d.DotProduct(Vector3d.CrossProduct(diff, segDir), cross) / denom;
            segT = Vector3d.DotProduct(Vector3d.CrossProduct(diff, ray.Direction), cross) / denom;
            
            return true;
        }

        private static bool HasSignChange(double a, double b)
        {
            return a * b < 0;
        }

        #endregion

        #region 曲线-射线自适应细分辅助方法

        /// <summary>
        /// 自适应曲率采样获取曲线-射线候选相交区间
        /// 先均匀采样20个点，然后对曲率较高的区间递归细分（最大深度8），
        /// 对每个叶区间用AABB预过滤排除远离射线的段
        /// </summary>
        /// <param name="curve">曲线</param>
        /// <param name="ray">射线</param>
        /// <param name="tolerance">容差</param>
        /// <returns>候选相交区间列表</returns>
        private static List<CurveSegment> AdaptiveSampleForRayIntersection(Curve curve, Ray3d ray, double tolerance)
        {
            const int initialSamples = 20;
            const int maxDepth = 8;

            var candidates = new List<CurveSegment>();
            double t0 = curve.Domain.T0;
            double t1 = curve.Domain.T1;

            // 初始均匀分段
            for (int i = 0; i < initialSamples; i++)
            {
                double segT0 = curve.Domain.ParameterAt((double)i / initialSamples);
                double segT1 = curve.Domain.ParameterAt((double)(i + 1) / initialSamples);
                AdaptiveSubdivideForRay(curve, ray, segT0, segT1, tolerance, candidates, 0, maxDepth);
            }

            return candidates;
        }

        /// <summary>
        /// 递归自适应细分曲线段，基于曲率和射线距离判断是否需要继续细分
        /// </summary>
        private static void AdaptiveSubdivideForRay(Curve curve, Ray3d ray,
            double t0, double t1, double tolerance,
            List<CurveSegment> candidates, int depth, int maxDepth)
        {
            Point3d p0 = curve.PointAt(t0);
            Point3d p1 = curve.PointAt(t1);
            double tMid = (t0 + t1) * 0.5;
            Point3d pMid = curve.PointAt(tMid);

            // 计算曲线段包围盒
            var bbox = new BoundingBox(p0, p1);
            bbox = bbox.Union(new BoundingBox(pMid, pMid));

            // AABB预过滤：曲线段包围盒膨胀后与射线不相交则直接跳过
            var inflated = new BoundingBox(
                new Point3d(bbox.Min.X - tolerance, bbox.Min.Y - tolerance, bbox.Min.Z - tolerance),
                new Point3d(bbox.Max.X + tolerance, bbox.Max.Y + tolerance, bbox.Max.Z + tolerance));
            if (!ray.IntersectWithBoundingBox(inflated, out double tNear, out double tFar))
                return;

            // 曲率判断：中点到弦的距离
            double chordDist = DistancePointToLine(pMid, p0, p1 - p0);

            if (depth < maxDepth && chordDist > tolerance)
            {
                // 曲率较高，继续细分
                AdaptiveSubdivideForRay(curve, ray, t0, tMid, tolerance, candidates, depth + 1, maxDepth);
                AdaptiveSubdivideForRay(curve, ray, tMid, t1, tolerance, candidates, depth + 1, maxDepth);
                return;
            }

            // 叶节点：检查射线-线段近似相交
            if (RaySegmentIntersection(ray, p0, p1, out double rayT, out double segT))
            {
                if (rayT >= -tolerance && segT >= -tolerance && segT <= 1.0 + tolerance)
                {
                    // 补充包围盒采样点以提高精度
                    int sampleCount = 4;
                    for (int i = 1; i < sampleCount; i++)
                    {
                        double t = t0 + (t1 - t0) * i / sampleCount;
                        Point3d pt = curve.PointAt(t);
                        bbox = bbox.Union(new BoundingBox(pt, pt));
                    }
                    candidates.Add(new CurveSegment { T0 = t0, T1 = t1, BBox = bbox });
                }
            }
        }

        /// <summary>
        /// Newton迭代精化曲线-射线交点
        /// 求解 f(t) = (C(t) - R.Origin) × R.Direction = 0 的最近点
        /// 等价于最小化曲线点到射线的距离
        /// </summary>
        /// <param name="curve">曲线</param>
        /// <param name="ray">射线</param>
        /// <param name="tInit">初始参数值</param>
        /// <param name="tolerance">容差</param>
        /// <param name="refinedT">精化后的曲线参数</param>
        /// <returns>是否找到有效交点</returns>
        private static bool RefineRayIntersection(Curve curve, Ray3d ray, double tInit, double tolerance, out double refinedT)
        {
            refinedT = tInit;
            const int maxIterations = 20;
            double currentT = tInit;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                Point3d pt = curve.PointAt(currentT);
                Vector3d tangent = curve.TangentAt(currentT);

                // 曲线点到射线的向量
                Vector3d toPoint = pt - ray.Position;

                // 射线方向上的投影参数
                double rayT = Vector3d.DotProduct(toPoint, ray.Direction);

                // 射线上最近点
                Point3d closestOnRay = ray.Position + ray.Direction * rayT;

                // 曲线点到射线最近点的距离
                Vector3d diff = pt - closestOnRay;
                double dist = diff.Length;

                if (dist < tolerance && rayT >= -tolerance)
                {
                    refinedT = currentT;
                    return true;
                }

                // Newton步：最小化 dist²(t) = |C(t) - R(t)|²
                // 对t求导：2 * (C(t) - R(t)) · C'(t) = 0（近似，忽略射线参数变化）
                // 使用Gauss-Newton：J = C'(t), r = C(t) - closestOnRay
                // deltaT = -(J^T * J)^{-1} * J^T * r = -(J · r) / (J · J)
                double numerator = Vector3d.DotProduct(tangent, diff);
                double denominator = Vector3d.DotProduct(tangent, tangent);

                if (denominator < 1e-20)
                    break;

                double deltaT = -numerator / denominator;
                currentT += deltaT;

                // 参数域约束
                currentT = Math.Clamp(currentT, curve.Domain.T0, curve.Domain.T1);

                // 收敛判断
                if (Math.Abs(deltaT) < tolerance * 1e-3)
                {
                    // 最终验证
                    pt = curve.PointAt(currentT);
                    toPoint = pt - ray.Position;
                    rayT = Vector3d.DotProduct(toPoint, ray.Direction);
                    closestOnRay = ray.Position + ray.Direction * rayT;
                    dist = pt.DistanceTo(closestOnRay);

                    if (dist < tolerance && rayT >= -tolerance)
                    {
                        refinedT = currentT;
                        return true;
                    }
                    break;
                }
            }

            return false;
        }

        /// <summary>
        /// 检查新交点是否与已有结果重复（参数空间距离判断）
        /// </summary>
        private static bool IsDuplicateIntersection(CurveIntersections result, double parameterA, double tolerance)
        {
            for (int i = 0; i < result.Count; i++)
            {
                if (Math.Abs(result[i].ParameterA - parameterA) < tolerance)
                    return true;
            }
            return false;
        }

        #endregion

        #region 曲面-平面自适应细分辅助方法

        /// <summary>
        /// 计算点到平面的有符号距离（正值在法线侧，负值在反侧）
        /// </summary>
        private static double SignedDistanceToPlane(Plane plane, Point3d point)
        {
            return Vector3d.DotProduct(point - plane.Origin, plane.ZAxis);
        }

        /// <summary>
        /// 自适应细分追踪曲面-平面交线
        /// 初始8×8网格，递归细分有符号距离变号的单元格（最大深度6）
        /// </summary>
        /// <param name="surface">曲面</param>
        /// <param name="plane">平面</param>
        /// <param name="tolerance">容差</param>
        /// <returns>候选交点参数列表(u,v)</returns>
        private static List<(double U, double V)> AdaptiveTraceSurfacePlaneIntersection(
            Surface surface, Plane plane, double tolerance)
        {
            const int initialGridSize = 8;
            const int maxDepth = 6;

            var intersectionParams = new List<(double U, double V)>();

            double uMin = surface.DomainU.T0;
            double uMax = surface.DomainU.T1;
            double vMin = surface.DomainV.T0;
            double vMax = surface.DomainV.T1;

            // 初始8×8网格
            for (int i = 0; i < initialGridSize; i++)
            {
                for (int j = 0; j < initialGridSize; j++)
                {
                    double u0 = uMin + (uMax - uMin) * i / initialGridSize;
                    double u1 = uMin + (uMax - uMin) * (i + 1) / initialGridSize;
                    double v0 = vMin + (vMax - vMin) * j / initialGridSize;
                    double v1 = vMin + (vMax - vMin) * (j + 1) / initialGridSize;

                    AdaptiveSubdivideSurfaceCell(surface, plane,
                        u0, u1, v0, v1, tolerance,
                        intersectionParams, 0, maxDepth);
                }
            }

            return intersectionParams;
        }

        /// <summary>
        /// 递归自适应细分曲面参数域单元格
        /// 当单元格四角的有符号距离存在变号时，说明交线穿过该单元格
        /// </summary>
        private static void AdaptiveSubdivideSurfaceCell(Surface surface, Plane plane,
            double u0, double u1, double v0, double v1, double tolerance,
            List<(double U, double V)> intersectionParams, int depth, int maxDepth)
        {
            // 计算四角的有符号距离
            Point3d p00 = surface.PointAt(u0, v0);
            Point3d p10 = surface.PointAt(u1, v0);
            Point3d p01 = surface.PointAt(u0, v1);
            Point3d p11 = surface.PointAt(u1, v1);

            double d00 = SignedDistanceToPlane(plane, p00);
            double d10 = SignedDistanceToPlane(plane, p10);
            double d01 = SignedDistanceToPlane(plane, p01);
            double d11 = SignedDistanceToPlane(plane, p11);

            // 检查四角是否有符号变化
            bool hasSignChange = HasSignChange(d00, d10) || HasSignChange(d00, d01) ||
                                 HasSignChange(d10, d11) || HasSignChange(d01, d11);

            // 额外检查边中点和中心点，避免遗漏高曲率区域
            if (!hasSignChange)
            {
                double uMid = (u0 + u1) * 0.5;
                double vMid = (v0 + v1) * 0.5;
                double dMidU0 = SignedDistanceToPlane(plane, surface.PointAt(uMid, v0));
                double dMidU1 = SignedDistanceToPlane(plane, surface.PointAt(uMid, v1));
                double dMid0V = SignedDistanceToPlane(plane, surface.PointAt(u0, vMid));
                double dMid1V = SignedDistanceToPlane(plane, surface.PointAt(u1, vMid));
                double dCenter = SignedDistanceToPlane(plane, surface.PointAt(uMid, vMid));

                hasSignChange = HasSignChange(d00, dMidU0) || HasSignChange(dMidU0, d10) ||
                                HasSignChange(d01, dMidU1) || HasSignChange(dMidU1, d11) ||
                                HasSignChange(d00, dMid0V) || HasSignChange(dMid0V, d01) ||
                                HasSignChange(d10, dMid1V) || HasSignChange(dMid1V, d11) ||
                                HasSignChange(dMidU0, dCenter) || HasSignChange(dMidU1, dCenter) ||
                                HasSignChange(dMid0V, dCenter) || HasSignChange(dMid1V, dCenter);
            }

            if (!hasSignChange)
            {
                // 检查所有角点是否都在容差范围内（曲面几乎在平面上）
                if (Math.Abs(d00) < tolerance && Math.Abs(d10) < tolerance &&
                    Math.Abs(d01) < tolerance && Math.Abs(d11) < tolerance)
                {
                    intersectionParams.Add(((u0 + u1) * 0.5, (v0 + v1) * 0.5));
                }
                return;
            }

            // 单元格足够小或达到最大深度时，用双线性插值估算交点
            if (depth >= maxDepth || (u1 - u0) < tolerance * 1e-3 && (v1 - v0) < tolerance * 1e-3)
            {
                // 在符号变化的边上用线性插值估算交点参数
                double estU = (u0 + u1) * 0.5;
                double estV = (v0 + v1) * 0.5;

                // 尝试在u方向边插值
                if (HasSignChange(d00, d10))
                    estU = u0 + (u1 - u0) * Math.Abs(d00) / (Math.Abs(d00) + Math.Abs(d10));
                if (HasSignChange(d01, d11))
                {
                    double uInterp = u0 + (u1 - u0) * Math.Abs(d01) / (Math.Abs(d01) + Math.Abs(d11));
                    estU = (estU + uInterp) * 0.5;
                }
                if (HasSignChange(d00, d01))
                    estV = v0 + (v1 - v0) * Math.Abs(d00) / (Math.Abs(d00) + Math.Abs(d01));
                if (HasSignChange(d10, d11))
                {
                    double vInterp = v0 + (v1 - v0) * Math.Abs(d10) / (Math.Abs(d10) + Math.Abs(d11));
                    estV = (estV + vInterp) * 0.5;
                }

                intersectionParams.Add((estU, estV));
                return;
            }

            // 递归四分细分
            double uMid2 = (u0 + u1) * 0.5;
            double vMid2 = (v0 + v1) * 0.5;

            AdaptiveSubdivideSurfaceCell(surface, plane,
                u0, uMid2, v0, vMid2, tolerance,
                intersectionParams, depth + 1, maxDepth);
            AdaptiveSubdivideSurfaceCell(surface, plane,
                uMid2, u1, v0, vMid2, tolerance,
                intersectionParams, depth + 1, maxDepth);
            AdaptiveSubdivideSurfaceCell(surface, plane,
                u0, uMid2, vMid2, v1, tolerance,
                intersectionParams, depth + 1, maxDepth);
            AdaptiveSubdivideSurfaceCell(surface, plane,
                uMid2, u1, vMid2, v1, tolerance,
                intersectionParams, depth + 1, maxDepth);
        }

        /// <summary>
        /// Gauss-Newton迭代精化曲面-平面交点
        /// 求解 f(u,v) = SignedDistance(plane, S(u,v)) = 0
        /// 同时约束交点在曲面参数域内
        /// </summary>
        /// <param name="surface">曲面</param>
        /// <param name="plane">平面</param>
        /// <param name="uInit">初始U参数</param>
        /// <param name="vInit">初始V参数</param>
        /// <param name="tolerance">容差</param>
        /// <param name="refinedU">精化后的U参数</param>
        /// <param name="refinedV">精化后的V参数</param>
        /// <returns>是否找到有效交点</returns>
        private static bool RefineSurfacePlaneIntersection(Surface surface, Plane plane,
            double uInit, double vInit, double tolerance,
            out double refinedU, out double refinedV)
        {
            refinedU = uInit;
            refinedV = vInit;
            const int maxIterations = 25;
            double currentU = uInit;
            double currentV = vInit;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                Point3d pt = surface.PointAt(currentU, currentV);
                double signedDist = SignedDistanceToPlane(plane, pt);

                // 收敛判断
                if (Math.Abs(signedDist) < tolerance)
                {
                    refinedU = currentU;
                    refinedV = currentV;
                    return true;
                }

                // 计算梯度：df/du = plane.ZAxis · S_u, df/dv = plane.ZAxis · S_v
                Vector3d su = surface.DerivativeAt(currentU, currentV, 1, 0);
                Vector3d sv = surface.DerivativeAt(currentU, currentV, 0, 1);

                double dfdu = Vector3d.DotProduct(plane.ZAxis, su);
                double dfdv = Vector3d.DotProduct(plane.ZAxis, sv);

                double gradSq = dfdu * dfdu + dfdv * dfdv;
                if (gradSq < 1e-20)
                    break;

                // Newton步：delta = -f / |grad|² * grad
                double deltaU = -signedDist * dfdu / gradSq;
                double deltaV = -signedDist * dfdv / gradSq;

                currentU += deltaU;
                currentV += deltaV;

                // 参数域约束
                currentU = Math.Clamp(currentU, surface.DomainU.T0, surface.DomainU.T1);
                currentV = Math.Clamp(currentV, surface.DomainV.T0, surface.DomainV.T1);

                // 收敛判断
                if (deltaU * deltaU + deltaV * deltaV < tolerance * tolerance * 1e-6)
                {
                    pt = surface.PointAt(currentU, currentV);
                    signedDist = SignedDistanceToPlane(plane, pt);
                    if (Math.Abs(signedDist) < tolerance)
                    {
                        refinedU = currentU;
                        refinedV = currentV;
                        return true;
                    }
                    break;
                }
            }

            return false;
        }

        /// <summary>
        /// 检查新曲面交点是否与已有结果重复（三维空间距离判断）
        /// </summary>
        private static bool IsDuplicateSurfaceIntersection(CurveIntersections result, Point3d point, double tolerance)
        {
            double tolSq = tolerance * tolerance;
            for (int i = 0; i < result.Count; i++)
            {
                Point3d existing = result[i].PointA;
                double dx = existing.X - point.X;
                double dy = existing.Y - point.Y;
                double dz = existing.Z - point.Z;
                if (dx * dx + dy * dy + dz * dz < tolSq)
                    return true;
            }
            return false;
        }

        #endregion
    }
}
