namespace Feii.Core.Geometry.Topology
{
    /// <summary>
    /// 拓扑元素映射名称
    /// 参考FreeCAD MappedName：经过映射后的稳定名称
    ///
    /// 格式示例：
    ///   "Edge1" — 简单情况，与IndexedName相同
    ///   "Edge1;:M;FUS;:H1:7,E" — 带历史来源的映射名称
    ///   ";:M;FUS" 表示该元素来自布尔并集(FUS)操作
    ///   ";:H1:7,E" 表示哈希为1:7的边(E)
    ///
    /// 特点：
    /// - 可携带元素的历史来源信息
    /// - 经过拓扑操作后保持稳定（不变或可追踪变化）
    /// - 支持与IndexedName互相转换
    /// </summary>
    public readonly struct MappedName : IEquatable<MappedName>
    {
        /// <summary>原始名称字符串</summary>
        public string Name { get; }

        /// <summary>是否为空</summary>
        public bool IsEmpty => string.IsNullOrEmpty(Name);

        /// <summary>
        /// 从名称字符串创建映射名称
        /// </summary>
        /// <param name="name">名称字符串，如 "Edge1" 或 "Edge1;:M;FUS;:H1:7,E"</param>
        public MappedName(string name)
        {
            Name = name ?? string.Empty;
        }

        /// <summary>
        /// 从IndexedName隐式转换为MappedName
        /// </summary>
        /// <param name="indexed">索引名称</param>
        public static implicit operator MappedName(IndexedName indexed) => new(indexed.FullName);

        /// <summary>
        /// 尝试从映射名称中提取IndexedName
        /// 如果Name以"Vertex"/"Edge"/"Face"开头且后跟数字，提取为IndexedName
        /// </summary>
        /// <param name="result">提取到的IndexedName；提取失败时为默认值</param>
        /// <returns>成功提取返回true；名称不以已知类型前缀开头或后缀非数字时返回false</returns>
        public bool TryExtractIndexedName(out IndexedName result)
        {
            result = default;

            if (string.IsNullOrEmpty(Name))
                return false;

            // 支持的拓扑元素类型前缀，按长度降序排列以确保最长匹配
            var prefixes = new[] { "Vertex", "Edge", "Face" };

            foreach (var prefix in prefixes)
            {
                if (!Name.StartsWith(prefix, StringComparison.Ordinal))
                    continue;

                // 提取前缀之后的数字部分
                var numberStart = prefix.Length;
                if (numberStart >= Name.Length)
                    return false;

                var numberEnd = numberStart;
                while (numberEnd < Name.Length && char.IsDigit(Name[numberEnd]))
                    numberEnd++;

                if (numberEnd == numberStart)
                    return false;

                var numberSpan = Name.AsSpan(numberStart, numberEnd - numberStart);
                if (!int.TryParse(numberSpan, out var index))
                    return false;

                result = new IndexedName(prefix, index);
                return true;
            }

            return false;
        }

        /// <summary>
        /// 追加后缀，用于记录操作历史
        /// </summary>
        /// <param name="suffix">要追加的后缀字符串，如 ";:M;FUS"</param>
        /// <returns>追加后缀后的新MappedName</returns>
        public MappedName Append(string suffix) => new(Name + suffix);

        /// <summary>
        /// 判断与另一个MappedName是否相等
        /// </summary>
        /// <param name="other">要比较的另一个映射名称</param>
        /// <returns>Name字符串相同则为true</returns>
        public bool Equals(MappedName other) => Name == other.Name;

        /// <summary>
        /// 判断与另一个对象是否相等
        /// </summary>
        /// <param name="obj">要比较的对象</param>
        /// <returns>obj为MappedName且Name相同则为true</returns>
        public override bool Equals(object? obj) => obj is MappedName other && Equals(other);

        /// <summary>
        /// 计算哈希码
        /// </summary>
        /// <returns>基于Name字符串的哈希值</returns>
        public override int GetHashCode() => Name is not null ? Name.GetHashCode() : 0;

        /// <summary>
        /// 判断两个MappedName是否相等
        /// </summary>
        public static bool operator ==(MappedName left, MappedName right) => left.Equals(right);

        /// <summary>
        /// 判断两个MappedName是否不等
        /// </summary>
        public static bool operator !=(MappedName left, MappedName right) => !left.Equals(right);

        /// <summary>
        /// 返回名称字符串
        /// </summary>
        /// <returns>映射名称字符串；空时返回空字符串</returns>
        public override string ToString() => Name ?? string.Empty;
    }
}
