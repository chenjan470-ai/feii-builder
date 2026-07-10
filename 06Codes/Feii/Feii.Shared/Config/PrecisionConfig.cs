using Feii.Shared.Units;

namespace Feii.Shared.Config
{

    /// <summary>
    /// 精度配置实现类，内置各行业和终端默认精度值，支持自定义精度覆盖，线程安全
    /// 支持热更新：行业切换或自定义精度变更时触发 PrecisionConfigChanged 事件
    /// </summary>
    public class PrecisionConfig : IPrecisionConfig
    {
        private readonly object _lock = new();
        private IndustryDomain _currentDomain = IndustryDomain.Architecture;
        private readonly Dictionary<(IndustryDomain, TerminalType), double> _customPrecisions = new();

        private static readonly Dictionary<IndustryDomain, double> s_modelingTolerances = new()
        {
            { IndustryDomain.Architecture, 1.0 },
            { IndustryDomain.Mechanical, 0.001 },
            { IndustryDomain.Mold, 0.01 },
            { IndustryDomain.Simulation, 0.0001 },
            { IndustryDomain.Scientific, 1e-6 },
            { IndustryDomain.Game, 0.001 },
            { IndustryDomain.PCB, 0.0001 },
            { IndustryDomain.Shipbuilding, 1.0 },
            { IndustryDomain.Aerospace, 0.001 },
            { IndustryDomain.Jewelry, 0.01 }
        };

        private static readonly Dictionary<IndustryDomain, double> s_computePrecisions = new()
        {
            { IndustryDomain.Architecture, 1e-3 },
            { IndustryDomain.Mechanical, 1e-6 },
            { IndustryDomain.Mold, 1e-5 },
            { IndustryDomain.Simulation, 1e-8 },
            { IndustryDomain.Scientific, 1e-12 },
            { IndustryDomain.Game, 1e-4 },
            { IndustryDomain.PCB, 1e-7 },
            { IndustryDomain.Shipbuilding, 1e-3 },
            { IndustryDomain.Aerospace, 1e-8 },
            { IndustryDomain.Jewelry, 1e-6 }
        };

        private static readonly Dictionary<IndustryDomain, int> s_displayPrecisions = new()
        {
            { IndustryDomain.Architecture, 0 },
            { IndustryDomain.Mechanical, 4 },
            { IndustryDomain.Mold, 3 },
            { IndustryDomain.Simulation, 6 },
            { IndustryDomain.Scientific, 8 },
            { IndustryDomain.Game, 3 },
            { IndustryDomain.PCB, 4 },
            { IndustryDomain.Shipbuilding, 1 },
            { IndustryDomain.Aerospace, 5 },
            { IndustryDomain.Jewelry, 3 }
        };

        private static readonly Dictionary<TerminalType, double> s_terminalPrecisions = new()
        {
            { TerminalType.CpuCompute, 1e-15 },
            { TerminalType.GpuCompute, 1e-7 },
            { TerminalType.RenderDisplay, 1e-6 },
            { TerminalType.FileStorage, 1e-15 },
            { TerminalType.MeshExport, 1e-6 }
        };

        /// <summary>各行业角度公差（弧度），用于切线连续性、向量平行判断</summary>
        private static readonly Dictionary<IndustryDomain, double> s_angleTolerances = new()
        {
            { IndustryDomain.Architecture, 0.0174532925199433 },   // 1°
            { IndustryDomain.Mechanical, 0.00174532925199433 },    // 0.1°
            { IndustryDomain.Mold, 0.00174532925199433 },          // 0.1°
            { IndustryDomain.Simulation, 0.000174532925199433 },   // 0.01°
            { IndustryDomain.Scientific, 0.0000174532925199433 },  // 0.001°
            { IndustryDomain.Game, 0.0174532925199433 },           // 1°
            { IndustryDomain.PCB, 0.00174532925199433 },           // 0.1°
            { IndustryDomain.Shipbuilding, 0.0174532925199433 },   // 1°
            { IndustryDomain.Aerospace, 0.000174532925199433 },    // 0.01°
            { IndustryDomain.Jewelry, 0.00174532925199433 }        // 0.1°
        };

        /// <summary>各行业相对公差（无量纲比例），用于相对偏差判断</summary>
        private static readonly Dictionary<IndustryDomain, double> s_relativeTolerances = new()
        {
            { IndustryDomain.Architecture, 0.01 },      // 1%
            { IndustryDomain.Mechanical, 0.001 },       // 0.1%
            { IndustryDomain.Mold, 0.001 },             // 0.1%
            { IndustryDomain.Simulation, 0.0001 },      // 0.01%
            { IndustryDomain.Scientific, 0.000001 },    // 0.0001%
            { IndustryDomain.Game, 0.01 },              // 1%
            { IndustryDomain.PCB, 0.0001 },             // 0.01%
            { IndustryDomain.Shipbuilding, 0.01 },      // 1%
            { IndustryDomain.Aerospace, 0.0001 },       // 0.01%
            { IndustryDomain.Jewelry, 0.001 }           // 0.1%
        };

        /// <summary>
        /// 各行业默认单位，解决 A2 报告"矛盾单位定义"问题
        /// 参考：AutoCAD INSUNITS、Rhino UnitSystem、Blender UnitSettings
        /// 建筑/机械/模具/PCB/航空航天/珠宝：mm（制造业标准）
        /// 仿真：mm（FEA前处理标准，求解器内部可转换）
        /// 科研：m（SI国际单位制标准）
        /// 游戏：m（Unity/Unreal引擎标准）
        /// 造船：m（大尺度结构，米更实用）
        /// </summary>
        private static readonly Dictionary<IndustryDomain, UnitType> s_defaultUnits = new()
        {
            { IndustryDomain.Architecture, UnitType.Millimeters },
            { IndustryDomain.Mechanical, UnitType.Millimeters },
            { IndustryDomain.Mold, UnitType.Millimeters },
            { IndustryDomain.Simulation, UnitType.Millimeters },
            { IndustryDomain.Scientific, UnitType.Meters },
            { IndustryDomain.Game, UnitType.Meters },
            { IndustryDomain.PCB, UnitType.Millimeters },
            { IndustryDomain.Shipbuilding, UnitType.Meters },
            { IndustryDomain.Aerospace, UnitType.Millimeters },
            { IndustryDomain.Jewelry, UnitType.Millimeters }
        };

        /// <summary>
        /// 精度配置变更事件，当行业领域或自定义精度变更时触发
        /// </summary>
        public event EventHandler<PrecisionConfigChangedEventArgs>? PrecisionConfigChanged;

        public IndustryDomain CurrentDomain
        {
            get
            {
                lock (_lock)
                {
                    return _currentDomain;
                }
            }
            set
            {
                IndustryDomain oldDomain;
                lock (_lock)
                {
                    oldDomain = _currentDomain;
                    if (oldDomain == value)
                        return;
                    _currentDomain = value;
                }
                OnPrecisionConfigChanged(PrecisionConfigChangeKind.DomainChanged, oldDomain, value);
            }
        }

        public double GetPrecision(IndustryDomain domain, TerminalType terminal)
        {
            lock (_lock)
            {
                if (_customPrecisions.TryGetValue((domain, terminal), out var custom))
                {
                    return custom;
                }

                var computePrecision = s_computePrecisions.GetValueOrDefault(domain, 1e-6);
                var terminalPrecision = s_terminalPrecisions.GetValueOrDefault(terminal, 1e-6);
                return Math.Max(computePrecision, terminalPrecision);
            }
        }

        public double GetModelingTolerance(IndustryDomain domain)
        {
            return s_modelingTolerances.GetValueOrDefault(domain, 0.001);
        }

        public int GetDisplayPrecision(IndustryDomain domain)
        {
            return s_displayPrecisions.GetValueOrDefault(domain, 3);
        }

        /// <summary>
        /// 获取指定行业的角度公差（弧度）
        /// 用于切线连续性判断、向量平行判断等场景
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <returns>角度公差（弧度）</returns>
        public double GetAngleTolerance(IndustryDomain domain)
        {
            return s_angleTolerances.GetValueOrDefault(domain, 0.00174532925199433);
        }

        /// <summary>
        /// 获取指定行业的相对公差（无量纲比例）
        /// 用于相对偏差判断，如两点距离与总长度的比值
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <returns>相对公差（0~1之间的比例值）</returns>
        public double GetRelativeTolerance(IndustryDomain domain)
        {
            return s_relativeTolerances.GetValueOrDefault(domain, 0.001);
        }

        /// <summary>
        /// 获取指定行业的默认单位
        /// 解决 F3mFileFormat.DEFAULT_UNIT="mm" 与 PrecisionConfig 未明确默认单位的矛盾
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <returns>默认单位类型</returns>
        public UnitType GetDefaultUnit(IndustryDomain domain)
        {
            return s_defaultUnits.GetValueOrDefault(domain, UnitType.Millimeters);
        }

        public void SetCustomPrecision(IndustryDomain domain, TerminalType terminal, double precision)
        {
            lock (_lock)
            {
                _customPrecisions[(domain, terminal)] = precision;
            }
            OnPrecisionConfigChanged(PrecisionConfigChangeKind.CustomPrecisionChanged, domain, domain);
        }

        /// <summary>
        /// 移除指定行业和终端的自定义精度覆盖
        /// </summary>
        public bool RemoveCustomPrecision(IndustryDomain domain, TerminalType terminal)
        {
            bool removed;
            lock (_lock)
            {
                removed = _customPrecisions.Remove((domain, terminal));
            }
            if (removed)
                OnPrecisionConfigChanged(PrecisionConfigChangeKind.CustomPrecisionChanged, domain, domain);
            return removed;
        }

        /// <summary>
        /// 清除所有自定义精度覆盖
        /// </summary>
        public void ClearCustomPrecisions()
        {
            lock (_lock)
            {
                _customPrecisions.Clear();
            }
            OnPrecisionConfigChanged(PrecisionConfigChangeKind.CustomPrecisionChanged, _currentDomain, _currentDomain);
        }

        /// <summary>
        /// 从配置创建指定行业的精度上下文
        /// 绝对公差取行业建模公差，角度公差取行业角度公差，相对公差取行业相对公差
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <returns>精度上下文实例</returns>
        public IPrecisionContext GetPrecisionContext(IndustryDomain domain)
        {
            double absoluteTolerance = GetModelingTolerance(domain);
            double angleTolerance = s_angleTolerances.GetValueOrDefault(domain, 0.00174532925199433);
            double relativeTolerance = s_relativeTolerances.GetValueOrDefault(domain, 0.001);
            return new PrecisionContext(absoluteTolerance, angleTolerance, relativeTolerance, domain);
        }

        /// <summary>
        /// 触发精度配置变更事件
        /// </summary>
        protected virtual void OnPrecisionConfigChanged(PrecisionConfigChangeKind changeKind, IndustryDomain oldDomain, IndustryDomain newDomain)
        {
            PrecisionConfigChanged?.Invoke(this, new PrecisionConfigChangedEventArgs(changeKind, oldDomain, newDomain));
        }
    }

    /// <summary>
    /// 精度配置变更类型
    /// </summary>
    public enum PrecisionConfigChangeKind
    {
        /// <summary>行业领域变更</summary>
        DomainChanged,
        /// <summary>自定义精度变更</summary>
        CustomPrecisionChanged
    }

    /// <summary>
    /// 精度配置变更事件参数
    /// </summary>
    public class PrecisionConfigChangedEventArgs : EventArgs
    {
        /// <summary>变更类型</summary>
        public PrecisionConfigChangeKind ChangeKind { get; }

        /// <summary>变更前的行业领域</summary>
        public IndustryDomain OldDomain { get; }

        /// <summary>变更后的行业领域</summary>
        public IndustryDomain NewDomain { get; }

        public PrecisionConfigChangedEventArgs(PrecisionConfigChangeKind changeKind, IndustryDomain oldDomain, IndustryDomain newDomain)
        {
            ChangeKind = changeKind;
            OldDomain = oldDomain;
            NewDomain = newDomain;
        }
    }

}
