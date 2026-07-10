using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Breps
{
#pragma warning disable CA1001 // BrepBuilder不应释放_brep，因为它会在Build()中返回给调用者
    public class BrepBuilder
    {
        private readonly Brep _brep;

        public BrepBuilder()
        {
            _brep = new Brep();
        }

        public BrepBuilder(Brep existingBrep)
        {
            _brep = existingBrep ?? throw new ArgumentNullException(nameof(existingBrep));
        }

        public int VertexCount => _brep.Vertices.Count;
        public int EdgeCount => _brep.Edges.Count;
        public int FaceCount => _brep.Faces.Count;

        public int AddVertex(Point3d point)
        {
            return _brep.AddVertex(point).VertexIndex;
        }

        public int MakeEdge(Curve curve3d, int startVertexIndex, int endVertexIndex, Interval? domain = null)
        {
            ArgumentNullException.ThrowIfNull(curve3d);
            var d = domain ?? curve3d.Domain;
            return _brep.AddEdge(curve3d, startVertexIndex, endVertexIndex, d).EdgeIndex;
        }

        public int MakeEdge(LineCurve lineCurve)
        {
            ArgumentNullException.ThrowIfNull(lineCurve);
            var startIdx = AddVertex(lineCurve.PointAtStart);
            var endIdx = AddVertex(lineCurve.PointAtEnd);
            return MakeEdge(lineCurve, startIdx, endIdx);
        }

        public int MakeFace(Surface? surface = null)
        {
            return _brep.AddFace(surface).FaceIndex;
        }

        public int MakeLoop(int faceIndex)
        {
            return _brep.AddLoop(faceIndex).LoopIndex;
        }

        public int MakeTrim(int edgeIndex, int loopIndex, Curve trimCurve2d, bool isReversed)
        {
            ArgumentNullException.ThrowIfNull(trimCurve2d);
            return _brep.AddTrim(edgeIndex, loopIndex, trimCurve2d, isReversed).TrimIndex;
        }

        public BrepBuilder AddEdgesAsWire(IEnumerable<Curve> curves)
        {
            ArgumentNullException.ThrowIfNull(curves);

            foreach (var curve in curves)
            {
                var startPt = curve.PointAt(curve.Domain.T0);
                var endPt = curve.PointAt(curve.Domain.T1);

                int startIdx = AddVertex(startPt);
                int endIdx = AddVertex(endPt);

                MakeEdge(curve, startIdx, endIdx);
            }

            return this;
        }

        public BrepBuilder MakeFaceFromSurface(Surface surface)
        {
            ArgumentNullException.ThrowIfNull(surface);

            int faceIdx = MakeFace(surface);
            int loopIdx = MakeLoop(faceIdx);

            var uDomain = surface.DomainU;
            var vDomain = surface.DomainV;

            var bottomCurve = surface.IsoCurveV(vDomain.T0);
            var rightCurve = surface.IsoCurveU(uDomain.T1);
            var topCurve = surface.IsoCurveV(vDomain.T1);
            var leftCurve = surface.IsoCurveU(uDomain.T0);

            var edges = new[] { bottomCurve, rightCurve, topCurve, leftCurve };
            var edgeIndices = new List<int>();

            foreach (var edgeCurve in edges)
            {
                if (edgeCurve is null) continue;
                var startPt = edgeCurve.PointAt(edgeCurve.Domain.T0);
                var endPt = edgeCurve.PointAt(edgeCurve.Domain.T1);
                int startIdx = AddVertex(startPt);
                int endIdx = AddVertex(endPt);
                int edgeIdx = MakeEdge(edgeCurve, startIdx, endIdx);
                edgeIndices.Add(edgeIdx);
            }

            bool[] reversals = { false, false, true, true };
            for (int i = 0; i < edgeIndices.Count; i++)
            {
                Curve? trimCurve = i switch
                {
                    0 => surface.IsoCurveV(vDomain.T0),
                    1 => surface.IsoCurveU(uDomain.T1),
                    2 => surface.IsoCurveV(vDomain.T1),
                    _ => surface.IsoCurveU(uDomain.T0)
                };
                if (trimCurve is not null)
                    MakeTrim(edgeIndices[i], loopIdx, trimCurve, reversals[i]);
            }

            return this;
        }

        public Brep Build()
        {
            _brep.Standardize();
            return _brep;
        }

        public BrepBuilder Validate()
        {
            var errors = _brep.ValidateTopology();
            if (errors.Count > 0)
                throw new InvalidOperationException($"BRep 拓扑验证失败: {string.Join("; ", errors)}");
            return this;
        }
    }
#pragma warning restore CA1001
}
