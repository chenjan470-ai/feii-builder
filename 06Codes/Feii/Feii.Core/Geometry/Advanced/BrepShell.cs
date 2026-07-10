using System;
using System.Collections.Generic;
using System.Linq;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    public class BrepShell
    {
        private double _thickness = 1.0;
        private bool _flipDirection;

        public double Thickness { get => _thickness; set => _thickness = Math.Max(0.001, value); }
        public bool FlipDirection { get => _flipDirection; set => _flipDirection = value; }

        public Result<Brep> CreateShell(Brep brep, List<int> faceIndicesToRemove)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (brep.Faces.Count == 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "输入Brep无效");

            var result = (Brep)brep.Duplicate();

            if (faceIndicesToRemove is null || faceIndicesToRemove.Count == 0)
                return result;

            double offsetDist = _flipDirection ? -_thickness : _thickness;

            var innerFaces = new List<Surface>();
            for (int i = 0; i < result.Faces.Count; i++)
            {
                var offsetSurface = OffsetSurface(result.Faces[i].Surface!, offsetDist);
                if (offsetSurface is not null)
                    innerFaces.Add(offsetSurface);
                else
                    innerFaces.Add(result.Faces[i].Surface!);
            }

            foreach (var faceIdx in faceIndicesToRemove.OrderByDescending(x => x))
            {
                if (faceIdx >= 0 && faceIdx < result.Faces.Count)
                    result.RemoveFace(faceIdx);
            }

            for (int i = 0; i < innerFaces.Count; i++)
            {
                bool isRemoved = faceIndicesToRemove.Contains(i);
                if (isRemoved) continue;

                var innerFace = result.AddFace(innerFaces[i]);
                _ = result.AddLoop(innerFace.FaceIndex);
            }

            for (int i = 0; i < result.Faces.Count; i++)
            {
                for (int j = i + 1; j < result.Faces.Count; j++)
                {
                    var faceA = result.Faces[i];
                    var faceB = result.Faces[j];

                    if (faceA.Surface is null || faceB.Surface is null) continue;

                    var bboxA = faceA.Surface.GetBoundingBox(true);
                    var bboxB = faceB.Surface.GetBoundingBox(true);

                    if (!bboxA.Intersects(bboxB)) continue;

                    var wallSurface = CreateWallBetweenFaces(faceA, faceB, offsetDist);
                    if (wallSurface is not null)
                    {
                        var wallFace = result.AddFace(wallSurface);
                        _ = result.AddLoop(wallFace.FaceIndex);
                    }
                }
            }

            return result;
        }

        public Result<Brep> Shell(Brep brep, int[] faceIndices)
        {
            ArgumentNullException.ThrowIfNull(brep);
            ArgumentNullException.ThrowIfNull(faceIndices);

            return CreateShell(brep, faceIndices.ToList());
        }

        private static NurbsSurface? OffsetSurface(Surface surface, double distance)
        {
            if (surface is NurbsSurface nurbsSurface)
            {
                int uCount = nurbsSurface.ControlPointCountU;
                int vCount = nurbsSurface.ControlPointCountV;
                var newControlPoints = new ControlPoint[uCount, vCount];

                for (int i = 0; i < uCount; i++)
                {
                    for (int j = 0; j < vCount; j++)
                    {
                        double u = nurbsSurface.DomainU.T0 + (nurbsSurface.DomainU.T1 - nurbsSurface.DomainU.T0) * i / Math.Max(1, uCount - 1);
                        double v = nurbsSurface.DomainV.T0 + (nurbsSurface.DomainV.T1 - nurbsSurface.DomainV.T0) * j / Math.Max(1, vCount - 1);

                        Vector3d normal = nurbsSurface.NormalAt(u, v);

                        Point3d origPt = nurbsSurface.ControlPoints[i, j].Location;
                        Point3d newPt = origPt + normal * distance;
                        double w = nurbsSurface.ControlPoints[i, j].Weight;
                        newControlPoints[i, j] = new ControlPoint(newPt, w);
                    }
                }

                var result = new NurbsSurface(nurbsSurface.DegreeU, nurbsSurface.DegreeV, uCount, vCount);
                for (int i = 0; i < uCount; i++)
                    for (int j = 0; j < vCount; j++)
                        result.ControlPoints[i, j] = newControlPoints[i, j];
                return result;
            }

            return null;
        }

        private static NurbsSurface? CreateWallBetweenFaces(BrepFace faceA, BrepFace _faceB, double thickness)
        {
            if (faceA.Surface is null) return null;
            int samples = 10;
            var points = new List<Point3d>();

            for (int i = 0; i <= samples; i++)
            {
                double t = (double)i / samples;
                double uA = faceA.Surface.DomainU.T0 + (faceA.Surface.DomainU.T1 - faceA.Surface.DomainU.T0) * t;
                double vA = (faceA.Surface.DomainV.T0 + faceA.Surface.DomainV.T1 - faceA.Surface.DomainV.T0) * 0.5;
                Point3d ptA = faceA.Surface.PointAt(uA, vA);
                Vector3d normal = faceA.Surface.NormalAt(uA, vA);
                points.Add(ptA);
                points.Add(ptA + normal * thickness);
            }

            int uCnt = samples + 1;
            int vCnt = 2;
            var controlPoints = new ControlPoint[uCnt, vCnt];

            for (int i = 0; i < uCnt; i++)
            {
                controlPoints[i, 0] = new ControlPoint(points[i * 2], 1.0);
                controlPoints[i, 1] = new ControlPoint(points[i * 2 + 1], 1.0);
            }

            var surface = new NurbsSurface(3, 1, uCnt, vCnt);
            for (int i = 0; i < uCnt; i++)
                for (int j = 0; j < vCnt; j++)
                    surface.ControlPoints[i, j] = controlPoints[i, j];
            return surface;
        }
    }
}
