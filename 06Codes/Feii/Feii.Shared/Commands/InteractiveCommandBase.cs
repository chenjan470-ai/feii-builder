using System.Collections.Generic;
using Feii.Shared.Commands.Options;
using Feii.Shared.Logging;
using Feii.Shared.UndoRedo;

namespace Feii.Shared.Commands
{
    public abstract class InteractiveCommandBase : CommandBase
    {
        private static readonly ILogger _logger = LoggerFactory.GetStaticLogger(nameof(InteractiveCommandBase));
        private InteractiveCommandState _state = InteractiveCommandState.Idle;
        private InteractiveCommandState _stateBeforeSuspend = InteractiveCommandState.Idle;
        private ICommandContext? _context;
        private readonly Dictionary<string, object> _collectedInputs = new();
        private IGetInput? _activeGetInput;  // 当前活动的输入实例
        private string _currentPrompt = string.Empty;

        /// <summary>
        /// ★ [2026-06-23修复] 交互步骤列表（借鉴Rhino命令历史记录机制）
        /// Rhino使用AppearanceSettings.EchoPromptsToHistoryWindow控制是否将提示回显到历史窗口
        /// Feii通过记录交互步骤，在每次提示变更时将步骤写入历史命令区
        /// </summary>
        private readonly List<InteractionStep> _interactionSteps = new();
        private int _currentStepNumber;

        /// <summary>
        /// 待处理的撤销动作（在Cleanup清空状态前由CreateUndoAction捕获）
        /// 由CommandDispatcher在交互命令完成时通过TakeUndoAction获取
        /// </summary>
        private IUndoAction? _pendingUndoAction;

        /// <summary>
        /// ★ [2026-06-23修复] 获取交互步骤列表（用于历史记录）
        /// 借鉴Rhino的CommandHistoryWindowText机制
        /// </summary>
        public IReadOnlyList<InteractionStep> GetInteractionSteps() => _interactionSteps;

        /// <summary>
        /// ★ [2026-06-23修复] 记录交互步骤（借鉴Rhino的历史命令区机制）
        /// 每次用户输入时，记录当前步骤的类型、描述和输入值
        /// </summary>
        protected void RecordInteractionStep(string stepType, string description, object? inputValue, string inputDisplay)
        {
            _currentStepNumber++;
            var step = new InteractionStep(
                stepNumber: _currentStepNumber,
                stepType: stepType,
                description: description,
                inputValue: inputValue,
                inputDisplay: inputDisplay,
                executedAt: DateTime.Now,
                durationMs: 0  // 暂时不记录耗时
            );
            _interactionSteps.Add(step);
            _logger.LogInfo($"[交互步骤] {step.StepNumber}: [{step.StepType}] {step.Description}: {step.InputDisplay}");
        }

        /// <summary>
        /// 当前交互命令状态
        /// </summary>
        public InteractiveCommandState CurrentState => _state;

        /// <summary>
        /// 命令上下文
        /// </summary>
        public ICommandContext? CommandContext => _context;

        /// <summary>
        /// 获取当前提示文本（最近一次 ShowPrompt 设置的值）
        /// </summary>
        public string CurrentPrompt => _currentPrompt;

        /// <summary>
        /// 命令是否正在运行
        /// </summary>
        public bool IsRunning => _state is InteractiveCommandState.Running
            or InteractiveCommandState.WaitingInput
            or InteractiveCommandState.Previewing
            or InteractiveCommandState.Suspended;

        /// <summary>
        /// 命令上下文（保护级别）
        /// </summary>
        protected ICommandContext? Context => _context;

        /// <summary>
        /// 已收集的输入数据
        /// </summary>
        protected Dictionary<string, object> CollectedInputs => _collectedInputs;

        /// <summary>
        /// 命令标志
        /// </summary>
        public override CommandFlag Flags { get; } = CommandFlag.Undoable | CommandFlag.Interactive;

        protected OptionRegistry Options { get; } = new();

        /// <summary>
        /// 获取当前输入约束状态
        /// <para>参考 Rhino Tab 键约束机制：在交互过程中锁定距离或角度</para>
        /// </summary>
        public InputConstraint Constraint { get; } = new();

        /// <summary>
        /// 获取当前交互步骤的构造平面原点
        /// <para>参考 Rhino 的 CPlane 机制：交互命令可指定构造平面原点</para>
        /// <para>返回 null 表示使用默认的 XY 平面（Z=0）；返回 (X, Y, Z) 元组指定平面原点</para>
        /// <para>在高度指定步骤中，返回底面中心点，视口将使用垂直于相机视线的平面经过此点求交</para>
        /// <para>使鼠标上下移动可改变高度值</para>
        /// </summary>
        public virtual (double X, double Y, double Z)? ConstructionPlaneOrigin => null;

        /// <summary>
        /// 获取当前可见的命令选项提示文本列表
        /// </summary>
        public IEnumerable<string> GetVisibleOptionTexts() => Options.VisibleOptions.Select(o => o.PromptText);

        public event EventHandler<InteractivePromptEventArgs>? PromptChanged;
        public event EventHandler<InteractivePreviewEventArgs>? PreviewUpdated;
        public event EventHandler<InteractiveCommandState>? StateChanged;

        private readonly string _commandName;
        protected InteractiveCommandBase(string name) : base() { _commandName = name; }
        public override string Name => _commandName;

        /// <summary>
        /// ★ [2026-06-23修复] 借鉴Rhino的RunCommand(RhinoDoc doc, RunMode mode)设计
        /// 支持参数化执行和交互式执行两种模式：
        /// - 参数化执行：ICommandContext包含参数时，直接调用ExecuteWithCollectedInputs
        /// - 交互式执行：ICommandContext无参数时，启动交互式输入流程
        /// </summary>
        protected override CommandResult ExecuteCore(ICommandContext context)
        {
            _context = context;
            _collectedInputs.Clear();
            Options.ResetAll();

            // ★ [2026-06-23修复] 检查是否有参数，决定执行模式
            // 借鉴Rhino的RunCommand(RhinoDoc doc, RunMode mode)设计
            // Rhino根据RunMode参数决定执行逻辑：Script模式直接执行，Interactive模式启动交互
            // Feii根据ICommandContext的Parameters判断执行模式
            if (context.Parameters.Count > 0)
            {
                // ★ 参数化执行模式：直接调用ExecuteWithCollectedInputs
                // 将ICommandContext的参数转换为inputs字典
                foreach (var param in context.Parameters)
                {
                    _collectedInputs[param.Key] = param.Value;
                }

                _logger.LogInfo($"命令 '{Name}' 参数化执行，参数数量：{context.Parameters.Count}");
                SetState(InteractiveCommandState.Running);
                var result = ExecuteWithCollectedInputs(context, _collectedInputs);
                SetState(InteractiveCommandState.Completed);
                Cleanup();
                return result;
            }

            // ★ 交互式执行模式：启动交互式输入流程
            _logger.LogInfo($"命令 '{Name}' 交互式执行，等待用户输入");
            SetState(InteractiveCommandState.Running);
            OnStart();
            return CommandResult.Success($"Interactive command '{Name}' started, waiting for user input");
        }

        protected override void UndoCore(ICommandContext context)
        {
            SetState(InteractiveCommandState.Idle);
            Cleanup();
        }

        protected virtual void OnStart()
        {
            PromptForNextInput();
        }

        protected abstract void PromptForNextInput();

        public virtual bool HandleMouseDown(float screenX, float screenY, object? worldPoint)
        {
            return false;
        }

        public virtual bool HandleMouseMove(float screenX, float screenY, object? worldPoint)
        {
            return false;
        }

        public virtual bool HandleMouseUp(float screenX, float screenY, object? worldPoint)
        {
            return false;
        }

        /// <summary>
        /// 处理鼠标右键事件
        /// <para>参考 Rhino/AutoCAD 的右键行为：右键通常等效于 Enter 完成当前步骤</para>
        /// </summary>
        /// <returns>是否处理了该事件</returns>
        public virtual bool HandleRightClick()
        {
            // 默认行为：等效于 Enter
            OnEnterPressed();
            return true;
        }

        public virtual bool HandleKeyDown(string key, string? text = null)
        {
            if (key == "Escape")
            {
                Cancel();
                return true;
            }

            if (key == "Enter")
            {
                OnEnterPressed();
                return true;
            }

            // U键统一回退到上一步输入（参考 AutoCAD/Rhino 的 U 命令）
            // 子类通过重写 StepBack() 实现具体的回退逻辑
            if (key == "U" || key == "u")
            {
                return StepBack();
            }

            // Tab键切换约束模式（参考 Rhino Tab 键约束机制）
            if (key == "Tab")
            {
                return ToggleConstraintMode();
            }

            return false;
        }

        /// <summary>
        /// 回退到上一步输入
        /// <para>参考 AutoCAD/Rhino 的 U 命令：在交互过程中回退到上一个输入点</para>
        /// <para>子类重写以实现具体的回退逻辑（如删除最后一个点、删除已添加的对象等）</para>
        /// </summary>
        /// <returns>成功回退返回 true；无步可回退返回 false</returns>
        protected virtual bool StepBack() => false;

        /// <summary>
        /// 切换约束模式（参考 Rhino Tab 键约束机制）
        /// <para>Tab 键循环切换：无约束 → 距离约束 → 角度约束 → 无约束</para>
        /// <para>子类可重写以实现自定义的约束切换逻辑</para>
        /// </summary>
        /// <returns>成功切换返回 true；不支持约束返回 false</returns>
        protected virtual bool ToggleConstraintMode()
        {
            // 基类默认不处理约束切换，由子类按需重写
            return false;
        }

        /// <summary>
        /// 清除当前约束状态
        /// </summary>
        protected void ClearConstraint()
        {
            if (Constraint.Mode != ConstraintMode.None)
            {
                Constraint.Clear();
                PromptForNextInput();
            }
        }

        public virtual bool HandleTextInput(string input)
        {
            // 优先转发给当前活动的 Get* 输入实例
            if (_activeGetInput != null && _activeGetInput.IsWaitingForInput)
            {
                if (_activeGetInput.ProvideTextInput(input))
                {
                    return true;
                }
                // Get* 实例未处理该输入（如格式不匹配），继续尝试选项匹配
            }

            // 选项切换处理（单字符快捷键）
            if (!string.IsNullOrEmpty(input) && input.Length == 1)
            {
                var option = Options.GetOptionByShortName(input[0]);
                if (option != null)
                {
                    // ★ [2026-06-24修复] 记录选项切换步骤（参考Rhino命令历史反馈机制）
                    // Rhino在选项切换时会在命令历史区显示 "模式 = 起点终点" 这样的反馈
                    HandleOptionToggle(option);
                    var newValueDisplay = CommandOption.FormatValue(option.CurrentValue);
                    RecordInteractionStep("SelectOption", option.DisplayName, option.CurrentValue,
                        $"{option.DisplayName}={newValueDisplay}");
                    PromptForNextInput();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 设置当前活动的输入实例
        /// 当交互命令调用 Get* 类的 Get() 等待用户输入时调用
        /// </summary>
        /// <param name="getInput">输入实例（实现 IGetInput 接口）</param>
        protected void SetActiveGetInput(IGetInput? getInput)
        {
            _activeGetInput = getInput;
        }

        /// <summary>
        /// 获取当前活动的输入实例
        /// </summary>
        /// <returns>当前活动的输入实例，或 null</returns>
        protected IGetInput? GetActiveGetInput() => _activeGetInput;

        protected virtual void HandleOptionToggle(CommandOption option)
        {
            switch (option.Type)
            {
                case OptionType.Toggle:
                    option.CurrentValue = !(bool)option.CurrentValue;
                    break;
                case OptionType.Enum:
                    var enumType = option.CurrentValue.GetType();
                    var values = Enum.GetValues(enumType);
                    var currentIndex = Array.IndexOf(values, option.CurrentValue);
                    var nextIndex = (currentIndex + 1) % values.Length;
                    option.CurrentValue = values.GetValue(nextIndex)!;
                    break;
            }
        }

        protected virtual void OnEnterPressed() { }

        /// <summary>
        /// 触发 Enter 键事件（公开接口，供命令提示行等外部调用者使用）
        /// <para>参考 Rhino/AutoCAD 行为：交互命令运行中按 Enter 等效于完成当前步骤</para>
        /// </summary>
        public void TriggerEnterPressed() => OnEnterPressed();

        public virtual void RenderPreview(object? renderContext) { }

        public virtual void Complete()
        {
            if (_context == null)
                return;

            ExecuteWithCollectedInputs(_context, _collectedInputs);
            _pendingUndoAction = CreateUndoAction(); // 在Cleanup清空状态前捕获撤销数据
            SetState(InteractiveCommandState.Completed); // 触发事件时 TakeUndoAction 能取到值
            Cleanup();
        }

        /// <summary>
        /// 取消命令并回滚交互过程中已产生的文档修改
        /// <para>参考 AutoCAD/Rhino/FreeCAD 的 ESC 取消机制：取消命令时自动回滚所有修改</para>
        /// <para>通过调用 UndoCore 撤销已添加到文档的对象，确保文档状态一致</para>
        /// </summary>
        public virtual void Cancel()
        {
            // 取消前先回滚交互过程中已产生的文档修改（如连续直线模式已添加的线段）
            // UndoCore 由子类重写以删除已添加的对象，确保取消后文档状态一致
            if (_context is not null)
            {
                try
                {
                    UndoCore(_context);
                }
                catch (Exception ex)
                {
                    _logger.LogError($"取消命令 '{Name}' 时回滚失败：{ex.Message}", ex);
                }
            }
            SetState(InteractiveCommandState.Cancelled);
            Cleanup();
        }

        /// <summary>
        /// 挂起命令以执行透明命令
        /// <para>参考 AutoCAD 透明命令机制：执行透明命令（如 'ZOOM）时挂起当前命令</para>
        /// <para>挂起后命令状态变为 Suspended，保留所有已收集的输入和状态</para>
        /// <para>透明命令完成后通过 Resume() 恢复命令到挂起前的状态</para>
        /// </summary>
        public virtual void Suspend()
        {
            if (_state is InteractiveCommandState.Running
                or InteractiveCommandState.WaitingInput
                or InteractiveCommandState.Previewing)
            {
                _stateBeforeSuspend = _state;
                SetState(InteractiveCommandState.Suspended);
                _logger.LogDebug($"命令 '{Name}' 已挂起以执行透明命令，挂起前状态：{_stateBeforeSuspend}");
            }
        }

        /// <summary>
        /// 恢复被挂起的命令
        /// <para>参考 AutoCAD 透明命令机制：透明命令完成后恢复原命令</para>
        /// <para>恢复后命令回到挂起前的状态（Running/WaitingInput/Previewing）</para>
        /// <para>如果挂起前状态为 WaitingInput 或 Previewing，重新显示提示</para>
        /// </summary>
        public virtual void Resume()
        {
            if (_state == InteractiveCommandState.Suspended)
            {
                var previousState = _stateBeforeSuspend;
                _stateBeforeSuspend = InteractiveCommandState.Idle;

                switch (previousState)
                {
                    case InteractiveCommandState.Running:
                        SetState(InteractiveCommandState.Running);
                        _logger.LogDebug($"命令 '{Name}' 已从挂起状态恢复到 Running");
                        break;
                    case InteractiveCommandState.Previewing:
                        SetState(InteractiveCommandState.Previewing);
                        _logger.LogDebug($"命令 '{Name}' 已从挂起状态恢复到 Previewing");
                        break;
                    default:
                        // WaitingInput 或其他状态，恢复到 WaitingInput 并重新显示提示
                        SetState(InteractiveCommandState.WaitingInput);
                        PromptForNextInput();
                        _logger.LogDebug($"命令 '{Name}' 已从挂起状态恢复到 WaitingInput");
                        break;
                }
            }
        }

        /// <summary>
        /// 创建自包含的撤销动作
        /// 子类重写此方法以在Cleanup清空状态前捕获撤销所需数据
        /// 参考TransformUndoAction的自包含设计模式
        /// </summary>
        /// <returns>撤销动作；无需撤销时返回null</returns>
        public virtual IUndoAction? CreateUndoAction() => null;

        /// <summary>
        /// 获取并清除待处理的撤销动作
        /// 由CommandDispatcher在交互命令完成时调用
        /// </summary>
        /// <returns>待处理的撤销动作；无待处理动作时返回null</returns>
        public IUndoAction? TakeUndoAction()
        {
            var action = _pendingUndoAction;
            _pendingUndoAction = null;
            return action;
        }

        protected virtual void Cleanup()
        {
            _collectedInputs.Clear();
            Options.ResetAll();
            // ★ [P1-1修复] 清空交互步骤列表
            _interactionSteps.Clear();
            _currentStepNumber = 0;
        }

        /// <summary>
        /// ★ [P1-1修复] 记录交互步骤（参考Rhino命令历史记录机制）
        /// <para>每次用户输入后调用此方法，记录交互详情</para>
        /// </summary>
        /// <param name="stepType">步骤类型（如"PickPoint"、"PickObject"、"InputNumber"、"SelectOption"）</param>
        /// <param name="description">步骤描述（如"选择圆心点"、"选择半径"）</param>
        /// <param name="inputValue">用户输入值</param>
        /// <param name="inputDisplay">输入值的字符串表示</param>
        /// <param name="durationMs">步骤执行耗时（毫秒，可选）</param>
        protected void RecordInteractionStep(string stepType, string description, object? inputValue, string inputDisplay, long durationMs = 0)
        {
            _currentStepNumber++;
            var step = new InteractionStep(
                _currentStepNumber,
                stepType,
                description,
                inputValue,
                inputDisplay,
                DateTime.UtcNow,
                durationMs
            );
            _interactionSteps.Add(step);
            _logger.LogDebug($"[InteractiveCommand] 记录交互步骤 #{_currentStepNumber}: {stepType} - {description}: {inputDisplay}");
        }

        protected abstract CommandResult ExecuteWithCollectedInputs(
            ICommandContext context, Dictionary<string, object> inputs);

        protected void SetState(InteractiveCommandState newState)
        {
            if (_state == newState) return;
            _state = newState;
            StateChanged?.Invoke(this, newState);
        }

        protected void ShowPrompt(string prompt, InputMode inputMode = InputMode.Point)
        {
            _currentPrompt = prompt;
            SetState(InteractiveCommandState.WaitingInput);
            PromptChanged?.Invoke(this, new InteractivePromptEventArgs(prompt, inputMode));
        }

        /// <summary>
        /// 显示带选项的提示文本（参考Rhino命令行提示格式）
        /// <para>Rhino格式: "指定第一点 [封闭(P)=否  角度(A)=0]"</para>
        /// <para>方括号[]表示可选选项，圆括号()内为快捷键</para>
        /// </summary>
        /// <param name="mainPrompt">主提示文本</param>
        /// <param name="mode">输入模式</param>
        protected void ShowPromptWithOptions(string mainPrompt, InputMode mode = InputMode.Point)
        {
            var suffix = Options.BuildPromptSuffix();
            var fullPrompt = string.IsNullOrWhiteSpace(suffix)
                ? mainPrompt
                : $"{mainPrompt} [{suffix}]";
            ShowPrompt(fullPrompt, mode);
        }

        protected void UpdatePreview(object? previewData)
        {
            SetState(InteractiveCommandState.Previewing);
            _logger.LogDebug($"[InteractiveCommand] UpdatePreview: type={previewData?.GetType().Name ?? "null"}, hasSubscribers={PreviewUpdated != null}");
            PreviewUpdated?.Invoke(this, new InteractivePreviewEventArgs(previewData));
        }

        protected void AddInput(string key, object value)
        {
            _collectedInputs[key] = value;

            // ★ [P1-1修复] 自动记录交互步骤（参考Rhino命令历史记录机制）
            // 根据value类型推断步骤类型，使用当前提示作为描述
            // 注意：Feii.Shared不能依赖Feii.Core，所以使用Type.FullName判断而不是模式匹配
            var typeFullName = value.GetType().FullName;
            var stepType = typeFullName switch
            {
                "Feii.Core.Geometry.Point3d" => "PickPoint",
                "Feii.Core.Geometry.Vector3d" => "PickDirection",
                "System.Double" => "InputNumber",
                "System.Int32" => "InputInteger",
                "System.String" => "InputString",
                "System.Boolean" => "SelectOption",
                _ => "InputValue"
            };
            var description = !string.IsNullOrEmpty(_currentPrompt) ? _currentPrompt : key;
            var inputDisplay = value.ToString() ?? "未知";
            RecordInteractionStep(stepType, description, value, inputDisplay);
        }

        protected T? GetInput<T>(string key)
        {
            if (_collectedInputs.TryGetValue(key, out var value) && value is T typed)
                return typed;
            return default;
        }

        protected bool HasInput(string key)
        {
            return _collectedInputs.ContainsKey(key);
        }
    }
}
