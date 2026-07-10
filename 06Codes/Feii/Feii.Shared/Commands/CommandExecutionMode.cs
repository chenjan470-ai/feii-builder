using System;

namespace Feii.Shared.Commands
{
    /// <summary>
    /// 命令执行模式，参考Rhino RunMode
    /// </summary>
    public enum CommandExecutionMode
    {
        /// <summary>
        /// 交互模式：通过GUI与用户交互，逐步收集参数
        /// </summary>
        Interactive = 0,

        /// <summary>
        /// 参数化模式：一次性提供所有参数，直接执行
        /// </summary>
        Parameterized = 1,

        /// <summary>
        /// 脚本模式：通过脚本或宏执行，无GUI交互
        /// </summary>
        Scripted = 2
    }
}