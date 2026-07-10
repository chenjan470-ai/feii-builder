namespace Feii.Shared.Serialization
{

    /// <summary>
    /// 压缩提供器接口，定义数据压缩与解压缩的基础契约
    /// </summary>
    public interface ICompressionProvider
    {
        /// <summary>
        /// 压缩算法名称
        /// </summary>
        string AlgorithmName { get; }

        /// <summary>
        /// 压缩数据
        /// </summary>
        byte[] Compress(byte[] data);

        /// <summary>
        /// 解压数据
        /// </summary>
        byte[] Decompress(byte[] compressedData);

        /// <summary>
        /// 压缩数据并写入输出流
        /// </summary>
        void CompressToStream(byte[] data, Stream outputStream);

        /// <summary>
        /// 从压缩流中解压数据到指定缓冲区
        /// </summary>
        void DecompressFromStream(Stream compressedStream, byte[] buffer, int offset, int count);
    }

}
