namespace Feii.Shared.Commands
{
    public interface ICommandContext
    {
        string CommandId { get; }

        string CommandName { get; }

        /// <summary>
        /// 用户输入的原始命令名（如"Arc"）
        /// <para>参考Godot display_name机制，历史显示用户输入而非解析后的命令名</para>
        /// </summary>
        string OriginalInput { get; }

        DateTime ExecutedAt { get; }

        RunMode Mode { get; }

        CancellationToken CancellationToken { get; }

        IReadOnlyDictionary<string, object> Parameters { get; }

        T? GetParameter<T>(string key);

        void SetParameter(string key, object value);

        bool HasParameter(string key);

        T? GetService<T>();

        object? GetService(Type serviceType);

        /// <summary>
        /// 注册服务到上下文，供命令执行期间通过 <see cref="GetService{T}"/> 获取。
        /// </summary>
        /// <typeparam name="T">服务类型</typeparam>
        /// <param name="service">服务实例</param>
        void RegisterService<T>(T service) where T : notnull;

        /// <summary>
        /// 注册服务到上下文，供命令执行期间通过 <see cref="GetService(Type)"/> 获取。
        /// </summary>
        /// <param name="serviceType">服务类型</param>
        /// <param name="service">服务实例</param>
        void RegisterService(Type serviceType, object service);
    }
}
