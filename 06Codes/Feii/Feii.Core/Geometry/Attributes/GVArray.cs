namespace Feii.Core.Geometry.Attributes
{
    /// <summary>
    /// 泛型虚拟数组
    /// 提供对属性数据的延迟访问，支持虚拟计算（如表达式、函数）
    /// 对标 Blender的GVArray（Generic Virtual Array）
    /// </summary>
    /// <typeparam name="T">元素类型</typeparam>
    public class GVArray<T>
    {
        private readonly GeometryAttribute? _attribute;
        private readonly Func<int, T>? _virtualFunc;
        private readonly int _size;

        /// <summary>空数组</summary>
        public static GVArray<T> Empty => new(0);

        /// <summary>数组大小</summary>
        public int Size => _size;

        /// <summary>是否为空</summary>
        public bool IsEmpty => _size == 0;

        /// <summary>是否为虚拟数组（延迟计算）</summary>
        public bool IsVirtual => _virtualFunc is not null;

        /// <summary>
        /// 从属性创建（真实数据）
        /// </summary>
        /// <param name="attribute">几何属性</param>
        public GVArray(GeometryAttribute attribute)
        {
            ArgumentNullException.ThrowIfNull(attribute);
            _attribute = attribute;
            _size = attribute.ElementCount;
        }

        /// <summary>
        /// 从函数创建（虚拟数据）
        /// </summary>
        /// <param name="size">数组大小</param>
        /// <param name="virtualFunc">虚拟计算函数</param>
        public GVArray(int size, Func<int, T> virtualFunc)
        {
            _size = size;
            ArgumentNullException.ThrowIfNull(virtualFunc);
            _virtualFunc = virtualFunc;
        }

        /// <summary>
        /// 私有构造函数（空数组）
        /// </summary>
        /// <param name="size">数组大小</param>
        private GVArray(int size) { _size = size; }

        /// <summary>
        /// 获取指定索引的值
        /// </summary>
        /// <param name="index">元素索引</param>
        /// <returns>元素值</returns>
        public T Get(int index)
        {
            if (index < 0 || index >= _size)
                throw new ArgumentOutOfRangeException(nameof(index));

            if (_virtualFunc is not null)
                return _virtualFunc(index);

            if (_attribute is not null)
                return _attribute.GetValue<T>(index);

            return default!;
        }

        /// <summary>
        /// 设置指定索引的值（仅对真实数组有效）
        /// </summary>
        /// <param name="index">元素索引</param>
        /// <param name="value">元素值</param>
        public void Set(int index, T value)
        {
            if (_virtualFunc is not null)
                throw new InvalidOperationException("虚拟数组不支持写入");

            if (_attribute is not null)
                _attribute.SetValue(index, value);
        }

        /// <summary>
        /// 转换为真实数组（将虚拟数组物化）
        /// </summary>
        /// <returns>真实数组</returns>
        public T[] Materialize()
        {
            var result = new T[_size];
            for (int i = 0; i < _size; i++)
                result[i] = Get(i);
            return result;
        }

        /// <summary>
        /// 枚举所有元素
        /// </summary>
        /// <returns>元素枚举</returns>
        public IEnumerable<T> AsEnumerable()
        {
            for (int i = 0; i < _size; i++)
                yield return Get(i);
        }
    }
}