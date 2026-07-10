using System.Collections.Generic;

namespace Feii.Shared.Commands
{
    /// <summary>
    /// 命令执行记录，保存命令执行的快照信息
    /// <para>参考Godot EditorCommandPalette的CommandEntry结构，包含时间戳和执行状态</para>
    /// </summary>
    public class CommandRecord
    {
        /// <summary>命令名称（实际执行的命令名，如"_Arc"）</summary>
        public string CommandName { get; }

        /// <summary>
        /// 用户输入的原始命令名（如"Arc"）
        /// <para>参考Godot display_name机制，历史显示用户输入而非解析后的命令名</para>
        /// </summary>
        public string OriginalInput { get; }

        /// <summary>命令实例唯一标识</summary>
        public string CommandId { get; }

        /// <summary>命令执行时间</summary>
        public DateTime ExecutedAt { get; }

        /// <summary>命令执行耗时（毫秒）</summary>
        /// <remarks>参考Rhino CommandTimer实现，记录命令执行性能数据</remarks>
        public long DurationMs { get; }

        /// <summary>命令执行结果</summary>
        public CommandResult Result { get; }

        /// <summary>命令执行上下文</summary>
        public ICommandContext? Context { get; }

        /// <summary>
        /// ★ [P1-1修复] 交互步骤列表（参考Rhino命令历史记录机制）
        /// <para>记录命令交互过程中的每一步操作，支持追溯交互细节</para>
        /// </summary>
        public IReadOnlyList<InteractionStep> InteractionSteps { get; }

        /// <summary>
        /// 初始化命令执行记录
        /// </summary>
        /// <param name="commandName">命令名称（实际执行的命令名）</param>
        /// <param name="originalInput">用户输入的原始命令名</param>
        /// <param name="commandId">命令实例唯一标识</param>
        /// <param name="executedAt">执行时间</param>
        /// <param name="durationMs">执行耗时（毫秒）</param>
        /// <param name="result">执行结果</param>
        /// <param name="context">执行上下文</param>
        /// <param name="interactionSteps">交互步骤列表（可选）</param>
        public CommandRecord(string commandName, string originalInput, string commandId, DateTime executedAt,
            long durationMs, CommandResult result, ICommandContext? context, IReadOnlyList<InteractionStep>? interactionSteps = null)
        {
            CommandName = commandName;
            OriginalInput = originalInput;
            CommandId = commandId;
            ExecutedAt = executedAt;
            DurationMs = durationMs;
            Result = result;
            Context = context;
            InteractionSteps = interactionSteps ?? [];
        }

        /// <summary>
        /// ★ [P1-1修复] 生成交互步骤摘要（用于历史显示）
        /// </summary>
        /// <returns>交互步骤摘要字符串</returns>
        public string GetInteractionSummary()
        {
            if (InteractionSteps.Count == 0)
                return string.Empty;

            var summary = new System.Text.StringBuilder();
            foreach (var step in InteractionSteps)
            {
                summary.AppendLine(step.GetSummary());
            }
            return summary.ToString();
        }
    }
}
