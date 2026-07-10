namespace Feii.Shared.Localization;

/// <summary>
/// 双语字符串对，用于命令选项等场景的本地化支持
/// <para>参考Rhino.UI.LocalizeStringPair，English为英文名，Local为本地化名</para>
/// <para>当仅传入英文名时，Local默认与English相同（尚未本地化的情况）</para>
/// </summary>
public sealed class LocalizeStringPair
{
    /// <summary>
    /// 英文名称
    /// </summary>
    public string English { get; }

    /// <summary>
    /// 本地化名称
    /// </summary>
    public string Local { get; }

    /// <summary>
    /// 创建双语字符串对
    /// </summary>
    /// <param name="english">英文名称</param>
    /// <param name="local">本地化名称</param>
    /// <exception cref="ArgumentNullException">english为null</exception>
    public LocalizeStringPair(string english, string local)
    {
        English = english ?? throw new ArgumentNullException(nameof(english));
        Local = local ?? throw new ArgumentNullException(nameof(local));
    }

    /// <summary>
    /// 创建双语字符串对（本地化名默认与英文名相同）
    /// </summary>
    /// <param name="english">英文名称，同时作为本地化名称</param>
    /// <exception cref="ArgumentNullException">english为null</exception>
    public LocalizeStringPair(string english) : this(english, english)
    {
    }

    /// <inheritdoc/>
    public override string ToString() => Local;

    /// <summary>
    /// 隐式转换为本地化字符串
    /// </summary>
    public static implicit operator string(LocalizeStringPair pair) => pair.Local;
}
