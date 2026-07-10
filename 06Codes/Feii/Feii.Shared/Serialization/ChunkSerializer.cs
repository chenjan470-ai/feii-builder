namespace Feii.Shared.Serialization
{

    /// <summary>
    /// 大对象分片序列化实现，先完整序列化再按分片大小切割
    /// </summary>
    public sealed class ChunkSerializer : IChunkSerializer
    {
        private const int DefaultChunkSize = 5 * 1024 * 1024;

        private readonly ISerializer _serializer;

        public int ChunkSizeBytes { get; } = DefaultChunkSize;

        public ChunkSerializer(ISerializer serializer, int chunkSizeBytes = DefaultChunkSize)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            if (chunkSizeBytes <= 0)
                throw new ArgumentOutOfRangeException(nameof(chunkSizeBytes), "分片大小必须大于0");
            ChunkSizeBytes = chunkSizeBytes;
        }

        public IEnumerable<byte[]> SerializeInChunks<T>(T value, int chunkSizeBytes)
        {
            if (chunkSizeBytes <= 0)
                throw new ArgumentOutOfRangeException(nameof(chunkSizeBytes), "分片大小必须大于0");

            var data = _serializer.Serialize(value);

            for (var offset = 0; offset < data.Length; offset += chunkSizeBytes)
            {
                var remaining = data.Length - offset;
                var chunkLength = Math.Min(chunkSizeBytes, remaining);
                var chunk = new byte[chunkLength];
                Array.Copy(data, offset, chunk, 0, chunkLength);
                yield return chunk;
            }
        }

        public T? DeserializeFromChunks<T>(IEnumerable<byte[]> chunks)
        {
            using var mergedStream = new MemoryStream();
            foreach (var chunk in chunks)
            {
                mergedStream.Write(chunk, 0, chunk.Length);
            }
            return _serializer.Deserialize<T>(mergedStream.ToArray());
        }
    }

}
