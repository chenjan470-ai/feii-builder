using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Feii.Shared.Config
{

    /// <summary>
    /// JSONC（JSON with Comments）格式支持与 _comment 字段注释管理
    /// <para>
    /// 提供两种注释保留机制：
    /// 1. JSONC 格式：支持 // 单行注释和 /* */ 多行注释，读取时剥离注释后解析为标准 JSON
    /// 2. _comment 字段：在 JSON 对象中嵌入 "_comment" 键值对，读写周期中自动保留
    /// </para>
    /// </summary>
    public class ConfigCommentSupport
    {
        private static readonly JsonSerializerOptions s_jsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>默认注释字段名</summary>
        private const string CommentFieldName = "_comment";

        /// <summary>
        /// 获取或设置是否在读写周期中保留注释
        /// </summary>
        public bool PreserveComments { get; set; } = true;

        /// <summary>
        /// 读取 JSONC 文件，自动剥离注释后解析为 JSON 数据
        /// </summary>
        /// <param name="filePath">JSONC 文件路径</param>
        /// <returns>解析后的 JSON 数据字典</returns>
        /// <exception cref="ArgumentNullException">filePath 为 null</exception>
        /// <exception cref="FileNotFoundException">文件不存在</exception>
        /// <exception cref="JsonException">JSON 解析失败</exception>
        public static Dictionary<string, object> ReadJsonc(string filePath)
        {
            ArgumentNullException.ThrowIfNull(filePath);

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"JSONC 文件不存在：{filePath}", filePath);
            }

            var jsoncContent = File.ReadAllText(filePath);
            var jsonContent = StripComments(jsoncContent);
            return ParseJsonToDictionary(jsonContent);
        }

        /// <summary>
        /// 异步读取 JSONC 文件，自动剥离注释后解析为 JSON 数据
        /// </summary>
        /// <param name="filePath">JSONC 文件路径</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>解析后的 JSON 数据字典</returns>
        /// <exception cref="ArgumentNullException">filePath 为 null</exception>
        /// <exception cref="FileNotFoundException">文件不存在</exception>
        /// <exception cref="JsonException">JSON 解析失败</exception>
        public static async Task<Dictionary<string, object>> ReadJsoncAsync(string filePath, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(filePath);

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"JSONC 文件不存在：{filePath}", filePath);
            }

            var jsoncContent = await File.ReadAllTextAsync(filePath, cancellationToken).ConfigureAwait(false);
            var jsonContent = StripComments(jsoncContent);
            return ParseJsonToDictionary(jsonContent);
        }

        /// <summary>
        /// 将数据写入 JSONC 文件，支持附加注释
        /// </summary>
        /// <param name="filePath">目标文件路径</param>
        /// <param name="data">要写入的 JSON 数据</param>
        /// <param name="comments">注释映射，键为 JSON 路径，值为注释内容</param>
        /// <exception cref="ArgumentNullException">filePath 或 data 为 null</exception>
        public void WriteJsonc(string filePath, Dictionary<string, object> data, IReadOnlyDictionary<string, string>? comments = null)
        {
            ArgumentNullException.ThrowIfNull(filePath);
            ArgumentNullException.ThrowIfNull(data);

            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            if (PreserveComments && comments is not null && comments.Count > 0)
            {
                var jsonContent = WriteWithComments(data, comments);
                File.WriteAllText(filePath, jsonContent);
            }
            else
            {
                var json = JsonSerializer.Serialize(data, s_jsonOptions);
                File.WriteAllText(filePath, json);
            }
        }

        /// <summary>
        /// 异步将数据写入 JSONC 文件，支持附加注释
        /// </summary>
        /// <param name="filePath">目标文件路径</param>
        /// <param name="data">要写入的 JSON 数据</param>
        /// <param name="comments">注释映射，键为 JSON 路径，值为注释内容</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <exception cref="ArgumentNullException">filePath 或 data 为 null</exception>
        public async Task WriteJsoncAsync(string filePath, Dictionary<string, object> data, IReadOnlyDictionary<string, string>? comments = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(filePath);
            ArgumentNullException.ThrowIfNull(data);

            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            if (PreserveComments && comments is not null && comments.Count > 0)
            {
                var jsonContent = WriteWithComments(data, comments);
                await File.WriteAllTextAsync(filePath, jsonContent, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                var json = JsonSerializer.Serialize(data, s_jsonOptions);
                await File.WriteAllTextAsync(filePath, json, cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// 剥离 JSONC 内容中的注释，返回纯净的 JSON 字符串
        /// <para>
        /// 支持 // 单行注释和 /* */ 多行注释，正确处理字符串内的注释标记
        /// </para>
        /// </summary>
        /// <param name="jsoncContent">JSONC 格式的内容</param>
        /// <returns>去除注释后的标准 JSON 字符串</returns>
        /// <exception cref="ArgumentNullException">jsoncContent 为 null</exception>
        public static string StripComments(string jsoncContent)
        {
            ArgumentNullException.ThrowIfNull(jsoncContent);

            var result = new StringBuilder(jsoncContent.Length);
            var i = 0;
            var length = jsoncContent.Length;

            while (i < length)
            {
                var current = jsoncContent[i];

                // 处理字符串字面量，跳过其中的注释标记
                if (current == '"')
                {
                    result.Append(current);
                    i++;
                    while (i < length)
                    {
                        var ch = jsoncContent[i];
                        result.Append(ch);

                        if (ch == '\\' && i + 1 < length)
                        {
                            i++;
                            result.Append(jsoncContent[i]);
                            i++;
                            continue;
                        }

                        if (ch == '"')
                        {
                            i++;
                            break;
                        }
                        i++;
                    }
                    continue;
                }

                // 处理单行注释 //
                if (current == '/' && i + 1 < length && jsoncContent[i + 1] == '/')
                {
                    // 跳过直到行尾
                    i += 2;
                    while (i < length && jsoncContent[i] != '\n')
                    {
                        i++;
                    }
                    continue;
                }

                // 处理多行注释 /* */
                if (current == '/' && i + 1 < length && jsoncContent[i + 1] == '*')
                {
                    i += 2;
                    while (i < length)
                    {
                        if (jsoncContent[i] == '*' && i + 1 < length && jsoncContent[i + 1] == '/')
                        {
                            i += 2;
                            break;
                        }
                        i++;
                    }
                    continue;
                }

                result.Append(current);
                i++;
            }

            return result.ToString();
        }

        /// <summary>
        /// 向 JSON 数据中添加 _comment 字段
        /// </summary>
        /// <param name="jsonData">原始 JSON 数据字典</param>
        /// <param name="commentMap">注释映射，键为 JSON 路径（如 "section.key"），值为注释内容</param>
        /// <returns>添加了 _comment 字段的新字典</returns>
        /// <exception cref="ArgumentNullException">jsonData 或 commentMap 为 null</exception>
        public static Dictionary<string, object> AddComments(Dictionary<string, object> jsonData, IReadOnlyDictionary<string, string> commentMap)
        {
            ArgumentNullException.ThrowIfNull(jsonData);
            ArgumentNullException.ThrowIfNull(commentMap);

            var result = new Dictionary<string, object>(jsonData);

            foreach (var kvp in commentMap)
            {
                var path = kvp.Key.Split('.');
                if (path.Length == 1)
                {
                    // 顶层键的注释
                    var commentKey = $"{path[0]}.{CommentFieldName}";
                    result[commentKey] = kvp.Value;
                }
                else if (path.Length == 2)
                {
                    // 嵌套键的注释：在父对象中添加 _comment 字段
                    if (result.TryGetValue(path[0], out var value) && value is Dictionary<string, object> nested)
                    {
                        nested[$"{path[1]}.{CommentFieldName}"] = kvp.Value;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 从 JSON 数据中提取所有 _comment 字段
        /// </summary>
        /// <param name="jsonData">包含 _comment 字段的 JSON 数据字典</param>
        /// <returns>注释映射，键为 JSON 路径，值为注释内容</returns>
        /// <exception cref="ArgumentNullException">jsonData 为 null</exception>
        public static Dictionary<string, string> ExtractComments(Dictionary<string, object> jsonData)
        {
            ArgumentNullException.ThrowIfNull(jsonData);

            var comments = new Dictionary<string, string>();
            ExtractCommentsRecursive(jsonData, string.Empty, comments);
            return comments;
        }

        /// <summary>
        /// 递归提取 _comment 字段
        /// </summary>
        /// <param name="data">当前层级的 JSON 数据</param>
        /// <param name="prefix">当前路径前缀</param>
        /// <param name="comments">注释收集字典</param>
        private static void ExtractCommentsRecursive(Dictionary<string, object> data, string prefix, Dictionary<string, string> comments)
        {
            foreach (var kvp in data)
            {
                if (kvp.Key.EndsWith($".{CommentFieldName}", StringComparison.Ordinal))
                {
                    // 提取注释对应的键名
                    var targetKey = kvp.Key[..^($".{CommentFieldName}".Length)];
                    var path = string.IsNullOrEmpty(prefix) ? targetKey : $"{prefix}.{targetKey}";
                    comments[path] = kvp.Value?.ToString() ?? string.Empty;
                }
                else if (kvp.Value is Dictionary<string, object> nested)
                {
                    var nestedPrefix = string.IsNullOrEmpty(prefix) ? kvp.Key : $"{prefix}.{kvp.Key}";
                    ExtractCommentsRecursive(nested, nestedPrefix, comments);
                }
            }
        }

        /// <summary>
        /// 将 JSON 字符串解析为数据字典
        /// </summary>
        /// <param name="jsonContent">标准 JSON 字符串</param>
        /// <returns>解析后的数据字典</returns>
        private static Dictionary<string, object> ParseJsonToDictionary(string jsonContent)
        {
            var node = JsonNode.Parse(jsonContent);
            if (node is not JsonObject jsonObj)
            {
                return [];
            }

            return JsonObjectToDictionary(jsonObj);
        }

        /// <summary>
        /// 将 JsonObject 递归转换为字典
        /// </summary>
        /// <param name="jsonObj">JSON 对象</param>
        /// <returns>数据字典</returns>
        private static Dictionary<string, object> JsonObjectToDictionary(JsonObject jsonObj)
        {
            var result = new Dictionary<string, object>();
            foreach (var kvp in jsonObj)
            {
                if (kvp.Value is null)
                {
                    result[kvp.Key] = null!;
                    continue;
                }

                result[kvp.Key] = ConvertJsonValue(kvp.Value);
            }
            return result;
        }

        /// <summary>
        /// 将 JsonNode 转换为运行时对象
        /// </summary>
        /// <param name="node">JSON 节点</param>
        /// <returns>转换后的对象</returns>
        private static object ConvertJsonValue(JsonNode node)
        {
            return node.GetValue<JsonElement>().ValueKind switch
            {
                JsonValueKind.String => node.GetValue<string>(),
                JsonValueKind.Number => node.GetValue<JsonElement>().TryGetInt64(out var l) ? l : node.GetValue<double>(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Object => JsonObjectToDictionary((JsonObject)node),
                JsonValueKind.Array => ConvertArray((JsonArray)node),
                _ => node.ToJsonString()
            };
        }

        /// <summary>
        /// 将 JsonArray 转换为列表
        /// </summary>
        /// <param name="array">JSON 数组</param>
        /// <returns>对象列表</returns>
        private static List<object> ConvertArray(JsonArray array)
        {
            var result = new List<object>(array.Count);
            foreach (var item in array)
            {
                if (item is null)
                {
                    result.Add(null!);
                }
                else
                {
                    result.Add(ConvertJsonValue(item));
                }
            }
            return result;
        }

        /// <summary>
        /// 将数据与注释合并写入，生成带注释的 JSONC 内容
        /// </summary>
        /// <param name="data">JSON 数据</param>
        /// <param name="comments">注释映射</param>
        /// <returns>带注释的 JSONC 内容</returns>
        private static string WriteWithComments(Dictionary<string, object> data, IReadOnlyDictionary<string, string> comments)
        {
            var json = JsonSerializer.Serialize(data, s_jsonOptions);
            var lines = json.Split('\n');
            var result = new StringBuilder(json.Length + comments.Count * 40);

            foreach (var line in lines)
            {
                var trimmedLine = line.TrimStart();

                // 检查当前行是否包含某个键，并查找对应的注释
                var commentAdded = false;
                foreach (var kvp in comments)
                {
                    var keyPattern = $"\"{kvp.Key}\"";
                    if (trimmedLine.StartsWith(keyPattern, StringComparison.Ordinal) ||
                        trimmedLine.Contains(keyPattern, StringComparison.Ordinal))
                    {
                        result.AppendLine($"  // {kvp.Value}");
                        result.Append(line);
                        commentAdded = true;
                        break;
                    }
                }

                if (!commentAdded)
                {
                    result.Append(line);
                }
            }

            return result.ToString();
        }
    }

}
