using Feii.Core.Geometry;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Parametric
{
    /// <summary>
    /// 修改器参数基类，定义修改器可配置参数的公共属性
    /// </summary>
    public abstract class ModifierParameter
    {
        /// <summary>参数标识名称</summary>
        public string Name { get; }

        /// <summary>参数显示名称</summary>
        public string DisplayName { get; set; }

        /// <summary>参数描述说明</summary>
        public string Description { get; set; }

        /// <summary>参数是否在界面中可见</summary>
        public bool IsVisible { get; set; } = true;

        /// <summary>参数是否可动画驱动</summary>
        public bool IsAnimatable { get; set; } = true;

        protected ModifierParameter(string name, string displayName, string description)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            DisplayName = displayName ?? string.Empty;
            Description = description ?? string.Empty;
        }
    }

    /// <summary>
    /// 双精度浮点参数，支持范围限制
    /// </summary>
    public class FloatParameter : ModifierParameter
    {
        private double _value;

        /// <summary>当前值</summary>
        public double Value
        {
            get => _value;
            set => _value = Math.Clamp(value, MinValue, MaxValue);
        }

        /// <summary>最小值</summary>
        public double MinValue { get; set; } = double.MinValue;

        /// <summary>最大值</summary>
        public double MaxValue { get; set; } = double.MaxValue;

        /// <summary>默认值</summary>
        public double DefaultValue { get; }

        public FloatParameter(string name, string displayName, string description, double defaultValue)
            : base(name, displayName, description)
        {
            DefaultValue = defaultValue;
            _value = defaultValue;
        }
    }

    /// <summary>
    /// 整数参数，支持范围限制
    /// </summary>
    public class IntParameter : ModifierParameter
    {
        private int _value;

        /// <summary>当前值</summary>
        public int Value
        {
            get => _value;
            set => _value = Math.Clamp(value, MinValue, MaxValue);
        }

        /// <summary>最小值</summary>
        public int MinValue { get; set; } = int.MinValue;

        /// <summary>最大值</summary>
        public int MaxValue { get; set; } = int.MaxValue;

        /// <summary>默认值</summary>
        public int DefaultValue { get; }

        public IntParameter(string name, string displayName, string description, int defaultValue)
            : base(name, displayName, description)
        {
            DefaultValue = defaultValue;
            _value = defaultValue;
        }
    }

    /// <summary>
    /// 布尔参数
    /// </summary>
    public class BoolParameter : ModifierParameter
    {
        private bool _value;

        /// <summary>当前值</summary>
        public bool Value
        {
            get => _value;
            set => _value = value;
        }

        /// <summary>默认值</summary>
        public bool DefaultValue { get; }

        public BoolParameter(string name, string displayName, string description, bool defaultValue)
            : base(name, displayName, description)
        {
            DefaultValue = defaultValue;
            _value = defaultValue;
        }
    }

    /// <summary>
    /// 三维向量参数，用于表示位移、缩放、旋转等空间属性
    /// </summary>
    public class VectorParameter : ModifierParameter
    {
        private Vector3d _value;

        /// <summary>当前值</summary>
        public Vector3d Value
        {
            get => _value;
            set => _value = value;
        }

        /// <summary>默认值</summary>
        public Vector3d DefaultValue { get; }

        public VectorParameter(string name, string displayName, string description, Vector3d defaultValue)
            : base(name, displayName, description)
        {
            DefaultValue = defaultValue;
            _value = defaultValue;
        }
    }

    /// <summary>
    /// 枚举参数，用于从预定义选项中选择一个值，对标Blender EnumProperty
    /// </summary>
    public class EnumParameter : ModifierParameter
    {
        private int _value;

        /// <summary>当前枚举值（整数索引）</summary>
        public int Value
        {
            get => _value;
            set
            {
                if (value < 0 || value >= Items.Count)
                    throw new ArgumentOutOfRangeException(nameof(value), $"枚举值索引 {value} 超出范围 [0, {Items.Count})");
                _value = value;
            }
        }

        /// <summary>默认值索引</summary>
        public int DefaultValue { get; }

        /// <summary>枚举项列表（显示名称）</summary>
        public IReadOnlyList<string> Items { get; }

        /// <summary>当前选中项的显示名称</summary>
        public string SelectedItem => Items.Count > 0 && _value >= 0 && _value < Items.Count ? Items[_value] : string.Empty;

        public EnumParameter(string name, string displayName, string description, IReadOnlyList<string> items, int defaultIndex = 0)
            : base(name, displayName, description)
        {
            ArgumentNullException.ThrowIfNull(items);
            if (items.Count == 0)
                throw new ArgumentException("枚举参数至少需要一个选项", nameof(items));
            if (defaultIndex < 0 || defaultIndex >= items.Count)
                throw new ArgumentOutOfRangeException(nameof(defaultIndex), $"默认索引 {defaultIndex} 超出范围");

            Items = items;
            DefaultValue = defaultIndex;
            _value = defaultIndex;
        }
    }

    /// <summary>
    /// 颜色参数，用于表示RGBA颜色值，对标Blender FloatVectorProperty(subtype='COLOR')
    /// </summary>
    public class ColorParameter : ModifierParameter
    {
        private Color4f _value;

        /// <summary>当前颜色值</summary>
        public Color4f Value
        {
            get => _value;
            set => _value = value;
        }

        /// <summary>默认颜色值</summary>
        public Color4f DefaultValue { get; }

        /// <summary>是否包含Alpha通道</summary>
        public bool HasAlpha { get; }

        public ColorParameter(string name, string displayName, string description, Color4f defaultValue, bool hasAlpha = true)
            : base(name, displayName, description)
        {
            DefaultValue = defaultValue;
            _value = defaultValue;
            HasAlpha = hasAlpha;
        }
    }

    /// <summary>
    /// RGBA颜色结构体，用于ColorParameter
    /// </summary>
    public readonly struct Color4f : IEquatable<Color4f>
    {
        public float R { get; }
        public float G { get; }
        public float B { get; }
        public float A { get; }

        public Color4f(float r, float g, float b, float a = 1.0f)
        {
            R = Math.Clamp(r, 0f, 1f);
            G = Math.Clamp(g, 0f, 1f);
            B = Math.Clamp(b, 0f, 1f);
            A = Math.Clamp(a, 0f, 1f);
        }

        public static Color4f White => new(1f, 1f, 1f);
        public static Color4f Black => new(0f, 0f, 0f);
        public static Color4f Transparent => new(0f, 0f, 0f, 0f);

        public bool Equals(Color4f other) => R.Equals(other.R) && G.Equals(other.G) && B.Equals(other.B) && A.Equals(other.A);
        public override bool Equals(object? obj) => obj is Color4f other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(R, G, B, A);
        public static bool operator ==(Color4f left, Color4f right) => left.Equals(right);
        public static bool operator !=(Color4f left, Color4f right) => !left.Equals(right);
    }

    /// <summary>
    /// 修改器执行上下文，提供容差设置、取消标记和回调接口
    /// </summary>
    public class ModifierContext
    {
        /// <summary>几何运算容差</summary>
        public double Tolerance { get; init; } = 1e-6;

        /// <summary>是否已请求取消</summary>
        public bool IsCancelled { get; set; }

        /// <summary>进度回调（0.0~1.0）</summary>
        public Action<double>? ProgressCallback { get; init; }

        /// <summary>日志回调</summary>
        public Action<string>? LogCallback { get; init; }
    }

    /// <summary>
    /// 修改器核心接口，定义修改器的参数管理、几何变换和克隆契约
    /// </summary>
    public interface IModifier
    {
        /// <summary>修改器唯一标识</summary>
        Guid Id { get; }

        /// <summary>修改器名称</summary>
        string Name { get; }

        /// <summary>修改器类型名称</summary>
        string TypeName { get; }

        /// <summary>是否启用</summary>
        bool IsEnabled { get; set; }

        /// <summary>参数只读列表</summary>
        IReadOnlyList<ModifierParameter> Parameters { get; }

        /// <summary>
        /// 按名称获取参数
        /// </summary>
        /// <param name="name">参数名称</param>
        /// <returns>匹配的参数，未找到返回null</returns>
        ModifierParameter? GetParameter(string name);

        /// <summary>
        /// 按名称设置参数值
        /// </summary>
        /// <param name="name">参数名称</param>
        /// <param name="value">参数值</param>
        void SetParameter(string name, object value);

        /// <summary>
        /// 对输入几何体应用修改器变换
        /// </summary>
        /// <param name="input">输入几何体</param>
        /// <param name="context">执行上下文</param>
        /// <returns>变换后的几何体，失败返回null</returns>
        GeometryBase? Apply(GeometryBase? input, ModifierContext context);

        /// <summary>
        /// 深度克隆修改器
        /// </summary>
        /// <returns>克隆实例</returns>
        IModifier Clone();

        /// <summary>参数变更通知</summary>
        event Action<IModifier, string>? ParameterChanged;
    }

    /// <summary>
    /// 修改器堆栈接口，管理修改器的有序集合和链式应用
    /// </summary>
    public interface IModifierStack
    {
        /// <summary>堆栈名称</summary>
        string Name { get; }

        /// <summary>修改器只读列表</summary>
        IReadOnlyList<IModifier> Modifiers { get; }

        /// <summary>
        /// 添加修改器到堆栈末尾
        /// </summary>
        /// <param name="modifier">修改器实例</param>
        void AddModifier(IModifier modifier);

        /// <summary>
        /// 在指定位置插入修改器
        /// </summary>
        /// <param name="index">插入位置</param>
        /// <param name="modifier">修改器实例</param>
        void InsertModifier(int index, IModifier modifier);

        /// <summary>
        /// 按标识移除修改器
        /// </summary>
        /// <param name="id">修改器唯一标识</param>
        /// <returns>是否移除成功</returns>
        bool RemoveModifier(Guid id);

        /// <summary>
        /// 移动修改器到目标位置
        /// </summary>
        /// <param name="id">修改器唯一标识</param>
        /// <param name="newIndex">目标位置索引</param>
        void MoveModifier(Guid id, int newIndex);

        /// <summary>
        /// 设置修改器启用状态
        /// </summary>
        /// <param name="id">修改器唯一标识</param>
        /// <param name="enabled">是否启用</param>
        void SetModifierEnabled(Guid id, bool enabled);

        /// <summary>
        /// 依次应用所有已启用的修改器
        /// </summary>
        /// <param name="input">输入几何体</param>
        /// <param name="context">执行上下文</param>
        /// <returns>最终变换后的几何体</returns>
        GeometryBase? ApplyAll(GeometryBase? input, ModifierContext context);

        /// <summary>
        /// 获取指定修改器的中间结果
        /// </summary>
        /// <param name="id">修改器唯一标识</param>
        /// <returns>该修改器应用后的几何体</returns>
        GeometryBase? GetIntermediateResult(Guid id);

        /// <summary>堆栈变更通知</summary>
        event Action<IModifierStack>? StackChanged;
    }

    /// <summary>
    /// 修改器抽象基类，提供参数查找和类型分派赋值的通用实现
    /// </summary>
    public abstract class ModifierBase : IModifier
    {
        /// <summary>修改器唯一标识</summary>
        public Guid Id { get; } = Guid.NewGuid();

        /// <summary>修改器名称</summary>
        public abstract string Name { get; }

        /// <summary>修改器类型名称</summary>
        public abstract string TypeName { get; }

        /// <summary>是否启用</summary>
        public bool IsEnabled { get; set; } = true;

        /// <summary>参数只读列表</summary>
        public abstract IReadOnlyList<ModifierParameter> Parameters { get; }

        /// <summary>参数变更通知</summary>
        public event Action<IModifier, string>? ParameterChanged;

        /// <summary>
        /// 按名称获取参数
        /// </summary>
        /// <param name="name">参数名称</param>
        /// <returns>匹配的参数，未找到返回null</returns>
        public ModifierParameter? GetParameter(string name)
        {
            foreach (var p in Parameters)
            {
                if (p.Name == name)
                    return p;
            }
            return null;
        }

        /// <summary>
        /// 按名称设置参数值，根据参数类型自动分派
        /// </summary>
        /// <param name="name">参数名称</param>
        /// <param name="value">参数值</param>
        public void SetParameter(string name, object value)
        {
            var param = GetParameter(name);
            if (param is null) return;

            switch (param)
            {
                case FloatParameter fp when value is double d:
                    fp.Value = d;
                    break;
                case FloatParameter fp when value is float f:
                    fp.Value = f;
                    break;
                case FloatParameter fp when value is int i:
                    fp.Value = i;
                    break;
                case IntParameter ip when value is int iv:
                    ip.Value = iv;
                    break;
                case BoolParameter bp when value is bool b:
                    bp.Value = b;
                    break;
                case VectorParameter vp when value is Vector3d v:
                    vp.Value = v;
                    break;
                case EnumParameter ep when value is int idx:
                    ep.Value = idx;
                    break;
                case EnumParameter ep when value is string s:
                    {
                        var index = ep.Items.ToList().FindIndex(item => string.Equals(item, s, StringComparison.OrdinalIgnoreCase));
                        if (index >= 0) ep.Value = index;
                        break;
                    }
                case ColorParameter cp when value is Color4f c:
                    cp.Value = c;
                    break;
            }

            ParameterChanged?.Invoke(this, name);
        }

        /// <summary>
        /// 对输入几何体应用修改器变换
        /// </summary>
        /// <param name="input">输入几何体</param>
        /// <param name="context">执行上下文</param>
        /// <returns>变换后的几何体，失败返回null</returns>
        public abstract GeometryBase? Apply(GeometryBase? input, ModifierContext context);

        /// <summary>
        /// 深度克隆修改器
        /// </summary>
        /// <returns>克隆实例</returns>
        public abstract IModifier Clone();
    }

    /// <summary>
    /// 修改器堆栈实现，管理修改器有序集合、链式应用和中间结果缓存
    /// </summary>
    public class ModifierStack : IModifierStack
    {
        private readonly List<IModifier> _modifiers = [];
        private readonly Dictionary<Guid, GeometryBase?> _intermediateResults = [];

        /// <summary>堆栈名称</summary>
        public string Name { get; }

        /// <summary>修改器只读列表</summary>
        public IReadOnlyList<IModifier> Modifiers => _modifiers;

        /// <summary>堆栈变更通知</summary>
        public event Action<IModifierStack>? StackChanged;

        public ModifierStack(string name)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
        }

        /// <summary>
        /// 添加修改器到堆栈末尾
        /// </summary>
        /// <param name="modifier">修改器实例</param>
        public void AddModifier(IModifier modifier)
        {
            ArgumentNullException.ThrowIfNull(modifier);
            _modifiers.Add(modifier);
            InvalidateCache();
            StackChanged?.Invoke(this);
        }

        /// <summary>
        /// 在指定位置插入修改器
        /// </summary>
        /// <param name="index">插入位置</param>
        /// <param name="modifier">修改器实例</param>
        public void InsertModifier(int index, IModifier modifier)
        {
            ArgumentNullException.ThrowIfNull(modifier);
            _modifiers.Insert(index, modifier);
            InvalidateCache();
            StackChanged?.Invoke(this);
        }

        /// <summary>
        /// 按标识移除修改器
        /// </summary>
        /// <param name="id">修改器唯一标识</param>
        /// <returns>是否移除成功</returns>
        public bool RemoveModifier(Guid id)
        {
            for (int i = 0; i < _modifiers.Count; i++)
            {
                if (_modifiers[i].Id == id)
                {
                    _modifiers.RemoveAt(i);
                    InvalidateCache();
                    StackChanged?.Invoke(this);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 移动修改器到目标位置
        /// </summary>
        /// <param name="id">修改器唯一标识</param>
        /// <param name="newIndex">目标位置索引</param>
        public void MoveModifier(Guid id, int newIndex)
        {
            int currentIndex = -1;
            for (int i = 0; i < _modifiers.Count; i++)
            {
                if (_modifiers[i].Id == id)
                {
                    currentIndex = i;
                    break;
                }
            }

            if (currentIndex < 0) return;

            var modifier = _modifiers[currentIndex];
            _modifiers.RemoveAt(currentIndex);
            int clampedIndex = Math.Clamp(newIndex, 0, _modifiers.Count);
            _modifiers.Insert(clampedIndex, modifier);
            InvalidateCache();
            StackChanged?.Invoke(this);
        }

        /// <summary>
        /// 设置修改器启用状态
        /// </summary>
        /// <param name="id">修改器唯一标识</param>
        /// <param name="enabled">是否启用</param>
        public void SetModifierEnabled(Guid id, bool enabled)
        {
            foreach (var modifier in _modifiers)
            {
                if (modifier.Id == id)
                {
                    modifier.IsEnabled = enabled;
                    InvalidateCache();
                    StackChanged?.Invoke(this);
                    return;
                }
            }
        }

        /// <summary>
        /// 依次应用所有已启用的修改器
        /// </summary>
        /// <param name="input">输入几何体</param>
        /// <param name="context">执行上下文</param>
        /// <returns>最终变换后的几何体</returns>
        public GeometryBase? ApplyAll(GeometryBase? input, ModifierContext context)
        {
            InvalidateCache();
            GeometryBase? current = input;

            foreach (var modifier in _modifiers)
            {
                if (context.IsCancelled) break;
                if (!modifier.IsEnabled)
                {
                    _intermediateResults[modifier.Id] = current;
                    continue;
                }

                current = modifier.Apply(current, context);
                _intermediateResults[modifier.Id] = current;

                if (current is null) break;

                context.ProgressCallback?.Invoke(
                    (double)(_modifiers.IndexOf(modifier) + 1) / _modifiers.Count);
            }

            return current;
        }

        /// <summary>
        /// 获取指定修改器的中间结果
        /// </summary>
        /// <param name="id">修改器唯一标识</param>
        /// <returns>该修改器应用后的几何体</returns>
        public GeometryBase? GetIntermediateResult(Guid id)
        {
            return _intermediateResults.TryGetValue(id, out var result) ? result : null;
        }

        private void InvalidateCache()
        {
            _intermediateResults.Clear();
        }
    }

    /// <summary>
    /// 修改器撤销操作接口，定义修改器堆栈操作的执行与撤销契约
    /// </summary>
    public interface IModifierUndoAction
    {
        /// <summary>操作描述</summary>
        string Description { get; }

        /// <summary>操作创建时间</summary>
        DateTime CreatedAt { get; }

        /// <summary>
        /// 执行操作
        /// </summary>
        /// <returns>操作结果</returns>
        Result<VoidResult> Execute();

        /// <summary>
        /// 撤销操作
        /// </summary>
        /// <returns>操作结果</returns>
        Result<VoidResult> Undo();
    }

    /// <summary>
    /// 修改器堆栈撤销操作类型
    /// </summary>
    public enum ModifierStackActionType
    {
        /// <summary>添加修改器</summary>
        AddModifier,

        /// <summary>移除修改器</summary>
        RemoveModifier,

        /// <summary>设置修改器启用状态</summary>
        SetModifierEnabled
    }

    /// <summary>
    /// 修改器堆栈撤销操作，支持添加、移除、启用状态变更的撤销与重做
    /// </summary>
    public class ModifierStackUndoAction : IModifierUndoAction
    {
        private readonly ModifierStack _stack;
        private readonly ModifierStackActionType _actionType;
        private readonly IModifier? _modifier;
        private readonly int _index;
        private readonly bool _previousEnabledState;
        private readonly Guid _modifierId;

        /// <summary>操作描述</summary>
        public string Description { get; }

        /// <summary>操作创建时间</summary>
        public DateTime CreatedAt { get; } = DateTime.UtcNow;

        public ModifierStackUndoAction(
            ModifierStack stack,
            ModifierStackActionType actionType,
            IModifier? modifier = null,
            int index = -1,
            bool previousEnabledState = true)
        {
            _stack = stack ?? throw new ArgumentNullException(nameof(stack));
            _actionType = actionType;
            _modifier = modifier;
            _index = index;
            _previousEnabledState = previousEnabledState;
            _modifierId = modifier?.Id ?? Guid.Empty;

            Description = _actionType switch
            {
                ModifierStackActionType.AddModifier => $"添加修改器: {modifier?.Name ?? "未知"}",
                ModifierStackActionType.RemoveModifier => $"移除修改器: {modifier?.Name ?? "未知"}",
                ModifierStackActionType.SetModifierEnabled => $"设置修改器启用状态: {modifier?.Name ?? "未知"}",
                _ => "修改器堆栈操作"
            };
        }

        /// <summary>
        /// 执行操作
        /// </summary>
        /// <returns>操作结果</returns>
        public Result<VoidResult> Execute()
        {
            try
            {
                switch (_actionType)
                {
                    case ModifierStackActionType.AddModifier when _modifier is not null:
                        if (_index >= 0 && _index <= _stack.Modifiers.Count)
                            _stack.InsertModifier(_index, _modifier);
                        else
                            _stack.AddModifier(_modifier);
                        break;

                    case ModifierStackActionType.RemoveModifier:
                        _stack.RemoveModifier(_modifierId);
                        break;

                    case ModifierStackActionType.SetModifierEnabled:
                        _stack.SetModifierEnabled(_modifierId, !_previousEnabledState);
                        break;
                }

                return VoidResult.Success();
            }
            catch (Exception ex)
            {
                return VoidResult.Failure(ErrorCodes.Shared.InternalError, ex.Message, nameof(ModifierStackUndoAction));
            }
        }

        /// <summary>
        /// 撤销操作
        /// </summary>
        /// <returns>操作结果</returns>
        public Result<VoidResult> Undo()
        {
            try
            {
                switch (_actionType)
                {
                    case ModifierStackActionType.AddModifier when _modifier is not null:
                        _stack.RemoveModifier(_modifier.Id);
                        break;

                    case ModifierStackActionType.RemoveModifier when _modifier is not null:
                        if (_index >= 0 && _index <= _stack.Modifiers.Count)
                            _stack.InsertModifier(_index, _modifier);
                        else
                            _stack.AddModifier(_modifier);
                        break;

                    case ModifierStackActionType.SetModifierEnabled:
                        _stack.SetModifierEnabled(_modifierId, _previousEnabledState);
                        break;
                }

                return VoidResult.Success();
            }
            catch (Exception ex)
            {
                return VoidResult.Failure(ErrorCodes.Shared.InternalError, ex.Message, nameof(ModifierStackUndoAction));
            }
        }
    }
}
