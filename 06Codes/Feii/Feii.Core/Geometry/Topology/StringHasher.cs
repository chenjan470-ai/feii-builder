namespace Feii.Core.Geometry.Topology
{
    /// <summary>
    /// 字符串哈希器
    /// 参考FreeCAD StringHasher：为拓扑元素名称生成高效哈希
    ///
    /// 设计理念：
    /// - 使用种子哈希，避免全局哈希碰撞
    /// - 支持增量哈希（可以逐步追加数据而不需要完整字符串）
    /// - 哈希结果可序列化/反序列化
    ///
    /// 哈希格式：":H{seed}:{hash_value}"
    /// 例如 ":H1:12345" 表示种子为1，哈希值为12345
    /// </summary>
    public sealed class StringHasher
    {
        /// <summary>FNV-1a偏移基数（32位）</summary>
        private const uint FnvOffsetBasis = 2166136261;

        /// <summary>FNV-1a素数（32位）</summary>
        private const uint FnvPrime = 16777619;

        private readonly int _seed;
        private long _hashCounter;

        /// <summary>哈希种子</summary>
        public int Seed => _seed;

        /// <summary>当前哈希计数器（已生成的哈希数量）</summary>
        public long HashCount => _hashCounter;

        /// <summary>
        /// 创建字符串哈希器
        /// </summary>
        /// <param name="seed">哈希种子，相同种子生成相同序列</param>
        public StringHasher(int seed = 0)
        {
            _seed = seed;
            _hashCounter = 0;
        }

        /// <summary>
        /// 计算字符串的确定性哈希
        /// 使用FNV-1a变体算法，结合种子
        /// </summary>
        /// <param name="text">输入文本</param>
        /// <returns>确定性哈希值</returns>
        public long Hash(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 0;

            // 将种子偏移混入FNV初始值
            var hash = FnvOffsetBasis ^ (uint)_seed;

            foreach (var ch in text)
            {
                hash ^= (uint)ch;
                hash *= FnvPrime;
            }

            _hashCounter++;
            return (long)hash;
        }

        /// <summary>
        /// 计算字节数组的确定性哈希
        /// </summary>
        /// <param name="data">输入字节数据</param>
        /// <returns>确定性哈希值</returns>
        public long Hash(ReadOnlySpan<byte> data)
        {
            if (data.IsEmpty)
                return 0;

            var hash = FnvOffsetBasis ^ (uint)_seed;

            foreach (var b in data)
            {
                hash ^= b;
                hash *= FnvPrime;
            }

            _hashCounter++;
            return (long)hash;
        }

        /// <summary>
        /// 生成哈希标识字符串
        /// 格式: ":H{seed}:{hash_value}"
        /// </summary>
        /// <param name="text">输入文本</param>
        /// <returns>哈希标识字符串，如 ":H1:12345"</returns>
        public string GetHashString(string text)
        {
            var hashValue = Hash(text);
            return $":H{_seed}:{hashValue}";
        }

        /// <summary>
        /// 从哈希标识字符串解析种子和哈希值
        /// </summary>
        /// <param name="hashString">哈希标识字符串，格式为 ":H{seed}:{hash_value}"</param>
        /// <param name="seed">解析出的种子值</param>
        /// <param name="hashValue">解析出的哈希值</param>
        /// <returns>解析成功返回true；格式不匹配时返回false</returns>
        public static bool TryParseHashString(string hashString, out int seed, out long hashValue)
        {
            seed = 0;
            hashValue = 0;

            if (string.IsNullOrEmpty(hashString) || hashString.Length < 4)
                return false;

            // 必须以 ":H" 开头
            if (!hashString.StartsWith(":H", StringComparison.Ordinal))
                return false;

            // 查找第二个冒号的位置，分离seed和hashValue
            var firstColonAfterH = -1;
            for (var i = 2; i < hashString.Length; i++)
            {
                if (hashString[i] == ':')
                {
                    firstColonAfterH = i;
                    break;
                }
            }

            if (firstColonAfterH < 0 || firstColonAfterH <= 2)
                return false;

            // 解析seed部分：":H"和第二个冒号之间的内容
            var seedSpan = hashString.AsSpan(2, firstColonAfterH - 2);
            if (!int.TryParse(seedSpan, out seed))
                return false;

            // 解析hashValue部分：第二个冒号之后的内容
            var hashSpan = hashString.AsSpan(firstColonAfterH + 1);
            if (hashSpan.IsEmpty)
                return false;

            return long.TryParse(hashSpan, out hashValue);
        }
    }
}
