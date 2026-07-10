namespace Feii.Shared.Commands
{
    /// <summary>
    /// 交互输入接口
    /// 用于 InteractiveCommandBase 引用 Get* 输入实例，避免循环依赖
    /// 由 Feii.Project.Input.GetBases.GetBaseClass 实现
    /// </summary>
    public interface IGetInput
    {
        /// <summary>是否正在等待用户输入</summary>
        bool IsWaitingForInput { get; }

        /// <summary>提供文本输入</summary>
        /// <param name="text">用户输入的文本</param>
        /// <returns>是否成功处理</returns>
        bool ProvideTextInput(string text);

        /// <summary>提供点坐标输入</summary>
        /// <param name="point">用户点击的点</param>
        /// <returns>是否成功处理</returns>
        bool ProvidePointInput(object point);
    }
}
