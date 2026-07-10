using System.Text.Json;

namespace Feii.Shared.Config
{

    /// <summary>
    /// 配置持久化接口
    /// </summary>
    public interface IConfigPersistence
    {
        void Save(string filePath, IReadOnlyDictionary<string, ConfigSection> sections);
        Task SaveAsync(string filePath, IReadOnlyDictionary<string, ConfigSection> sections, CancellationToken cancellationToken = default);
        IReadOnlyDictionary<string, ConfigSection> Load(string filePath);
        Task<IReadOnlyDictionary<string, ConfigSection>> LoadAsync(string filePath, CancellationToken cancellationToken = default);
    }

}
