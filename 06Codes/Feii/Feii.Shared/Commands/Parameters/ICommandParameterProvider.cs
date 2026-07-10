namespace Feii.Shared.Commands.Parameters
{
    /// <summary>
    /// 命令参数提供者接口
    /// <para>参考Blender Operator的RNA属性定义机制，命令通过此接口提供参数定义</para>
    /// </summary>
    public interface ICommandParameterProvider
    {
        /// <summary>
        /// 获取命令的所有参数定义
        /// </summary>
        /// <returns>参数定义列表</returns>
        IReadOnlyList<CommandParameterDefinition> GetParameterDefinitions();

        /// <summary>
        /// 获取参数当前值（用于UI显示）
        /// </summary>
        /// <param name="parameterName">参数名称</param>
        /// <returns>参数当前值，若不存在返回null</returns>
        object? GetParameterValue(string parameterName);

        /// <summary>
        /// 设置参数值（用户通过UI修改时调用）
        /// </summary>
        /// <param name="parameterName">参数名称</param>
        /// <param name="value">参数值</param>
        void SetParameterValue(string parameterName, object? value);

        /// <summary>
        /// 参数值变化事件（用于UI刷新）
        /// </summary>
        event EventHandler<ParameterChangedEventArgs>? ParameterChanged;
    }

    /// <summary>
    /// 参数变化事件参数
    /// </summary>
    public sealed class ParameterChangedEventArgs : EventArgs
    {
        /// <summary>变化的参数名称</summary>
        public string ParameterName { get; }

        /// <summary>旧值</summary>
        public object? OldValue { get; }

        /// <summary>新值</summary>
        public object? NewValue { get; }

        public ParameterChangedEventArgs(string parameterName, object? oldValue, object? newValue)
        {
            ParameterName = parameterName;
            OldValue = oldValue;
            NewValue = newValue;
        }
    }
}