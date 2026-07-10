using System.Text.Json;
using System.Text.Json.Serialization;

namespace Feii.Shared.Config
{
    /// <summary>
    /// 配置JSON序列化源生成上下文
    /// 为所有配置持久化涉及的类型提供AOT兼容的类型信息
    /// </summary>
    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        WriteIndented = true,
        GenerationMode = JsonSourceGenerationMode.Default)]
    [JsonSerializable(typeof(Dictionary<string, Dictionary<string, JsonElement>>))]
    [JsonSerializable(typeof(Dictionary<string, Dictionary<string, object>>))]
    [JsonSerializable(typeof(ConfigSection))]
    /// <summary>
    /// ★ [P1-2修复] 注册基础数值类型（修复JSON序列化失败）
    /// <para>注意：几何类型不能在此注册（架构约束：Shared层不能依赖Core层）</para>
    /// </summary>
    [JsonSerializable(typeof(double))]
    [JsonSerializable(typeof(float))]
    [JsonSerializable(typeof(long))]
    [JsonSerializable(typeof(int))]
    [JsonSerializable(typeof(bool))]
    [JsonSerializable(typeof(string))]
    internal partial class ConfigJsonContext : JsonSerializerContext
    {
    }
}
