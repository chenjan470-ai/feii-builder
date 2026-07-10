using System.IO.Compression;

namespace Feii.Shared.Serialization
{

    /// <summary>
    /// 基于 GZipStream 的压缩/解压实现
    /// </summary>
    public sealed class GzipCompression : ICompressionProvider
    {
        private readonly CompressionLevel _compressionLevel;
        private readonly object _lock = new();

        public string AlgorithmName => "Gzip";

        public GzipCompression(CompressionLevel compressionLevel = CompressionLevel.Optimal)
        {
            _compressionLevel = compressionLevel;
        }

        public byte[] Compress(byte[] data)
        {
            lock (_lock)
            {
                using var outputStream = new MemoryStream();
                using (var gzipStream = new GZipStream(outputStream, _compressionLevel, leaveOpen: true))
                {
                    gzipStream.Write(data, 0, data.Length);
                }
                return outputStream.ToArray();
            }
        }

        public byte[] Decompress(byte[] compressedData)
        {
            lock (_lock)
            {
                using var inputStream = new MemoryStream(compressedData);
                using var gzipStream = new GZipStream(inputStream, CompressionMode.Decompress);
                using var outputStream = new MemoryStream();
                gzipStream.CopyTo(outputStream);
                return outputStream.ToArray();
            }
        }

        public void CompressToStream(byte[] data, Stream outputStream)
        {
            lock (_lock)
            {
                using var gzipStream = new GZipStream(outputStream, _compressionLevel, leaveOpen: true);
                gzipStream.Write(data, 0, data.Length);
            }
        }

        public void DecompressFromStream(Stream compressedStream, byte[] buffer, int offset, int count)
        {
            lock (_lock)
            {
                using var gzipStream = new GZipStream(compressedStream, CompressionMode.Decompress, leaveOpen: true);
                gzipStream.ReadExactly(buffer, offset, count);
            }
        }
    }

}
