using System;

namespace Feii.Shared.Commands
{
    /// <summary>
    /// 交互步骤记录，记录命令交互过程中的每一步操作
    /// <para>参考Rhino命令历史记录机制，支持追溯交互细节</para>
    /// </summary>
    public class InteractionStep
    {
        /// <summary>步骤序号（从1开始）</summary>
        public int StepNumber { get; }

        /// <summary>步骤类型（如"PickPoint"、"PickObject"、"InputNumber"、"SelectOption"）</summary>
        public string StepType { get; }

        /// <summary>步骤描述（如"选择圆心点"、"选择半径"、"选择对象类型"）</summary>
        public string Description { get; }

        /// <summary>用户输入值（如点坐标、对象ID、数值、选项索引）</summary>
        public object? InputValue { get; }

        /// <summary>输入值的字符串表示（用于历史显示）</summary>
        public string InputDisplay { get; }

        /// <summary>步骤执行时间</summary>
        public DateTime ExecutedAt { get; }

        /// <summary>步骤执行耗时（毫秒）</summary>
        public long DurationMs { get; }

        /// <summary>
        /// 初始化交互步骤记录
        /// </summary>
        /// <param name="stepNumber">步骤序号</param>
        /// <param name="stepType">步骤类型</param>
        /// <param name="description">步骤描述</param>
        /// <param name="inputValue">用户输入值</param>
        /// <param name="inputDisplay">输入值的字符串表示</param>
        /// <param name="executedAt">执行时间</param>
        /// <param name="durationMs">执行耗时（毫秒）</param>
        public InteractionStep(int stepNumber, string stepType, string description, object? inputValue, string inputDisplay, DateTime executedAt, long durationMs)
        {
            StepNumber = stepNumber;
            StepType = stepType;
            Description = description;
            InputValue = inputValue;
            InputDisplay = inputDisplay;
            ExecutedAt = executedAt;
            DurationMs = durationMs;
        }

        /// <summary>
        /// 生成步骤摘要（用于历史显示）
        /// </summary>
        /// <returns>步骤摘要字符串</returns>
        public string GetSummary()
        {
            return $"[{StepNumber}] {Description}: {InputDisplay}";
        }
    }
}