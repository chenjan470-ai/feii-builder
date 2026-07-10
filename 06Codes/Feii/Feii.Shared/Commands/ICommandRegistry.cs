using System;

namespace Feii.Shared.Commands
{
    public interface ICommandRegistry
    {
        void Register(ICommand command);

        void Unregister(string commandName);

        ICommand? GetCommand(string commandName);

        IReadOnlyList<ICommand> GetCommandsByCategory(string category);

        IEnumerable<ICommand> GetCommandsByGroup(string group);

        IReadOnlyList<ICommand> GetAllCommands();

        /// <summary>
        /// 精确匹配命令是否存在（不解析别名）。
        /// </summary>
        /// <param name="commandName">命令注册名</param>
        /// <returns>存在返回 true</returns>
        bool ContainsExact(string commandName);

        /// <summary>
        /// 判断命令是否存在（先解析别名再匹配）。
        /// </summary>
        /// <param name="commandName">命令名或别名</param>
        /// <returns>存在返回 true</returns>
        bool ContainsWithAlias(string commandName);

        void RegisterAlias(string alias, string commandName);

        string ResolveAlias(string commandName);

        /// <summary>
        /// 获取指定命令的所有已注册别名。
        /// 参考 AutoCAD 的命令别名系统和 Rhino 的命令缩写机制。
        /// </summary>
        /// <param name="commandName">命令名</param>
        /// <returns>别名列表（小写形式），无别名时返回空列表</returns>
        IReadOnlyList<string> GetAliasesForCommand(string commandName);

        /// <summary>
        /// 获取所有别名到命令名的映射。
        /// 用于命令补全和帮助系统。
        /// </summary>
        /// <returns>别名到命令名的只读字典</returns>
        IReadOnlyDictionary<string, string> GetAllAliases();

        event EventHandler<CommandRegisteredEventArgs>? CommandRegistered;

        event EventHandler<CommandRegisteredEventArgs>? CommandUnregistered;
    }

    public class CommandRegisteredEventArgs : EventArgs
    {
        public string CommandName { get; }

        public CommandRegisteredEventArgs(string commandName) { CommandName = commandName; }
    }
}
