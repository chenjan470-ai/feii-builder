namespace Feii.Shared.Commands
{
    /// <summary>
    /// 交互命令状态枚举，定义命令生命周期的所有可能状态
    /// <para>参考Rhino命令状态机（Idle/Running/WaitingForInput/Completed/Cancelled）</para>
    /// <para>和Blender Operator状态（RUNNING_MODAL/FINISHED/CANCELLED）</para>
    /// </summary>
    public enum InteractiveCommandState
    {
        /// <summary>空闲状态，无活动命令</summary>
        Idle,
        /// <summary>命令运行中，正在执行初始化逻辑</summary>
        Running,
        /// <summary>等待用户输入（点/数值/选择/字符串等），参考Rhino GetPoint.Get()</summary>
        WaitingInput,
        /// <summary>正在更新预览，参考Rhino DynamicDraw / Blender Modal绘制</summary>
        Previewing,
        /// <summary>命令成功完成，参考Rhino Result.Success / Blender OPERATOR_FINISHED</summary>
        Completed,
        /// <summary>命令被取消，参考Rhino Result.Cancel / Blender OPERATOR_CANCELLED</summary>
        Cancelled,
        /// <summary>命令被挂起，参考AutoCAD透明命令机制：执行透明命令时挂起当前命令</summary>
        Suspended
    }
}
