namespace Feii.Core.Geometry
{
    /// <summary>
    /// 鲁棒几何判定
    /// 参考 geometry4Sharp PrimalQuery2d 和 WildMagic5 Query2 实现
    /// 提供精确的几何位置判定，避免浮点误差
    /// </summary>
    public static class RobustPredicates
    {
        /// <summary>
        /// 2D 定向判定 (Orient2D)
        /// 判断点 P 相对于有向线段 (A, B) 的位置
        /// 使用Shewchuk自适应精度算法，退化情况下仍能给出正确符号
        /// 返回值：
        ///   +1 : P 在线段左侧（逆时针）
        ///   -1 : P 在线段右侧（顺时针）
        ///    0 : P 在线段上（共线）
        /// </summary>
        public static int Orient2D(Point3d a, Point3d b, Point3d p)
        {
            double det = ShewchukPredicates.Orient2DExact(a.X, a.Y, b.X, b.Y, p.X, p.Y);
            return det > 0 ? +1 : (det < 0 ? -1 : 0);
        }

        /// <summary>
        /// 2D 定向判定（使用 Vector2d）
        /// 使用Shewchuk自适应精度算法
        /// </summary>
        public static int Orient2D(Vector2d a, Vector2d b, Vector2d p)
        {
            double det = ShewchukPredicates.Orient2DExact(a.X, a.Y, b.X, b.Y, p.X, p.Y);
            return det > 0 ? +1 : (det < 0 ? -1 : 0);
        }

        /// <summary>
        /// 3D 定向判定 (Orient3D)
        /// 判断点 D 相对于平面 ABC 的位置
        /// 使用Shewchuk自适应精度算法，退化情况下仍能给出正确符号
        /// 返回值：
        ///   +1 : D 在平面正侧（ABC 逆时针方向）
        ///   -1 : D 在平面负侧
        ///    0 : D 在平面上（共面）
        /// </summary>
        public static int Orient3D(Point3d a, Point3d b, Point3d c, Point3d d)
        {
            double det = ShewchukPredicates.Orient3DExact(a, b, c, d);
            return det > 0 ? +1 : (det < 0 ? -1 : 0);
        }

        /// <summary>
        /// 2D 圆内判定 (InCircle2D)
        /// 判断点 D 是否在三角形 ABC 的外接圆内
        /// 使用Shewchuk自适应精度算法，退化情况下仍能给出正确符号
        /// 返回值：
        ///   +1 : D 在外接圆外
        ///   -1 : D 在外接圆内
        ///    0 : D 在外接圆上
        /// </summary>
        public static int InCircle2D(Point3d a, Point3d b, Point3d c, Point3d d)
        {
            double det = ShewchukPredicates.InCircle2DExact(a, b, c, d);
            return det < 0 ? +1 : (det > 0 ? -1 : 0);
        }

        /// <summary>
        /// 2D 圆内判定（使用 Vector2d）
        /// 使用Shewchuk自适应精度算法
        /// </summary>
        public static int InCircle2D(Vector2d a, Vector2d b, Vector2d c, Vector2d d)
        {
            double det = ShewchukPredicates.InCircle2DExact(a.X, a.Y, b.X, b.Y, c.X, c.Y, d.X, d.Y);
            return det < 0 ? +1 : (det > 0 ? -1 : 0);
        }

        /// <summary>
        /// 3D 球内判定 (InSphere3D)
        /// 判断点 E 是否在四面体 ABCD 的外接球内
        /// 使用Shewchuk自适应精度算法，退化情况下仍能给出正确符号
        /// 返回值：
        ///   +1 : E 在外接球外
        ///   -1 : E 在外接球内
        ///    0 : E 在外接球上
        /// </summary>
        public static int InSphere3D(Point3d a, Point3d b, Point3d c, Point3d d, Point3d e)
        {
            double det = ShewchukPredicates.InSphere3DExact(a, b, c, d, e);
            return det > 0 ? +1 : (det < 0 ? -1 : 0);
        }

        /// <summary>
        /// 判断点是否在三角形内（2D）
        /// 返回值：
        ///   +1 : 点在三角形外
        ///   -1 : 点在三角形内
        ///    0 : 点在三角形边上
        /// </summary>
        public static int InTriangle2D(Point3d p, Point3d v0, Point3d v1, Point3d v2)
        {
            int sign0 = Orient2D(v1, v2, p);
            if (sign0 > 0) return +1;

            int sign1 = Orient2D(v0, v2, p);
            if (sign1 < 0) return +1;

            int sign2 = Orient2D(v0, v1, p);
            if (sign2 > 0) return +1;

            return (sign0 != 0 && sign1 != 0 && sign2 != 0) ? -1 : 0;
        }

        /// <summary>
        /// 判断点是否在三角形内（无符号版本，适用于顺时针或逆时针三角形）
        /// </summary>
        public static int InTriangle2DUnsigned(Point3d p, Point3d v0, Point3d v1, Point3d v2)
        {
            int sign0 = Orient2D(v1, v2, p);
            int sign1 = Orient2D(v0, v2, p);
            int sign2 = Orient2D(v0, v1, p);

            // 有效符号模式是 -+- 和 +-+
            if ((sign0 <= 0 && sign1 >= 0 && sign2 <= 0) ||
                (sign0 >= 0 && sign1 <= 0 && sign2 >= 0))
            {
                return (sign0 != 0 && sign1 != 0 && sign2 != 0) ? -1 : 0;
            }
            return +1;
        }

        /// <summary>
        /// 判断点是否在线段上的扩展分类
        /// </summary>
        public enum PointLineRelation
        {
            /// <summary>线段端点重合（Q0 = Q1）</summary>
            Q0EqualsQ1,
            /// <summary>点等于线段起点（P = Q0）</summary>
            PEqualsQ0,
            /// <summary>点等于线段终点（P = Q1）</summary>
            PEqualsQ1,
            /// <summary>点在线段左侧（逆时针三角形）</summary>
            Positive,
            /// <summary>点在线段右侧（顺时针三角形）</summary>
            Negative,
            /// <summary>点在线段延长线上，位于起点外侧</summary>
            CollinearLeft,
            /// <summary>点在线段延长线上，位于终点外侧</summary>
            CollinearRight,
            /// <summary>点在线段内部</summary>
            CollinearContain
        }

        /// <summary>
        /// 判断点与线段的详细关系
        /// </summary>
        public static PointLineRelation PointToSegmentRelation(Vector2d p, Vector2d q0, Vector2d q1)
        {
            double x0 = q1.X - q0.X;
            double y0 = q1.Y - q0.Y;
            if (x0 == 0 && y0 == 0)
                return PointLineRelation.Q0EqualsQ1;

            double x1 = p.X - q0.X;
            double y1 = p.Y - q0.Y;
            if (x1 == 0 && y1 == 0)
                return PointLineRelation.PEqualsQ0;

            double x2 = p.X - q1.X;
            double y2 = p.Y - q1.Y;
            if (x2 == 0 && y2 == 0)
                return PointLineRelation.PEqualsQ1;

            double det = x0 * y1 - x1 * y0;

            if (det > 0)
                return PointLineRelation.Positive;
            if (det < 0)
                return PointLineRelation.Negative;

            // 共线情况
            double dot = x0 * x1 + y0 * y1;
            if (dot < 0)
                return PointLineRelation.CollinearLeft;

            double sqrLen = x0 * x0 + y0 * y0;
            if (dot > sqrLen)
                return PointLineRelation.CollinearRight;

            return PointLineRelation.CollinearContain;
        }

        /// <summary>
        /// 判断射线-三角形相交（Möller-Trumbore 算法）
        /// 返回相交点和参数 t，如果相交
        /// </summary>
        public static bool RayTriangleIntersection(
            Point3d rayOrigin, Vector3d rayDir,
            Point3d v0, Point3d v1, Point3d v2,
            out double t, out Point3d intersectionPoint)
        {
            t = 0;
            intersectionPoint = Point3d.Origin;

            Vector3d edge1 = v1 - v0;
            Vector3d edge2 = v2 - v0;
            Vector3d h = Vector3d.CrossProduct(rayDir, edge2);
            double a = Vector3d.DotProduct(edge1, h);

            if (Math.Abs(a) < Precision.Computational)
                return false; // 射线与三角形平行

            double f = 1.0 / a;
            Vector3d s = rayOrigin - v0;
            double u = f * Vector3d.DotProduct(s, h);

            if (u < 0.0 || u > 1.0)
                return false;

            Vector3d q = Vector3d.CrossProduct(s, edge1);
            double v = f * Vector3d.DotProduct(rayDir, q);

            if (v < 0.0 || u + v > 1.0)
                return false;

            t = f * Vector3d.DotProduct(edge2, q);
            if (t <= 0)
                return false; // 相交点在射线起点之前

            intersectionPoint = rayOrigin + rayDir * t;
            return true;
        }

        /// <summary>
        /// 三角形-三角形相交类型
        /// </summary>
        public enum TriTriIntersectionType
        {
            /// <summary>不相交</summary>
            None,
            /// <summary>点相交</summary>
            Point,
            /// <summary>线段相交</summary>
            Segment,
            /// <summary>共面</summary>
            Coplanar
        }

        /// <summary>
        /// 三角形-三角形相交结果
        /// </summary>
        public struct TriTriIntersection
        {
            /// <summary>相交类型</summary>
            public TriTriIntersectionType Type;
            /// <summary>交点1（点相交或线段相交时有效）</summary>
            public Point3d Point0;
            /// <summary>交点2（线段相交时有效）</summary>
            public Point3d Point1;

            public static TriTriIntersection NoneResult => new() { Type = TriTriIntersectionType.None };
            public static TriTriIntersection CoplanarResult => new() { Type = TriTriIntersectionType.Coplanar };

            public static TriTriIntersection PointResult(Point3d p) => new()
            {
                Type = TriTriIntersectionType.Point,
                Point0 = p
            };

            public static TriTriIntersection SegmentResult(Point3d p0, Point3d p1) => new()
            {
                Type = TriTriIntersectionType.Segment,
                Point0 = p0,
                Point1 = p1
            };
        }

        /// <summary>
        /// 判断三角形-三角形相交（3D），返回详细交线段信息
        /// 参考 Blender isect_tri_tri_v3_ex 和 Moller 算法
        /// </summary>
        public static TriTriIntersection TriangleTriangleIntersection3DEx(
            Point3d a0, Point3d a1, Point3d a2,
            Point3d b0, Point3d b1, Point3d b2)
        {
            // 快速排斥测试：包围盒
            BoundingBox boxA = new BoundingBox(new[] { a0, a1, a2 }.AsSpan());
            BoundingBox boxB = new BoundingBox(new[] { b0, b1, b2 }.AsSpan());
            if (!boxA.Intersects(boxB))
                return TriTriIntersection.NoneResult;

            // 计算三角形A的平面方程
            Vector3d normalA = Vector3d.CrossProduct((Vector3d)(a1 - a0), (Vector3d)(a2 - a0));
            double dA = -Vector3d.DotProduct(normalA, (Vector3d)a0);

            // 测试三角形B顶点相对于三角形A平面的有符号距离
            double distB0 = Vector3d.DotProduct(normalA, (Vector3d)b0) + dA;
            double distB1 = Vector3d.DotProduct(normalA, (Vector3d)b1) + dA;
            double distB2 = Vector3d.DotProduct(normalA, (Vector3d)b2) + dA;

            // 使用 Intersection 精度作为平面测试容差
            double planeTol = Precision.Intersection;

            // 如果所有B顶点严格在A平面同侧，不相交
            if (distB0 > planeTol && distB1 > planeTol && distB2 > planeTol)
                return TriTriIntersection.NoneResult;
            if (distB0 < -planeTol && distB1 < -planeTol && distB2 < -planeTol)
                return TriTriIntersection.NoneResult;

            // 计算三角形B的平面方程
            Vector3d normalB = Vector3d.CrossProduct((Vector3d)(b1 - b0), (Vector3d)(b2 - b0));
            double dB = -Vector3d.DotProduct(normalB, (Vector3d)b0);

            double distA0 = Vector3d.DotProduct(normalB, (Vector3d)a0) + dB;
            double distA1 = Vector3d.DotProduct(normalB, (Vector3d)a1) + dB;
            double distA2 = Vector3d.DotProduct(normalB, (Vector3d)a2) + dB;

            if (distA0 > planeTol && distA1 > planeTol && distA2 > planeTol)
                return TriTriIntersection.NoneResult;
            if (distA0 < -planeTol && distA1 < -planeTol && distA2 < -planeTol)
                return TriTriIntersection.NoneResult;

            // 计算交线方向
            Vector3d lineDir = Vector3d.CrossProduct(normalA, normalB);

            // 共面检测
            if (lineDir.Length < planeTol)
                return TriTriIntersection.CoplanarResult;

            // 将三角形顶点投影到交线上
            // 投影值 = P · lineDir
            double projA0 = Vector3d.DotProduct((Vector3d)a0, lineDir);
            double projA1 = Vector3d.DotProduct((Vector3d)a1, lineDir);
            double projA2 = Vector3d.DotProduct((Vector3d)a2, lineDir);
            double projB0 = Vector3d.DotProduct((Vector3d)b0, lineDir);
            double projB1 = Vector3d.DotProduct((Vector3d)b1, lineDir);
            double projB2 = Vector3d.DotProduct((Vector3d)b2, lineDir);

            // 计算三角形A与交线的相交区间
            double tA0, tA1;
            if (!ComputeInterval(projA0, projA1, projA2, distA0, distA1, distA2, out tA0, out tA1))
                return TriTriIntersection.NoneResult;

            // 确保 tA0 < tA1
            if (tA0 > tA1) (tA0, tA1) = (tA1, tA0);

            // 计算三角形B与交线的相交区间
            double tB0, tB1;
            if (!ComputeInterval(projB0, projB1, projB2, distB0, distB1, distB2, out tB0, out tB1))
                return TriTriIntersection.NoneResult;

            if (tB0 > tB1) (tB0, tB1) = (tB1, tB0);

            // 检查区间重叠
            double tMin = Math.Max(tA0, tB0);
            double tMax = Math.Min(tA1, tB1);

            if (tMin > tMax + planeTol)
                return TriTriIntersection.NoneResult;

            // 钳制
            tMin = Math.Min(tMin, tMax);
            tMax = Math.Max(tMin, tMax);

            // 计算交点坐标
            lineDir.Unitize();
            Point3d p0 = new Point3d(lineDir.X * tMin, lineDir.Y * tMin, lineDir.Z * tMin);
            Point3d p1 = new Point3d(lineDir.X * tMax, lineDir.Y * tMax, lineDir.Z * tMax);

            // 判断是点相交还是线段相交
            if (Math.Abs(tMax - tMin) < Precision.Confusion)
                return TriTriIntersection.PointResult(p0);

            return TriTriIntersection.SegmentResult(p0, p1);
        }

        /// <summary>
        /// 计算三角形与平面交线在交线方向上的投影区间
        /// </summary>
        private static bool ComputeInterval(
            double proj0, double proj1, double proj2,
            double dist0, double dist1, double dist2,
            out double t0, out double t1)
        {
            t0 = t1 = 0;

            // 根据顶点在平面两侧的分布计算交点
            // 统计正、负、零侧的顶点数
            int posCount = 0, negCount = 0, zeroCount = 0;
            if (Math.Abs(dist0) < Precision.Intersection) zeroCount++;
            else if (dist0 > 0) posCount++;
            else negCount++;
            if (Math.Abs(dist1) < Precision.Intersection) zeroCount++;
            else if (dist1 > 0) posCount++;
            else negCount++;
            if (Math.Abs(dist2) < Precision.Intersection) zeroCount++;
            else if (dist2 > 0) posCount++;
            else negCount++;

            // 所有顶点在同一侧（不考虑零侧）
            if (posCount == 3 || negCount == 3)
                return false;

            // 处理各种情况
            if (zeroCount == 2)
            {
                // 两个顶点在平面上
                int idx0 = -1, idx1 = -1;
                if (Math.Abs(dist0) < Precision.Intersection) { idx0 = 0; if (Math.Abs(dist1) < Precision.Intersection) idx1 = 1; else idx1 = 2; }
                else if (Math.Abs(dist1) < Precision.Intersection) { idx0 = 1; idx1 = 2; }
                var projs = new[] { proj0, proj1, proj2 };
                t0 = projs[idx0];
                t1 = projs[idx1];
                return true;
            }

            if (zeroCount == 1)
            {
                // 一个顶点在平面上
                int zeroIdx = -1;
                if (Math.Abs(dist0) < Precision.Intersection) zeroIdx = 0;
                else if (Math.Abs(dist1) < Precision.Intersection) zeroIdx = 1;
                else zeroIdx = 2;

                var projs = new[] { proj0, proj1, proj2 };
                var dists = new[] { dist0, dist1, dist2 };

                // 另外两个顶点在平面同侧 -> 只有一个交点
                int i1 = (zeroIdx + 1) % 3;
                int i2 = (zeroIdx + 2) % 3;

                if (dists[i1] * dists[i2] > 0)
                {
                    // 同侧，只有一个交点
                    t0 = t1 = projs[zeroIdx];
                    return true;
                }

                // 异侧，边 i1-i2 与平面相交
                double t = dists[i1] / (dists[i1] - dists[i2]);
                double projIntersect = projs[i1] + t * (projs[i2] - projs[i1]);
                t0 = projs[zeroIdx];
                t1 = projIntersect;
                return true;
            }

            // zeroCount == 0: 所有顶点严格在平面两侧
            // 找到唯一在正侧的顶点
            if (dist0 > 0 && dist1 < 0 && dist2 < 0)
                return ComputeEdgeIntersections(proj0, proj1, proj2, dist0, dist1, dist2, out t0, out t1);
            if (dist1 > 0 && dist0 < 0 && dist2 < 0)
                return ComputeEdgeIntersections(proj1, proj2, proj0, dist1, dist2, dist0, out t0, out t1);
            if (dist2 > 0 && dist0 < 0 && dist1 < 0)
                return ComputeEdgeIntersections(proj2, proj0, proj1, dist2, dist0, dist1, out t0, out t1);

            // 两个在正侧
            if (dist0 < 0 && dist1 > 0 && dist2 > 0)
                return ComputeEdgeIntersections(proj1, proj2, proj0, dist1, dist2, dist0, out t0, out t1);
            if (dist1 < 0 && dist0 > 0 && dist2 > 0)
                return ComputeEdgeIntersections(proj0, proj2, proj1, dist0, dist2, dist1, out t0, out t1);
            if (dist2 < 0 && dist0 > 0 && dist1 > 0)
                return ComputeEdgeIntersections(proj0, proj1, proj2, dist0, dist1, dist2, out t0, out t1);

            return false;
        }

        /// <summary>
        /// 计算从正侧顶点出发的两条边与平面的交点
        /// posProj: 正侧顶点投影值, negProj1/negProj2: 负侧顶点投影值
        /// </summary>
        private static bool ComputeEdgeIntersections(
            double posProj, double negProj1, double negProj2,
            double posDist, double negDist1, double negDist2,
            out double t0, out double t1)
        {
            t0 = t1 = 0;
            double t01 = posDist / (posDist - negDist1);
            double t02 = posDist / (posDist - negDist2);
            t0 = posProj + t01 * (negProj1 - posProj);
            t1 = posProj + t02 * (negProj2 - posProj);
            return true;
        }

        /// <summary>
        /// 判断三角形-三角形相交（3D）
        /// 使用分离轴定理（简化版，仅返回是否相交）
        /// </summary>
        public static bool TriangleTriangleIntersection3D(
            Point3d a0, Point3d a1, Point3d a2,
            Point3d b0, Point3d b1, Point3d b2)
        {
            return TriangleTriangleIntersection3DEx(a0, a1, a2, b0, b1, b2).Type != TriTriIntersectionType.None;
        }
    }
}