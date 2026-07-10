namespace Feii.Shared.Serialization
{

    /// <summary>
    /// 大对象分片序列化接口，支持将大对象拆分为多个分片进行处理
    /// </summary>
    public interface IChunkSerializer
    {
        /// <summary>
        /// 分片大小（字节）
        /// </summary>
        int ChunkSizeBytes { get; }

        /// <summary>
        /// 将对象按指定分片大小序列化为多个字节数组分片
        /// </summary>
        IEnumerable<byte[]> SerializeInChunks<T>(T value, int chunkSizeBytes);

        /// <summary>
        /// 将多个分片合并反序列化为对象
        /// </summary>
        T? DeserializeFromChunks<T>(IEnumerable<byte[]> chunks);
    }

}
