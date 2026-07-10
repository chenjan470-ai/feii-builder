using Feii.Shared.Errors;

namespace Feii.Shared.Commands
{
    /// <summary>
    /// 命令调度器接口，负责命令的派发、执行与撤销重做
    /// </summary>
    public interface ICommandDispatcher
    {
        /// <summary>按名称和上下文派发命令</summary>
        /// <param name="commandName">命令名称</param>
        /// <param name="context">命令上下文，可为 null</param>
        /// <returns>命令执行结果</returns>
        CommandResult Dispatch(string commandName, ICommandContext? context = null);

        /// <summary>
        /// 透明派发命令
        /// <para>参考 AutoCAD 透明命令机制：在交互命令执行期间派发透明命令（如 'ZOOM）</para>
        /// <para>透明命令执行前挂起当前活动命令，执行完成后恢复</para>
        /// <para>仅支持标记为 Transparent 的命令</para>
        /// </summary>
        /// <param name="commandName">透明命令名称</param>
        /// <param name="context">命令上下文，可为 null</param>
        /// <returns>命令执行结果；无活动交互命令时退化为普通 Dispatch</returns>
        CommandResult DispatchTransparent(string commandName, ICommandContext? context = null);

        /// <summary>按名称和参数字典执行命令</summary>
        /// <param name="commandName">命令名称</param>
        /// <param name="parameters">命令参数字典，可为 null</param>
        /// <returns>命令执行结果</returns>
        CommandResult Execute(string commandName, Dictionary<string, object>? parameters = null);

        /// <summary>异步执行命令</summary>
        /// <param name="commandName">命令名称</param>
        /// <param name="parameters">命令参数字典，可为 null</param>
        /// <returns>命令执行结果任务</returns>
        Task<CommandResult> ExecuteAsync(string commandName, Dictionary<string, object>? parameters = null);

        /// <summary>撤销最近一次可撤销命令</summary>
        /// <returns>撤销结果；无可撤销命令时返回失败</returns>
        CommandResult Undo();

        /// <summary>重做最近一次撤销的命令</summary>
        /// <returns>重做结果；无可重做命令时返回失败</returns>
        CommandResult Redo();

        /// <summary>是否可撤销</summary>
        bool CanUndo { get; }

        /// <summary>是否可重做</summary>
        bool CanRedo { get; }
    }
}
