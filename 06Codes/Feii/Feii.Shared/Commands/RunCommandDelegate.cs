namespace Feii.Shared.Commands;

/// <summary>
/// 代理命令回调委托
/// <para>参考RhinoCommon Command.RunCommandDelegate(RhinoDoc doc, RunMode mode, object data)</para>
/// <para>Feii版本：使用CommandContext替代RhinoDoc+RunMode，享有完整命令生命周期</para>
/// </summary>
/// <param name="context">命令执行上下文</param>
/// <param name="data">用户自定义数据</param>
/// <returns>命令执行结果</returns>
public delegate CommandResult RunCommandDelegate(CommandContext context, object? data);
