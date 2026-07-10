namespace Feii.Core.Geometry.Morphs
{
    /// <summary>
    /// 空间变形基类
    /// 对标 Rhino.Geometry.Morphs.SpaceMorph
    /// </summary>
    public abstract class SpaceMorph
    {
        private double _tolerance = 1e-6;

        /// <summary>变形容差</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = value; }

        /// <summary>变形是否有效</summary>
        public virtual bool IsValid => true;

        /// <summary>
        /// 变形一个点
        /// </summary>
        /// <param name="point">输入点</param>
        /// <returns>变形后的点</returns>
        public abstract Point3d MorphPoint(Point3d point);

        /// <summary>
        /// 变形一个向量
        /// </summary>
        /// <param name="vector">输入向量</param>
        /// <returns>变形后的向量</returns>
        public virtual Vector3d MorphVector(Vector3d vector) => new(MorphPoint(new Point3d(vector)));

        /// <summary>
        /// 创建近似变换矩阵
        /// </summary>
        /// <returns>近似变换矩阵</returns>
        public virtual Transform MorphTransform() => Transform.Identity;
    }
}
