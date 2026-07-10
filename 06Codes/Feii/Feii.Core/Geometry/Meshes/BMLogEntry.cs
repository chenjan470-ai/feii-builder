using System.Text;

namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 操作日志条目，记录一次网格操作的所有变更
    /// 包含顶点和面的添加、删除、修改前后的快照
    /// </summary>
    public class BMLogEntry
    {
        /// <summary>新增的顶点（持久化ID → 快照）</summary>
        public Dictionary<uint, BMLogVertSnapshot> AddedVerts { get; } = [];

        /// <summary>删除的顶点（持久化ID → 快照）</summary>
        public Dictionary<uint, BMLogVertSnapshot> DeletedVerts { get; } = [];

        /// <summary>修改前的顶点快照（持久化ID → 快照）</summary>
        public Dictionary<uint, BMLogVertSnapshot> ModifiedVertsOld { get; } = [];

        /// <summary>修改后的顶点快照（持久化ID → 快照）</summary>
        public Dictionary<uint, BMLogVertSnapshot> ModifiedVertsNew { get; } = [];

        /// <summary>新增的面（持久化ID → 快照）</summary>
        public Dictionary<uint, BMLogFaceSnapshot> AddedFaces { get; } = [];

        /// <summary>删除的面（持久化ID → 快照）</summary>
        public Dictionary<uint, BMLogFaceSnapshot> DeletedFaces { get; } = [];

        /// <summary>修改前的面快照（持久化ID → 快照）</summary>
        public Dictionary<uint, BMLogFaceSnapshot> ModifiedFacesOld { get; } = [];

        /// <summary>修改后的面快照（持久化ID → 快照）</summary>
        public Dictionary<uint, BMLogFaceSnapshot> ModifiedFacesNew { get; } = [];

        /// <summary>操作名称</summary>
        public string OperationName { get; }

        /// <summary>操作时间戳</summary>
        public DateTime Timestamp { get; }

        /// <summary>
        /// 构造操作日志条目
        /// </summary>
        /// <param name="operationName">操作名称</param>
        public BMLogEntry(string operationName)
        {
            OperationName = operationName;
            Timestamp = DateTime.Now;
        }

        /// <summary>
        /// 判断此条目是否为空（所有字典均无记录）
        /// </summary>
        public bool IsEmpty =>
            AddedVerts.Count == 0 &&
            DeletedVerts.Count == 0 &&
            ModifiedVertsOld.Count == 0 &&
            ModifiedVertsNew.Count == 0 &&
            AddedFaces.Count == 0 &&
            DeletedFaces.Count == 0 &&
            ModifiedFacesOld.Count == 0 &&
            ModifiedFacesNew.Count == 0;

        /// <summary>
        /// 获取操作摘要字符串，包含操作名称和各类变更的计数
        /// </summary>
        /// <returns>操作摘要</returns>
        public string GetSummary()
        {
            var sb = new StringBuilder();
            sb.Append($"[{OperationName}]");
            if (AddedVerts.Count > 0) sb.Append($" +V{AddedVerts.Count}");
            if (DeletedVerts.Count > 0) sb.Append($" -V{DeletedVerts.Count}");
            if (ModifiedVertsOld.Count > 0) sb.Append($" ~V{ModifiedVertsOld.Count}");
            if (AddedFaces.Count > 0) sb.Append($" +F{AddedFaces.Count}");
            if (DeletedFaces.Count > 0) sb.Append($" -F{DeletedFaces.Count}");
            if (ModifiedFacesOld.Count > 0) sb.Append($" ~F{ModifiedFacesOld.Count}");
            return sb.ToString();
        }
    }
}
