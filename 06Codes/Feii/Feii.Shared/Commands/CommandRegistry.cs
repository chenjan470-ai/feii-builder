namespace Feii.Shared.Commands
{
    /// <summary>
    /// 命令注册表，管理命令的注册、查询和别名映射。
    /// 支持多名称映射（一个命令可有多个别名），参考 AutoCAD 命令别名系统和 Rhino 命令缩写机制。
    /// </summary>
    public class CommandRegistry : ICommandRegistry
    {
        private readonly Dictionary<string, ICommand> _commands = new();
        /// <summary>别名→命令名映射（键统一为小写，实现大小写不敏感查询）</summary>
        private readonly Dictionary<string, string> _aliases = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>命令名→别名列表的反向映射（用于 GetAliasesForCommand）</summary>
        private readonly Dictionary<string, List<string>> _commandToAliases = new(StringComparer.OrdinalIgnoreCase);
        private readonly object _lock = new();

        public event EventHandler<CommandRegisteredEventArgs>? CommandRegistered;
        public event EventHandler<CommandRegisteredEventArgs>? CommandUnregistered;

        public void Register(ICommand command)
        {
            lock (_lock)
            {
                _commands[command.Name] = command;
            }
            CommandRegistered?.Invoke(this, new CommandRegisteredEventArgs(command.Name));
        }

        public void Unregister(string commandName)
        {
            bool removed;
            lock (_lock)
            {
                removed = _commands.Remove(commandName);
                if (removed && _commandToAliases.TryGetValue(commandName, out var aliases))
                {
                    // N-T4修复：在单个 lock 块内同步删除命令和关联别名，消除竞态条件
                    foreach (var alias in aliases)
                    {
                        _aliases.Remove(alias);
                    }
                    _commandToAliases.Remove(commandName);
                }
            }

            if (removed)
                CommandUnregistered?.Invoke(this, new CommandRegisteredEventArgs(commandName));
        }

        public ICommand? GetCommand(string commandName)
        {
            return GetCommand(commandName, CommandExecutionMode.Interactive);
        }

        /// <summary>
        /// 根据执行模式获取命令
        /// </summary>
        /// <param name="commandName">命令名或别名</param>
        /// <param name="mode">执行模式</param>
        /// <returns>支持当前执行模式的命令，否则返回null</returns>
        public ICommand? GetCommand(string commandName, CommandExecutionMode mode)
        {
            lock (_lock)
            {
                // 尝试直接查找
                if (_commands.TryGetValue(commandName, out var command))
                {
                    // 检查命令是否支持当前执行模式
                    if (CanExecuteInMode(command, mode))
                        return command;
                }

                // 尝试别名解析
                var resolvedName = ResolveAliasInternal(commandName);
                if (_commands.TryGetValue(resolvedName, out var resolvedCommand))
                {
                    if (CanExecuteInMode(resolvedCommand, mode))
                        return resolvedCommand;
                }

                // 尝试查找 "_" 前缀命令（如"Box" → "_Box"，借鉴Rhino命令命名规范）
                var underscoreName = "_" + commandName;
                if (_commands.TryGetValue(underscoreName, out var interactiveCommand))
                {
                    if (mode == CommandExecutionMode.Interactive && CanExecuteInMode(interactiveCommand, mode))
                        return interactiveCommand;
                }

                return null;
            }
        }

        /// <summary>
        /// 检查命令是否支持指定的执行模式
        /// </summary>
        /// <param name="command">命令实例</param>
        /// <param name="mode">执行模式</param>
        /// <returns>支持返回true，否则返回false</returns>
        public static bool CanExecuteInMode(ICommand command, CommandExecutionMode mode)
        {
            var flags = command.Flags;
            // ★ [2026-06-24修复] 没有特定模式标志的命令可以在所有模式下执行
            // 修复前：交互模式下只允许有Interactive标志的命令，导致EditUndo等非交互命令无法执行
            // 修复后：只有明确标记了特定模式的命令才受限制，未标记的命令可在所有模式下执行
            return mode switch
            {
                CommandExecutionMode.Interactive => (flags & CommandFlag.Interactive) != 0 || (flags & (CommandFlag.Parameterized | CommandFlag.Scripted)) == 0,
                CommandExecutionMode.Parameterized => (flags & CommandFlag.Parameterized) != 0 || (flags & (CommandFlag.Interactive | CommandFlag.Scripted)) == 0,
                CommandExecutionMode.Scripted => (flags & CommandFlag.Scripted) != 0 || (flags & (CommandFlag.Interactive | CommandFlag.Parameterized)) == 0,
                _ => true
            };
        }

        public IReadOnlyList<ICommand> GetCommandsByCategory(string category)
        {
            lock (_lock)
            {
                return _commands.Values
                    .Where(c => c.Category == category)
                    .ToList();
            }
        }

        public IEnumerable<ICommand> GetCommandsByGroup(string group)
        {
            lock (_lock)
            {
                return _commands.Values
                    .Where(c => c.Category == group || (c is CommandBase cb && cb.Group == group))
                    .ToList();
            }
        }

        public IReadOnlyList<ICommand> GetAllCommands()
        {
            lock (_lock)
            {
                return _commands.Values.ToList();
            }
        }

        /// <summary>
        /// 精确匹配命令是否存在（不解析别名）。
        /// </summary>
        /// <param name="commandName">命令注册名</param>
        /// <returns>存在返回 true</returns>
        public bool ContainsExact(string commandName)
        {
            lock (_lock)
            {
                return _commands.ContainsKey(commandName);
            }
        }

        /// <summary>
        /// 判断命令是否存在（先解析别名再匹配）。
        /// </summary>
        /// <param name="commandName">命令名或别名</param>
        /// <returns>存在返回 true</returns>
        public bool ContainsWithAlias(string commandName)
        {
            lock (_lock)
            {
                var resolvedName = ResolveAliasInternal(commandName);
                return _commands.ContainsKey(resolvedName);
            }
        }

        public void RegisterAlias(string alias, string commandName)
        {
            if (string.IsNullOrWhiteSpace(alias) || string.IsNullOrWhiteSpace(commandName))
                return;

            lock (_lock)
            {
                _aliases[alias] = commandName;

                if (!_commandToAliases.TryGetValue(commandName, out var aliasList))
                {
                    aliasList = [];
                    _commandToAliases[commandName] = aliasList;
                }

                if (!aliasList.Contains(alias, StringComparer.OrdinalIgnoreCase))
                    aliasList.Add(alias);
            }
        }

        public string ResolveAlias(string commandName)
        {
            lock (_lock)
            {
                return ResolveAliasInternal(commandName);
            }
        }

        /// <summary>
        /// 获取指定命令的所有已注册别名。
        /// </summary>
        /// <param name="commandName">命令名</param>
        /// <returns>别名列表，无别名时返回空列表</returns>
        public IReadOnlyList<string> GetAliasesForCommand(string commandName)
        {
            lock (_lock)
            {
                return _commandToAliases.TryGetValue(commandName, out var aliases)
                    ? [.. aliases]
                    : [];
            }
        }

        /// <summary>
        /// 获取所有别名到命令名的映射。
        /// </summary>
        /// <returns>别名到命令名的只读字典</returns>
        public IReadOnlyDictionary<string, string> GetAllAliases()
        {
            lock (_lock)
            {
                return new Dictionary<string, string>(_aliases, StringComparer.OrdinalIgnoreCase);
            }
        }

        private string ResolveAliasInternal(string commandName)
        {
            if (_aliases.TryGetValue(commandName, out var resolved))
                return resolved;
            return commandName;
        }
    }
}
