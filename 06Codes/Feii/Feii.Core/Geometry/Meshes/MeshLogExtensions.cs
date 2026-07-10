namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// Mesh 类的 BMLog 扩展方法
    /// 提供便捷的日志记录入口，自动捕获修改前快照
    /// </summary>
    public static class MeshLogExtensions
    {
        /// <summary>
        /// 为 Mesh 创建 BMLog 实例并初始化持久化ID映射
        /// </summary>
        /// <param name="mesh">网格实例</param>
        /// <returns>初始化完成的 BMLog 实例</returns>
        public static BMLog CreateLog(this Mesh mesh)
        {
            return new BMLog(mesh);
        }

        /// <summary>
        /// 开始操作记录
        /// </summary>
        /// <param name="mesh">网格实例（未直接使用，保持扩展方法签名一致性）</param>
        /// <param name="log">BMLog 实例</param>
        /// <param name="name">操作名称</param>
        /// <returns>新创建的日志条目</returns>
        public static BMLogEntry BeginMeshOperation(this Mesh mesh, BMLog log, string name)
        {
            ArgumentNullException.ThrowIfNull(log);
            log.BeginOperation(name);
            return log.CurrentEntry!;
        }

        /// <summary>
        /// 记录顶点变更（仅捕获修改前快照）
        /// 必须在修改顶点前调用，以正确捕获修改前的状态
        /// 修改后的快照将在 EndOperation 时自动从网格当前状态捕获
        /// </summary>
        /// <param name="mesh">网格实例</param>
        /// <param name="log">BMLog 实例</param>
        /// <param name="vertexIndex">待修改的顶点索引</param>
        public static void LogVertexChange(this Mesh mesh, BMLog log, int vertexIndex)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            ArgumentNullException.ThrowIfNull(log);

            if (!log.TryGetVertId(vertexIndex, out var vertId))
                return; // 顶点尚未分配ID（不应发生），静默跳过

            var oldSnapshot = BMLogVertSnapshot.Capture(mesh, vertexIndex);
            log.LogVertModifyBefore(vertId, in oldSnapshot);
        }

        /// <summary>
        /// 记录面变更（仅捕获修改前快照）
        /// 必须在修改面前调用，以正确捕获修改前的状态
        /// 修改后的快照将在 EndOperation 时自动从网格当前状态捕获
        /// </summary>
        /// <param name="mesh">网格实例</param>
        /// <param name="log">BMLog 实例</param>
        /// <param name="faceIndex">待修改的面索引</param>
        public static void LogFaceChange(this Mesh mesh, BMLog log, int faceIndex)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            ArgumentNullException.ThrowIfNull(log);

            if (!log.TryGetFaceId(faceIndex, out var faceId))
                return; // 面尚未分配ID，静默跳过

            var oldSnapshot = BMLogFaceSnapshot.Capture(mesh, faceIndex);
            log.LogFaceModifyBefore(faceId, in oldSnapshot);
        }
    }
}
