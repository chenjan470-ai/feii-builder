namespace Feii.Shared.Display
{

    /// <summary>显示优先级规则</summary>
    public class DisplayPriorityRule
    {
        public string RuleName { get; }
        public DisplayPriorityLevel Level { get; }
        public string? ElementType { get; }
        public int CustomPriority { get; }

        public DisplayPriorityRule(string ruleName, DisplayPriorityLevel level, string? elementType = null, int customPriority = 0)
        {
            RuleName = ruleName;
            Level = level;
            ElementType = elementType;
            CustomPriority = customPriority;
        }
    }

}
