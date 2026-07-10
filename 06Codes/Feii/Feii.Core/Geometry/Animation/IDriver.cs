namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 驱动器接口
    /// 对标 Blender Driver
    /// </summary>
    public interface IDriver
    {
        /// <summary>驱动器类型</summary>
        DriverType DriverType { get; set; }

        /// <summary>表达式（当类型为Scripted时使用）</summary>
        string Expression { get; set; }

        /// <summary>函数曲线</summary>
        IFCurve Curve { get; }

        /// <summary>输入变量数量</summary>
        int VariableCount { get; }

        /// <summary>
        /// 添加输入变量
        /// </summary>
        void AddVariable(string name, string dataPath);

        /// <summary>
        /// 移除输入变量
        /// </summary>
        bool RemoveVariable(string name);

        /// <summary>
        /// 求值
        /// </summary>
        double Evaluate();
    }
}
