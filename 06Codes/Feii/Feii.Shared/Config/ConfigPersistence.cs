using System.Text.Json;

namespace Feii.Shared.Config
{

    /// <summary>
    /// 配置持久化实现类，使用 System.Text.Json 源生成模式进行 JSON 序列化/反序列化，线程安全
    /// </summary>
    public class ConfigPersistence : IConfigPersistence
    {
        /// <summary>
        /// 源生成JSON序列化选项，使用ConfigJsonContext提供AOT兼容的类型信息
        /// </summary>
        private static readonly JsonSerializerOptions s_jsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            TypeInfoResolver = ConfigJsonContext.Default
        };

        private readonly object _lock = new();

        public void Save(string filePath, IReadOnlyDictionary<string, ConfigSection> sections)
        {
            lock (_lock)
            {
                var dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var data = new Dictionary<string, Dictionary<string, object>>();
                foreach (var kvp in sections)
                {
                    data[kvp.Key] = kvp.Value.GetRawValues();
                }

                var json = JsonSerializer.Serialize(data, s_jsonOptions);
                File.WriteAllText(filePath, json);
            }
        }

        public async Task SaveAsync(string filePath, IReadOnlyDictionary<string, ConfigSection> sections, CancellationToken cancellationToken = default)
        {
            var data = new Dictionary<string, Dictionary<string, object>>();
            foreach (var kvp in sections)
            {
                data[kvp.Key] = kvp.Value.GetRawValues();
            }

            string json;
            lock (_lock)
            {
                json = JsonSerializer.Serialize(data, s_jsonOptions);
            }

            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            await File.WriteAllTextAsync(filePath, json, cancellationToken).ConfigureAwait(false);
        }

        public IReadOnlyDictionary<string, ConfigSection> Load(string filePath)
        {
            lock (_lock)
            {
                if (!File.Exists(filePath))
                {
                    return new Dictionary<string, ConfigSection>();
                }

                var json = File.ReadAllText(filePath);
                return DeserializeSections(json);
            }
        }

        public async Task<IReadOnlyDictionary<string, ConfigSection>> LoadAsync(string filePath, CancellationToken cancellationToken = default)
        {
            if (!File.Exists(filePath))
            {
                return new Dictionary<string, ConfigSection>();
            }

            var json = await File.ReadAllTextAsync(filePath, cancellationToken).ConfigureAwait(false);

            lock (_lock)
            {
                return DeserializeSections(json);
            }
        }

        private static IReadOnlyDictionary<string, ConfigSection> DeserializeSections(string json)
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, JsonElement>>>(json, s_jsonOptions);
            if (data is null)
            {
                return new Dictionary<string, ConfigSection>();
            }

            var sections = new Dictionary<string, ConfigSection>();
            foreach (var kvp in data)
            {
                var section = new ConfigSection(kvp.Key);
                var values = new Dictionary<string, object>();
                foreach (var item in kvp.Value)
                {
                    values[item.Key] = ConvertJsonElement(item.Value);
                }
                section.LoadValues(values);
                sections[kvp.Key] = section;
            }
            return sections;
        }

        private static object ConvertJsonElement(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString()!,
                JsonValueKind.Number => element.TryGetInt64(out var l) ? l : element.GetDouble(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null!,
                _ => element.GetRawText()
            };
        }
    }

}
