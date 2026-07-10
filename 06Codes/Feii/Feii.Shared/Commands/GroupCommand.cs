namespace Feii.Shared.Commands
{
    /// <summary>
    /// 命令组合模式实现，将多个命令组合为单个原子操作
    /// <para>参考 GoF Composite 模式和 WPF ICommand 组合机制</para>
    /// <para>执行顺序：按添加顺序依次执行所有子命令</para>
    /// <para>撤销顺序：按添加顺序逆序撤销所有子命令（与 GroupUndoAction 一致）</para>
    /// <para>与 GroupUndoAction 的区别：GroupCommand 是命令层组合（ICommand），GroupUndoAction 是撤销层组合（IUndoAction）</para>
    /// </summary>
    public class GroupCommand : CommandBase
    {
        private readonly List<ICommand> _commands = [];
        private readonly string _name;
        private readonly string _displayName;
        private readonly object _lock = new();

        /// <summary>子命令数量</summary>
        public int Count
        {
            get
            {
                lock (_lock) { return _commands.Count; }
            }
        }

        /// <summary>子命令只读列表</summary>
        public IReadOnlyList<ICommand> Commands
        {
            get
            {
                lock (_lock) { return _commands.AsReadOnly(); }
            }
        }

        public override string Name => _name;
        public override string DisplayName => _displayName;
        public override CommandFlag Flags => ComputeFlags();
        public override RunMode RunMode => RunMode.Once;
        public override CommandChangeType ChangeType => ComputeChangeType();

        /// <summary>
        /// 创建命令组
        /// </summary>
        /// <param name="name">命令组名称</param>
        /// <param name="displayName">显示名称，为空时使用 name</param>
        public GroupCommand(string name, string? displayName = null)
        {
            _name = name ?? throw new ArgumentNullException(nameof(name));
            _displayName = displayName ?? name;
        }

        /// <summary>
        /// 添加子命令
        /// </summary>
        /// <param name="command">要添加的命令</param>
        /// <exception cref="ArgumentNullException">command 为 null</exception>
        public void Add(ICommand command)
        {
            ArgumentNullException.ThrowIfNull(command);
            lock (_lock) { _commands.Add(command); }
        }

        /// <summary>
        /// 移除子命令
        /// </summary>
        /// <param name="command">要移除的命令</param>
        /// <returns>是否成功移除</returns>
        public bool Remove(ICommand command)
        {
            if (command is null) return false;
            lock (_lock) { return _commands.Remove(command); }
        }

        /// <summary>
        /// 清空所有子命令
        /// </summary>
        public void Clear()
        {
            lock (_lock) { _commands.Clear(); }
        }

        /// <summary>
        /// 获取子命令枚举器
        /// </summary>
        public IEnumerator<ICommand> GetEnumerator()
        {
            IReadOnlyList<ICommand> snapshot;
            lock (_lock) { snapshot = _commands.AsReadOnly(); }
            return snapshot.GetEnumerator();
        }

        protected override CommandResult ExecuteCore(ICommandContext context)
        {
            IReadOnlyList<ICommand> snapshot;
            lock (_lock) { snapshot = [.. _commands]; }

            if (snapshot.Count == 0)
                return CommandResult.Success($"GroupCommand '{Name}' executed with no sub-commands");

            var executedIndices = new List<int>();
            for (var i = 0; i < snapshot.Count; i++)
            {
                var cmd = snapshot[i];
                if (!cmd.CanExecute(context))
                {
                    // 回滚已执行的命令
                    RollbackExecuted(snapshot, executedIndices, context);
                    return CommandResult.Failure("GROUP_COMMAND_CANNOT_EXECUTE",
                        $"Sub-command '{cmd.Name}' at index {i} cannot be executed in current context");
                }

                var result = cmd.Execute(context);
                if (result.IsFailed)
                {
                    // 回滚已执行的命令
                    RollbackExecuted(snapshot, executedIndices, context);
                    return CommandResult.Failure("GROUP_COMMAND_EXECUTION_FAILED",
                        $"Sub-command '{cmd.Name}' at index {i} failed: {result.Message}");
                }

                executedIndices.Add(i);
            }

            return CommandResult.Success($"GroupCommand '{Name}' executed {snapshot.Count} sub-commands");
        }

        protected override async Task<CommandResult> ExecuteCoreAsync(ICommandContext context, CancellationToken cancellationToken)
        {
            IReadOnlyList<ICommand> snapshot;
            lock (_lock) { snapshot = [.. _commands]; }

            if (snapshot.Count == 0)
                return CommandResult.Success($"GroupCommand '{Name}' executed with no sub-commands");

            var executedIndices = new List<int>();
            for (var i = 0; i < snapshot.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var cmd = snapshot[i];
                if (!cmd.CanExecute(context))
                {
                    RollbackExecuted(snapshot, executedIndices, context);
                    return CommandResult.Failure("GROUP_COMMAND_CANNOT_EXECUTE",
                        $"Sub-command '{cmd.Name}' at index {i} cannot be executed in current context");
                }

                var result = await cmd.ExecuteAsync(context, cancellationToken);
                if (result.IsFailed)
                {
                    RollbackExecuted(snapshot, executedIndices, context);
                    return CommandResult.Failure("GROUP_COMMAND_EXECUTION_FAILED",
                        $"Sub-command '{cmd.Name}' at index {i} failed: {result.Message}");
                }

                executedIndices.Add(i);
            }

            return CommandResult.Success($"GroupCommand '{Name}' executed {snapshot.Count} sub-commands");
        }

        protected override void UndoCore(ICommandContext context)
        {
            IReadOnlyList<ICommand> snapshot;
            lock (_lock) { snapshot = [.. _commands]; }

            // 逆序撤销，与 GroupUndoAction 一致
            for (var i = snapshot.Count - 1; i >= 0; i--)
            {
                var cmd = snapshot[i];
                if (cmd.CanUndo)
                {
                    cmd.Undo(context);
                }
            }
        }

        protected override bool CanExecuteCore(ICommandContext context)
        {
            IReadOnlyList<ICommand> snapshot;
            lock (_lock) { snapshot = [.. _commands]; }

            foreach (var cmd in snapshot)
            {
                if (!cmd.CanExecute(context))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// 回滚已执行的子命令（逆序撤销）
        /// </summary>
        private static void RollbackExecuted(IReadOnlyList<ICommand> commands, List<int> executedIndices, ICommandContext context)
        {
            for (var j = executedIndices.Count - 1; j >= 0; j--)
            {
                var idx = executedIndices[j];
                var cmd = commands[idx];
                if (cmd.CanUndo)
                {
                    cmd.Undo(context);
                }
            }
        }

        /// <summary>
        /// 计算组合标志：任意子命令可撤销则组合可撤销，所有子命令可记录则组合可记录
        /// </summary>
        private CommandFlag ComputeFlags()
        {
            IReadOnlyList<ICommand> snapshot;
            lock (_lock) { snapshot = [.. _commands]; }

            if (snapshot.Count == 0)
                return CommandFlag.None;

            var flags = CommandFlag.Recordable | CommandFlag.Repeatable;
            foreach (var cmd in snapshot)
            {
                if (cmd.Flags.HasFlag(CommandFlag.Undoable))
                    flags |= CommandFlag.Undoable;
                if (cmd.Flags.HasFlag(CommandFlag.Redoable))
                    flags |= CommandFlag.Redoable;
                if (!cmd.Flags.HasFlag(CommandFlag.Recordable))
                    flags &= ~CommandFlag.Recordable;
                if (!cmd.Flags.HasFlag(CommandFlag.Repeatable))
                    flags &= ~CommandFlag.Repeatable;
            }

            return flags;
        }

        /// <summary>
        /// 计算组合变更类型：合并所有子命令的变更类型
        /// </summary>
        private CommandChangeType ComputeChangeType()
        {
            IReadOnlyList<ICommand> snapshot;
            lock (_lock) { snapshot = [.. _commands]; }

            var changeType = CommandChangeType.NoTransaction;
            foreach (var cmd in snapshot)
            {
                changeType |= cmd.ChangeType;
            }

            return changeType;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                IReadOnlyList<ICommand> snapshot;
                lock (_lock) { snapshot = [.. _commands]; }

                foreach (var cmd in snapshot)
                {
                    cmd.Dispose();
                }

                _commands.Clear();
            }

            base.Dispose(disposing);
        }
    }
}
