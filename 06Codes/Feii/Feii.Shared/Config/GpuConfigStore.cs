using System.Text.Json;
using Feii.Shared.Logging;

namespace Feii.Shared.Config
{
    /// <summary>
    /// GPU 配置统一存储（gpu.json 单一真相源）
    /// <para>★ [2026-07-05新增] P1-7: 修复前 UI.Gpu 写入 %AppData%\Feii\gpu.json (BackendSelectionRecord)，</para>
    /// <para>Core.Gpu 读取 AppContext.BaseDirectory\gpu.json (PerformanceThresholds)，路径不一致且 Schema 不兼容。</para>
    /// <para>现统一为 %AppData%\Feii\gpu.json 单一文件，分两个 section 存储：</para>
    /// <para>• "backendSelection": 后端选择记录（含硬件标识，用于检测 GPU 更换）</para>
    /// <para>• "performance": 性能阈值配置（控制 GPU 加速启用时机）</para>
    /// <para>• "userSettings": 用户偏好设置（PreferredBackend 等）</para>
    /// <para>线程安全：所有读写操作通过 _lock 串行化。</para>
    /// <para>容错：文件不存在/解析失败时返回默认值，不抛异常。</para>
    /// </summary>
    public static class GpuConfigStore
    {
        private static readonly ILogger _logger = LoggerFactory.GetStaticLogger("GpuConfigStore");
        private static readonly Lock _lock = new();

        /// <summary>统一配置文件路径：%AppData%\Feii\gpu.json</summary>
        public static readonly string ConfigFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Feii", "gpu.json");

        /// <summary>JSON 序列化选项（CamelCase 命名，缩进格式）</summary>
        private static readonly JsonSerializerOptions s_jsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        /// <summary>Section 名称常量</summary>
        public static class Sections
        {
            public const string BackendSelection = "backendSelection";
            public const string Performance = "performance";
            public const string UserSettings = "userSettings";
        }

        /// <summary>
        /// 读取指定 section 的数据
        /// <para>如果文件不存在、section 缺失或解析失败，返回 default(T)。</para>
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="sectionName">section 名称（如 "performance"）</param>
        /// <returns>反序列化的数据，或 default(T)</returns>
        public static T? ReadSection<T>(string sectionName) where T : class
        {
            lock (_lock)
            {
                try
                {
                    if (!File.Exists(ConfigFilePath))
                        return null;

                    string json = File.ReadAllText(ConfigFilePath);
                    using var doc = JsonDocument.Parse(json);

                    if (doc.RootElement.TryGetProperty(sectionName, out var sectionElement))
                    {
                        return JsonSerializer.Deserialize<T>(sectionElement.GetRawText(), s_jsonOptions);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarn($"读取 GPU 配置 section '{sectionName}' 失败: {ex.Message}");
                }
                return null;
            }
        }

        /// <summary>
        /// 写入指定 section 的数据（保留其他 section）
        /// <para>如果文件不存在则创建，存在则合并更新指定 section。</para>
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="sectionName">section 名称</param>
        /// <param name="data">要写入的数据</param>
        public static void WriteSection<T>(string sectionName, T data) where T : class
        {
            lock (_lock)
            {
                try
                {
                    var dir = Path.GetDirectoryName(ConfigFilePath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);

                    // 读取现有配置（如果存在）
                    Dictionary<string, object> configData = new();
                    if (File.Exists(ConfigFilePath))
                    {
                        try
                        {
                            string existingJson = File.ReadAllText(ConfigFilePath);
                            var existing = JsonSerializer.Deserialize<Dictionary<string, object>>(existingJson, s_jsonOptions);
                            if (existing != null)
                                configData = existing;
                        }
                        catch
                        {
                            // 文件损坏则覆盖
                            _logger.LogWarn($"现有 gpu.json 解析失败，将覆盖写入");
                        }
                    }

                    // 更新指定 section
                    configData[sectionName] = data!;

                    // 写入文件
                    string json = JsonSerializer.Serialize(configData, s_jsonOptions);
                    File.WriteAllText(ConfigFilePath, json);
                }
                catch (Exception ex)
                {
                    _logger.LogWarn($"写入 GPU 配置 section '{sectionName}' 失败: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 读取后端选择记录 section
        /// </summary>
        /// <returns>后端选择记录，或 null</returns>
        public static BackendSelectionConfigData? LoadBackendSelection()
            => ReadSection<BackendSelectionConfigData>(Sections.BackendSelection);

        /// <summary>
        /// 写入后端选择记录 section
        /// </summary>
        /// <param name="data">后端选择记录</param>
        public static void SaveBackendSelection(BackendSelectionConfigData data)
            => WriteSection(Sections.BackendSelection, data);

        /// <summary>
        /// 读取用户偏好设置 section
        /// </summary>
        /// <returns>用户偏好设置，或 null</returns>
        public static GpuUserSettingsData? LoadUserSettings()
            => ReadSection<GpuUserSettingsData>(Sections.UserSettings);

        /// <summary>
        /// 写入用户偏好设置 section
        /// </summary>
        /// <param name="settings">用户偏好设置</param>
        public static void SaveUserSettings(GpuUserSettingsData settings)
            => WriteSection(Sections.UserSettings, settings);
    }

    /// <summary>
    /// 后端选择记录配置数据（持久化用）
    /// <para>★ [2026-07-05新增] P1-7: 替代原 BackendSelectionRecord，</para>
    /// <para>新增 DeviceId/VendorId/DeviceName 硬件标识字段，用于检测 GPU 更换。</para>
    /// <para>放在 Feii.Shared 层，避免 Core.Gpu 反向依赖 UI.Gpu。</para>
    /// </summary>
    public sealed class BackendSelectionConfigData
    {
        /// <summary>当前激活的后端（字符串形式，避免枚举序列化兼容性问题）</summary>
        public string CurrentBackend { get; set; } = "";

        /// <summary>后端选择原因</summary>
        public string BackendSelectionReason { get; set; } = "";

        /// <summary>降级历史（按尝试顺序）</summary>
        public List<string> FallbackHistory { get; set; } = [];

        /// <summary>选择时间（UTC）</summary>
        public DateTime SelectedAt { get; set; } = DateTime.UtcNow;

        /// <summary>GPU 设备 ID（用于检测 GPU 更换）</summary>
        public uint? DeviceId { get; set; }

        /// <summary>GPU 厂商 ID（用于检测 GPU 更换）</summary>
        public uint? VendorId { get; set; }

        /// <summary>GPU 设备名称（用于检测 GPU 更换）</summary>
        public string? DeviceName { get; set; }

        /// <summary>是否发生降级</summary>
        public bool HasFallback => FallbackHistory.Count > 0;

        /// <summary>降级次数</summary>
        public int FallbackCount => FallbackHistory.Count;
    }

    /// <summary>
    /// GPU 用户偏好设置（持久化用）
    /// <para>★ [2026-07-05新增] P1-8: 替代 GpuSettingsPage 和 GpuSettings 的重复定义，</para>
    /// <para>统一用户偏好持久化路径，避免 4 处 PreferredBackend 定义不一致。</para>
    /// </summary>
    public sealed class GpuUserSettingsData
    {
        /// <summary>首选后端（字符串形式，避免枚举序列化兼容性问题）</summary>
        public string PreferredBackend { get; set; } = "Vulkan";

        /// <summary>是否启用 VSync</summary>
        public bool EnableVSync { get; set; } = true;

        /// <summary>抗锯齿模式</summary>
        public string Antialiasing { get; set; } = "MSAA4x";

        /// <summary>是否启用硬件加速</summary>
        public bool UseHardwareAcceleration { get; set; } = true;

        /// <summary>是否启用 GPU 验证层</summary>
        public bool EnableGpuValidation { get; set; }

        /// <summary>最大纹理尺寸</summary>
        public int MaxTextureSize { get; set; } = 4096;

        /// <summary>各向异性过滤级别</summary>
        public int AnisotropicFilterLevel { get; set; } = 8;
    }
}
