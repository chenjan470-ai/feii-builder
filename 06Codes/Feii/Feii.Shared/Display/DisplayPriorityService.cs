namespace Feii.Shared.Display
{

    /// <summary>显示优先级服务实现类，内置默认规则，线程安全</summary>
    public sealed class DisplayPriorityService : IDisplayPriorityService
    {
        private readonly List<DisplayPriorityRule> _rules = new();
        private readonly object _lock = new();

        public DisplayPriorityService()
        {
            AddDefaultRules();
        }

        public int GetPriority(DisplayPriorityLevel level)
        {
            return (int)level;
        }

        public DisplayPriorityLevel GetLevel(int priority)
        {
            if (Enum.IsDefined(typeof(DisplayPriorityLevel), priority))
                return (DisplayPriorityLevel)priority;
            return DisplayPriorityLevel.Background;
        }

        public bool IsHigherPriority(DisplayPriorityLevel a, DisplayPriorityLevel b)
        {
            return a > b;
        }

        public IReadOnlyList<DisplayPriorityRule> GetRules()
        {
            lock (_lock) { return _rules.ToList().AsReadOnly(); }
        }

        public void AddRule(DisplayPriorityRule rule)
        {
            ArgumentNullException.ThrowIfNull(rule);
            lock (_lock) { _rules.Add(rule); }
        }

        public void RemoveRule(string ruleName)
        {
            if (string.IsNullOrWhiteSpace(ruleName)) return;
            lock (_lock) { _rules.RemoveAll(r => r.RuleName == ruleName); }
        }

        private void AddDefaultRules()
        {
            _rules.Add(new DisplayPriorityRule("模态对话框", DisplayPriorityLevel.System, "ModalDialog"));
            _rules.Add(new DisplayPriorityRule("右键菜单", DisplayPriorityLevel.Popup, "ContextMenu"));
            _rules.Add(new DisplayPriorityRule("浮动面板", DisplayPriorityLevel.Floating, "FloatingPanel"));
            _rules.Add(new DisplayPriorityRule("停靠面板", DisplayPriorityLevel.Docked, "DockedPanel"));
            _rules.Add(new DisplayPriorityRule("网格", DisplayPriorityLevel.Background, "Grid"));
        }
    }

}
