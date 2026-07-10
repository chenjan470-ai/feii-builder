using System.Text.Json;
using System.Text.Json.Serialization;

namespace Feii.Shared.Serialization
{

    /// <summary>
    /// 基于 System.Text.Json 的 JSON 序列化实现，支持源生成模式
    /// </summary>
    public sealed class JsonSerializer : IJsonSerializer
    {
        private readonly JsonSerializerOptions _options;
        private readonly JsonSerializerContext? _context;
        private readonly object _lock = new();

        public string FormatName => "JSON";

        public JsonSerializer(JsonSerializerOptions? options = null, JsonSerializerContext? context = null)
        {
            _context = context;
            _options = options ?? new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                WriteIndented = false
            };
        }

        public byte[] Serialize<T>(T value)
        {
            lock (_lock)
            {
                if (_context != null)
                    return System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(value, typeof(T), _context);
                return System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(value, _options);
            }
        }

        public T? Deserialize<T>(byte[] data)
        {
            lock (_lock)
            {
                if (_context != null)
                    return (T?)System.Text.Json.JsonSerializer.Deserialize(data, typeof(T), _context);
                return System.Text.Json.JsonSerializer.Deserialize<T>(data, _options);
            }
        }

        public void SerializeToStream<T>(T value, Stream stream)
        {
            lock (_lock)
            {
                if (_context != null)
                    System.Text.Json.JsonSerializer.Serialize(stream, value, typeof(T), _context);
                else
                    System.Text.Json.JsonSerializer.Serialize(stream, value, _options);
            }
        }

        public T? DeserializeFromStream<T>(Stream stream)
        {
            lock (_lock)
            {
                if (_context != null)
                    return (T?)System.Text.Json.JsonSerializer.Deserialize(stream, typeof(T), _context);
                return System.Text.Json.JsonSerializer.Deserialize<T>(stream, _options);
            }
        }

        public string SerializeToString<T>(T value)
        {
            lock (_lock)
            {
                if (_context != null)
                    return System.Text.Json.JsonSerializer.Serialize(value, typeof(T), _context);
                return System.Text.Json.JsonSerializer.Serialize(value, _options);
            }
        }

        public T? DeserializeFromString<T>(string json)
        {
            lock (_lock)
            {
                if (_context != null)
                    return (T?)System.Text.Json.JsonSerializer.Deserialize(json, typeof(T), _context);
                return System.Text.Json.JsonSerializer.Deserialize<T>(json, _options);
            }
        }

        public async ValueTask<T?> DeserializeFromStringAsync<T>(string json, CancellationToken cancellationToken = default)
        {
            if (_context != null)
                return (T?)System.Text.Json.JsonSerializer.Deserialize(json, typeof(T), _context);

            using var doc = await JsonDocument.ParseAsync(
                new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json)),
                cancellationToken: cancellationToken);

            return System.Text.Json.JsonSerializer.Deserialize<T>(doc.RootElement.GetRawText(), _options);
        }

        public ValueTask<string> SerializeToStringAsync<T>(T value, CancellationToken cancellationToken = default)
        {
            var result = SerializeToString(value);
            return new ValueTask<string>(result);
        }
    }

}
