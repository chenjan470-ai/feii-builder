using System;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 连续性类型
    /// 对标 Rhino.Geometry.Continuity
    /// </summary>
    public enum Continuity
    {
        C0 = 0,
        C1 = 1,
        C2 = 2,
        G1 = 3,
        G2 = 4,
        Cloc = 5
    }

    /// <summary>
    /// 组件状态
    /// 对标 Rhino.Geometry.ComponentStatus
    /// </summary>
    public enum ComponentStatus
    {
        None = 0,
        Selected = 1,
        Highlighted = 2,
        Hidden = 4,
        Locked = 8
    }

    /// <summary>
    /// 曲线偏移角样式
    /// 对标 Rhino.Geometry.CurveOffsetCornerStyle
    /// </summary>
    public enum CurveOffsetCornerStyle
    {
        None = 0,
        Sharp = 1,
        Round = 2,
        Smooth = 3,
        Chamfer = 4
    }

    /// <summary>
    /// 曲线延伸样式
    /// 对标 Rhino.Geometry.CurveExtensionStyle
    /// </summary>
    public enum CurveExtensionStyle
    {
        Line = 0,
        Arc = 1,
        Smooth = 2
    }

    /// <summary>
    /// 曲线节点样式
    /// 对标 Rhino.Geometry.CurveKnotStyle
    /// </summary>
    public enum CurveKnotStyle
    {
        Uniform = 0,
        UniformQuasi = 1,
        UniformPeriodic = 2,
        Chord = 3,
        ChordQuasi = 4,
        ChordPeriodic = 5,
        Centripetal = 6,
        CentripetalQuasi = 7,
        CentripetalPeriodic = 8
    }

    /// <summary>
    /// 混合连续性
    /// 对标 Rhino.Geometry.BlendContinuity
    /// </summary>
    public enum BlendContinuity
    {
        Position = 0,
        Tangency = 1,
        Curvature = 2
    }

    /// <summary>
    /// 放样类型
    /// 对标 Rhino.Geometry.LoftType
    /// </summary>
    public enum LoftType
    {
        Normal = 0,
        Loose = 1,
        Tight = 2,
        Straight = 3,
        Developable = 4,
        Uniform = 5
    }

    /// <summary>
    /// 网格类型
    /// 对标 Rhino.Geometry.MeshType
    /// </summary>
    public enum MeshType
    {
        Default = 0,
        Triangle = 1,
        Quad = 2,
        Mixed = 3
    }

    /// <summary>
    /// Brep环类型
    /// 对标 Rhino.Geometry.BrepLoopType
    /// </summary>
    public enum BrepLoopType
    {
        Unknown = 0,
        Outer = 1,
        Inner = 2,
        Slit = 3,
        Curve = 4
    }

    /// <summary>
    /// Brep修剪类型
    /// 对标 Rhino.Geometry.BrepTrimType
    /// </summary>
    public enum BrepTrimType
    {
        Unknown = 0,
        Boundary = 1,
        Mated = 2,
        Seam = 3,
        Singular = 4
    }

    /// <summary>
    /// ISO状态
    /// 对标 Rhino.Geometry.IsoStatus
    /// </summary>
    public enum IsoStatus
    {
        None = 0,
        West = 1,
        South = 2,
        East = 3,
        North = 4
    }

    /// <summary>
    /// Brep实体方向
    /// 对标 Rhino.Geometry.BrepSolidOrientation
    /// 表示Brep作为实体时法线的朝向
    /// </summary>
    public enum BrepSolidOrientation
    {
        None = 0,
        Inward = -1,
        Outward = 1,
        Unset = -2
    }

    /// <summary>
    /// 变换刚性类型
    /// 对标 Rhino.Geometry.TransformRigidType
    /// </summary>
    public enum TransformRigidType
    {
        None = 0,
        Rigid = 1,
        Similarity = 2,
        Affine = 3
    }

    /// <summary>
    /// 变换相似性类型
    /// 对标 Rhino.Geometry.TransformSimilarityType
    /// </summary>
    public enum TransformSimilarityType
    {
        NotSimilarity = 0,
        OrientationReversing = 1,
        OrientationPreserving = 2
    }

    /// <summary>
    /// 组件索引类型
    /// </summary>
    public enum ComponentIndexType
    {
        None = 0,
        BrepVertex = 1,
        BrepEdge = 2,
        BrepFace = 3,
        BrepTrim = 4,
        BrepLoop = 5,
        MeshVertex = 6,
        MeshEdge = 7,
        MeshFace = 8,
        SubDVertex = 9,
        SubDEdge = 10,
        SubDFace = 11
    }

    /// <summary>
    /// 网格面类型
    /// </summary>
    public enum MeshFaceType
    {
        Triangle = 3,
        Quad = 4,
        Ngon = 5
    }

    /// <summary>
    /// 灯光样式
    /// 对标 Rhino.Geometry.LightStyle
    /// </summary>
    public enum LightStyle
    {
        None = 0,
        Point = 1,
        Directional = 2,
        Spot = 3,
        Linear = 4,
        Rectangular = 5,
        Ambient = 6
    }

    /// <summary>
    /// 曲线方向
    /// 对标 Rhino.Geometry.CurveOrientation
    /// </summary>
    public enum CurveOrientation
    {
        None = 0,
        CounterClockwise = 1,
        Clockwise = -1
    }

    /// <summary>
    /// 曲线简化选项
    /// 对标 Rhino.Geometry.CurveSimplifyOptions
    /// </summary>
    [Flags]
    public enum CurveSimplifyOptions
    {
        None = 0,
        MergeSegments = 1,
        RebuildLines = 2,
        RebuildArcs = 4,
        SplitAtFullyMultipleKnots = 8
    }

    /// <summary>
    /// 曲线类型
    /// 对标 Rhino.Geometry.CurveType
    /// </summary>
    public enum CurveType
    {
        Unknown = 0,
        LineCurve = 1,
        ArcCurve = 2,
        PolylineCurve = 3,
        NurbsCurve = 4,
        PolyCurve = 5,
        BezierCurve = 6
    }

    /// <summary>
    /// 曲面类型
    /// 对标 Rhino.Geometry.SurfaceType
    /// </summary>
    public enum SurfaceType
    {
        Unknown = 0,
        PlaneSurface = 1,
        NurbsSurface = 2,
        RevSurface = 3,
        SumSurface = 4,
        Extrusion = 5,
        BezierSurface = 6,
        Hermite = 7,
        Developable = 8
    }

    /// <summary>
    /// 曲线偏移端部样式
    /// 对标 Rhino.Geometry.CurveOffsetEndStyle
    /// </summary>
    public enum CurveOffsetEndStyle
    {
        None = 0,
        Flat = 1,
        Round = 2
    }

    /// <summary>
    /// 混合类型
    /// 对标 Rhino.Geometry.BlendType
    /// </summary>
    public enum BlendType
    {
        Chamfer = 0,
        Fillet = 1,
        Blend = 2
    }

    /// <summary>
    /// 挤出角类型
    /// 对标 Rhino.Geometry.ExtrudeCornerType
    /// </summary>
    public enum ExtrudeCornerType
    {
        None = 0,
        Sharp = 1,
        Round = 2,
        Smooth = 3,
        Chamfer = 4
    }

    /// <summary>
    /// 倒角曲面分割类型
    /// 对标 Rhino.Geometry.FilletSurfaceSplitType
    /// </summary>
    public enum FilletSurfaceSplitType
    {
        None = 0,
        AtFillet = 1,
        AtRail = 2
    }

    /// <summary>
    /// 网格化参数样式
    /// 对标 Rhino.Geometry.MeshingParameterStyle
    /// </summary>
    public enum MeshingParameterStyle
    {
        None = 0,
        Fast = 1,
        Quality = 2,
        Custom = 9,
        PerObject = 10
    }

    /// <summary>
    /// 网格化参数纹理范围
    /// 对标 Rhino.Geometry.MeshingParameterTextureRange
    /// </summary>
    public enum MeshingParameterTextureRange
    {
        None = 0,
        Original = 1,
        Normalized = 2
    }

    /// <summary>
    /// 网格管道封盖样式
    /// 对标 Rhino.Geometry.MeshPipeCapStyle
    /// </summary>
    public enum MeshPipeCapStyle
    {
        None = 0,
        Flat = 1,
        Box = 2,
        Dome = 3
    }

    /// <summary>
    /// 网格展开方法
    /// 对标 Rhino.Geometry.MeshUnwrapMethod
    /// </summary>
    public enum MeshUnwrapMethod
    {
        LSCM = 0,
        ABFPP = 1,
        ARAP = 2
    }

    /// <summary>
    /// 圆锥截面类型
    /// 对标 Rhino.Geometry.ConicSectionType
    /// </summary>
    public enum ConicSectionType
    {
        Unknown = 0,
        Circle = 1,
        Ellipse = 2,
        Hyperbola = 3,
        Parabola = 4
    }

    /// <summary>
    /// 距离模式
    /// 对标 Rhino.Geometry.DistancingMode
    /// </summary>
    public enum DistancingMode
    {
        Undefined = 0,
        Linear = 1,
        LinearFromEnd = 2,
        Ratio = 3,
        RatioFromEnd = 4
    }

    /// <summary>
    /// 凹度类型
    /// 对标 Rhino.Geometry.Concavity
    /// </summary>
    public enum Concavity
    {
        None = -1,
        Tangent = 0,
        Convex = 1,
        Concave = 2
    }

    /// <summary>
    /// 保留端点
    /// 对标 Rhino.Geometry.PreserveEnd
    /// </summary>
    public enum PreserveEnd
    {
        None = 0,
        Position = 1,
        Tangency = 2,
        Curvature = 3
    }

    /// <summary>
    /// 边邻接类型
    /// 对标 Rhino.Geometry.EdgeAdjacency
    /// </summary>
    public enum EdgeAdjacency
    {
        None = 0,
        Naked = 1,
        Interior = 2,
        NonManifold = 3
    }

    /// <summary>
    /// SubD链类型
    /// 对标 Rhino.Geometry.SubDChainType
    /// </summary>
    public enum SubDChainType
    {
        None = 0,
        EdgeChain = 1,
        FaceChain = 2
    }

    /// <summary>
    /// SubD组件位置
    /// 对标 Rhino.Geometry.SubDComponentLocation
    /// </summary>
    public enum SubDComponentLocation
    {
        None = 0,
        Vertex = 1,
        Edge = 2,
        Face = 3
    }

    /// <summary>
    /// SubD边标签
    /// 对标 Rhino.Geometry.SubDEdgeTag
    /// </summary>
    public enum SubDEdgeTag
    {
        None = 0,
        Crease = 1,
        Corner = 2,
        Seam = 3
    }

    /// <summary>
    /// SubD边类型
    /// 对标 Rhino.Geometry.SubDEdgeType
    /// </summary>
    public enum SubDEdgeType
    {
        None = 0,
        Smooth = 1,
        Crease = 2,
        Corner = 3
    }

    /// <summary>
    /// SubD端盖样式
    /// 对标 Rhino.Geometry.SubDEndCapStyle
    /// </summary>
    public enum SubDEndCapStyle
    {
        None = 0,
        Sharp = 1,
        Round = 2,
        Smooth = 3
    }

    /// <summary>
    /// SubD顶点标签
    /// 对标 Rhino.Geometry.SubDVertexTag
    /// </summary>
    public enum SubDVertexTag
    {
        Smooth = 0,
        Crease = 1,
        Corner = 2,
        Seam = 3,
        NonManifold = 4
    }

    /// <summary>
    /// SubD顶点面类型
    /// 对标 Rhino.Geometry.SubDVertexFacetType
    /// </summary>
    public enum SubDVertexFacetType
    {
        None = 0,
        Smooth = 1,
        Crease = 2,
        Corner = 3
    }

    /// <summary>
    /// 轨道类型
    /// 对标 Rhino.Geometry.RailType
    /// </summary>
    public enum RailType
    {
        None = 0,
        OneRail = 1,
        TwoRail = 2
    }

    /// <summary>
    /// 平面拟合结果
    /// 对标 Rhino.Geometry.PlaneFitResult
    /// </summary>
    public enum PlaneFitResult
    {
        Failure = -1,
        Success = 0,
        Inconclusive = 1
    }

    /// <summary>
    /// 点包含关系
    /// 对标 Rhino.Geometry.PointContainment
    /// </summary>
    public enum PointContainment
    {
        Outside = 0,
        Inside = 1,
        Boundary = 2,
        Coincident = 3
    }

    /// <summary>
    /// 曲线端点
    /// 对标 Rhino.Geometry.CurveEnd
    /// </summary>
    public enum CurveEnd
    {
        Start = 0,
        End = 1,
        Both = 2
    }

    /// <summary>
    /// 曲线求值侧
    /// 对标 Rhino.Geometry.CurveEvaluationSide
    /// </summary>
    public enum CurveEvaluationSide
    {
        Below = 0,
        Above = 1
    }

    /// <summary>
    /// 管道封盖模式
    /// 对标 Rhino.Geometry.PipeCapMode
    /// </summary>
    public enum PipeCapMode
    {
        None = 0,
        Flat = 1,
        Round = 2
    }

    /// <summary>
    /// 点与面关系
    /// 对标 Rhino.Geometry.PointFaceRelation
    /// </summary>
    public enum PointFaceRelation
    {
        Exterior = 0,
        Interior = 1,
        Boundary = 2
    }

    /// <summary>
    /// 捕捉模式
    /// 对标 Rhino.ApplicationSettings.OsnapModes
    /// </summary>
    [Flags]
    public enum SnapMode
    {
        None = 0,
        Endpoint = 1 << 0,
        Midpoint = 1 << 1,
        Center = 1 << 2,
        Intersection = 1 << 3,
        Perpendicular = 1 << 4,
        Tangent = 1 << 5,
        Nearest = 1 << 6,
        Point = 1 << 7,
        Quadrant = 1 << 8,
        Knot = 1 << 9,
        Grid = 1 << 10,
        Project = 1 << 11,
        All = Endpoint | Midpoint | Center | Intersection |
              Perpendicular | Tangent | Nearest | Point |
              Quadrant | Knot | Grid | Project
    }

    /// <summary>
    /// 几何精度级别
    /// </summary>
    public enum GeometryPrecision
    {
        Coarse = 0,
        Medium = 1,
        Fine = 2,
        Custom = 3
    }
}
