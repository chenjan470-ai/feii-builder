namespace Feii.Core.Geometry.SubDs
{
    /// <summary>
    /// SubD组件抽象基类
    /// 对标 Rhino.Geometry.SubDComponent
    /// 所有SubD拓扑组件（顶点、边、面）的公共基类
    /// </summary>
    public abstract class SubDComponent
    {
        private ComponentIndex _componentIndex;

        /// <summary>组件索引</summary>
        public ComponentIndex ComponentIndex => _componentIndex;

        /// <summary>组件是否有效</summary>
        public abstract bool IsValid { get; }

        protected SubDComponent() { }

        protected SubDComponent(ComponentIndex componentIndex)
        {
            _componentIndex = componentIndex;
        }

        /// <summary>
        /// 设置组件索引
        /// </summary>
        protected internal void SetComponentIndex(ComponentIndex componentIndex)
        {
            _componentIndex = componentIndex;
        }
    }
}
