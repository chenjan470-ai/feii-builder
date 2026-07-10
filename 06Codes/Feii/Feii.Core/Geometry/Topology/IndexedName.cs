namespace Feii.Core.Geometry.Topology
{
    /// <summary>
    /// 拓扑元素索引名称
    /// 参考FreeCAD IndexedName：带类型前缀的索引名称
    /// 格式: "{Type}{Index}"，如 "Edge1", "Face3", "Vertex10"
    ///
    /// 特点：
    /// - 值类型(readonly struct)，轻量高效
    /// - 支持类型前缀提取（从"Edge3"提取"Edge"和3）
    /// - 支持递增（Edge1→Edge2）
    /// - 支持比较和哈希
    /// </summary>
    public readonly struct IndexedName : IEquatable<IndexedName>, IComparable<IndexedName>
    {
        /// <summary>元素类型前缀（如 "Vertex", "Edge", "Face"）</summary>
        public string Type { get; }

        /// <summary>元素索引（从1开始）</summary>
        public int Index { get; }

        /// <summary>是否为空（Type为空或Index小于等于0）</summary>
        public bool IsEmpty => string.IsNullOrEmpty(Type) || Index <= 0;

        /// <summary>完整名称字符串（Type+Index，如"Edge3"）</summary>
        public string FullName => IsEmpty ? string.Empty : $"{Type}{Index}";

        /// <summary>
        /// 创建指定类型和索引的索引名称
        /// </summary>
        /// <param name="type">元素类型前缀，如 "Vertex"、"Edge"、"Face"</param>
        /// <param name="index">元素索引，必须大于0</param>
        public IndexedName(string type, int index)
        {
            Type = type ?? string.Empty;
            Index = index;
        }

        /// <summary>
        /// 从完整名称字符串解析创建索引名称
        /// 解析 "Edge3" 为 Type="Edge", Index=3
        /// </summary>
        /// <param name="fullName">完整名称字符串，格式为 "{Type}{Index}"</param>
        public IndexedName(string fullName)
        {
            if (string.IsNullOrEmpty(fullName))
            {
                Type = string.Empty;
                Index = 0;
                return;
            }

            // 从末尾查找第一个非数字字符的位置，分离类型前缀和索引
            var separatorIndex = fullName.Length;
            for (var i = fullName.Length - 1; i >= 0; i--)
            {
                if (!char.IsDigit(fullName[i]))
                {
                    separatorIndex = i + 1;
                    break;
                }

                if (i == 0)
                {
                    // 整个字符串都是数字，无法提取类型前缀
                    Type = string.Empty;
                    Index = 0;
                    return;
                }
            }

            if (separatorIndex >= fullName.Length)
            {
                // 字符串没有数字后缀（如 "Edge"），无法提取索引
                Type = fullName;
                Index = 0;
                return;
            }

            Type = fullName[..separatorIndex];
            var indexSpan = fullName.AsSpan(separatorIndex);
            if (!int.TryParse(indexSpan, out var index))
            {
                Index = 0;
                return;
            }

            Index = index;
        }

        /// <summary>创建指定索引的顶点索引名称</summary>
        /// <param name="index">顶点索引，从1开始</param>
        /// <returns>如 "Vertex1" 的索引名称</returns>
        public static IndexedName Vertex(int index) => new("Vertex", index);

        /// <summary>创建指定索引的边索引名称</summary>
        /// <param name="index">边索引，从1开始</param>
        /// <returns>如 "Edge1" 的索引名称</returns>
        public static IndexedName Edge(int index) => new("Edge", index);

        /// <summary>创建指定索引的面索引名称</summary>
        /// <param name="index">面索引，从1开始</param>
        /// <returns>如 "Face1" 的索引名称</returns>
        public static IndexedName Face(int index) => new("Face", index);

        /// <summary>
        /// 返回同类型的下一个索引名称
        /// </summary>
        /// <returns>索引递增1的新的IndexedName，如 Edge1→Edge2</returns>
        public IndexedName Next() => new(Type, Index + 1);

        /// <summary>
        /// 判断与另一个IndexedName是否相等
        /// 当Type和Index都相同时返回true
        /// </summary>
        /// <param name="other">要比较的另一个索引名称</param>
        /// <returns>Type和Index都相同则为true</returns>
        public bool Equals(IndexedName other) => Type == other.Type && Index == other.Index;

        /// <summary>
        /// 判断与另一个对象是否相等
        /// </summary>
        /// <param name="obj">要比较的对象</param>
        /// <returns>obj为IndexedName且Type和Index相同则为true</returns>
        public override bool Equals(object? obj) => obj is IndexedName other && Equals(other);

        /// <summary>
        /// 计算哈希码
        /// </summary>
        /// <returns>基于Type和Index的组合哈希值</returns>
        public override int GetHashCode() => HashCode.Combine(Type, Index);

        /// <summary>
        /// 与另一个IndexedName比较大小
        /// 先比较Type（按字符串序），再比较Index（按数值序）
        /// </summary>
        /// <param name="other">要比较的另一个索引名称</param>
        /// <returns>小于0表示当前较小，0表示相等，大于0表示当前较大</returns>
        public int CompareTo(IndexedName other)
        {
            var typeComparison = string.Compare(Type, other.Type, StringComparison.Ordinal);
            return typeComparison != 0 ? typeComparison : Index.CompareTo(other.Index);
        }

        /// <summary>
        /// 判断两个IndexedName是否相等
        /// </summary>
        public static bool operator ==(IndexedName left, IndexedName right) => left.Equals(right);

        /// <summary>
        /// 判断两个IndexedName是否不等
        /// </summary>
        public static bool operator !=(IndexedName left, IndexedName right) => !left.Equals(right);

        /// <summary>
        /// 判断左侧是否小于右侧
        /// </summary>
        public static bool operator <(IndexedName left, IndexedName right) => left.CompareTo(right) < 0;

        /// <summary>
        /// 判断左侧是否大于右侧
        /// </summary>
        public static bool operator >(IndexedName left, IndexedName right) => left.CompareTo(right) > 0;

        /// <summary>
        /// 判断左侧是否小于等于右侧
        /// </summary>
        public static bool operator <=(IndexedName left, IndexedName right) => left.CompareTo(right) <= 0;

        /// <summary>
        /// 判断左侧是否大于等于右侧
        /// </summary>
        public static bool operator >=(IndexedName left, IndexedName right) => left.CompareTo(right) >= 0;

        /// <summary>
        /// 返回完整名称字符串
        /// </summary>
        /// <returns>如 "Edge3"；空时返回空字符串</returns>
        public override string ToString() => FullName;
    }
}
