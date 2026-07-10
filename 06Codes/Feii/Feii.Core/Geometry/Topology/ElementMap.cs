namespace Feii.Core.Geometry.Topology
{
    /// <summary>
    /// 拓扑元素映射表
    /// 参考FreeCAD ElementMap：IndexedName → MappedName 的双向映射表
    ///
    /// 核心职责：
    /// 1. 维护 IndexedName 到 MappedName 的映射
    /// 2. 支持反向查找（MappedName → IndexedName）
    /// 3. 支持映射的合并（两个ElementMap合并，用于布尔操作后）
    /// 4. 支持序列化/反序列化
    ///
    /// 使用场景：
    /// - BRep布尔操作后，新拓扑元素需要映射到原始元素
    /// - 参数化修改后，元素索引可能变化，映射表保持稳定引用
    /// - 特征树中，需要追踪元素的来源
    /// </summary>
    public sealed class ElementMap
    {
        /// <summary>正向映射: IndexedName → MappedName</summary>
        private readonly Dictionary<IndexedName, MappedName> _forwardMap = [];

        /// <summary>反向映射: MappedName → IndexedName</summary>
        private readonly Dictionary<MappedName, IndexedName> _reverseMap = [];

        /// <summary>映射条目数量</summary>
        public int Count => _forwardMap.Count;

        /// <summary>是否为空映射</summary>
        public bool IsEmpty => _forwardMap.Count == 0;

        /// <summary>
        /// 添加映射条目
        /// 如果IndexedName已存在，则更新其映射的MappedName
        /// 同时更新反向映射
        /// </summary>
        /// <param name="indexedName">索引名称</param>
        /// <param name="mappedName">映射名称</param>
        public void Add(IndexedName indexedName, MappedName mappedName)
        {
            // 如果已存在该IndexedName，先移除旧的反向映射
            if (_forwardMap.TryGetValue(indexedName, out var oldMapped))
                _reverseMap.Remove(oldMapped);

            _forwardMap[indexedName] = mappedName;
            _reverseMap[mappedName] = indexedName;
        }

        /// <summary>
        /// 查找索引名称对应的映射名称
        /// </summary>
        /// <param name="indexedName">要查找的索引名称</param>
        /// <param name="mappedName">找到的映射名称；未找到时为默认值</param>
        /// <returns>找到映射返回true；否则返回false</returns>
        public bool TryGetMappedName(IndexedName indexedName, out MappedName mappedName)
            => _forwardMap.TryGetValue(indexedName, out mappedName);

        /// <summary>
        /// 查找映射名称对应的索引名称
        /// </summary>
        /// <param name="mappedName">要查找的映射名称</param>
        /// <param name="indexedName">找到的索引名称；未找到时为默认值</param>
        /// <returns>找到映射返回true；否则返回false</returns>
        public bool TryGetIndexedName(MappedName mappedName, out IndexedName indexedName)
            => _reverseMap.TryGetValue(mappedName, out indexedName);

        /// <summary>
        /// 移除映射条目
        /// 同时从正向和反向映射中移除
        /// </summary>
        /// <param name="indexedName">要移除的索引名称</param>
        /// <returns>成功移除返回true；条目不存在返回false</returns>
        public bool Remove(IndexedName indexedName)
        {
            if (!_forwardMap.TryGetValue(indexedName, out var mappedName))
                return false;

            _forwardMap.Remove(indexedName);
            _reverseMap.Remove(mappedName);
            return true;
        }

        /// <summary>
        /// 判断是否包含指定索引名称
        /// </summary>
        /// <param name="indexedName">要检查的索引名称</param>
        /// <returns>包含返回true；否则返回false</returns>
        public bool Contains(IndexedName indexedName) => _forwardMap.ContainsKey(indexedName);

        /// <summary>
        /// 判断是否包含指定映射名称
        /// </summary>
        /// <param name="mappedName">要检查的映射名称</param>
        /// <returns>包含返回true；否则返回false</returns>
        public bool Contains(MappedName mappedName) => _reverseMap.ContainsKey(mappedName);

        /// <summary>
        /// 合并另一个ElementMap到当前映射表
        /// 参考FreeCAD ElementMap::merge：用于布尔操作后的映射合并
        /// 如果有冲突（同一IndexedName映射到不同MappedName），保留当前映射
        /// </summary>
        /// <param name="other">要合并的映射表</param>
        /// <param name="prefix">合并时的名称前缀（可选），非空时追加到MappedName前</param>
        public void Merge(ElementMap other, string? prefix = null)
        {
            if (other is null || other.IsEmpty)
                return;

            foreach (var (indexedName, mappedName) in other._forwardMap)
            {
                // 如果当前已包含该IndexedName，跳过（保留当前映射）
                if (_forwardMap.ContainsKey(indexedName))
                    continue;

                // 如果指定了前缀，将其追加到MappedName
                var finalMappedName = prefix is not null && !string.IsNullOrEmpty(prefix)
                    ? mappedName.Append(prefix)
                    : mappedName;

                Add(indexedName, finalMappedName);
            }
        }

        /// <summary>
        /// 清空映射表
        /// </summary>
        public void Clear()
        {
            _forwardMap.Clear();
            _reverseMap.Clear();
        }

        /// <summary>
        /// 获取所有映射条目
        /// </summary>
        /// <returns>包含所有(IndexedName, MappedName)映射对的枚举序列</returns>
        public IEnumerable<(IndexedName Indexed, MappedName Mapped)> GetAllMappings()
        {
            foreach (var kvp in _forwardMap)
                yield return (kvp.Key, kvp.Value);
        }
    }
}
