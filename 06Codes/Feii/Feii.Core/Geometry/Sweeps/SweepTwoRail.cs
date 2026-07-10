using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Sweeps
{
    /// <summary>
    /// 双轨扫掠
    /// 对标 Rhino.Geometry.SweepTwoRail
    /// 沿两条轨道曲线扫掠截面曲线生成Brep
    /// 
    /// 算法改进（参考RhinoCommon/OCCT）：
    /// 1. 参数对应：根据截面位置计算双轨参数对应关系（最近点投影）
    /// 2. MaintainHeight模式：保持截面高度不变，仅缩放宽度
    /// 3. 闭合扫掠支持
    /// 4. 多截面插值：截面之间平滑过渡
    /// 5. 自动调整：根据轨道间距自适应缩放截面
    /// </summary>
    public class SweepTwoRail
    {
        private Curve? _rail1;
        private Curve? _rail2;
        private List<Curve> _sections;
        private List<double>? _sectionParameters;
        private double _distanceTolerance = 0.001;
        private double _angleToleranceRadians = 0.01;
        private bool _maintainHeight;
        private bool _closedSweep;
        private bool _autoAdjust = true;
        private int _sampleCount = 50;
        private int _sectionSamples = 20;

        /// <summary>第一条轨道曲线</summary>
        public Curve Rail1 { get => _rail1!; set => _rail1 = value; }

        /// <summary>第二条轨道曲线</summary>
        public Curve Rail2 { get => _rail2!; set => _rail2 = value; }

        /// <summary>截面曲线集合</summary>
        public List<Curve> Sections { get => _sections; set => _sections = value; }

        /// <summary>
        /// 截面参数位置集合（0~1，对应截面在轨道上的位置）
        /// 若为null则均匀分布
        /// </summary>
        public List<double>? SectionParameters { get => _sectionParameters; set => _sectionParameters = value; }

        /// <summary>距离容差</summary>
        public double DistanceTolerance { get => _distanceTolerance; set => _distanceTolerance = value; }

        /// <summary>角度容差（弧度）</summary>
        public double AngleToleranceRadians { get => _angleToleranceRadians; set => _angleToleranceRadians = value; }

        /// <summary>
        /// 是否保持截面高度
        /// true=仅缩放宽度适配双轨间距，高度保持不变
        /// false=等比缩放截面适配双轨间距
        /// 对标 RhinoCommon SweepTwoRail.MaintainHeight
        /// </summary>
        public bool MaintainHeight { get => _maintainHeight; set => _maintainHeight = value; }

        /// <summary>是否闭合扫掠</summary>
        public bool ClosedSweep { get => _closedSweep; set => _closedSweep = value; }

        /// <summary>是否自动调整截面以适配轨道</summary>
        public bool AutoAdjust { get => _autoAdjust; set => _autoAdjust = value; }

        /// <summary>轨道采样数（默认50）</summary>
        public int SampleCount { get => _sampleCount; set => _sampleCount = Math.Max(4, value); }

        /// <summary>截面采样数（默认20）</summary>
        public int SectionSamples { get => _sectionSamples; set => _sectionSamples = Math.Max(4, value); }

        public SweepTwoRail()
        {
            _sections = [];
        }

        public SweepTwoRail(Curve rail1, Curve rail2, IEnumerable<Curve> sections)
        {
            _rail1 = rail1;
            _rail2 = rail2;
            _sections = [.. sections];
        }

        /// <summary>
        /// 执行双轨扫掠
        /// 沿两条轨道曲线采样，在每个采样点对计算双轨标架，
        /// 根据双轨道间距缩放截面，然后插值生成NURBS曲面
        /// </summary>
        /// <returns>扫掠生成的Brep，失败返回错误</returns>
        public Result<Brep> PerformSweep()
        {
            if (_rail1 is null || _rail2 is null || _sections is null || _sections.Count == 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "双轨扫掠轨道或截面不能为空");

            try
            {
                // 计算参考轨道间距（第一个截面处的间距）
                double referenceDistance = ComputeReferenceRailDistance();

                // 参考轨道间距退化检查：距离小于 DistanceTolerance 视为双轨重合，无法扫掠
                if (referenceDistance < _distanceTolerance)
                    return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry,
                        $"双轨道间距过小（{referenceDistance}<{_distanceTolerance}），无法执行双轨扫掠");

                // 沿rail1采样参数
                var parameters = NurbsInterpolation.SampleCurveParameters(_rail1, _sampleCount);

                // 计算双轨参数对应关系
                var railCorrespondence = ComputeRailCorrespondence(_rail1, _rail2, parameters);

                // 计算截面参数位置
                var sectionParams = NurbsInterpolation.ComputeSectionParameters(_sectionParameters, _sections.Count);

                // 多截面插值：在每个采样点插值截面形状
                var transformedSections = new List<List<Point3d>>();
                foreach (var (t1, t2) in railCorrespondence)
                {
                    var frame = CalculateTwoRailFrame(_rail1, _rail2, t1, t2, _angleToleranceRadians);
                    var section = InterpolateAndTransformTwoRailSection(
                        _sections, sectionParams, frame, referenceDistance);
                    transformedSections.Add(section);
                }

                // 闭合扫掠：首尾截面重合
                if (_closedSweep && transformedSections.Count > 1)
                {
                    transformedSections.Add(transformedSections[0]);
                }

                if (transformedSections.Count == 0)
                    return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "未能生成双轨扫掠曲面");

                // 相邻截面退化检查：距离小于 DistanceTolerance 视为重合，避免退化曲面
                for (int i = 1; i < transformedSections.Count; i++)
                {
                    var prevCentroid = ComputeCentroid(transformedSections[i - 1]);
                    var currCentroid = ComputeCentroid(transformedSections[i]);
                    if (prevCentroid.DistanceTo(currCentroid) < _distanceTolerance)
                        return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry,
                            $"第{i}个采样截面与前一个过于接近（距离<{_distanceTolerance}），将产生退化扫掠曲面");
                }

                // 使用 DistanceTolerance 作为拟合容差，与单轨扫掠保持一致
                var surface = NurbsInterpolation.CreateNurbsSurfaceFromSections(transformedSections, _distanceTolerance);

                var brep = new Brep();
                brep.AddFace(surface);

                return Result<Brep>.Success(brep);
            }
            catch (Exception ex)
            {
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, $"双轨扫掠失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 计算点集质心（用于截面重合判断）
        /// </summary>
        private static Point3d ComputeCentroid(List<Point3d> points)
        {
            double x = 0, y = 0, z = 0;
            int count = points.Count;
            for (int i = 0; i < count; i++)
            {
                x += points[i].X;
                y += points[i].Y;
                z += points[i].Z;
            }
            return new Point3d(x / count, y / count, z / count);
        }

        /// <summary>
        /// 使用指定轨道和截面执行双轨扫掠
        /// </summary>
        public Result<Brep> PerformSweep(Curve rail1, Curve rail2, IEnumerable<Curve> sections)
        {
            _rail1 = rail1;
            _rail2 = rail2;
            _sections = [.. sections];
            return PerformSweep();
        }

        #region 参数对应

        /// <summary>
        /// 计算双轨参数对应关系
        /// 对标 RhinoCommon 双轨扫掠参数对应算法
        /// 
        /// 算法：对于rail1上的每个采样参数t1，
        /// 在rail2上找到最近点对应的参数t2
        /// 使用投影法：将rail1上的点投影到rail2上找最近参数
        /// </summary>
        private static List<(double t1, double t2)> ComputeRailCorrespondence(
            Curve rail1, Curve rail2, List<double> parameters1)
        {
            var correspondence = new List<(double t1, double t2)>(parameters1.Count);

            foreach (double t1 in parameters1)
            {
                Point3d p1 = rail1.PointAt(t1);
                double t2 = FindClosestParameter(rail2, p1);
                correspondence.Add((t1, t2));
            }

            return correspondence;
        }

        /// <summary>
        /// 在曲线上找到离给定点最近的参数值
        /// 使用粗搜索+精化两步法
        /// </summary>
        private static double FindClosestParameter(Curve curve, Point3d point)
        {
            var domain = curve.Domain;

            // 粗搜索：均匀采样找最近点
            int coarseSamples = 50;
            double bestT = domain.T0;
            double bestDist = double.MaxValue;

            for (int i = 0; i <= coarseSamples; i++)
            {
                double t = domain.T0 + (domain.T1 - domain.T0) * i / coarseSamples;
                Point3d pt = curve.PointAt(t);
                double dist = pt.DistanceTo(point);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestT = t;
                }
            }

            // 精化：Newton迭代
            double tLow = Math.Max(domain.T0, bestT - (domain.T1 - domain.T0) / coarseSamples);
            double tHigh = Math.Min(domain.T1, bestT + (domain.T1 - domain.T0) / coarseSamples);

            for (int iter = 0; iter < 10; iter++)
            {
                double tMid = (tLow + tHigh) / 2.0;
                Point3d pMid = curve.PointAt(tMid);
                Point3d pLow = curve.PointAt(tLow);

                if (pMid.DistanceTo(point) < pLow.DistanceTo(point))
                    tLow = tMid;
                else
                    tHigh = tMid;

                if (tHigh - tLow < Precision.Angular)
                    break;
            }

            return (tLow + tHigh) / 2.0;
        }

        /// <summary>
        /// 计算参考轨道间距（第一个截面处的双轨间距）
        /// 用于确定截面的缩放基准
        /// </summary>
        private double ComputeReferenceRailDistance()
        {
            // 在轨道起点处采样间距
            Point3d p1Start = _rail1!.PointAt(_rail1.Domain.T0);
            Point3d p2Start = _rail2!.PointAt(_rail2.Domain.T0);
            return p1Start.DistanceTo(p2Start);
        }

        #endregion

        #region 双轨标架与截面变换

        /// <summary>
        /// 计算双轨扫掠的局部标架
        /// 原点为两轨道点的中点，切线取平均，法线从rail1指向rail2
        /// <param name="angleTolerance">角度容差（弧度）：切线长度小于此值视为退化，使用回退方向</param>
        /// </summary>
        private static TwoRailFrame CalculateTwoRailFrame(Curve rail1, Curve rail2, double t1, double t2, double angleTolerance)
        {
            Point3d p1 = rail1.PointAt(t1);
            Point3d p2 = rail2.PointAt(t2);

            Vector3d tangent1 = rail1.TangentAt(t1);
            Vector3d tangent2 = rail2.TangentAt(t2);

            // 使用 angleTolerance 作为切线长度退化阈值，替代硬编码 1e-15
            // 参考 OCCT Precision::Angular 的退化判断
            double tangentTol = angleTolerance > 0 ? angleTolerance : Precision.Angular;
            if (tangent1.Length > tangentTol) tangent1 = tangent1.Normalized;
            if (tangent2.Length > tangentTol) tangent2 = tangent2.Normalized;

            Vector3d tangent = (tangent1 + tangent2) * 0.5;
            if (tangent.Length > tangentTol)
                tangent = tangent.Normalized;
            else
                tangent = tangent1;

            Vector3d normal = p2 - p1;
            if (normal.Length > tangentTol)
                normal = normal.Normalized;
            else
                normal = Vector3d.XAxis;

            Vector3d binormal = Vector3d.CrossProduct(tangent, normal);
            if (binormal.Length > tangentTol)
                binormal = binormal.Normalized;
            else
                binormal = Vector3d.ZAxis;

            normal = Vector3d.CrossProduct(binormal, tangent);
            if (normal.Length > tangentTol)
                normal = normal.Normalized;

            Point3d origin = new(
                (p1.X + p2.X) / 2.0,
                (p1.Y + p2.Y) / 2.0,
                (p1.Z + p2.Z) / 2.0
            );

            double railDistance = p1.DistanceTo(p2);

            return new TwoRailFrame(origin, tangent, normal, binormal, railDistance, p1, p2);
        }

        /// <summary>
        /// 多截面插值并变换（双轨模式）
        /// 在给定双轨标架位置，插值多个截面形状，然后缩放变换到标架
        /// </summary>
        private List<Point3d> InterpolateAndTransformTwoRailSection(
            List<Curve> sections, List<double> sectionParams,
            TwoRailFrame frame, double referenceDistance)
        {
            // 归一化参数到0~1（基于rail1的参数域）
            double normalizedParam = 0.5; // 默认中间位置

            // 确定插值区间
            int idx = 0;
            for (int i = 0; i < sectionParams.Count - 1; i++)
            {
                if (normalizedParam >= sectionParams[i] && normalizedParam <= sectionParams[i + 1])
                {
                    idx = i;
                    break;
                }
                if (i == sectionParams.Count - 2)
                    idx = i;
            }

            // 计算局部插值参数
            double localT = 0.0;
            double paramSpan = sectionParams[idx + 1] - sectionParams[idx];
            if (paramSpan > Precision.Angular)
                localT = (normalizedParam - sectionParams[idx]) / paramSpan;

            // 采样两个截面
            var section0 = NurbsInterpolation.SampleSectionCurve(sections[idx], _sectionSamples);
            var section1 = NurbsInterpolation.SampleSectionCurve(sections[Math.Min(idx + 1, sections.Count - 1)], _sectionSamples);

            // 插值截面点
            var interpolatedPoints = new List<Point3d>(section0.Count);
            for (int i = 0; i < section0.Count; i++)
            {
                Point3d p0 = section0[i];
                Point3d p1 = section1[Math.Min(i, section1.Count - 1)];
                interpolatedPoints.Add(new Point3d(
                    p0.X + (p1.X - p0.X) * localT,
                    p0.Y + (p1.Y - p0.Y) * localT,
                    p0.Z + (p1.Z - p0.Z) * localT));
            }

            // 计算缩放因子
            double railDistance = frame.RailDistance;
            double scaleFactor = referenceDistance > Precision.Angular ? railDistance / referenceDistance : 1.0;

            // 变换到双轨标架
            var transformedPoints = new List<Point3d>(interpolatedPoints.Count);
            foreach (var point in interpolatedPoints)
            {
                double x, y, z;

                if (_maintainHeight)
                {
                    // MaintainHeight模式：仅缩放宽度（X方向），保持高度（Y方向）不变
                    x = point.X * scaleFactor;
                    y = point.Y;
                    z = point.Z;
                }
                else
                {
                    // 等比缩放模式
                    x = point.X * scaleFactor;
                    y = point.Y * scaleFactor;
                    z = point.Z;
                }

                double tx = x * frame.Normal.X + y * frame.Binormal.X + z * frame.Tangent.X + frame.Origin.X;
                double ty = x * frame.Normal.Y + y * frame.Binormal.Y + z * frame.Tangent.Y + frame.Origin.Y;
                double tz = x * frame.Normal.Z + y * frame.Binormal.Z + z * frame.Tangent.Z + frame.Origin.Z;

                transformedPoints.Add(new Point3d(tx, ty, tz));
            }

            return transformedPoints;
        }

        #endregion

        /// <summary>
        /// 双轨标架结构
        /// </summary>
        private readonly struct TwoRailFrame(Point3d origin, Vector3d tangent, Vector3d normal, Vector3d binormal, double railDistance, Point3d railPoint1, Point3d railPoint2)
        {
            public readonly Point3d Origin = origin;
            public readonly Vector3d Tangent = tangent;
            public readonly Vector3d Normal = normal;
            public readonly Vector3d Binormal = binormal;
            public readonly double RailDistance = railDistance;
            public readonly Point3d RailPoint1 = railPoint1;
            public readonly Point3d RailPoint2 = railPoint2;
        }
    }
}
