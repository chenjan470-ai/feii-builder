namespace Feii.Shared.Serialization
{

    /// <summary>
    /// 序列化抽象接口，定义二进制序列化与反序列化的基础契约
    /// </summary>
    public interface ISerializer
    {
        /// <summary>
        /// 序列化格式名称
        /// </summary>
        string FormatName { get; }

        /// <summary>
        /// 将对象序列化为字节数组
        /// </summary>
        byte[] Serialize<T>(T value);

        /// <summary>
        /// 将字节数组反序列化为对象
        /// </summary>
        T? Deserialize<T>(byte[] data);

        /// <summary>
        /// 将对象序列化到流
        /// </summary>
        void SerializeToStream<T>(T value, Stream stream);

        /// <summary>
        /// 从流反序列化为对象
        /// </summary>
        T? DeserializeFromStream<T>(Stream stream);
    }

}
