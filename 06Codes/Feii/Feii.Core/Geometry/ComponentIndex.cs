namespace Feii.Core.Geometry
{
    /// <summary>
    /// 组件索引
    /// 对标 Rhino.Geometry.ComponentIndex
    /// 用于定位几何对象内部组件
    /// </summary>
    public struct ComponentIndex : IEquatable<ComponentIndex>
    {
        /// <summary>组件类型</summary>
        public ComponentIndexType ComponentIndexType { get; }

        /// <summary>组件索引值</summary>
        public int Index { get; }

        public ComponentIndex()
        {
            ComponentIndexType = ComponentIndexType.None;
            Index = -1;
        }

        public ComponentIndex(ComponentIndexType type, int index)
        {
            ComponentIndexType = type;
            Index = index;
        }

        public bool Equals(ComponentIndex other) => ComponentIndexType == other.ComponentIndexType && Index == other.Index;
        public override bool Equals(object? obj) => obj is ComponentIndex ci && Equals(ci);
        public override int GetHashCode() => HashCode.Combine(ComponentIndexType, Index);
        public static bool operator ==(ComponentIndex a, ComponentIndex b) => a.Equals(b);
        public static bool operator !=(ComponentIndex a, ComponentIndex b) => !a.Equals(b);
    }
}
