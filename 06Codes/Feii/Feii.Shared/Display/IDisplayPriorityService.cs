namespace Feii.Shared.Display
{

    /// <summary>显示优先级服务接口，提供UI元素的显示层级和优先级规则管理</summary>
    public interface IDisplayPriorityService
    {
        /// <summary>获取指定层级的优先级数值</summary>
        int GetPriority(DisplayPriorityLevel level);

        /// <summary>根据优先级数值获取层级</summary>
        DisplayPriorityLevel GetLevel(int priority);

        /// <summary>判断层级a是否高于层级b</summary>
        bool IsHigherPriority(DisplayPriorityLevel a, DisplayPriorityLevel b);

        /// <summary>获取所有规则</summary>
        IReadOnlyList<DisplayPriorityRule> GetRules();

        /// <summary>添加规则</summary>
        void AddRule(DisplayPriorityRule rule);

        /// <summary>移除指定名称的规则</summary>
        void RemoveRule(string ruleName);
    }

}
