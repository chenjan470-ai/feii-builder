namespace Feii.Shared.UndoRedo
{
    /// <summary>
    /// 撤销策略类型
    /// 不同类型的操作使用不同的撤销机制，优化内存占用和撤销粒度
    /// 参考 RhinoCommon UndoRecording 和 Blender UndoStepType
    /// </summary>
    public enum UndoStrategyType
    {
        /// <summary>
        /// 通用策略
        /// 使用传统的 Command/Action 撤销模式，记录正向和逆向操作对
        /// 适用于大多数命令操作
        /// </summary>
        General = 0,

        /// <summary>
        /// 网格编辑策略
        /// 使用 BMLog 日志式细粒度撤销，记录拓扑操作日志
        /// 适用于顶点/边/面的添加、删除、修改操作
        /// 参考 Blender bmesh_log.cc
        /// </summary>
        MeshEdit = 1,

        /// <summary>
        /// 特征编辑策略
        /// 使用事务(Transaction)模式，将参数化特征操作作为原子单元
        /// 适用于特征树的创建、修改、删除操作
        /// 参考 FreeCAD App::Transaction
        /// </summary>
        FeatureEdit = 2,

        /// <summary>
        /// UI状态策略
        /// 使用轻量级快照模式，仅记录UI状态差异
        /// 适用于视图变换、选择状态、面板展开/折叠等操作
        /// </summary>
        UiState = 3
    }
}
