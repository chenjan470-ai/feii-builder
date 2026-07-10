using System.Collections.Generic;
using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.Spatial;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// Mesh布尔运算类
    /// 实现网格的并集、差集、交集运算
    ///
    /// <para><b>算法原理：</b></para>
    /// <para>本类采用交线裁剪重三角化算法，参考geometry4Sharp和Open3D的实现：</para>
    /// <para>1. 空间加速：使用AABBTree进行空间划分，避免O(n*m)全对比较</para>
    /// <para>2. 交线计算：使用Möller-Trumbore算法变体计算三角形交线段</para>
    /// <para>3. 裁剪分割：使用Sutherland-Hodgman半平面裁剪算法分割三角形</para>
    /// <para>4. 重三角化：对凸多边形使用扇形三角化，对凹多边形使用Ear Clipping</para>
    /// <para>5. 内外判断：使用环绕数（Winding Number）算法判断面片内外</para>
    ///
    /// <para><b>边际处理：</b></para>
    /// <para>1. 自适应容差：参考OCCT BRepAlgoAPI的自适应容差机制</para>
    /// <para>2. 自动模糊容差：根据包围盒尺寸自动计算模糊容差，解决浮点精度问题</para>
    /// <para>3. 顶点吸附：将距离小于容差的顶点合并，参考geometry4Sharp的resolve_vtx_pairs</para>
    /// <para>4. 退化边折叠：移除长度为零或接近零的边对应的面</para>
    /// <para>5. 多采样点投票：使用面中心+顶点投票法判断面片内外，提高鲁棒性</para>
    ///
    /// <para><b>性能优化：</b></para>
    /// <para>1. AABBTree空间加速：将O(n*m)降为O(n*log(m))</para>
    /// <para>2. 包围盒快速排除：不相交的包围盒直接跳过</para>
    /// <para>3. 自适应容差重试：失败时自动调整容差并重试</para>
    /// <para>4. GPU加速预处理：MeshBooleanKernel提供GPU加速的空间划分和面片分类</para>
    ///
    /// <para><b>参考：</b></para>
    /// <para>- geometry4Sharp: MeshBoolean, MeshMeshCut</para>
    /// <para>- Open3D: MeshBoolean</para>
    /// <para>- OCCT: BRepAlgoAPI_BooleanOperation</para>
    /// <para>- FreeCAD: setAutoFuzzy()</para>
    /// </summary>
    public class MeshBoolean
    {
        private double _tolerance = 0.001;
        private bool _autoFuzzy = true;
        private AdaptiveTolerance? _adaptiveTolerance;
        private int _maxRetries = 3;

        public double Tolerance { get => _tolerance; set => _tolerance = Math.Max(0, value); }

        /// <summary>
        /// 是否启用自动模糊容差
        /// 根据输入几何体的包围盒尺寸自动计算模糊容差
        /// 解决浮点精度导致的布尔失败问题
        /// </summary>
        public bool AutoFuzzy { get => _autoFuzzy; set => _autoFuzzy = value; }

        /// <summary>
        /// 是否启用自适应容差机制
        /// 参考 OCCT BRepAlgoAPI的自适应容差机制
        /// 提供容差传播、收敛检测和自适应调整功能
        /// </summary>
        public bool UseAdaptiveTolerance { get; set; } = true;

        /// <summary>
        /// 最大重试次数（自适应容差调整）
        /// </summary>
        public int MaxRetries { get => _maxRetries; set => _maxRetries = Math.Max(1, value); }

        /// <summary>顶点吸附容差，参考geometry4Sharp VertexSnapTol</summary>
        public double VertexSnapTolerance { get; set; } = 1e-5;

        /// <summary>是否在布尔运算后折叠退化边</summary>
        public bool CollapseDegenerateEdges { get; set; } = true;

#pragma warning disable CA1801 // 未使用的参数 - 公共API保留参数以保持向后兼容性
        public Result<Mesh> BooleanUnion(Mesh meshA, Mesh meshB, MeshBooleanOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(meshA);
            ArgumentNullException.ThrowIfNull(meshB);

            // 初始化自适应容差系统
            if (UseAdaptiveTolerance)
            {
                _adaptiveTolerance = AdaptiveTolerance.FromGeometrySize(meshA, meshB);
                _adaptiveTolerance.PropagateIteratively(meshA);
                _adaptiveTolerance.PropagateIteratively(meshB);
            }

            double savedTolerance = _tolerance;
            if (_autoFuzzy)
                _tolerance = ComputeAutoFuzzyTolerance(meshA, meshB);

            // 如果使用自适应容差，使用自适应容差系统的当前容差
            if (UseAdaptiveTolerance && _adaptiveTolerance != null)
                _tolerance = _adaptiveTolerance.CurrentTolerance;

            try
            {
                // 尝试布尔运算，最多重试maxRetries次
                for (int attempt = 0; attempt < _maxRetries; attempt++)
                {
                    var result = AttemptBooleanUnion(meshA, meshB);
                    if (result.IsSuccess)
                        return result;

                    // 如果失败且使用自适应容差，调整容差并重试
                    if (UseAdaptiveTolerance && _adaptiveTolerance != null && attempt < _maxRetries - 1)
                    {
                        double complexity = ComputeComplexity(meshA, meshB);
                        _adaptiveTolerance.AdjustAdaptive(complexity, attempt + 1);
                        _tolerance = _adaptiveTolerance.CurrentTolerance;
                    }
                }

                // 所有尝试都失败，返回最后一次的结果
                return AttemptBooleanUnion(meshA, meshB);
            }
            finally
            {
                _tolerance = savedTolerance;
                _adaptiveTolerance?.Reset();
            }
        }

        private Result<Mesh> AttemptBooleanUnion(Mesh meshA, Mesh meshB)
        {
            var bboxA = meshA.GetBoundingBox(true);
            var bboxB = meshB.GetBoundingBox(true);

            if (!bboxA.Intersects(bboxB))
            {
                var merged = (Mesh)meshA.Duplicate();
                for (int i = 0; i < meshB.VertexCount; i++)
                    merged.Vertices.AddVertex(meshB.Vertices[i]);
                for (int i = 0; i < meshB.FaceCount; i++)
                {
                    var f = meshB.Faces[i];
                    int offset = meshA.VertexCount;
                    if (f.IsTriangle)
                        merged.Faces.AddFace(new TriFace(f[0] + offset, f[1] + offset, f[2] + offset));
                    else if (f.IsQuad)
                        merged.Faces.AddFace(new QuadFace(f[0] + offset, f[1] + offset, f[2] + offset, f[3] + offset));
                }
                merged.ComputeNormals();
                return Result<Mesh>.Success(merged);
            }

            // 计算所有交线段
            double tol = Math.Max(_tolerance, Precision.Confusion);
            var intersections = ComputeAllIntersections(meshA, meshB, tol);

            // 如果没有交线段，使用原有的简单面分类逻辑（完全包含的情况）
            if (intersections.Count == 0)
            {
                return AttemptBooleanUnionSimple(meshA, meshB);
            }

            // 使用交线裁剪重三角化
            return AttemptBooleanUnionWithClipping(meshA, meshB, intersections, tol);
        }

        /// <summary>
        /// 简单面分类布尔并集（无交线时的回退路径）
        /// </summary>
        private Result<Mesh> AttemptBooleanUnionSimple(Mesh meshA, Mesh meshB)
        {
            var result = (Mesh)meshA.Duplicate();
            var facesInsideA = FindFacesInsideMesh(meshB, meshA);
            var facesInsideB = FindFacesInsideMesh(meshA, meshB);

            for (int i = result.FaceCount - 1; i >= 0; i--)
            {
                if (facesInsideB.Contains(i))
                    result.Faces.RemoveAt(i);
            }

            int vertexOffset = result.VertexCount;
            for (int i = 0; i < meshB.VertexCount; i++)
                result.Vertices.AddVertex(meshB.Vertices[i]);

            for (int i = 0; i < meshB.FaceCount; i++)
            {
                if (facesInsideA.Contains(i)) continue;

                var f = meshB.Faces[i];
                if (f.IsTriangle)
                    result.Faces.AddFace(new TriFace(f[0] + vertexOffset, f[1] + vertexOffset, f[2] + vertexOffset));
                else if (f.IsQuad)
                    result.Faces.AddFace(new QuadFace(f[0] + vertexOffset, f[1] + vertexOffset, f[2] + vertexOffset, f[3] + vertexOffset));
            }

            PostProcessResult(result);
            result.ComputeNormals();
            return Result<Mesh>.Success(result);
        }

        /// <summary>
        /// 使用交线裁剪重三角化的布尔并集
        /// 保留meshA外部面 + meshB外部面
        /// </summary>
        private Result<Mesh> AttemptBooleanUnionWithClipping(
            Mesh meshA, Mesh meshB,
            List<(Point3d P0, Point3d P1, int TriA, int TriB)> intersections, double tolerance)
        {
            // 收集被交线穿过的面索引
            var clippedFacesA = new HashSet<int>();
            var clippedFacesB = new HashSet<int>();
            foreach (var (p0, p1, triA, triB) in intersections)
            {
                clippedFacesA.Add(triA);
                clippedFacesB.Add(triB);
            }

            var result = new Mesh();

            // 处理meshA的面
            AddClippedFaces(result, meshA, meshB, clippedFacesA, intersections, tolerance,
                insideOther => !insideOther); // 并集：保留不在B内部的面

            // 处理meshB的面
            AddClippedFaces(result, meshB, meshA, clippedFacesB, intersections, tolerance,
                insideOther => !insideOther); // 并集：保留不在A内部的面

            if (result.FaceCount == 0)
                return Result<Mesh>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔并集结果为空");

            PostProcessResult(result);
            result.ComputeNormals();
            return Result<Mesh>.Success(result);
        }

#pragma warning disable CA1801 // 未使用的参数 - 公共API保留参数以保持向后兼容性
        public Result<Mesh> BooleanDifference(Mesh meshA, Mesh meshB, MeshBooleanOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(meshA);
            ArgumentNullException.ThrowIfNull(meshB);

            // 初始化自适应容差系统
            if (UseAdaptiveTolerance)
            {
                _adaptiveTolerance = AdaptiveTolerance.FromGeometrySize(meshA, meshB);
                _adaptiveTolerance.PropagateIteratively(meshA);
                _adaptiveTolerance.PropagateIteratively(meshB);
            }

            double savedTolerance = _tolerance;
            if (_autoFuzzy)
                _tolerance = ComputeAutoFuzzyTolerance(meshA, meshB);

            // 如果使用自适应容差，使用自适应容差系统的当前容差
            if (UseAdaptiveTolerance && _adaptiveTolerance != null)
                _tolerance = _adaptiveTolerance.CurrentTolerance;

            try
            {
                // 尝试布尔运算，最多重试maxRetries次
                for (int attempt = 0; attempt < _maxRetries; attempt++)
                {
                    var result = AttemptBooleanDifference(meshA, meshB);
                    if (result.IsSuccess)
                        return result;

                    // 如果失败且使用自适应容差，调整容差并重试
                    if (UseAdaptiveTolerance && _adaptiveTolerance != null && attempt < _maxRetries - 1)
                    {
                        double complexity = ComputeComplexity(meshA, meshB);
                        _adaptiveTolerance.AdjustAdaptive(complexity, attempt + 1);
                        _tolerance = _adaptiveTolerance.CurrentTolerance;
                    }
                }

                // 所有尝试都失败，返回最后一次的结果
                return AttemptBooleanDifference(meshA, meshB);
            }
            finally
            {
                _tolerance = savedTolerance;
                _adaptiveTolerance?.Reset();
            }
        }

        private Result<Mesh> AttemptBooleanDifference(Mesh meshA, Mesh meshB)
        {
            var bboxA = meshA.GetBoundingBox(true);
            var bboxB = meshB.GetBoundingBox(true);

            if (!bboxA.Intersects(bboxB))
                return Result<Mesh>.Success((Mesh)meshA.Duplicate());

            double tol = Math.Max(_tolerance, Precision.Confusion);
            var intersections = ComputeAllIntersections(meshA, meshB, tol);

            if (intersections.Count == 0)
            {
                return AttemptBooleanDifferenceSimple(meshA, meshB);
            }

            return AttemptBooleanDifferenceWithClipping(meshA, meshB, intersections, tol);
        }

        /// <summary>
        /// 简单面分类布尔差集（无交线时的回退路径）
        /// </summary>
        private Result<Mesh> AttemptBooleanDifferenceSimple(Mesh meshA, Mesh meshB)
        {
            var result = (Mesh)meshA.Duplicate();
            var facesInsideB = FindFacesInsideMesh(meshA, meshB);

            for (int i = result.FaceCount - 1; i >= 0; i--)
            {
                if (facesInsideB.Contains(i))
                    result.Faces.RemoveAt(i);
            }

            PostProcessResult(result);
            result.ComputeNormals();
            return Result<Mesh>.Success(result);
        }

        /// <summary>
        /// 使用交线裁剪重三角化的布尔差集
        /// 保留meshA中不在meshB内部的面
        /// </summary>
        private Result<Mesh> AttemptBooleanDifferenceWithClipping(
            Mesh meshA, Mesh meshB,
            List<(Point3d P0, Point3d P1, int TriA, int TriB)> intersections, double tolerance)
        {
            var clippedFacesA = new HashSet<int>();
            var clippedFacesB = new HashSet<int>();
            foreach (var (p0, p1, triA, triB) in intersections)
            {
                clippedFacesA.Add(triA);
                clippedFacesB.Add(triB);
            }

            var result = new Mesh();

            // 差集：只保留meshA中不在meshB内部的面
            AddClippedFaces(result, meshA, meshB, clippedFacesA, intersections, tolerance,
                insideOther => !insideOther);

            if (result.FaceCount == 0)
                return Result<Mesh>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔差集结果为空");

            PostProcessResult(result);
            result.ComputeNormals();
            return Result<Mesh>.Success(result);
        }

#pragma warning disable CA1801 // 未使用的参数 - 公共API保留参数以保持向后兼容性
        public Result<Mesh> BooleanIntersection(Mesh meshA, Mesh meshB, MeshBooleanOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(meshA);
            ArgumentNullException.ThrowIfNull(meshB);

            // 初始化自适应容差系统
            if (UseAdaptiveTolerance)
            {
                _adaptiveTolerance = AdaptiveTolerance.FromGeometrySize(meshA, meshB);
                _adaptiveTolerance.PropagateIteratively(meshA);
                _adaptiveTolerance.PropagateIteratively(meshB);
            }

            double savedTolerance = _tolerance;
            if (_autoFuzzy)
                _tolerance = ComputeAutoFuzzyTolerance(meshA, meshB);

            // 如果使用自适应容差，使用自适应容差系统的当前容差
            if (UseAdaptiveTolerance && _adaptiveTolerance != null)
                _tolerance = _adaptiveTolerance.CurrentTolerance;

            try
            {
                // 尝试布尔运算，最多重试maxRetries次
                for (int attempt = 0; attempt < _maxRetries; attempt++)
                {
                    var result = AttemptBooleanIntersection(meshA, meshB);
                    if (result.IsSuccess)
                        return result;

                    // 如果失败且使用自适应容差，调整容差并重试
                    if (UseAdaptiveTolerance && _adaptiveTolerance != null && attempt < _maxRetries - 1)
                    {
                        double complexity = ComputeComplexity(meshA, meshB);
                        _adaptiveTolerance.AdjustAdaptive(complexity, attempt + 1);
                        _tolerance = _adaptiveTolerance.CurrentTolerance;
                    }
                }

                // 所有尝试都失败，返回最后一次的结果
                return AttemptBooleanIntersection(meshA, meshB);
            }
            finally
            {
                _tolerance = savedTolerance;
                _adaptiveTolerance?.Reset();
            }
        }

        /// <summary>
        /// 对称差集（XOR）：(A - B) ∪ (B - A)
        /// 实现方式：先计算 A-B，再计算 B-A，最后合并两个结果
        /// </summary>
        public Result<Mesh> BooleanSymmetricDifference(Mesh meshA, Mesh meshB, MeshBooleanOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(meshA);
            ArgumentNullException.ThrowIfNull(meshB);

            var diffAB = BooleanDifference(meshA, meshB, options);
            var diffBA = BooleanDifference(meshB, meshA, options);

            if (!diffAB.IsSuccess && !diffBA.IsSuccess)
                return Result<Mesh>.Failure(ErrorCodes.Geom.BooleanFailed, "对称差集：两个差集运算均失败");

            if (!diffAB.IsSuccess)
                return diffBA;

            if (!diffBA.IsSuccess)
                return diffAB;

            // 合并两个差集结果
            var result = (Mesh)diffAB.Value!.Duplicate();
            var meshB2 = diffBA.Value!;
            int vertexOffset = result.Vertices.Count;

            foreach (var v in meshB2.Vertices)
                result.Vertices.AddVertex(v);

            for (int i = 0; i < meshB2.FaceCount; i++)
            {
                var face = meshB2.Faces[i];
                if (face.IsQuad)
                    result.Faces.AddFace(new QuadFace(face[0] + vertexOffset, face[1] + vertexOffset, face[2] + vertexOffset, face[3] + vertexOffset));
                else
                    result.Faces.AddFace(new TriFace(face[0] + vertexOffset, face[1] + vertexOffset, face[2] + vertexOffset));
            }

            return Result<Mesh>.Success(result);
        }

        private Result<Mesh> AttemptBooleanIntersection(Mesh meshA, Mesh meshB)
        {
            var bboxA = meshA.GetBoundingBox(true);
            var bboxB = meshB.GetBoundingBox(true);

            if (!bboxA.Intersects(bboxB))
                return Result<Mesh>.Failure(ErrorCodes.Geom.BooleanFailed, "mesh no intersection");

            double tol = Math.Max(_tolerance, Precision.Confusion);
            var intersections = ComputeAllIntersections(meshA, meshB, tol);

            if (intersections.Count == 0)
            {
                return AttemptBooleanIntersectionSimple(meshA, meshB);
            }

            return AttemptBooleanIntersectionWithClipping(meshA, meshB, intersections, tol);
        }

        /// <summary>
        /// 简单面分类布尔交集（无交线时的回退路径）
        /// </summary>
        private Result<Mesh> AttemptBooleanIntersectionSimple(Mesh meshA, Mesh meshB)
        {
            var result = (Mesh)meshA.Duplicate();
            var facesInsideB = FindFacesInsideMesh(meshA, meshB);

            for (int i = result.FaceCount - 1; i >= 0; i--)
            {
                if (!facesInsideB.Contains(i))
                    result.Faces.RemoveAt(i);
            }

            if (result.FaceCount == 0)
                return Result<Mesh>.Failure(ErrorCodes.Geom.BooleanFailed, "mesh intersection empty");

            PostProcessResult(result);
            result.ComputeNormals();
            return Result<Mesh>.Success(result);
        }

        /// <summary>
        /// 使用交线裁剪重三角化的布尔交集
        /// 保留同时在meshA和meshB内部的面
        /// </summary>
        private Result<Mesh> AttemptBooleanIntersectionWithClipping(
            Mesh meshA, Mesh meshB,
            List<(Point3d P0, Point3d P1, int TriA, int TriB)> intersections, double tolerance)
        {
            var clippedFacesA = new HashSet<int>();
            var clippedFacesB = new HashSet<int>();
            foreach (var (p0, p1, triA, triB) in intersections)
            {
                clippedFacesA.Add(triA);
                clippedFacesB.Add(triB);
            }

            var result = new Mesh();

            // 交集：保留meshA中在meshB内部的面
            AddClippedFaces(result, meshA, meshB, clippedFacesA, intersections, tolerance,
                insideOther => insideOther);

            // 交集：保留meshB中在meshA内部的面
            AddClippedFaces(result, meshB, meshA, clippedFacesB, intersections, tolerance,
                insideOther => insideOther);

            if (result.FaceCount == 0)
                return Result<Mesh>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔交集结果为空");

            PostProcessResult(result);
            result.ComputeNormals();
            return Result<Mesh>.Success(result);
        }

        #region 交线裁剪重三角化核心算法

        /// <summary>
        /// 计算两个三角形之间的交线段
        /// 使用 Möller-Trumbore 算法的变体
        /// 返回交线段的两个端点，如果不相交返回 null
        /// </summary>
        private static (Point3d P0, Point3d P1)? ComputeTriangleIntersection(
            Point3d a0, Point3d a1, Point3d a2,  // 三角形A
            Point3d b0, Point3d b1, Point3d b2,  // 三角形B
            double tolerance)
        {
            // 计算三角形B的法线和平面方程
            Vector3d bEdge1 = b1 - b0;
            Vector3d bEdge2 = b2 - b0;
            Vector3d bNormal = Vector3d.CrossProduct(bEdge1, bEdge2);
            double bLen = bNormal.Length;
            if (bLen < tolerance)
                return null; // 退化三角形
            bNormal *= 1.0 / bLen;

            // 计算三角形A的三个顶点到B平面的有符号距离
            double dA0 = Vector3d.DotProduct(a0 - b0, bNormal);
            double dA1 = Vector3d.DotProduct(a1 - b0, bNormal);
            double dA2 = Vector3d.DotProduct(a2 - b0, bNormal);

            // 如果三个距离同号（且都大于容差），不相交
            if (dA0 > tolerance && dA1 > tolerance && dA2 > tolerance)
                return null;
            if (dA0 < -tolerance && dA1 < -tolerance && dA2 < -tolerance)
                return null;

            // 计算三角形A的法线和平面方程
            Vector3d aEdge1 = a1 - a0;
            Vector3d aEdge2 = a2 - a0;
            Vector3d aNormal = Vector3d.CrossProduct(aEdge1, aEdge2);
            double aLen = aNormal.Length;
            if (aLen < tolerance)
                return null; // 退化三角形
            aNormal *= 1.0 / aLen;

            // 计算三角形B的三个顶点到A平面的有符号距离
            double dB0 = Vector3d.DotProduct(b0 - a0, aNormal);
            double dB1 = Vector3d.DotProduct(b1 - a0, aNormal);
            double dB2 = Vector3d.DotProduct(b2 - a0, aNormal);

            if (dB0 > tolerance && dB1 > tolerance && dB2 > tolerance)
                return null;
            if (dB0 < -tolerance && dB1 < -tolerance && dB2 < -tolerance)
                return null;

            // 计算三角形A与B平面的交线段
            var segA = ComputePlaneTriangleIntersection(a0, a1, a2, dA0, dA1, dA2, tolerance);
            if (segA == null)
                return null;

            // 计算三角形B与A平面的交线段
            var segB = ComputePlaneTriangleIntersection(b0, b1, b2, dB0, dB1, dB2, tolerance);
            if (segB == null)
                return null;

            // 两条交线段都在两个平面的交线上，计算它们的重叠部分
            // 两个平面的交线方向
            Vector3d lineDir = Vector3d.CrossProduct(aNormal, bNormal);
            double lineDirLen = lineDir.Length;
            if (lineDirLen < tolerance)
                return null; // 平面平行，无交线

            lineDir *= 1.0 / lineDirLen;

            // 将交线段投影到交线方向上，计算重叠区间
            // 选择投影轴：取lineDir中绝对值最大的分量方向
            int projAxis = 0;
            double maxComp = Math.Abs(lineDir.X);
            if (Math.Abs(lineDir.Y) > maxComp) { projAxis = 1; maxComp = Math.Abs(lineDir.Y); }
            if (Math.Abs(lineDir.Z) > maxComp) { projAxis = 2; }

            double sa0 = GetCoordinate(segA.Value.P0, projAxis);
            double sa1 = GetCoordinate(segA.Value.P1, projAxis);
            double sb0 = GetCoordinate(segB.Value.P0, projAxis);
            double sb1 = GetCoordinate(segB.Value.P1, projAxis);

            // 排序
            if (sa0 > sa1) (sa0, sa1) = (sa1, sa0);
            if (sb0 > sb1) (sb0, sb1) = (sb1, sb0);

            // 计算重叠区间
            double tMin = Math.Max(sa0, sb0);
            double tMax = Math.Min(sa1, sb1);

            if (tMax - tMin < tolerance)
                return null; // 无重叠

            // 从投影参数反推3D点
            // 使用segA的端点做线性插值
            double segALen = GetCoordinate(segA.Value.P1, projAxis) - GetCoordinate(segA.Value.P0, projAxis);
            Point3d intP0, intP1;
            if (Math.Abs(segALen) < tolerance)
            {
                intP0 = segA.Value.P0;
                intP1 = segA.Value.P0;
            }
            else
            {
                double param0 = (tMin - GetCoordinate(segA.Value.P0, projAxis)) / segALen;
                double param1 = (tMax - GetCoordinate(segA.Value.P0, projAxis)) / segALen;
                param0 = Math.Clamp(param0, 0, 1);
                param1 = Math.Clamp(param1, 0, 1);
                Vector3d segADir = segA.Value.P1 - segA.Value.P0;
                intP0 = segA.Value.P0 + segADir * param0;
                intP1 = segA.Value.P0 + segADir * param1;
            }

            // 验证交线段长度
            double intLen = intP0.DistanceTo(intP1);
            if (intLen < tolerance)
                return null;

            return (intP0, intP1);
        }

        /// <summary>
        /// 计算平面与三角形边的交线段
        /// dist0/dist1/dist2 是三角形三个顶点到平面的有符号距离
        /// </summary>
        private static (Point3d P0, Point3d P1)? ComputePlaneTriangleIntersection(
            Point3d v0, Point3d v1, Point3d v2,
            double dist0, double dist1, double dist2,
            double tolerance)
        {
            // 找到与平面相交的边
            var intersections = new List<Point3d>(2);

            // 边 v0-v1
            TryEdgePlaneIntersection(v0, v1, dist0, dist1, tolerance, intersections);
            // 边 v1-v2
            TryEdgePlaneIntersection(v1, v2, dist1, dist2, tolerance, intersections);
            // 边 v2-v0
            TryEdgePlaneIntersection(v2, v0, dist2, dist0, tolerance, intersections);

            if (intersections.Count < 2)
                return null;

            // 去重：如果两个交点太近，视为一个
            if (intersections[0].DistanceTo(intersections[1]) < tolerance)
                return null;

            return (intersections[0], intersections[1]);
        }

        /// <summary>
        /// 计算边与平面的交点
        /// </summary>
        private static void TryEdgePlaneIntersection(
            Point3d p0, Point3d p1,
            double d0, double d1,
            double tolerance,
            List<Point3d> intersections)
        {
            // 检查边是否跨越平面
            if (d0 * d1 > 0)
                return; // 同侧，不相交

            if (Math.Abs(d0) < tolerance && Math.Abs(d1) < tolerance)
            {
                // 两个端点都在平面上，添加中点
                intersections.Add(new Point3d(
                    (p0.X + p1.X) * 0.5,
                    (p0.Y + p1.Y) * 0.5,
                    (p0.Z + p1.Z) * 0.5));
                return;
            }

            // 线性插值计算交点
            double denom = d0 - d1;
            if (Math.Abs(denom) < 1e-15)
                return;

            double t = d0 / denom;
            t = Math.Clamp(t, 0.0, 1.0);

            Point3d intersection = new Point3d(
                p0.X + t * (p1.X - p0.X),
                p0.Y + t * (p1.Y - p0.Y),
                p0.Z + t * (p1.Z - p0.Z));

            intersections.Add(intersection);
        }

        /// <summary>
        /// 获取点在指定轴上的坐标
        /// </summary>
        private static double GetCoordinate(Point3d p, int axis)
        {
            return axis switch
            {
                0 => p.X,
                1 => p.Y,
                _ => p.Z
            };
        }

        /// <summary>
        /// 计算两个网格之间的所有交线段
        /// 使用AABBTree做空间加速，避免O(n*m)全对比较
        /// </summary>
        private List<(Point3d P0, Point3d P1, int TriA, int TriB)> ComputeAllIntersections(
            Mesh meshA, Mesh meshB, double tolerance)
        {
            var results = new List<(Point3d P0, Point3d P1, int TriA, int TriB)>();

            // 为meshB构建AABBTree
            var treeB = new AABBTree();
            for (int i = 0; i < meshB.FaceCount; i++)
            {
                var face = meshB.Faces[i];
                var tris = TriangulateFace(meshB, face);
                foreach (var (v0, v1, v2) in tris)
                {
                    var bbox = TriangleBoundingBox(v0, v1, v2, tolerance);
                    treeB.Insert(bbox, i);
                }
            }
            treeB.Build();

            // 对meshA的每个三角形，查询AABBTree找到可能相交的三角形
            for (int fiA = 0; fiA < meshA.FaceCount; fiA++)
            {
                var faceA = meshA.Faces[fiA];
                var trisA = TriangulateFace(meshA, faceA);

                foreach (var (a0, a1, a2) in trisA)
                {
                    var bboxA = TriangleBoundingBox(a0, a1, a2, tolerance);
                    var candidates = treeB.Search(bboxA);

                    foreach (int fiB in candidates)
                    {
                        var faceB = meshB.Faces[fiB];
                        var trisB = TriangulateFace(meshB, faceB);

                        foreach (var (b0, b1, b2) in trisB)
                        {
                            var intersection = ComputeTriangleIntersection(a0, a1, a2, b0, b1, b2, tolerance);
                            if (intersection.HasValue)
                            {
                                results.Add((intersection.Value.P0, intersection.Value.P1, fiA, fiB));
                            }
                        }
                    }
                }
            }

            return results;
        }

        /// <summary>
        /// 计算三角形的包围盒（带膨胀）
        /// </summary>
        private static BoundingBox TriangleBoundingBox(Point3d v0, Point3d v1, Point3d v2, double expansion)
        {
            double minX = Math.Min(v0.X, Math.Min(v1.X, v2.X));
            double minY = Math.Min(v0.Y, Math.Min(v1.Y, v2.Y));
            double minZ = Math.Min(v0.Z, Math.Min(v1.Z, v2.Z));
            double maxX = Math.Max(v0.X, Math.Max(v1.X, v2.X));
            double maxY = Math.Max(v0.Y, Math.Max(v1.Y, v2.Y));
            double maxZ = Math.Max(v0.Z, Math.Max(v1.Z, v2.Z));

            return new BoundingBox(
                new Point3d(minX - expansion, minY - expansion, minZ - expansion),
                new Point3d(maxX + expansion, maxY + expansion, maxZ + expansion));
        }

        /// <summary>
        /// 用交线段裁剪三角形，返回裁剪后的子多边形列表
        /// 每个子多边形用顶点列表表示
        /// 使用 Sutherland-Hodgman 半平面裁剪算法
        /// </summary>
        private List<List<Point3d>> ClipTriangleWithSegments(
            Point3d v0, Point3d v1, Point3d v2,
            List<(Point3d P0, Point3d P1)> segments,
            double tolerance)
        {
            if (segments.Count == 0)
            {
                // 没有交线段，返回原始三角形
                List<List<Point3d>> result = [[v0, v1, v2]];
                return result;
            }

            // 构建三角形平面的法线
            Vector3d edge1 = v1 - v0;
            Vector3d edge2 = v2 - v0;
            Vector3d normal = Vector3d.CrossProduct(edge1, edge2);
            double normalLen = normal.Length;
            if (normalLen < tolerance)
            {
                List<List<Point3d>> empty = [];
                return empty; // 退化三角形
            }

            // 使用交线段将三角形分割为多个子区域
            // 策略：依次用每条交线段做半平面裁剪
            // 先收集所有裁剪平面（交线段+三角形法线定义的平面）
            List<List<Point3d>> polygons = [[v0, v1, v2]];

            foreach (var (p0, p1) in segments)
            {
                // 交线段方向
                Vector3d segDir = p1 - p0;
                double segLen = segDir.Length;
                if (segLen < tolerance)
                    continue;

                segDir *= 1.0 / segLen;

                // 裁剪平面法线 = 交线方向 × 三角形法线
                Vector3d clipNormal = Vector3d.CrossProduct(segDir, normal);
                double clipNormalLen = clipNormal.Length;
                if (clipNormalLen < tolerance)
                    continue;
                clipNormal *= 1.0 / clipNormalLen;

                // 用此平面将每个多边形分为正侧和负侧
                var newPolygons = new List<List<Point3d>>();
                foreach (var polygon in polygons)
                {
                    var (positive, negative) = ClipPolygonByPlane(polygon, p0, clipNormal, tolerance);
                    if (positive != null && positive.Count >= 3)
                        newPolygons.Add(positive);
                    if (negative != null && negative.Count >= 3)
                        newPolygons.Add(negative);
                }

                polygons = newPolygons;
                if (polygons.Count == 0)
                    break;
            }

            return polygons;
        }

        /// <summary>
        /// 用半平面裁剪多边形
        /// 返回正侧和负侧的多边形
        /// 使用 Sutherland-Hodgman 算法
        /// </summary>
        private static (List<Point3d>? Positive, List<Point3d>? Negative) ClipPolygonByPlane(
            List<Point3d> polygon, Point3d planePoint, Vector3d planeNormal, double tolerance)
        {
            if (polygon.Count < 3)
                return (null, null);

            var positive = new List<Point3d>();
            var negative = new List<Point3d>();

            for (int i = 0; i < polygon.Count; i++)
            {
                Point3d current = polygon[i];
                Point3d next = polygon[(i + 1) % polygon.Count];

                double dCurrent = Vector3d.DotProduct(current - planePoint, planeNormal);
                double dNext = Vector3d.DotProduct(next - planePoint, planeNormal);

                bool currentInside = dCurrent > -tolerance;
                bool nextInside = dNext > -tolerance;
                bool currentOutside = dCurrent < tolerance;
                bool nextOutside = dNext < tolerance;

                // 当前点在正侧
                if (currentInside)
                    positive.Add(current);
                // 当前点在负侧
                if (currentOutside)
                    negative.Add(current);

                // 边跨越平面，计算交点
                if ((dCurrent > tolerance && dNext < -tolerance) ||
                    (dCurrent < -tolerance && dNext > tolerance))
                {
                    double denom = dCurrent - dNext;
                    if (Math.Abs(denom) > 1e-15)
                    {
                        double t = dCurrent / denom;
                        t = Math.Clamp(t, 0.0, 1.0);
                        Point3d intersection = new Point3d(
                            current.X + t * (next.X - current.X),
                            current.Y + t * (next.Y - current.Y),
                            current.Z + t * (next.Z - current.Z));
                        positive.Add(intersection);
                        negative.Add(intersection);
                    }
                }
            }

            return (positive.Count >= 3 ? positive : null,
                    negative.Count >= 3 ? negative : null);
        }

        /// <summary>
        /// 将多边形三角化
        /// 对于凸多边形使用扇形三角化，对于凹多边形使用 Ear Clipping
        /// </summary>
        private static List<(Point3d A, Point3d B, Point3d C)> TriangulatePolygon(
            List<Point3d> polygon)
        {
            var result = new List<(Point3d, Point3d, Point3d)>();

            if (polygon.Count < 3)
                return result;

            if (polygon.Count == 3)
            {
                result.Add((polygon[0], polygon[1], polygon[2]));
                return result;
            }

            // 检测多边形是否为凸多边形
            if (IsConvexPolygon(polygon))
            {
                // 扇形三角化
                for (int i = 1; i < polygon.Count - 1; i++)
                {
                    result.Add((polygon[0], polygon[i], polygon[i + 1]));
                }
            }
            else
            {
                // Ear Clipping 三角化
                result = EarClippingTriangulate(polygon);
            }

            return result;
        }

        /// <summary>
        /// 检测多边形是否为凸多边形
        /// 通过检查所有相邻边的叉积符号是否一致
        /// </summary>
        private static bool IsConvexPolygon(List<Point3d> polygon)
        {
            if (polygon.Count < 3)
                return false;

            // 计算多边形法线（使用Newell方法）
            Vector3d normal = ComputePolygonNormal(polygon);

            int sign = 0;
            for (int i = 0; i < polygon.Count; i++)
            {
                Point3d prev = polygon[(i - 1 + polygon.Count) % polygon.Count];
                Point3d curr = polygon[i];
                Point3d next = polygon[(i + 1) % polygon.Count];

                Vector3d edge1 = curr - prev;
                Vector3d edge2 = next - curr;
                Vector3d cross = Vector3d.CrossProduct(edge1, edge2);
                double dot = Vector3d.DotProduct(cross, normal);

                if (dot > 1e-10)
                {
                    if (sign < 0) return false;
                    sign = 1;
                }
                else if (dot < -1e-10)
                {
                    if (sign > 0) return false;
                    sign = -1;
                }
            }

            return true;
        }

        /// <summary>
        /// 使用Newell方法计算多边形法线
        /// </summary>
        private static Vector3d ComputePolygonNormal(List<Point3d> polygon)
        {
            double nx = 0, ny = 0, nz = 0;
            for (int i = 0; i < polygon.Count; i++)
            {
                Point3d curr = polygon[i];
                Point3d next = polygon[(i + 1) % polygon.Count];
                nx += (curr.Y - next.Y) * (curr.Z + next.Z);
                ny += (curr.Z - next.Z) * (curr.X + next.X);
                nz += (curr.X - next.X) * (curr.Y + next.Y);
            }
            var normal = new Vector3d(nx, ny, nz);
            normal.Unitize();
            return normal;
        }

        /// <summary>
        /// Ear Clipping 三角化算法
        /// 适用于任意简单多边形（凸或凹）
        /// </summary>
        private static List<(Point3d A, Point3d B, Point3d C)> EarClippingTriangulate(List<Point3d> polygon)
        {
            var result = new List<(Point3d, Point3d, Point3d)>();

            if (polygon.Count < 3)
                return result;

            if (polygon.Count == 3)
            {
                result.Add((polygon[0], polygon[1], polygon[2]));
                return result;
            }

            // 构建索引列表
            var indices = new List<int>();
            for (int i = 0; i < polygon.Count; i++)
                indices.Add(i);

            // 计算多边形法线
            Vector3d polyNormal = ComputePolygonNormal(polygon);

            int safetyCounter = 0;
            int maxIterations = polygon.Count * 3;

            while (indices.Count > 3 && safetyCounter < maxIterations)
            {
                safetyCounter++;
                bool earFound = false;

                for (int i = 0; i < indices.Count; i++)
                {
                    int prevIdx = indices[(i - 1 + indices.Count) % indices.Count];
                    int currIdx = indices[i];
                    int nextIdx = indices[(i + 1) % indices.Count];

                    Point3d prev = polygon[prevIdx];
                    Point3d curr = polygon[currIdx];
                    Point3d next = polygon[nextIdx];

                    // 检查是否为"耳朵"：当前顶点是凸顶点且三角形内部无其他顶点
                    Vector3d edge1 = curr - prev;
                    Vector3d edge2 = next - curr;
                    Vector3d cross = Vector3d.CrossProduct(edge1, edge2);

                    // 检查是否为凸顶点
                    double dot = Vector3d.DotProduct(cross, polyNormal);
                    if (dot < 1e-10)
                        continue; // 凹顶点，跳过

                    // 检查三角形内部是否包含其他顶点
                    bool isEar = true;
                    for (int j = 0; j < indices.Count; j++)
                    {
                        int testIdx = indices[j];
                        if (testIdx == prevIdx || testIdx == currIdx || testIdx == nextIdx)
                            continue;

                        if (IsPointInTriangle(polygon[testIdx], prev, curr, next))
                        {
                            isEar = false;
                            break;
                        }
                    }

                    if (isEar)
                    {
                        result.Add((prev, curr, next));
                        indices.RemoveAt(i);
                        earFound = true;
                        break;
                    }
                }

                if (!earFound)
                {
                    // 找不到耳朵，可能是多边形退化，强制移除一个顶点
                    if (indices.Count > 3)
                        indices.RemoveAt(indices.Count / 2);
                    else
                        break;
                }
            }

            // 添加最后一个三角形
            if (indices.Count == 3)
            {
                result.Add((polygon[indices[0]], polygon[indices[1]], polygon[indices[2]]));
            }

            return result;
        }

        /// <summary>
        /// 判断点是否在三角形内部
        /// 使用重心坐标法
        /// </summary>
        private static bool IsPointInTriangle(Point3d p, Point3d a, Point3d b, Point3d c)
        {
            Vector3d v0 = c - a;
            Vector3d v1 = b - a;
            Vector3d v2 = p - a;

            double dot00 = Vector3d.DotProduct(v0, v0);
            double dot01 = Vector3d.DotProduct(v0, v1);
            double dot02 = Vector3d.DotProduct(v0, v2);
            double dot11 = Vector3d.DotProduct(v1, v1);
            double dot12 = Vector3d.DotProduct(v1, v2);

            double denom = dot00 * dot11 - dot01 * dot01;
            if (Math.Abs(denom) < 1e-15)
                return false;

            double invDenom = 1.0 / denom;
            double u = (dot11 * dot02 - dot01 * dot12) * invDenom;
            double v = (dot00 * dot12 - dot01 * dot02) * invDenom;

            return u >= -1e-10 && v >= -1e-10 && u + v <= 1.0 + 1e-10;
        }

        /// <summary>
        /// 将裁剪后的面添加到结果网格中
        /// 对被交线穿过的面执行裁剪和重三角化，对未穿过的面使用简单分类
        /// </summary>
        private void AddClippedFaces(
            Mesh result, Mesh sourceMesh, Mesh otherMesh,
            HashSet<int> clippedFaceIndices,
            List<(Point3d P0, Point3d P1, int TriA, int TriB)> intersections,
            double tolerance,
            Func<bool, bool> shouldKeep) // shouldKeep(insideOther) => 是否保留
        {
            // 收集每个面相关的交线段
            var faceSegmentsA = new Dictionary<int, List<(Point3d P0, Point3d P1)>>();
            foreach (var (p0, p1, triA, triB) in intersections)
            {
                if (!faceSegmentsA.TryGetValue(triA, out var list))
                {
                    list = [];
                    faceSegmentsA[triA] = list;
                }
                list.Add((p0, p1));
            }

            for (int fi = 0; fi < sourceMesh.FaceCount; fi++)
            {
                var face = sourceMesh.Faces[fi];

                if (clippedFaceIndices.Contains(fi))
                {
                    // 被交线穿过的面：执行裁剪和重三角化
                    var segments = faceSegmentsA.GetValueOrDefault(fi, new List<(Point3d, Point3d)>());
                    var tris = TriangulateFace(sourceMesh, face);

                    foreach (var (v0, v1, v2) in tris)
                    {
                        // 筛选与此三角形相关的交线段
                        var relevantSegments = FilterRelevantSegments(v0, v1, v2, segments, tolerance);

                        if (relevantSegments.Count == 0)
                        {
                            // 没有交线穿过此三角形，用简单分类
                            Point3d center = new Point3d(
                                (v0.X + v1.X + v2.X) / 3.0,
                                (v0.Y + v1.Y + v2.Y) / 3.0,
                                (v0.Z + v1.Z + v2.Z) / 3.0);
                            bool inside = IsPointInsideMesh(center, otherMesh);
                            if (shouldKeep(inside))
                            {
                                int idx0 = result.Vertices.AddVertex(v0);
                                int idx1 = result.Vertices.AddVertex(v1);
                                int idx2 = result.Vertices.AddVertex(v2);
                                result.Faces.AddFace(new TriFace(idx0, idx1, idx2));
                            }
                        }
                        else
                        {
                            // 有交线穿过，执行裁剪和重三角化
                            var subPolygons = ClipTriangleWithSegments(v0, v1, v2, relevantSegments, tolerance);

                            foreach (var polygon in subPolygons)
                            {
                                if (polygon.Count < 3)
                                    continue;

                                // 计算子多边形中心判断内外
                                Point3d polyCenter = ComputePolygonCenter(polygon);
                                bool inside = IsPointInsideMesh(polyCenter, otherMesh);

                                if (shouldKeep(inside))
                                {
                                    var subTris = TriangulatePolygon(polygon);
                                    foreach (var (a, b, c) in subTris)
                                    {
                                        int idx0 = result.Vertices.AddVertex(a);
                                        int idx1 = result.Vertices.AddVertex(b);
                                        int idx2 = result.Vertices.AddVertex(c);
                                        result.Faces.AddFace(new TriFace(idx0, idx1, idx2));
                                    }
                                }
                            }
                        }
                    }
                }
                else
                {
                    // 未被交线穿过的面：使用简单分类
                    Point3d center = ComputeFaceCenter(sourceMesh, face);
                    bool inside = IsPointInsideMesh(center, otherMesh);
                    if (shouldKeep(inside))
                    {
                        int vertexOffset = result.VertexCount;
                        for (int vi = 0; vi < face.VertexCount; vi++)
                            result.Vertices.AddVertex(sourceMesh.Vertices[face[vi]]);

                        if (face.IsTriangle)
                            result.Faces.AddFace(new TriFace(
                                vertexOffset, vertexOffset + 1, vertexOffset + 2));
                        else if (face.IsQuad)
                            result.Faces.AddFace(new QuadFace(
                                vertexOffset, vertexOffset + 1, vertexOffset + 2, vertexOffset + 3));
                        else
                        {
                            // Ngon面：扇形三角化
                            for (int ti = 1; ti < face.VertexCount - 1; ti++)
                                result.Faces.AddFace(new TriFace(
                                    vertexOffset, vertexOffset + ti, vertexOffset + ti + 1));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 筛选与三角形相关的交线段
        /// 只保留与三角形包围盒相交的交线段
        /// </summary>
        private static List<(Point3d P0, Point3d P1)> FilterRelevantSegments(
            Point3d v0, Point3d v1, Point3d v2,
            List<(Point3d P0, Point3d P1)> segments,
            double tolerance)
        {
            var relevant = new List<(Point3d, Point3d)>();
            var triBBox = TriangleBoundingBox(v0, v1, v2, tolerance);

            foreach (var seg in segments)
            {
                // 检查交线段是否与三角形包围盒相交
                var segBBox = new BoundingBox(
                    new Point3d(
                        Math.Min(seg.P0.X, seg.P1.X) - tolerance,
                        Math.Min(seg.P0.Y, seg.P1.Y) - tolerance,
                        Math.Min(seg.P0.Z, seg.P1.Z) - tolerance),
                    new Point3d(
                        Math.Max(seg.P0.X, seg.P1.X) + tolerance,
                        Math.Max(seg.P0.Y, seg.P1.Y) + tolerance,
                        Math.Max(seg.P0.Z, seg.P1.Z) + tolerance));

                if (triBBox.Intersects(segBBox))
                    relevant.Add(seg);
            }

            return relevant;
        }

        /// <summary>
        /// 计算多边形中心点
        /// </summary>
        private static Point3d ComputePolygonCenter(List<Point3d> polygon)
        {
            double x = 0, y = 0, z = 0;
            for (int i = 0; i < polygon.Count; i++)
            {
                x += polygon[i].X;
                y += polygon[i].Y;
                z += polygon[i].Z;
            }
            double n = polygon.Count;
            return new Point3d(x / n, y / n, z / n);
        }

        #endregion

        /// <summary>
        /// 计算几何复杂度（0-1）
        /// 用于自适应容差调整
        /// </summary>
        private static double ComputeComplexity(Mesh meshA, Mesh meshB)
        {
            // 基于面数和顶点数估算复杂度
            int totalFaces = meshA.FaceCount + meshB.FaceCount;
            int totalVertices = meshA.VertexCount + meshB.VertexCount;

            // 简化的复杂度估算：面数越多，复杂度越高
            // 阈值：1000面以下为简单，10000面以上为复杂
            double faceComplexity = Math.Min(1.0, totalFaces / 10000.0);
            double vertexComplexity = Math.Min(1.0, totalVertices / 10000.0);

            return (faceComplexity + vertexComplexity) * 0.5;
        }

        /// <summary>
        /// 判断sourceMesh中哪些面在testMesh内部
        /// 使用面中心+顶点投票法：采样面中心和前3个顶点（共4个采样点），
        /// 超过50%的采样点在内部则判定该面在内部
        /// 参考BrepBooleanCore的ClassifyFaces多采样点投票策略
        /// </summary>
        private HashSet<int> FindFacesInsideMesh(Mesh sourceMesh, Mesh testMesh)
        {
            var insideFaces = new HashSet<int>();

            for (int i = 0; i < sourceMesh.FaceCount; i++)
            {
                var face = sourceMesh.Faces[i];
                int insideCount = 0;
                int sampleCount = 0;

                // 采样点1：面中心
                Point3d center = ComputeFaceCenter(sourceMesh, face);
                sampleCount++;
                if (ComputeWindingNumber(center, testMesh) > 0)
                    insideCount++;

                // 采样点2-4：前3个顶点
                int vertexSamples = Math.Min(3, face.VertexCount);
                for (int vi = 0; vi < vertexSamples; vi++)
                {
                    Point3d vertex = sourceMesh.Vertices[face[vi]];
                    sampleCount++;
                    if (ComputeWindingNumber(vertex, testMesh) > 0)
                        insideCount++;
                }

                // 超过50%的采样点在内部则判定该面在内部
                if (insideCount > sampleCount / 2)
                    insideFaces.Add(i);
            }

            return insideFaces;
        }

        private static Point3d ComputeFaceCenter(Mesh mesh, MeshFace face)
        {
            double x = 0, y = 0, z = 0;
            for (int i = 0; i < face.VertexCount; i++)
            {
                var v = mesh.Vertices[face[i]];
                x += v.X; y += v.Y; z += v.Z;
            }
            double n = face.VertexCount;
            return new Point3d(x / n, y / n, z / n);
        }

        /// <summary>
        /// 判断点是否在网格内部
        /// 使用环绕数（Winding Number）算法，比射线投票法更鲁棒
        /// 环绕数 > 0 表示点在内部
        /// </summary>
        private bool IsPointInsideMesh(Point3d point, Mesh mesh)
        {
            return ComputeWindingNumber(point, mesh) > 0;
        }

        /// <summary>
        /// 计算点相对于网格的环绕数（Winding Number）
        /// 环绕数 > 0 表示点在网格内部
        /// 使用射线投射法，但比5射线投票法更鲁棒
        /// 参考 geometry4Sharp WindingNumber
        /// </summary>
        private int ComputeWindingNumber(Point3d point, Mesh mesh)
        {
            int windingNumber = 0;
            Vector3d rayDir = Vector3d.ZAxis;

            for (int i = 0; i < mesh.FaceCount; i++)
            {
                var face = mesh.Faces[i];
                var tris = TriangulateFace(mesh, face);

                foreach (var (v0, v1, v2) in tris)
                {
                    windingNumber += TriangleWindingNumber(point, rayDir, v0, v1, v2);
                }
            }

            return windingNumber;
        }

        /// <summary>
        /// 计算单个三角形对环绕数的贡献
        /// 使用有符号交点计数：射线与三角形相交时根据法线方向决定正负
        /// </summary>
        private static int TriangleWindingNumber(Point3d origin, Vector3d direction, Point3d v0, Point3d v1, Point3d v2)
        {
            Vector3d edge1 = v1 - v0;
            Vector3d edge2 = v2 - v0;
            Vector3d h = Vector3d.CrossProduct(direction, edge2);
            double a = Vector3d.DotProduct(edge1, h);

            if (Math.Abs(a) < 1e-10)
                return 0;

            double f = 1.0 / a;
            Vector3d s = origin - v0;
            double u = f * Vector3d.DotProduct(s, h);

            if (u < 0.0 || u > 1.0)
                return 0;

            Vector3d q = Vector3d.CrossProduct(s, edge1);
            double v = f * Vector3d.DotProduct(direction, q);

            if (v < 0.0 || u + v > 1.0)
                return 0;

            double t = f * Vector3d.DotProduct(edge2, q);
            if (t <= 0)
                return 0;

            // 根据三角形法线与射线方向的关系决定正负
            Vector3d normal = Vector3d.CrossProduct(edge1, edge2);
            double dot = Vector3d.DotProduct(normal, direction);
            return dot > 0 ? -1 : 1;
        }

        /// <summary>
        /// 根据包围盒计算自动模糊容差
        /// 公式：fuzzy = sqrt(bounds.SquareExtent) * 1e-10
        /// 参考 FreeCAD setAutoFuzzy()
        /// </summary>
        private static double ComputeAutoFuzzyTolerance(Mesh meshA, Mesh meshB)
        {
            var bboxA = meshA.GetBoundingBox(true);
            var bboxB = meshB.GetBoundingBox(true);
            var combined = bboxA.Union(bboxB);

            double dx = combined.Max.X - combined.Min.X;
            double dy = combined.Max.Y - combined.Min.Y;
            double dz = combined.Max.Z - combined.Min.Z;
            double squareExtent = dx * dx + dy * dy + dz * dz;

            return Math.Sqrt(squareExtent) * 1e-10;
        }

        /// <summary>
        /// 顶点吸附：将距离小于容差的顶点合并
        /// 参考geometry4Sharp的resolve_vtx_pairs
        /// </summary>
        private void SnapVertices(Mesh mesh)
        {
            var vertices = mesh.Vertices;
            var snapTol2 = VertexSnapTolerance * VertexSnapTolerance;

            for (int i = 0; i < vertices.Count; i++)
            {
                for (int j = i + 1; j < vertices.Count; j++)
                {
                    double dx = vertices[i].X - vertices[j].X;
                    double dy = vertices[i].Y - vertices[j].Y;
                    double dz = vertices[i].Z - vertices[j].Z;
                    double dist2 = dx * dx + dy * dy + dz * dz;
                    if (dist2 < snapTol2 && dist2 > 0)
                    {
                        vertices[j] = vertices[i];
                    }
                }
            }
        }

        /// <summary>
        /// 折叠退化边：移除长度为零或接近零的边对应的面
        /// 参考geometry4Sharp的CollapseDegenerateEdgesOnCut
        /// </summary>
        private void CollapseDegenerateEdgesOnMesh(Mesh mesh)
        {
            var vertices = mesh.Vertices;
            var faces = mesh.Faces;
            var snapTol2 = VertexSnapTolerance * VertexSnapTolerance;
            var removedFaceIndices = new HashSet<int>();

            for (int fi = 0; fi < faces.Count; fi++)
            {
                if (removedFaceIndices.Contains(fi)) continue;
                var face = faces[fi];
                var indices = face.VertexIndices;

                bool degenerate = false;
                for (int i = 0; i < indices.Count; i++)
                {
                    int next = (i + 1) % indices.Count;
                    if (indices[i] == indices[next] || indices[i] < 0 || indices[next] < 0)
                    {
                        degenerate = true;
                        break;
                    }
                    var v0 = vertices[indices[i]];
                    var v1 = vertices[indices[next]];
                    double dx = v0.X - v1.X, dy = v0.Y - v1.Y, dz = v0.Z - v1.Z;
                    if (dx * dx + dy * dy + dz * dz < snapTol2)
                    {
                        degenerate = true;
                        break;
                    }
                }

                if (degenerate)
                    removedFaceIndices.Add(fi);
            }

            if (removedFaceIndices.Count > 0)
            {
                // 从后向前移除，避免索引偏移
                var sortedIndices = new List<int>(removedFaceIndices);
                sortedIndices.Sort((a, b) => b.CompareTo(a));
                foreach (int fi in sortedIndices)
                    faces.RemoveAt(fi);
            }
        }

        /// <summary>
        /// 对布尔运算结果Mesh执行后处理：顶点吸附、退化边折叠、压缩
        /// </summary>
        private void PostProcessResult(Mesh mesh)
        {
            SnapVertices(mesh);
            if (CollapseDegenerateEdges)
                CollapseDegenerateEdgesOnMesh(mesh);
            mesh.Compact();
        }

        private static List<(Point3d A, Point3d B, Point3d C)> TriangulateFace(Mesh mesh, MeshFace face)
        {
            var result = new List<(Point3d, Point3d, Point3d)>();
            if (face.IsTriangle)
            {
                result.Add((mesh.Vertices[face[0]], mesh.Vertices[face[1]], mesh.Vertices[face[2]]));
            }
            else if (face.IsQuad)
            {
                result.Add((mesh.Vertices[face[0]], mesh.Vertices[face[1]], mesh.Vertices[face[2]]));
                result.Add((mesh.Vertices[face[0]], mesh.Vertices[face[2]], mesh.Vertices[face[3]]));
            }
            else
            {
                for (int i = 1; i < face.VertexCount - 1; i++)
                    result.Add((mesh.Vertices[face[0]], mesh.Vertices[face[i]], mesh.Vertices[face[i + 1]]));
            }
            return result;
        }

    }
}
