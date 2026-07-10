namespace Feii.Shared.Commands
{
    /// <summary>
    /// 命令基类（借鉴Rhino的Command机制）
    /// 所有命令都继承自此类
    /// </summary>
    public abstract class CommandBase : ICommand
    {
        /// <summary>
        /// 命令名称（默认为类名，可重写）
        /// ★ 借鉴Rhino的EnglishName机制
        /// </summary>
        public virtual string Name => GetType().Name;

        /// <summary>
        /// 命令显示名称（本地化名称）
        /// ★ 借鉴Rhino的LocalName机制
        /// </summary>
        public virtual string DisplayName => Name;

        /// <summary>
        /// 命令分类
        /// </summary>
        public virtual string Category => string.Empty;

        /// <summary>
        /// 命令分组
        /// </summary>
        public virtual string Group => Category;

        /// <summary>
        /// 命令描述
        /// </summary>
        public virtual string? Description => null;

        /// <summary>
        /// 命令标志（可重写，也可通过CommandStyleAttribute特性设置）
        /// ★ 借鉴Rhino的Style机制
        /// </summary>
        public virtual CommandFlag Flags
        {
            get
            {
                // ★ [2026-06-23修复] 优先使用CommandStyleAttribute特性设置的标志
                var attr = GetType().GetCustomAttributes(typeof(CommandStyleAttribute), false)
                    .FirstOrDefault() as CommandStyleAttribute;
                return attr?.Flags ?? CommandFlag.None;
            }
        }

        /// <summary>
        /// 命令运行模式
        /// </summary>
        public virtual RunMode RunMode => RunMode.Once;

        /// <summary>
        /// 命令变更类型
        /// </summary>
        public virtual CommandChangeType ChangeType => CommandChangeType.AlterDoc;

        private CommandResult? _lastResult;

        /// <summary>
        /// 执行命令
        /// </summary>
        public virtual CommandResult Execute(ICommandContext context)
        {
            if (!CanExecute(context))
                return CommandResult.Failure("COMMAND_CANNOT_EXECUTE", $"Command '{Name}' cannot be executed in current context.");

            var result = ExecuteCore(context);
            _lastResult = result;
            return result;
        }

        /// <summary>
        /// 异步执行命令
        /// </summary>
        public virtual async Task<CommandResult> ExecuteAsync(ICommandContext context, CancellationToken cancellationToken = default)
        {
            if (!CanExecute(context))
                return CommandResult.Failure("COMMAND_CANNOT_EXECUTE", $"Command '{Name}' cannot be executed in current context.");

            var result = await ExecuteCoreAsync(context, cancellationToken);
            _lastResult = result;
            return result;
        }

        /// <summary>
        /// 撤销命令
        /// </summary>
        public virtual CommandResult Undo(ICommandContext context)
        {
            UndoCore(context);
            return CommandResult.Success();
        }

        /// <summary>
        /// 是否可执行
        /// </summary>
        public virtual bool CanExecute(ICommandContext context) => CanExecuteCore(context);

        /// <summary>
        /// 是否可撤销
        /// </summary>
        public virtual bool CanUndo => (Flags & CommandFlag.Undoable) != CommandFlag.None;

        /// <summary>
        /// 核心执行逻辑（子类实现）
        /// </summary>
        protected virtual CommandResult ExecuteCore(ICommandContext context)
        {
            return CommandResult.Success();
        }

        /// <summary>
        /// 异步核心执行逻辑（子类实现）
        /// </summary>
        protected virtual Task<CommandResult> ExecuteCoreAsync(ICommandContext context, CancellationToken cancellationToken)
        {
            return Task.FromResult(ExecuteCore(context));
        }

        /// <summary>
        /// 核心可执行逻辑（子类实现）
        /// </summary>
        protected virtual bool CanExecuteCore(ICommandContext context) => true;

        /// <summary>
        /// 核心撤销逻辑（子类实现）
        /// </summary>
        protected virtual void UndoCore(ICommandContext context) { }

        /// <summary>
        /// 设置命令结果
        /// </summary>
        protected void SetResult(CommandResult result)
        {
            _lastResult = result;
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 释放资源（子类实现）
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
        }
    }
}
