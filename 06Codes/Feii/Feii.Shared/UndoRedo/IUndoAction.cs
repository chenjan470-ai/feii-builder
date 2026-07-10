using Feii.Shared.Errors;

namespace Feii.Shared.UndoRedo
{
    /// <summary>
    /// 撤销操作接口，定义单个可撤销操作的执行与撤销契约
    /// </summary>
    public interface IUndoAction
    {
        /// <summary>操作描述</summary>
        string Description { get; }

        /// <summary>操作创建时间</summary>
        DateTime CreatedAt { get; }

        /// <summary>
        /// 执行操作
        /// </summary>
        Result<VoidResult> Execute();

        /// <summary>
        /// 撤销操作
        /// </summary>
        Result<VoidResult> Undo();
    }
}
