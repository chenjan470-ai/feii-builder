using System;

namespace Feii.Shared.Commands
{
    [Flags]
    public enum CommandFlag
    {
        None = 0,
        Undoable = 1,
        Redoable = 2,
        Recordable = 4,
        Repeatable = 8,
        Transparent = 16,
        Modal = 32,
        NoHistory = 64,
        Interactive = 128,

        /// <summary>
        /// 支持参数化执行：命令可通过参数字典直接执行
        /// </summary>
        Parameterized = 256,

        /// <summary>
        /// 支持脚本执行：命令可在脚本模式下执行
        /// </summary>
        Scripted = 512,

        /// <summary>
        /// 隐藏命令：命令不在命令列表中显示，仅供内部调用
        /// </summary>
        Hidden = 1024
    }
}
