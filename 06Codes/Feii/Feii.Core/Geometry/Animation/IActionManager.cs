namespace Feii.Core.Geometry.Animation
{
    public interface IActionManager
    {
        IAction? ActiveAction { get; }
        IReadOnlyList<IAction> Actions { get; }
        IAction CreateAction(string name);
        bool RemoveAction(IAction action);
        IAction? FindAction(string name);
        void SetActiveAction(IAction? action);
    }
}
