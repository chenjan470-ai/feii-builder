using System.Collections.ObjectModel;

namespace Feii.Shared.Commands
{
    public class CommandContext : ICommandContext
    {
        private readonly Dictionary<string, object> _parameters;
        private readonly ReadOnlyDictionary<string, object> _readOnlyParameters;
        private readonly object _lock = new();
        private readonly Dictionary<Type, object> _services = new();

        public string CommandId { get; }

        public string CommandName { get; }

        /// <summary>
        /// 用户输入的原始命令名（如"Arc"）
        /// <para>参考Godot display_name机制，历史显示用户输入而非解析后的命令名</para>
        /// </summary>
        public string OriginalInput { get; }

        public DateTime ExecutedAt { get; }

        public RunMode Mode { get; }

        public CancellationToken CancellationToken { get; }

        public IReadOnlyDictionary<string, object> Parameters
        {
            get
            {
                lock (_lock)
                {
                    return _readOnlyParameters;
                }
            }
        }

        public CommandContext(string commandId) : this(commandId, string.Empty, string.Empty, RunMode.Interactive, CancellationToken.None, null)
        {
        }

        public CommandContext(string commandId, IDictionary<string, object>? parameters) : this(commandId, string.Empty, string.Empty, RunMode.Interactive, CancellationToken.None, parameters)
        {
        }

        public CommandContext(string commandId, string commandName, RunMode mode, CancellationToken cancellationToken, IDictionary<string, object>? parameters = null)
            : this(commandId, commandName, commandName, mode, cancellationToken, parameters)
        {
        }

        /// <summary>
        /// 初始化命令上下文
        /// </summary>
        /// <param name="commandId">命令实例唯一标识</param>
        /// <param name="commandName">实际执行的命令名（如"_Arc"）</param>
        /// <param name="originalInput">用户输入的原始命令名（如"Arc"）</param>
        /// <param name="mode">执行模式</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <param name="parameters">参数字典</param>
        public CommandContext(string commandId, string commandName, string originalInput, RunMode mode, CancellationToken cancellationToken, IDictionary<string, object>? parameters = null)
        {
            CommandId = commandId;
            CommandName = commandName;
            OriginalInput = originalInput;
            Mode = mode;
            CancellationToken = cancellationToken;
            ExecutedAt = DateTime.UtcNow;
            _parameters = parameters != null ? new Dictionary<string, object>(parameters) : new Dictionary<string, object>();
            _readOnlyParameters = new ReadOnlyDictionary<string, object>(_parameters);
        }

        public T? GetParameter<T>(string key)
        {
            lock (_lock)
            {
                if (_parameters.TryGetValue(key, out var value) && value is T typed)
                    return typed;
                return default;
            }
        }

        public void SetParameter(string key, object value)
        {
            lock (_lock)
            {
                _parameters[key] = value;
            }
        }

        public bool HasParameter(string key)
        {
            lock (_lock)
            {
                return _parameters.ContainsKey(key);
            }
        }

        public T? GetService<T>()
        {
            lock (_lock)
            {
                if (_services.TryGetValue(typeof(T), out var service) && service is T typed)
                    return typed;
                return default;
            }
        }

        public object? GetService(Type serviceType)
        {
            lock (_lock)
            {
                return _services.TryGetValue(serviceType, out var service) ? service : null;
            }
        }

        public void RegisterService<T>(T service) where T : notnull
        {
            lock (_lock)
            {
                _services[typeof(T)] = service;
            }
        }

        public void RegisterService(Type serviceType, object service)
        {
            lock (_lock)
            {
                _services[serviceType] = service;
            }
        }
    }
}
