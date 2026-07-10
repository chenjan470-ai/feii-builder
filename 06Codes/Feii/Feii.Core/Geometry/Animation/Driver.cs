namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 驱动器输入变量
    /// </summary>
    public class DriverVariable
    {
        private string _name = string.Empty;
        private string _dataPath = string.Empty;
        private double _value;

        /// <summary>变量名称</summary>
        public string Name { get => _name; set => _name = value ?? string.Empty; }

        /// <summary>数据路径</summary>
        public string DataPath { get => _dataPath; set => _dataPath = value ?? string.Empty; }

        /// <summary>变量当前值</summary>
        public double Value { get => _value; set => _value = value; }

        public DriverVariable() { }

        public DriverVariable(string name, string dataPath)
        {
            _name = name ?? string.Empty;
            _dataPath = dataPath ?? string.Empty;
        }
    }

    /// <summary>
    /// 驱动器实现
    /// 对标 Blender Driver
    /// </summary>
    public class Driver : IDriver
    {
        private DriverType _driverType;
        private string _expression = string.Empty;
        private readonly FCurve _curve;
        private readonly List<DriverVariable> _variables = new();

        /// <summary>驱动器类型</summary>
        public DriverType DriverType { get => _driverType; set => _driverType = value; }

        /// <summary>表达式（当类型为Scripted时使用）</summary>
        public string Expression { get => _expression; set => _expression = value ?? string.Empty; }

        /// <summary>函数曲线</summary>
        public IFCurve Curve => _curve;

        /// <summary>输入变量数量</summary>
        public int VariableCount => _variables.Count;

        public Driver()
        {
            _curve = new FCurve();
            _driverType = DriverType.Average;
        }

        public Driver(DriverType driverType)
        {
            _curve = new FCurve();
            _driverType = driverType;
        }

        /// <summary>
        /// 添加输入变量
        /// </summary>
        public void AddVariable(string name, string dataPath)
        {
            _variables.Add(new DriverVariable(name, dataPath));
        }

        /// <summary>
        /// 移除输入变量
        /// </summary>
        public bool RemoveVariable(string name)
        {
            for (int i = 0; i < _variables.Count; i++)
            {
                if (_variables[i].Name == name)
                {
                    _variables.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 求值
        /// 根据驱动器类型对输入变量进行聚合计算
        /// </summary>
        public double Evaluate()
        {
            if (_variables.Count == 0) return 0.0;

            return _driverType switch
            {
                DriverType.Average => _variables.Sum(v => v.Value) / _variables.Count,
                DriverType.Sum => _variables.Sum(v => v.Value),
                DriverType.Min => _variables.Min(v => v.Value),
                DriverType.Max => _variables.Max(v => v.Value),
                DriverType.Scripted => EvaluateScripted(),
                _ => 0.0
            };
        }

        private static double EvaluateScripted()
        {
            return 0.0;
        }
    }
}
