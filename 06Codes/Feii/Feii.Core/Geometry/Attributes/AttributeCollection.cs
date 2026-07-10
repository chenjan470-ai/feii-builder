namespace Feii.Core.Geometry.Attributes
{
    using System.Collections;

    /// <summary>
    /// 属性集合
    /// 管理几何体上的所有属性，提供属性的增删改查接口
    /// 对标 Blender的AttributeAccessor
    /// </summary>
    public class AttributeCollection : IEnumerable<GeometryAttribute>
    {
        private readonly Dictionary<string, GeometryAttribute> _attributes = new();
        private readonly int[] _domainSizes; // 各域的元素数量

        /// <summary>
        /// 构造属性集合
        /// </summary>
        public AttributeCollection()
        {
            _domainSizes = new int[7]; // Point, Edge, Face, FaceCorner, Curve, Instance, Auto
        }

        /// <summary>属性数量</summary>
        public int Count => _attributes.Count;

        /// <summary>
        /// 设置域大小（几何体变更时调用）
        /// </summary>
        /// <param name="domain">属性域</param>
        /// <param name="size">元素数量</param>
        public void SetDomainSize(AttributeDomain domain, int size)
        {
            if (domain != AttributeDomain.Auto)
                _domainSizes[(int)domain] = size;
        }

        /// <summary>
        /// 获取域大小
        /// </summary>
        /// <param name="domain">属性域</param>
        /// <returns>元素数量</returns>
        public int GetDomainSize(AttributeDomain domain) => domain == AttributeDomain.Auto ? 0 : _domainSizes[(int)domain];

        /// <summary>
        /// 添加属性
        /// </summary>
        /// <param name="name">属性名称</param>
        /// <param name="domain">属性域</param>
        /// <param name="dataType">属性数据类型</param>
        /// <returns>新创建的属性</returns>
        public GeometryAttribute Add(string name, AttributeDomain domain, AttributeDataType dataType)
        {
            if (_attributes.ContainsKey(name))
                throw new ArgumentException($"属性 '{name}' 已存在", nameof(name));

            int elementCount = GetDomainSize(domain);
            var attr = new GeometryAttribute(name, domain, dataType, elementCount);
            _attributes[name] = attr;
            return attr;
        }

        /// <summary>
        /// 获取属性
        /// </summary>
        /// <param name="name">属性名称</param>
        /// <returns>属性实例；未找到时返回 null</returns>
        public GeometryAttribute? Get(string name) => _attributes.TryGetValue(name, out var attr) ? attr : null;

        /// <summary>
        /// 移除属性
        /// </summary>
        /// <param name="name">属性名称</param>
        /// <returns>是否成功移除</returns>
        public bool Remove(string name) => _attributes.Remove(name);

        /// <summary>
        /// 是否存在属性
        /// </summary>
        /// <param name="name">属性名称</param>
        /// <returns>是否存在</returns>
        public bool Contains(string name) => _attributes.ContainsKey(name);

        /// <summary>
        /// 获取指定域的所有属性
        /// </summary>
        /// <param name="domain">属性域</param>
        /// <returns>属性集合</returns>
        public IEnumerable<GeometryAttribute> GetByDomain(AttributeDomain domain) => _attributes.Values.Where(a => a.Domain == domain);

        /// <summary>
        /// 获取指定数据类型的所有属性
        /// </summary>
        /// <param name="dataType">属性数据类型</param>
        /// <returns>属性集合</returns>
        public IEnumerable<GeometryAttribute> GetByType(AttributeDataType dataType) => _attributes.Values.Where(a => a.DataType == dataType);

        /// <summary>
        /// 清空所有属性
        /// </summary>
        public void Clear() => _attributes.Clear();

        /// <summary>
        /// 枚举器
        /// </summary>
        /// <returns>属性枚举器</returns>
        public IEnumerator<GeometryAttribute> GetEnumerator() => _attributes.Values.GetEnumerator();

        /// <summary>
        /// 枚举器（非泛型）
        /// </summary>
        /// <returns>属性枚举器</returns>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}