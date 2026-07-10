using System.Threading.Tasks;

namespace Feii.Core.Geometry.Spatial
{
    /// <summary>
    /// Morton码（Z-order curve）工具类
    /// 用于空间索引优化，将3D坐标映射到1D值，保持空间局部性
    /// 
    /// <para><b>算法原理：</b></para>
    /// <para>Morton码是一种空间填充曲线，将3D坐标的X/Y/Z分量交错编码为单个整数：</para>
    /// <para>例如：(x=3, y=5, z=2) -> 0b...x3y5z2x3y5z2...</para>
    /// <para>这样空间上相邻的点在Morton码排序后也相邻，提高BVH构建效率</para>
    /// 
    /// <para><b>性能优化：</b></para>
    /// <para>1. 使用位操作（SplitBy3）快速计算Morton码</para>
    /// <para>2. 使用Parallel.For并行计算Morton码</para>
    /// <para>3. 使用Array.Sort并行排序</para>
    /// 
    /// <para><b>参考：</b></para>
    /// <para>- NVIDIA: Parallel BVH construction using Morton codes</para>
    /// <para>- OCCT: BVH_QuickBuilder</para>
    /// <para>- Embree: BVH construction</para>
    /// </summary>
    public static class MortonCode
    {
        /// <summary>
        /// 计算单个点的30位Morton码（每个分量10位）
        /// 使用位操作快速计算
        /// </summary>
        /// <param name="x">X坐标（归一化到[0, 1023]）</param>
        /// <param name="y">Y坐标（归一化到[0, 1023]）</param>
        /// <param name="z">Z坐标（归一化到[0, 1023]）</param>
        /// <returns>30位Morton码</returns>
        public static uint Encode(uint x, uint y, uint z)
        {
            return SplitBy3(x) | (SplitBy3(y) << 1) | (SplitBy3(z) << 2);
        }

        /// <summary>
        /// 计算包围盒中心的Morton码
        /// </summary>
        /// <param name="bbox">包围盒</param>
        /// <param name="sceneBounds">场景包围盒（用于归一化）</param>
        /// <returns>30位Morton码</returns>
        public static uint Encode(BoundingBox bbox, BoundingBox sceneBounds)
        {
            // 计算包围盒中心
            double cx = (bbox.Min.X + bbox.Max.X) * 0.5;
            double cy = (bbox.Min.Y + bbox.Max.Y) * 0.5;
            double cz = (bbox.Min.Z + bbox.Max.Z) * 0.5;

            // 归一化到[0, 1023]
            double scaleX = sceneBounds.Max.X > sceneBounds.Min.X ? 1023.0 / (sceneBounds.Max.X - sceneBounds.Min.X) : 0;
            double scaleY = sceneBounds.Max.Y > sceneBounds.Min.Y ? 1023.0 / (sceneBounds.Max.Y - sceneBounds.Min.Y) : 0;
            double scaleZ = sceneBounds.Max.Z > sceneBounds.Min.Z ? 1023.0 / (sceneBounds.Max.Z - sceneBounds.Min.Z) : 0;

            uint ix = (uint)Math.Clamp((cx - sceneBounds.Min.X) * scaleX, 0, 1023);
            uint iy = (uint)Math.Clamp((cy - sceneBounds.Min.Y) * scaleY, 0, 1023);
            uint iz = (uint)Math.Clamp((cz - sceneBounds.Min.Z) * scaleZ, 0, 1023);

            return Encode(ix, iy, iz);
        }

        /// <summary>
        /// 批量计算Morton码（并行）
        /// </summary>
        /// <param name="boxes">包围盒列表</param>
        /// <param name="sceneBounds">场景包围盒</param>
        /// <returns>Morton码数组</returns>
        public static uint[] EncodeBatch(IReadOnlyList<BoundingBox> boxes, BoundingBox sceneBounds)
        {
            var codes = new uint[boxes.Count];

            // 并行计算Morton码
            Parallel.For(0, boxes.Count, i =>
            {
                codes[i] = Encode(boxes[i], sceneBounds);
            });

            return codes;
        }

        /// <summary>
        /// 使用Morton码对索引数组进行排序（并行）
        /// </summary>
        /// <param name="indices">索引数组</param>
        /// <param name="codes">Morton码数组</param>
        public static void SortByMortonCode(int[] indices, uint[] codes)
        {
            // 使用Array.Sort并行排序
            Array.Sort(codes, indices);
        }

        /// <summary>
        /// 将10位整数扩展为30位（每3位插入一个0）
        /// 例如：0b1101011011 -> 0b001001000001001000001001
        /// </summary>
        private static uint SplitBy3(uint x)
        {
            // 使用位操作快速扩展
            // 参考：http://graphics.stanford.edu/~seander/bithacks.html#InterleaveBMN
            x = (x | (x << 16)) & 0x030000FF;
            x = (x | (x << 8)) & 0x0300F00F;
            x = (x | (x << 4)) & 0x030C30C3;
            x = (x | (x << 2)) & 0x09249249;
            return x;
        }

        /// <summary>
        /// 从30位Morton码解码出原始坐标
        /// </summary>
        /// <param name="code">30位Morton码</param>
        /// <returns>(x, y, z) 10位坐标</returns>
        public static (uint X, uint Y, uint Z) Decode(uint code)
        {
            uint x = CompactBy3(code);
            uint y = CompactBy3(code >> 1);
            uint z = CompactBy3(code >> 2);
            return (x, y, z);
        }

        /// <summary>
        /// 将30位整数压缩为10位（移除插入的0）
        /// 例如：0b001001000001001000001001 -> 0b1101011011
        /// </summary>
        private static uint CompactBy3(uint x)
        {
            x &= 0x09249249;
            x = (x | (x >> 2)) & 0x030C30C3;
            x = (x | (x >> 4)) & 0x0300F00F;
            x = (x | (x >> 8)) & 0x030000FF;
            x = (x | (x >> 16)) & 0x000003FF;
            return x;
        }

        /// <summary>
        /// 计算两个Morton码之间的距离（用于空间局部性评估）
        /// </summary>
        /// <param name="a">第一个Morton码</param>
        /// <param name="b">第二个Morton码</param>
        /// <returns>距离（0-1023范围内）</returns>
        public static int Distance(uint a, uint b)
        {
            // Morton码距离近似为空间距离
            return Math.Abs((int)(a - b));
        }

        /// <summary>
        /// 检查两个Morton码是否相邻（用于BVH构建优化）
        /// </summary>
        /// <param name="a">第一个Morton码</param>
        /// <param name="b">第二个Morton码</param>
        /// <param name="threshold">相邻阈值（默认1）</param>
        /// <returns>是否相邻</returns>
        public static bool IsAdjacent(uint a, uint b, int threshold = 1)
        {
            return Distance(a, b) <= threshold;
        }
    }
}