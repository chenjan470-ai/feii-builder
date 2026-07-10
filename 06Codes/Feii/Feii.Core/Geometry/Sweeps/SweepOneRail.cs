using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Sweeps
{
    /// <summary>
    /// 扫掠方向模式
    /// 对标 Rhino.Geometry.SweepOrientation
    /// </summary>
    public enum SweepOrientation
    {
        /// <summary>自由形式扫掠（使用最小旋转帧RMF）</summary>
        Freeform = 0,
        /// <summary>道路模式扫掠（使用固定参考方向）</summary>
        Roadlike = 1
    }

    /// <summary>
    /// 扫掠斜接类型
    /// 对标 Rhino.Geometry.SweepMiterType
    /// </summary>
    public enum SweepMiterType
    {
        /// <summary>无斜接</summary>
        None = 0,
        /// <summary>修剪斜接</summary>
        Trim = 1,
        /// <summary>旋转斜接</summary>
        Rotated = 2
    }

    /// <summary>
    /// 扫掠轮廓控制
    /// 对标 RhinoCommon 扫掠轮廓缩放/旋转控制
    /// 控制截面在扫掠过程中的缩放、旋转和扭曲
    /// </summary>
    public class SweepProfile
    {
        /// <summary>截面参数位置（0~1，沿轨道的位置）</summary>
        public double Parameter { get; set; }

        /// <summary>缩放因子（1.0=原始大小）</summary>
        public double Scale { get; set; } = 1.0;

        /// <summary>旋转角度（弧度，绕切线方向旋转截面）</summary>
        public double RotationAngle { get; set; }

        /// <summary>扭曲量（弧度，额外扭曲偏移）</summary>
        public double Twist { get; set; }

        public SweepProfile() { }

        public SweepProfile(double parameter, double scale, double rotationAngle = 0.0, double twist = 0.0)
        {
            Parameter = parameter;
            Scale = scale;
            RotationAngle = rotationAngle;
            Twist = twist;
        }
    }

    /// <summary>
    /// 单轨扫掠
    /// 对标 Rhino.Geometry.SweepOneRail
    /// 沿一条轨道曲线扫掠截面曲线生成Brep
    /// 
    /// 算法改进（参考RhinoCommon/OCCT）：
    /// 1. 使用最小旋转帧（RMF）替代Frenet帧，避免曲率为零处的帧跳变
    ///    - 实现 Wang et al. 2008 Double Reflection 方法
    /// 2. Roadlike模式使用固定参考方向（Z轴向上）
    /// 3. 多截面插值：截面之间平滑过渡
    /// 4. 闭合扫掠支持
    /// 5. 扫掠轮廓控制：缩放/旋转/扭曲
    /// </summary>
    public class SweepOneRail
    {
        private Curve? _rail;
        private List<Curve> _sections;
        private List<double>? _sectionParameters;
        private List<SweepProfile>? _profiles;
        private double _distanceTolerance = 0.001;
        private double _angleToleranceRadians = 0.01;
        private SweepOrientation _orientation;
        private SweepMiterType _miterType;
        private bool _closedSweep;
        private double _globalShapeBlending;
        private int _rebuildCount;
        private double _refitTolerance = 0.001;
        private int _sampleCount = 50;
        private int _sectionSamples = 20;

        /// <summary>轨道曲线</summary>
        public Curve Rail { get => _rail!; set => _rail = value; }

        /// <summary>截面曲线集合</summary>
        public List<Curve> Sections { get => _sections; set => _sections = value; }

        /// <summary>
        /// 截面参数位置集合（0~1，对应截面在轨道上的位置）
        /// 若为null则均匀分布
        /// </summary>
        public List<double>? SectionParameters { get => _sectionParameters; set => _sectionParameters = value; }

        /// <summary>扫掠轮廓控制集合</summary>
        public List<SweepProfile>? Profiles { get => _profiles; set => _profiles = value; }

        /// <summary>距离容差</summary>
        public double DistanceTolerance { get => _distanceTolerance; set => _distanceTolerance = value; }

        /// <summary>角度容差（弧度）</summary>
        public double AngleToleranceRadians { get => _angleToleranceRadians; set => _angleToleranceRadians = value; }

        /// <summary>扫掠模式（Freeform=RMF帧，Roadlike=固定参考方向帧）</summary>
        public SweepOrientation Orientation { get => _orientation; set => _orientation = value; }

        /// <summary>斜接类型</summary>
        public SweepMiterType MiterType { get => _miterType; set => _miterType = value; }

        /// <summary>是否闭合扫掠（轨道首尾相连时使用）</summary>
        public bool ClosedSweep { get => _closedSweep; set => _closedSweep = value; }

        /// <summary>全局形状混合因子（0~1，控制截面间的混合程度）</summary>
        public double GlobalShapeBlending { get => _globalShapeBlending; set => _globalShapeBlending = value; }

        /// <summary>扫掠重建参数（0=不重建，>0指定重建控制点数）</summary>
        public int RebuildCount { get => _rebuildCount; set => _rebuildCount = value; }

        /// <summary>扫掠拟合容差</summary>
        public double RefitTolerance { get => _refitTolerance; set => _refitTolerance = value; }

        /// <summary>轨道采样数（默认50）</summary>
        public int SampleCount { get => _sampleCount; set => _sampleCount = Math.Max(4, value); }

        /// <summary>截面采样数（默认20）</summary>
        public int SectionSamples { get => _sectionSamples; set => _sectionSamples = Math.Max(4, value); }

        public SweepOneRail()
        {
            _sections = [];
        }

        public SweepOneRail(Curve rail, IEnumerable<Curve> sections)
        {
            _rail = rail;
            _sections = [.. sections];
        }

        /// <summary>
        /// 执行单轨扫掠
        /// 沿轨道曲线采样，在每个采样点计算局部标架（RMF帧/Roadlike帧），
        /// 将截面曲线变换到各标架位置，然后插值生成NURBS曲面
        /// </summary>
        /// <returns>扫掠生成的Brep，失败返回错误</returns>
        public Result<Brep> PerformSweep()
        {
            if (_rail is null || _sections is null || _sections.Count == 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "扫掠轨道或截面不能为空");

            try
            {
                // 沿轨道采样参数
                var parameters = NurbsInterpolation.SampleCurveParameters(_rail, _sampleCount);

                // 计算局部标架序列（传递角度容差用于切线方向变化判断）
                var frames = ComputeFrames(_rail, parameters, _orientation, _angleToleranceRadians);

                // 计算截面参数位置
                var sectionParams = NurbsInterpolation.ComputeSectionParameters(_sectionParameters, _sections.Count);

                // 多截面插值：在每个采样点插值截面形状
                var transformedSections = new List<List<Point3d>>();
                foreach (var frame in frames)
                {
                    double railParam = frame.Parameter;
                    var section = InterpolateAndTransformSection(
                        _sections, sectionParams, _profiles, frame, railParam);
                    transformedSections.Add(section);
                }

                // 闭合扫掠：首尾截面重合
                if (_closedSweep && transformedSections.Count > 1)
                {
                    transformedSections.Add(transformedSections[0]);
                }

                // 相邻截面退化检查：距离小于 DistanceTolerance 视为重合，避免退化曲面
                // 参考 OCCT BRepOffsetAPI_MakePipeShell 的截面重合检查
                for (int i = 1; i < transformedSections.Count; i++)
                {
                    var prevCentroid = ComputeCentroid(transformedSections[i - 1]);
                    var currCentroid = ComputeCentroid(transformedSections[i]);
                    if (prevCentroid.DistanceTo(currCentroid) < _distanceTolerance)
                        return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry,
                            $"第{i}个采样截面与前一个过于接近（距离<{_distanceTolerance}），将产生退化扫掠曲面");
                }

                var surface = NurbsInterpolation.CreateNurbsSurfaceFromSections(transformedSections, _refitTolerance);

                var brep = new Brep();
                brep.AddFace(surface);

                return Result<Brep>.Success(brep);
            }
            catch (Exception ex)
            {
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, $"单轨扫掠失败: {ex.Message}");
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
        /// 使用指定轨道和截面执行单轨扫掠
        /// </summary>
        public Result<Brep> PerformSweep(Curve rail, IEnumerable<Curve> sections)
        {
            _rail = rail;
            _sections = [.. sections];
            return PerformSweep();
        }

        #region 帧计算

        /// <summary>
        /// 计算沿轨道的局部标架序列
        /// Freeform模式：使用最小旋转帧（RMF），Wang et al. 2008 Double Reflection方法
        /// Roadlike模式：使用固定参考方向（Z轴向上）计算帧
        /// <param name="angleTolerance">角度容差（弧度）：切线方向变化小于此值视为方向未变，跳过RMF传播</param>
        /// </summary>
        private static List<Frame> ComputeFrames(Curve rail, List<double> parameters, SweepOrientation orientation, double angleTolerance)
        {
            var frames = new List<Frame>(parameters.Count);

            if (orientation == SweepOrientation.Roadlike)
            {
                // Roadlike模式：使用固定参考方向
                foreach (double t in parameters)
                {
                    frames.Add(CalculateRoadlikeFrame(rail, t));
                }
            }
            else
            {
                // Freeform模式：使用最小旋转帧（RMF）
                // 先计算初始帧（Frenet帧），然后逐点传播RMF
                if (parameters.Count == 0)
                    return frames;

                var initialFrame = CalculateFrenetFrame(rail, parameters[0]);
                frames.Add(new Frame(initialFrame.Origin, initialFrame.Tangent, initialFrame.Normal, initialFrame.Binormal, parameters[0]));

                for (int i = 1; i < parameters.Count; i++)
                {
                    var prevFrame = frames[i - 1];
                    var nextFrame = PropagateRMF(rail, prevFrame, parameters[i], angleTolerance);
                    frames.Add(nextFrame);
                }
            }

            return frames;
        }

        /// <summary>
        /// 计算Frenet帧（作为RMF的初始帧）
        /// 切线T + 由二阶导数确定的法线N + 副法线B
        /// 曲率为零时使用固定参考方向
        /// </summary>
        private static Frame CalculateFrenetFrame(Curve curve, double t)
        {
            Point3d origin = curve.PointAt(t);
            Vector3d tangent = curve.TangentAt(t);

            if (tangent.Length > Precision.Angular)
                tangent = tangent.Normalized;

            Vector3d normal;
            Vector3d binormal;

            var derivs = curve.DerivativesAt(t, 2);
            Vector3d derivative2 = derivs.Length > 1 ? derivs[1] : Vector3d.Zero;
            Vector3d binormalDir = Vector3d.CrossProduct(tangent, derivative2);

            if (binormalDir.Length > Precision.ZeroTolerance)
            {
                binormal = binormalDir.Normalized;
                normal = Vector3d.CrossProduct(binormal, tangent).Normalized;
            }
            else
            {
                Vector3d up = Math.Abs(tangent.Z) < 0.9 ? new Vector3d(0, 0, 1) : new Vector3d(1, 0, 0);
                normal = Vector3d.CrossProduct(tangent, up).Normalized;
                binormal = Vector3d.CrossProduct(tangent, normal).Normalized;
            }

            return new Frame(origin, tangent, normal, binormal, t);
        }

        /// <summary>
        /// 计算Roadlike帧（固定参考方向模式）
        /// 对标 RhinoCommon SweepOrientation.Roadlike
        /// 使用固定参考方向（Z轴向上）计算法线和副法线
        /// 适用于建筑/机械领域，确保截面始终"竖直"
        /// </summary>
        private static Frame CalculateRoadlikeFrame(Curve curve, double t)
        {
            Point3d origin = curve.PointAt(t);
            Vector3d tangent = curve.TangentAt(t);

            if (tangent.Length > Precision.Angular)
                tangent = tangent.Normalized;

            // 固定参考方向：Z轴向上
            Vector3d up = new(0, 0, 1);

            // 当切线接近垂直时，改用X轴作为参考
            if (Math.Abs(Vector3d.DotProduct(tangent, up)) > 0.99)
                up = new(1, 0, 0);

            Vector3d normal = Vector3d.CrossProduct(tangent, up);
            if (normal.Length > Precision.Angular)
                normal = normal.Normalized;
            else
                normal = Vector3d.XAxis;

            Vector3d binormal = Vector3d.CrossProduct(tangent, normal);
            if (binormal.Length > Precision.Angular)
                binormal = binormal.Normalized;
            else
                binormal = Vector3d.YAxis;

            return new Frame(origin, tangent, normal, binormal, t);
        }

        /// <summary>
        /// 最小旋转帧传播（RMF - Rotation Minimizing Frame）
        /// 使用 Wang et al. 2008 的 Double Reflection 方法
        ///
        /// 优势：相比Frenet帧，RMF在曲率为零处不会跳变，
        /// 帧的旋转最小化，截面不会出现不必要的扭转
        ///
        /// 算法：
        /// 1. 计算前一帧原点到当前点的反射平面1（过中点，法线为方向向量）
        /// 2. 将前一帧的切线和法线通过反射平面1变换
        /// 3. 计算反射后切线到当前切线的反射平面2
        /// 4. 将反射后的法线通过反射平面2变换，得到RMF法线
        /// 5. 副法线 = 切线 × 法线
        /// <param name="angleTolerance">角度容差（弧度）：切线变化量平方小于此值的平方视为方向未变</param>
        /// </summary>
        private static Frame PropagateRMF(Curve curve, Frame prevFrame, double t, double angleTolerance)
        {
            Point3d origin = curve.PointAt(t);
            Vector3d tangent = curve.TangentAt(t);

            if (tangent.Length > Precision.Angular)
                tangent = tangent.Normalized;

            // Double Reflection 方法
            // Step 1: 第一重反射 - 反射前一帧到当前点的位置
            Vector3d v1 = origin - prevFrame.Origin;
            double c1 = Vector3d.DotProduct(v1, v1);

            // c1 是两点距离平方，使用 Precision.SquareConfusion 作为退化阈值
            // 参考 OCCT Precision::SquareConfusion = 1e-14
            if (c1 < Precision.SquareConfusion)
            {
                // 两点重合，直接使用前一帧
                return new Frame(origin, tangent, prevFrame.Normal, prevFrame.Binormal, t);
            }

            // 反射切线
            Vector3d reflectedTangent = ReflectVector(prevFrame.Tangent, v1, c1);
            // 反射法线
            Vector3d reflectedNormal = ReflectVector(prevFrame.Normal, v1, c1);

            // Step 2: 第二重反射 - 将反射后的切线对齐到当前切线
            Vector3d v2 = tangent - reflectedTangent;
            double c2 = Vector3d.DotProduct(v2, v2);

            // c2 是切线变化量的平方，使用 angleTolerance² 作为方向未变阈值
            // 切线已归一化，|v2| ≈ 2*sin(θ/2) ≈ θ（小角度），故 c2 ≈ θ²
            double angleToleranceSq = angleTolerance * angleTolerance;
            if (c2 < angleToleranceSq)
            {
                // 切线方向未变，直接使用反射后的法线
                Vector3d normal = reflectedNormal;
                Vector3d binormal = Vector3d.CrossProduct(tangent, normal);
                if (binormal.Length > Precision.Angular)
                {
                    binormal = binormal.Normalized;
                    normal = Vector3d.CrossProduct(binormal, tangent).Normalized;
                }
                return new Frame(origin, tangent, normal, binormal, t);
            }

            // 反射法线到最终位置
            Vector3d rmlNormal = ReflectVector(reflectedNormal, v2, c2);

            // 确保正交性
            Vector3d binormalFinal = Vector3d.CrossProduct(tangent, rmlNormal);
            if (binormalFinal.Length > Precision.Angular)
            {
                binormalFinal = binormalFinal.Normalized;
                rmlNormal = Vector3d.CrossProduct(binormalFinal, tangent).Normalized;
            }
            else
            {
                // 退化情况：使用前一帧的副法线
                binormalFinal = prevFrame.Binormal;
                rmlNormal = Vector3d.CrossProduct(binormalFinal, tangent);
                if (rmlNormal.Length > Precision.Angular)
                    rmlNormal = rmlNormal.Normalized;
            }

            return new Frame(origin, tangent, rmlNormal, binormalFinal, t);
        }

        /// <summary>
        /// 向量反射：将向量v通过法线为n、系数为c的反射平面反射
        /// 反射公式：v' = v - (2 * dot(v, n) / c) * n
        /// </summary>
        private static Vector3d ReflectVector(Vector3d v, Vector3d n, double c)
        {
            double dot = Vector3d.DotProduct(v, n);
            return v - (2.0 * dot / c) * n;
        }

        #endregion

        #region 截面插值与变换

        /// <summary>
        /// 多截面插值并变换
        /// 在给定轨道参数位置，插值多个截面形状，然后变换到局部标架
        /// 对标 RhinoCommon 多截面扫掠
        /// 
        /// 算法：
        /// 1. 确定当前轨道参数落在哪两个截面之间
        /// 2. 使用线性/三次Hermite插值截面形状
        /// 3. 应用轮廓控制（缩放/旋转/扭曲）
        /// 4. 变换到局部标架
        /// </summary>
        private List<Point3d> InterpolateAndTransformSection(
            List<Curve> sections, List<double> sectionParams,
            List<SweepProfile>? profiles, Frame frame, double railParam)
        {
            // 归一化轨道参数到0~1
            double normalizedParam = railParam;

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

            // 应用全局形状混合（Hermite平滑）
            localT = ApplyShapeBlending(localT, _globalShapeBlending);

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

            // 应用轮廓控制
            interpolatedPoints = ApplyProfileControl(interpolatedPoints, profiles, normalizedParam);

            // 变换到局部标架
            var transformedPoints = new List<Point3d>(interpolatedPoints.Count);
            foreach (var point in interpolatedPoints)
            {
                transformedPoints.Add(TransformPointToFrame(point, frame));
            }

            return transformedPoints;
        }

        /// <summary>
        /// 应用全局形状混合
        /// 使用Hermite平滑函数调整插值参数
        /// blending=0时为线性插值，blending=1时为强平滑
        /// </summary>
        private static double ApplyShapeBlending(double t, double blending)
        {
            if (blending <= 0)
                return t;

            // Hermite平滑：smoothstep(t) = 3t² - 2t³
            double smoothT = t * t * (3.0 - 2.0 * t);
            return t + (smoothT - t) * Math.Min(1.0, blending);
        }

        /// <summary>
        /// 应用轮廓控制（缩放/旋转/扭曲）
        /// 在给定轨道参数位置，根据SweepProfile集合插值控制参数
        /// </summary>
        private static List<Point3d> ApplyProfileControl(
            List<Point3d> points, List<SweepProfile>? profiles, double railParam)
        {
            if (profiles is null || profiles.Count == 0)
                return points;

            // 找到当前参数位置的轮廓控制值
            double scale;
            double rotation;
            double twist;

            // 线性插值轮廓参数
            if (profiles.Count == 1)
            {
                scale = profiles[0].Scale;
                rotation = profiles[0].RotationAngle;
                twist = profiles[0].Twist;
            }
            else
            {
                // 找到插值区间
                int idx = 0;
                for (int i = 0; i < profiles.Count - 1; i++)
                {
                    if (railParam >= profiles[i].Parameter && railParam <= profiles[i + 1].Parameter)
                    {
                        idx = i;
                        break;
                    }
                    if (i == profiles.Count - 2)
                        idx = i;
                }

                double p0 = profiles[idx].Parameter;
                double p1 = profiles[idx + 1].Parameter;
                // 参数间隔为零时（小于Angular精度）视为重合，避免除零
                double localT = (p1 - p0) > Precision.Angular ? (railParam - p0) / (p1 - p0) : 0.0;

                scale = profiles[idx].Scale + (profiles[idx + 1].Scale - profiles[idx].Scale) * localT;
                rotation = profiles[idx].RotationAngle + (profiles[idx + 1].RotationAngle - profiles[idx].RotationAngle) * localT;
                twist = profiles[idx].Twist + (profiles[idx + 1].Twist - profiles[idx].Twist) * localT;
            }

            // 应用缩放
            var result = new List<Point3d>(points.Count);
            double totalRotation = rotation + twist * railParam;

            foreach (var point in points)
            {
                // 先缩放
                double x = point.X * scale;
                double y = point.Y * scale;
                double z = point.Z;

                // 再绕切线方向（Z轴在局部坐标系中）旋转
                if (Math.Abs(totalRotation) > Precision.Angular)
                {
                    double cosR = Math.Cos(totalRotation);
                    double sinR = Math.Sin(totalRotation);
                    double rx = x * cosR - y * sinR;
                    double ry = x * sinR + y * cosR;
                    x = rx;
                    y = ry;
                }

                result.Add(new Point3d(x, y, z));
            }

            return result;
        }

        /// <summary>
        /// 将点变换到局部标架
        /// 截面点(X,Y,Z)映射为：Origin + X*Normal + Y*Binormal + Z*Tangent
        /// </summary>
        private static Point3d TransformPointToFrame(Point3d point, Frame frame)
        {
            double x = point.X * frame.Normal.X + point.Y * frame.Binormal.X + point.Z * frame.Tangent.X + frame.Origin.X;
            double y = point.X * frame.Normal.Y + point.Y * frame.Binormal.Y + point.Z * frame.Tangent.Y + frame.Origin.Y;
            double z = point.X * frame.Normal.Z + point.Y * frame.Binormal.Z + point.Z * frame.Tangent.Z + frame.Origin.Z;

            return new Point3d(x, y, z);
        }

        #endregion

        /// <summary>
        /// 局部标架结构
        /// 包含参数位置信息，用于多截面插值
        /// </summary>
        private readonly struct Frame(Point3d origin, Vector3d tangent, Vector3d normal, Vector3d binormal, double parameter = 0.0)
        {
            public readonly Point3d Origin = origin;
            public readonly Vector3d Tangent = tangent;
            public readonly Vector3d Normal = normal;
            public readonly Vector3d Binormal = binormal;
            public readonly double Parameter = parameter;
        }
    }
}
