namespace Feii.Core.Geometry.Morphs
{
    /// <summary>
    /// 空间变形插值
    /// 对标 Rhino.Geometry.Morphs.SporphSpaceMorph
    /// 将源曲面参数空间中的点映射到目标曲面参数空间
    /// </summary>
    public class SporphSpaceMorph : SpaceMorph
    {
        private Surfaces.Surface _sourceSurface;
        private Surfaces.Surface _targetSurface;

        /// <summary>源曲面</summary>
        public Surfaces.Surface SourceSurface { get => _sourceSurface; set => _sourceSurface = value; }

        /// <summary>目标曲面</summary>
        public Surfaces.Surface TargetSurface { get => _targetSurface; set => _targetSurface = value; }

        public SporphSpaceMorph(Surfaces.Surface sourceSurface, Surfaces.Surface targetSurface)
        {
            _sourceSurface = sourceSurface;
            _targetSurface = targetSurface;
        }

        /// <summary>
        /// 沿曲面流动变形一个点
        /// 将点从源曲面映射到目标曲面
        /// </summary>
        public override Point3d MorphPoint(Point3d point)
        {
            if (_sourceSurface == null || _targetSurface == null)
                return point;

            if (!FindClosestUVOnSurface(_sourceSurface, point, out double u, out double v))
                return point;

            Point3d sourcePt = _sourceSurface.PointAt(u, v);
            Vector3d offset = point - sourcePt;

            Vector3d sourceNormal = _sourceSurface.NormalAt(u, v);
            if (sourceNormal.Length > 1e-10)
            {
                sourceNormal.Unitize();
                double normalOffset = Vector3d.DotProduct(offset, sourceNormal);

                Point3d targetPt = _targetSurface.PointAt(u, v);
                Vector3d targetNormal = _targetSurface.NormalAt(u, v);
                if (targetNormal.Length > 1e-10)
                {
                    targetNormal.Unitize();
                    return targetPt + targetNormal * normalOffset;
                }

                return targetPt;
            }

            return _targetSurface.PointAt(u, v);
        }

        private bool FindClosestUVOnSurface(Surfaces.Surface surface, Point3d point, out double u, out double v)
        {
            u = (surface.DomainU.T0 + surface.DomainU.T1) * 0.5;
            v = (surface.DomainV.T0 + surface.DomainV.T1) * 0.5;

            int maxIterations = 20;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                Point3d surfacePt = surface.PointAt(u, v);
                Vector3d diff = point - surfacePt;

                if (diff.Length < Tolerance)
                    return true;

                Vector3d du = surface.DerivativeAt(u, v, 1, 0);
                Vector3d dv = surface.DerivativeAt(u, v, 0, 1);

                double f1 = Vector3d.DotProduct(du, diff);
                double f2 = Vector3d.DotProduct(dv, diff);

                double a11 = Vector3d.DotProduct(du, du);
                double a12 = Vector3d.DotProduct(du, dv);
                double a22 = Vector3d.DotProduct(dv, dv);

                double det = a11 * a22 - a12 * a12;
                if (Math.Abs(det) < 1e-15)
                    break;

                double deltaU = (a22 * f1 - a12 * f2) / det;
                double deltaV = (a11 * f2 - a12 * f1) / det;

                u += deltaU;
                v += deltaV;

                u = Math.Clamp(u, surface.DomainU.T0, surface.DomainU.T1);
                v = Math.Clamp(v, surface.DomainV.T0, surface.DomainV.T1);
            }

            Point3d finalPt = surface.PointAt(u, v);
            return point.DistanceTo(finalPt) < Tolerance * 100;
        }
    }
}
