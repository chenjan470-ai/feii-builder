namespace Feii.Core.Geometry.Attributes
{
    using Feii.Core.Geometry;
    using Feii.Core.Geometry.Parametric;

    /// <summary>
    /// 属性访问器
    /// 提供读写几何体属性的统一接口
    /// 对标 Blender的AttributeAccessor
    /// 支持延迟计算和虚拟数组访问
    /// </summary>
    public class AttributeAccessor
    {
        private readonly AttributeCollection _collection;

        /// <summary>
        /// 构造属性访问器
        /// </summary>
        /// <param name="collection">属性集合</param>
        public AttributeAccessor(AttributeCollection collection)
        {
            ArgumentNullException.ThrowIfNull(collection);
            _collection = collection;
        }

        /// <summary>
        /// 获取属性（返回GVArray用于延迟访问）
        /// </summary>
        /// <typeparam name="T">属性值类型</typeparam>
        /// <param name="name">属性名称</param>
        /// <returns>属性虚拟数组；未找到时返回空数组</returns>
        public GVArray<T> GetAttribute<T>(string name)
        {
            var attr = _collection.Get(name);
            if (attr is null)
                return GVArray<T>.Empty;

            return new GVArray<T>(attr);
        }

        /// <summary>
        /// 设置属性值
        /// </summary>
        /// <typeparam name="T">属性值类型</typeparam>
        /// <param name="name">属性名称</param>
        /// <param name="values">属性值数组</param>
        public void SetAttribute<T>(string name, T[] values)
        {
            var attr = _collection.Get(name);
            if (attr is null)
                throw new KeyNotFoundException($"属性 '{name}' 不存在");

            var rawData = attr.GetRawData<T>();
            Array.Copy(values, rawData, Math.Min(values.Length, rawData.Length));
        }

        /// <summary>
        /// 创建或获取属性
        /// </summary>
        /// <typeparam name="T">属性值类型</typeparam>
        /// <param name="name">属性名称</param>
        /// <param name="domain">属性域</param>
        /// <returns>属性虚拟数组</returns>
        public GVArray<T> LookupOrAdd<T>(string name, AttributeDomain domain)
        {
            var attr = _collection.Get(name);
            if (attr is null)
                attr = _collection.Add(name, domain, GetDataType<T>());

            return new GVArray<T>(attr);
        }

        /// <summary>
        /// 移除属性
        /// </summary>
        /// <param name="name">属性名称</param>
        /// <returns>是否成功移除</returns>
        public bool Remove(string name) => _collection.Remove(name);

        /// <summary>
        /// 获取所有属性名
        /// </summary>
        /// <returns>属性名称集合</returns>
        public IEnumerable<string> GetAttributeNames() => _collection.Select(a => a.Name);

        /// <summary>
        /// 根据类型获取对应的数据类型枚举
        /// </summary>
        /// <typeparam name="T">值类型</typeparam>
        /// <returns>属性数据类型</returns>
        private static AttributeDataType GetDataType<T>()
        {
            var type = typeof(T);
            if (type == typeof(float)) return AttributeDataType.Float;
            if (type == typeof(int)) return AttributeDataType.Int;
            if (type == typeof(bool)) return AttributeDataType.Bool;
            if (type == typeof(Vector3d)) return AttributeDataType.Vector;
            if (type == typeof(Color4f)) return AttributeDataType.Color;
            if (type == typeof(string)) return AttributeDataType.String;
            if (type == typeof(Vector2d)) return AttributeDataType.Vector2;
            if (type == typeof(Quaternion)) return AttributeDataType.Quaternion;
            if (type == typeof(Transform)) return AttributeDataType.Matrix;
            throw new ArgumentException($"不支持的数据类型: {type}", nameof(T));
        }
    }
}