namespace Feii.Shared.Serialization
{

    /// <summary>
    /// JSON 序列化接口，扩展字符串形式的序列化与异步操作
    /// </summary>
    public interface IJsonSerializer : ISerializer
    {
        /// <summary>
        /// 将对象序列化为 JSON 字符串
        /// </summary>
        string SerializeToString<T>(T value);

        /// <summary>
        /// 将 JSON 字符串反序列化为对象
        /// </summary>
        T? DeserializeFromString<T>(string json);

        /// <summary>
        /// 异步将 JSON 字符串反序列化为对象
        /// </summary>
        ValueTask<T?> DeserializeFromStringAsync<T>(string json, CancellationToken cancellationToken = default);

        /// <summary>
        /// 异步将对象序列化为 JSON 字符串
        /// </summary>
        ValueTask<string> SerializeToStringAsync<T>(T value, CancellationToken cancellationToken = default);
    }

}
