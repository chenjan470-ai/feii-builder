namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 驱动器变量接口
    /// 对标 Blender DriverVar
    /// </summary>
    public interface IDriverVar
    {
        /// <summary>变量名称</summary>
        string Name { get; set; }

        /// <summary>
        /// 求值
        /// </summary>
        double Evaluate();
    }

    /// <summary>
    /// 驱动器变量实现
    /// 对标 Blender DriverVar
    /// 遍历所有目标，根据变量类型聚合求值
    /// </summary>
    public class DriverVar : IDriverVar
    {
        /// <summary>变量名称</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>目标列表</summary>
        public List<DriverTarget> Targets { get; } = [];

        /// <summary>
        /// 变量类型，决定如何聚合多个目标的值
        /// </summary>
        public DriverVarType VarType { get; set; } = DriverVarType.SingleProp;

        /// <summary>
        /// 求值：遍历所有目标，根据变量类型聚合结果
        /// </summary>
        /// <returns>聚合后的值</returns>
        public double Evaluate()
        {
            if (Targets.Count == 0)
                return 0.0;

            var values = new List<double>();
            foreach (var target in Targets)
            {
                double val = DriverTarget.ResolveValue();
                values.Add(val);
            }

            return VarType switch
            {
                DriverVarType.SingleProp => values.Count > 0 ? values[0] : 0.0,
                DriverVarType.TransformChannel => values.Count > 0 ? values[0] : 0.0,
                DriverVarType.RotDiff => ComputeRotationDifference(values),
                DriverVarType.LocDiff => ComputeLocationDifference(values),
                _ => 0.0
            };
        }

        private static double ComputeRotationDifference(List<double> values)
        {
            if (values.Count < 2) return 0.0;
            return values[0] - values[1];
        }

        private static double ComputeLocationDifference(List<double> values)
        {
            if (values.Count < 2) return 0.0;
            return values[0] - values[1];
        }
    }

    /// <summary>
    /// 驱动器变量类型
    /// 对标 Blender eDriverVar_Type
    /// </summary>
    public enum DriverVarType
    {
        /// <summary>单一属性</summary>
        SingleProp = 0,
        /// <summary>变换通道</summary>
        TransformChannel = 1,
        /// <summary>旋转差</summary>
        RotDiff = 2,
        /// <summary>位置差</summary>
        LocDiff = 3
    }
}
