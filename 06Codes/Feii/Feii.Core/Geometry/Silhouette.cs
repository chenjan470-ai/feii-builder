namespace Feii.Core.Geometry
{
    /// <summary>
    /// 轮廓线类型
    /// </summary>
    public enum SilhouetteType
    {
        /// <summary>未知</summary>
        Unknown = 0,
        /// <summary>外轮廓</summary>
        Outer = 1,
        /// <summary>内轮廓</summary>
        Inner = 2,
        /// <summary>脊线</summary>
        Crease = 3
    }

    /// <summary>
    /// 轮廓线
    /// 对标 Rhino.Geometry.Silhouette
    /// </summary>
    public class Silhouette
    {
        private Curves.Curve? _curve;
        private SilhouetteType _silhouetteType;

        /// <summary>轮廓曲线</summary>
        public Curves.Curve? Curve { get => _curve; set => _curve = value; }

        /// <summary>轮廓线类型</summary>
        public SilhouetteType SilhouetteType { get => _silhouetteType; set => _silhouetteType = value; }

        public Silhouette() { }

        public Silhouette(Curves.Curve curve, SilhouetteType silhouetteType)
        {
            _curve = curve;
            _silhouetteType = silhouetteType;
        }
    }
}
