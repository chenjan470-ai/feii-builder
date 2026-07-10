namespace Feii.Shared.Commands
{
    public interface ICommand : IDisposable
    {
        string Name { get; }

        string DisplayName { get; }

        string Category { get; }

        string? Description { get; }

        CommandFlag Flags { get; }

        RunMode RunMode { get; }

        CommandChangeType ChangeType { get; }

        CommandResult Execute(ICommandContext context);

        Task<CommandResult> ExecuteAsync(ICommandContext context, CancellationToken cancellationToken = default);

        CommandResult Undo(ICommandContext context);

        bool CanExecute(ICommandContext context);

        /// <summary>
        /// 上下文可用性检查（参考Blender Operator.poll）
        /// <para>在CanExecute之前调用，用于判断当前上下文是否允许该命令执行</para>
        /// <para>返回false时命令不会出现在菜单/工具栏中，也不会被执行</para>
        /// </summary>
        /// <param name="context">命令上下文</param>
        /// <returns>当前上下文是否允许执行</returns>
        bool Poll(ICommandContext context) => true;

        /// <summary>
        /// 是否可撤销。此判断基于命令的 <see cref="Flags"/>（<see cref="CommandFlag.Undoable"/>），
        /// 不依赖执行上下文。
        /// </summary>
        bool CanUndo { get; }
    }
}
