namespace Feii.Core.Geometry.Animation
{
    public class ActionManager : IActionManager
    {
        private readonly List<IAction> _actions = new();
        public IAction? ActiveAction { get; private set; }
        public IReadOnlyList<IAction> Actions => _actions;

        public IAction CreateAction(string name)
        {
            var action = new Action(name);
            _actions.Add(action);
            return action;
        }

        public bool RemoveAction(IAction action) => _actions.Remove(action);
        public IAction? FindAction(string name) => _actions.FirstOrDefault(a => a.Name == name);
        public void SetActiveAction(IAction? action) => ActiveAction = action;
    }
}
