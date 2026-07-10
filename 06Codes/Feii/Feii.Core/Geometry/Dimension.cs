namespace Feii.Core.Geometry
{
    /// <summary>
    /// 标注基类（抽象）
    /// 对标 Rhino.Geometry.Dimension
    /// 所有标注类型（线性、角度、径向等）的父类
    /// </summary>
    public abstract class Dimension : AnnotationBase
    {
        /// <summary>测量值</summary>
        public abstract double Measurement { get; }

        protected Dimension() { }

        protected Dimension(Plane plane, string text) : base(plane, text) { }
    }
}
