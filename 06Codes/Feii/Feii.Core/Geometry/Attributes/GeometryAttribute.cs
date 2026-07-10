namespace Feii.Core.Geometry.Attributes
{
    using Feii.Core.Geometry;
    using Feii.Core.Geometry.Parametric;

    /// <summary>
    /// 几何属性
    /// 存储在几何体元素上的数据，每个元素（点、边、面等）有一个属性值
    /// 对标 Blender的Attribute系统
    /// </summary>
    public class GeometryAttribute : IValidable
    {
        private readonly string _name;
        private readonly AttributeDomain _domain;
        private readonly AttributeDataType _dataType;
        private readonly int _elementCount;
        private readonly object _dataStorage;

        /// <summary>属性名称（唯一标识）</summary>
        public string Name => _name;

        /// <summary>属性域（数据存储在哪种元素上）</summary>
        public AttributeDomain Domain => _domain;

        /// <summary>属性数据类型</summary>
        public AttributeDataType DataType => _dataType;

        /// <summary>元素数量（域中元素的总数）</summary>
        public int ElementCount => _elementCount;

        /// <summary>内部数据存储（类型根据DataType确定）</summary>
        public object DataStorage => _dataStorage;

        /// <summary>是否为匿名属性（无名称，通过节点socket传递）</summary>
        public bool IsAnonymous => _name.StartsWith('.') || _name.StartsWith('_');

        /// <summary>
        /// 构造几何属性
        /// </summary>
        /// <param name="name">属性名称</param>
        /// <param name="domain">属性域</param>
        /// <param name="dataType">属性数据类型</param>
        /// <param name="elementCount">元素数量</param>
        public GeometryAttribute(string name, AttributeDomain domain, AttributeDataType dataType, int elementCount)
        {
            ArgumentNullException.ThrowIfNull(name);
            _name = name;
            _domain = domain;
            _dataType = dataType;
            _elementCount = elementCount;
            _dataStorage = CreateDataStorage(dataType, elementCount);
        }

        /// <summary>
        /// 创建数据存储数组
        /// </summary>
        /// <param name="dataType">数据类型</param>
        /// <param name="count">元素数量</param>
        /// <returns>数据存储对象</returns>
        private static object CreateDataStorage(AttributeDataType dataType, int count)
        {
            return dataType switch
            {
                AttributeDataType.Float => new float[count],
                AttributeDataType.Int => new int[count],
                AttributeDataType.Bool => new bool[count],
                AttributeDataType.Vector => new Vector3d[count],
                AttributeDataType.Color => new Color4f[count],
                AttributeDataType.String => new string[count],
                AttributeDataType.Vector2 => new Vector2d[count],
                AttributeDataType.Quaternion => new Quaternion[count],
                AttributeDataType.Matrix => new Transform[count],
                AttributeDataType.Int8 => new sbyte[count],
                AttributeDataType.ByteColor => new byte[count * 4],
                _ => throw new ArgumentException($"不支持的数据类型: {dataType}", nameof(dataType))
            };
        }

        /// <summary>
        /// 获取指定索引的值（泛型版本）
        /// </summary>
        /// <typeparam name="T">值类型</typeparam>
        /// <param name="index">元素索引</param>
        /// <returns>属性值</returns>
        public T GetValue<T>(int index)
        {
            if (index < 0 || index >= _elementCount)
                throw new ArgumentOutOfRangeException(nameof(index));

            var storage = _dataStorage;
            if (storage is T[] array)
                return array[index];

            // 特殊处理byte数组（ByteColor）
            if (storage is byte[] bytes && typeof(T) == typeof(Color4f))
            {
                int offset = index * 4;
                float r = bytes[offset] / 255f;
                float g = bytes[offset + 1] / 255f;
                float b = bytes[offset + 2] / 255f;
                float a = bytes[offset + 3] / 255f;
                return (T)(object)new Color4f(r, g, b, a);
            }

            throw new InvalidOperationException($"数据类型 {typeof(T)} 与属性类型 {_dataType} 不匹配");
        }

        /// <summary>
        /// 设置指定索引的值（泛型版本）
        /// </summary>
        /// <typeparam name="T">值类型</typeparam>
        /// <param name="index">元素索引</param>
        /// <param name="value">属性值</param>
        public void SetValue<T>(int index, T value)
        {
            if (index < 0 || index >= _elementCount)
                throw new ArgumentOutOfRangeException(nameof(index));

            var storage = _dataStorage;
            if (storage is T[] array)
            {
                array[index] = value;
                return;
            }

            // 特殊处理byte数组（ByteColor）
            if (storage is byte[] bytes && value is Color4f color)
            {
                int offset = index * 4;
                bytes[offset] = (byte)(color.R * 255);
                bytes[offset + 1] = (byte)(color.G * 255);
                bytes[offset + 2] = (byte)(color.B * 255);
                bytes[offset + 3] = (byte)(color.A * 255);
                return;
            }

            throw new InvalidOperationException($"数据类型 {typeof(T)} 与属性类型 {_dataType} 不匹配");
        }

        /// <summary>
        /// 获取原始数据数组（用于批量操作）
        /// </summary>
        /// <typeparam name="T">数组元素类型</typeparam>
        /// <returns>原始数据数组</returns>
        public T[] GetRawData<T>() => _dataStorage as T[] ?? throw new InvalidOperationException($"数据类型不匹配");

        /// <summary>
        /// 验证属性有效性
        /// </summary>
        public bool IsValid => !string.IsNullOrEmpty(_name) && _elementCount >= 0 && _dataStorage is not null;

        /// <summary>
        /// 深拷贝属性
        /// </summary>
        /// <returns>属性副本</returns>
        public GeometryAttribute Duplicate()
        {
            var copy = new GeometryAttribute(_name, _domain, _dataType, _elementCount);
            // 复制数据
            if (_dataStorage is Array source && copy._dataStorage is Array dest)
                Array.Copy(source, dest, _elementCount);
            return copy;
        }
    }
}