using System;

namespace Feii.Shared.Commands
{
    /// <summary>
    /// 命令样式特性（借鉴Rhino的CommandStyleAttribute机制）
    /// 用于装饰命令类，提供样式标志
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class CommandStyleAttribute : Attribute
    {
        private readonly CommandFlag _flags;

        /// <summary>
        /// 获取命令样式标志
        /// </summary>
        public CommandFlag Flags => _flags;

        /// <summary>
        /// 构造命令样式特性
        /// </summary>
        /// <param name="flags">命令样式标志（可组合多个标志）</param>
        public CommandStyleAttribute(CommandFlag flags)
        {
            _flags = flags;
        }
    }
}