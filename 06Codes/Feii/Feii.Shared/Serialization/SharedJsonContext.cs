using System.Text.Json.Serialization;

namespace Feii.Shared.Serialization
{

    /// <summary>
    /// Feii.Shared 层公共 JSON 源生成上下文，为已知类型提供 AOT 友好的序列化支持
    /// </summary>
    [JsonSerializable(typeof(Feii.Shared.Errors.Error))]
    [JsonSerializable(typeof(Feii.Shared.Errors.ErrorSeverity))]
    [JsonSerializable(typeof(Feii.Shared.Config.IndustryDomain))]
    [JsonSerializable(typeof(Feii.Shared.Config.TerminalType))]
    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
    public partial class SharedJsonContext : JsonSerializerContext
    {
    }

}
