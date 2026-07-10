using Feii.Core.Geometry;
using Feii.Shared.Types;

namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格拓扑操作日志，管理细粒度撤销/重做
    /// 参考 Blender bmesh_log.cc 设计，适配 Feii 的 Mesh 类
    /// 使用持久化ID（而非指针）追踪顶点和面，支持数组索引偏移后的正确重映射
    /// </summary>
    public class BMLog
    {
        /// <summary>关联的网格实例</summary>
        private readonly Mesh _mesh;

        /// <summary>下一个可用ID（从1开始，0=无效ID）</summary>
        private uint _nextId = 1;

        /// <summary>ID到顶点索引映射</summary>
        private readonly Dictionary<uint, int> _idToVertIndex = [];

        /// <summary>顶点索引到ID映射</summary>
        private readonly Dictionary<int, uint> _vertIndexToId = [];

        /// <summary>ID到面索引映射</summary>
        private readonly Dictionary<uint, int> _idToFaceIndex = [];

        /// <summary>面索引到ID映射</summary>
        private readonly Dictionary<int, uint> _faceIndexToId = [];

        /// <summary>操作日志条目列表</summary>
        private readonly List<BMLogEntry> _entries = [];

        /// <summary>当前正在记录的条目</summary>
        private BMLogEntry? _currentEntry;

        /// <summary>撤销位置索引（指向下一个可撤销的条目）</summary>
        private int _undoIndex;

        /// <summary>
        /// 构造网格操作日志
        /// </summary>
        /// <param name="mesh">关联的网格实例</param>
        public BMLog(Mesh mesh)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            _mesh = mesh;
            InitializeIds();
        }

        /// <summary>是否可以撤销</summary>
        public bool CanUndo => _undoIndex > 0;

        /// <summary>是否可以重做</summary>
        public bool CanRedo => _undoIndex < _entries.Count;

        /// <summary>日志条目总数</summary>
        public int EntryCount => _entries.Count;

        /// <summary>可撤销的条目数</summary>
        public int UndoableCount => _undoIndex;

        /// <summary>当前正在记录的条目</summary>
        public BMLogEntry? CurrentEntry => _currentEntry;

        /// <summary>
        /// 为现有顶点和面分配持久化ID
        /// 在构造函数中自动调用，也可在网格结构变化后手动调用重建映射
        /// </summary>
        public void InitializeIds()
        {
            _idToVertIndex.Clear();
            _vertIndexToId.Clear();
            _idToFaceIndex.Clear();
            _faceIndexToId.Clear();

            for (int i = 0; i < _mesh.Vertices.Count; i++)
            {
                var id = _nextId++;
                _idToVertIndex[id] = i;
                _vertIndexToId[i] = id;
            }

            for (int i = 0; i < _mesh.Faces.Count; i++)
            {
                var id = _nextId++;
                _idToFaceIndex[id] = i;
                _faceIndexToId[i] = id;
            }
        }

        /// <summary>
        /// 开始记录一个操作
        /// </summary>
        /// <param name="name">操作名称</param>
        /// <exception cref="InvalidOperationException">已有操作正在记录时抛出</exception>
        public void BeginOperation(string name)
        {
            if (_currentEntry is not null)
                throw new InvalidOperationException("已有操作正在记录中，请先调用 EndOperation");

            _currentEntry = new BMLogEntry(name);
        }

        /// <summary>
        /// 记录顶点添加
        /// 在顶点被添加到网格后调用
        /// </summary>
        /// <param name="vertexIndex">新添加的顶点索引</param>
        public void LogVertAdd(int vertexIndex)
        {
            EnsureRecording();
            var id = AllocateVertId(vertexIndex);
            var snapshot = BMLogVertSnapshot.Capture(_mesh, vertexIndex);
            _currentEntry!.AddedVerts[id] = snapshot;
        }

        /// <summary>
        /// 记录顶点删除
        /// 在顶点从网格中移除前调用，snapshot 应已捕获顶点的当前状态
        /// </summary>
        /// <param name="vertId">顶点持久化ID</param>
        /// <param name="snapshot">顶点删除前的快照</param>
        public void LogVertRemove(uint vertId, in BMLogVertSnapshot snapshot)
        {
            EnsureRecording();
            if (vertId == 0)
                throw new ArgumentOutOfRangeException(nameof(vertId), "顶点ID不能为0");
            _currentEntry!.DeletedVerts[vertId] = snapshot;
            RemoveVertId(vertId);
        }

        /// <summary>
        /// 记录顶点修改
        /// </summary>
        /// <param name="vertId">顶点持久化ID</param>
        /// <param name="oldSnapshot">修改前的顶点快照</param>
        /// <param name="newSnapshot">修改后的顶点快照</param>
        public void LogVertModify(uint vertId, in BMLogVertSnapshot oldSnapshot, in BMLogVertSnapshot newSnapshot)
        {
            EnsureRecording();
            if (vertId == 0)
                throw new ArgumentOutOfRangeException(nameof(vertId), "顶点ID不能为0");
            _currentEntry!.ModifiedVertsOld[vertId] = oldSnapshot;
            _currentEntry!.ModifiedVertsNew[vertId] = newSnapshot;
        }

        /// <summary>
        /// 记录面添加
        /// 在面被添加到网格后调用
        /// </summary>
        /// <param name="faceIndex">新添加的面索引</param>
        public void LogFaceAdd(int faceIndex)
        {
            EnsureRecording();
            var id = AllocateFaceId(faceIndex);
            var snapshot = CaptureFaceSnapshotWithVertIds(faceIndex);
            _currentEntry!.AddedFaces[id] = snapshot;
        }

        /// <summary>
        /// 记录面删除
        /// 在面从网格中移除前调用，snapshot 应已捕获面的当前状态
        /// </summary>
        /// <param name="faceId">面持久化ID</param>
        /// <param name="snapshot">面删除前的快照</param>
        public void LogFaceRemove(uint faceId, in BMLogFaceSnapshot snapshot)
        {
            EnsureRecording();
            if (faceId == 0)
                throw new ArgumentOutOfRangeException(nameof(faceId), "面ID不能为0");
            // 用当前ID映射补充顶点持久化ID
            var enriched = EnrichFaceSnapshotWithVertIds(in snapshot);
            _currentEntry!.DeletedFaces[faceId] = enriched;
            RemoveFaceId(faceId);
        }

        /// <summary>
        /// 记录面修改
        /// </summary>
        /// <param name="faceId">面持久化ID</param>
        /// <param name="oldSnapshot">修改前的面快照</param>
        /// <param name="newSnapshot">修改后的面快照</param>
        public void LogFaceModify(uint faceId, in BMLogFaceSnapshot oldSnapshot, in BMLogFaceSnapshot newSnapshot)
        {
            EnsureRecording();
            if (faceId == 0)
                throw new ArgumentOutOfRangeException(nameof(faceId), "面ID不能为0");
            _currentEntry!.ModifiedFacesOld[faceId] = EnrichFaceSnapshotWithVertIds(in oldSnapshot);
            _currentEntry!.ModifiedFacesNew[faceId] = EnrichFaceSnapshotWithVertIds(in newSnapshot);
        }

        /// <summary>
        /// 仅记录顶点修改前的快照
        /// 修改后的快照将在 EndOperation 时自动从网格当前状态捕获
        /// 适用于"先记录再修改"的使用模式：调用此方法捕获旧状态，然后修改顶点，最后调用 EndOperation
        /// </summary>
        /// <param name="vertId">顶点持久化ID</param>
        /// <param name="oldSnapshot">修改前的顶点快照</param>
        public void LogVertModifyBefore(uint vertId, in BMLogVertSnapshot oldSnapshot)
        {
            EnsureRecording();
            if (vertId == 0)
                throw new ArgumentOutOfRangeException(nameof(vertId), "顶点ID不能为0");
            _currentEntry!.ModifiedVertsOld[vertId] = oldSnapshot;
        }

        /// <summary>
        /// 仅记录面修改前的快照
        /// 修改后的快照将在 EndOperation 时自动从网格当前状态捕获
        /// 适用于"先记录再修改"的使用模式：调用此方法捕获旧状态，然后修改面，最后调用 EndOperation
        /// </summary>
        /// <param name="faceId">面持久化ID</param>
        /// <param name="oldSnapshot">修改前的面快照</param>
        public void LogFaceModifyBefore(uint faceId, in BMLogFaceSnapshot oldSnapshot)
        {
            EnsureRecording();
            if (faceId == 0)
                throw new ArgumentOutOfRangeException(nameof(faceId), "面ID不能为0");
            _currentEntry!.ModifiedFacesOld[faceId] = EnrichFaceSnapshotWithVertIds(in oldSnapshot);
        }

        /// <summary>
        /// 结束当前操作记录
        /// 自动为仅记录了修改前快照的顶点/面捕获修改后快照
        /// 若当前条目为空则丢弃；若存在可重做条目则先截断
        /// </summary>
        /// <exception cref="InvalidOperationException">无操作正在记录时抛出</exception>
        public void EndOperation()
        {
            if (_currentEntry is null)
                throw new InvalidOperationException("没有正在记录的操作");

            // 自动捕获修改后快照：如果 ModifiedVertsOld 有记录但 ModifiedVertsNew 没有，
            // 说明通过 LogVertexChange 仅记录了修改前状态，此处自动捕获修改后状态
            AutoCaptureModifiedVertSnapshots();
            AutoCaptureModifiedFaceSnapshots();

            // 比较并移除实际未变更的条目（old == new 表示无实际修改）
            RemoveUnchangedVertModifications();
            RemoveUnchangedFaceModifications();

            // 空操作直接丢弃
            if (_currentEntry.IsEmpty)
            {
                _currentEntry = null;
                return;
            }

            // 截断可重做的条目（新操作使重做历史失效）
            if (_undoIndex < _entries.Count)
            {
                _entries.RemoveRange(_undoIndex, _entries.Count - _undoIndex);
            }

            _entries.Add(_currentEntry);
            _undoIndex = _entries.Count;
            _currentEntry = null;
        }

        /// <summary>
        /// 撤销最近一个操作
        /// </summary>
        /// <returns>是否成功撤销</returns>
        public bool Undo()
        {
            if (!CanUndo)
                return false;

            var entry = _entries[_undoIndex - 1];

            // 执行顺序：
            // 1. 恢复修改的面（用旧快照替换，顶点ID→当前索引重映射）
            // 2. 恢复修改的顶点（用旧快照替换位置/法线等）
            // 3. 删除新增的面（从后向前删除，避免索引偏移）
            // 4. 删除新增的顶点（从后向前删除）
            // 5. 添加回删除的顶点（追加到末尾，重建ID映射）
            // 6. 添加回删除的面（用顶点ID重映射索引，重建ID映射）

            RestoreModifiedFaces(entry.ModifiedFacesOld);
            RestoreModifiedVerts(entry.ModifiedVertsOld);
            RemoveAddedFaces(entry.AddedFaces);
            RemoveAddedVerts(entry.AddedVerts);
            AddDeletedVerts(entry.DeletedVerts);
            AddDeletedFaces(entry.DeletedFaces);

            _undoIndex--;
            return true;
        }

        /// <summary>
        /// 重做最近一个被撤销的操作
        /// </summary>
        /// <returns>是否成功重做</returns>
        public bool Redo()
        {
            if (!CanRedo)
                return false;

            var entry = _entries[_undoIndex];

            // 执行顺序（撤销的逆序）：
            // 1. 删除之前恢复的面
            // 2. 删除之前恢复的顶点
            // 3. 添加之前删除的顶点
            // 4. 添加之前删除的面
            // 5. 应用修改后的顶点新值
            // 6. 应用修改后的面新值

            RemoveDeletedFaces(entry.DeletedFaces);
            RemoveDeletedVerts(entry.DeletedVerts);
            AddAddedVerts(entry.AddedVerts);
            AddAddedFaces(entry.AddedFaces);
            RestoreModifiedVerts(entry.ModifiedVertsNew);
            RestoreModifiedFaces(entry.ModifiedFacesNew);

            _undoIndex++;
            return true;
        }

        #region ID分配与映射

        /// <summary>
        /// 为顶点分配新的持久化ID
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>分配的持久化ID</returns>
        public uint AllocateVertId(int vertexIndex)
        {
            var id = _nextId++;
            _idToVertIndex[id] = vertexIndex;
            _vertIndexToId[vertexIndex] = id;
            return id;
        }

        /// <summary>
        /// 为面分配新的持久化ID
        /// </summary>
        /// <param name="faceIndex">面索引</param>
        /// <returns>分配的持久化ID</returns>
        public uint AllocateFaceId(int faceIndex)
        {
            var id = _nextId++;
            _idToFaceIndex[id] = faceIndex;
            _faceIndexToId[faceIndex] = id;
            return id;
        }

        /// <summary>
        /// 移除顶点ID映射
        /// </summary>
        /// <param name="id">顶点持久化ID</param>
        public void RemoveVertId(uint id)
        {
            if (_idToVertIndex.TryGetValue(id, out var index))
            {
                _idToVertIndex.Remove(id);
                _vertIndexToId.Remove(index);
            }
        }

        /// <summary>
        /// 移除面ID映射
        /// </summary>
        /// <param name="id">面持久化ID</param>
        public void RemoveFaceId(uint id)
        {
            if (_idToFaceIndex.TryGetValue(id, out var index))
            {
                _idToFaceIndex.Remove(id);
                _faceIndexToId.Remove(index);
            }
        }

        /// <summary>
        /// 通过顶点索引查询持久化ID
        /// </summary>
        /// <param name="index">顶点索引</param>
        /// <param name="id">输出的持久化ID</param>
        /// <returns>是否找到</returns>
        public bool TryGetVertId(int index, out uint id) => _vertIndexToId.TryGetValue(index, out id);

        /// <summary>
        /// 通过面索引查询持久化ID
        /// </summary>
        /// <param name="index">面索引</param>
        /// <param name="id">输出的持久化ID</param>
        /// <returns>是否找到</returns>
        public bool TryGetFaceId(int index, out uint id) => _faceIndexToId.TryGetValue(index, out id);

        /// <summary>
        /// 通过持久化ID查询顶点索引
        /// </summary>
        /// <param name="id">持久化ID</param>
        /// <param name="index">输出的顶点索引</param>
        /// <returns>是否找到</returns>
        public bool TryGetVertIndex(uint id, out int index) => _idToVertIndex.TryGetValue(id, out index);

        /// <summary>
        /// 通过持久化ID查询面索引
        /// </summary>
        /// <param name="id">持久化ID</param>
        /// <param name="index">输出的面索引</param>
        /// <returns>是否找到</returns>
        public bool TryGetFaceIndex(uint id, out int index) => _idToFaceIndex.TryGetValue(id, out index);

        #endregion

        #region 撤销/重做内部实现

        /// <summary>
        /// 恢复修改的面到指定快照状态
        /// 使用快照中的顶点持久化ID重映射到当前顶点索引
        /// </summary>
        private void RestoreModifiedFaces(Dictionary<uint, BMLogFaceSnapshot> snapshots)
        {
            foreach (var (faceId, snapshot) in snapshots)
            {
                if (!_idToFaceIndex.TryGetValue(faceId, out var faceIndex))
                    continue;
                if (faceIndex < 0 || faceIndex >= _mesh.Faces.Count)
                    continue;

                var remappedIndices = RemapFaceVertexIds(snapshot.VertexIds);
                var face = CreateMeshFace(snapshot.FaceType, remappedIndices);
                face.Normal = snapshot.Normal;
                _mesh.Faces[faceIndex] = face;
            }
        }

        /// <summary>
        /// 恢复修改的顶点到指定快照状态
        /// </summary>
        private void RestoreModifiedVerts(Dictionary<uint, BMLogVertSnapshot> snapshots)
        {
            foreach (var (vertId, snapshot) in snapshots)
            {
                if (!_idToVertIndex.TryGetValue(vertId, out var vertIndex))
                    continue;
                if (vertIndex < 0 || vertIndex >= _mesh.Vertices.Count)
                    continue;

                _mesh.Vertices[vertIndex] = snapshot.Position;
                if (_mesh.HasVertexNormals && vertIndex < _mesh.Normals.Count)
                    _mesh.Normals[vertIndex] = snapshot.Normal;
                if (snapshot.Color.HasValue && _mesh.HasVertexColors && vertIndex < _mesh.Colors.Count)
                    _mesh.Colors[vertIndex] = snapshot.Color.Value;
                if (snapshot.TextureCoordinate.HasValue && _mesh.HasTextureCoordinates
                    && vertIndex < _mesh.TextureCoordinates.Count)
                    _mesh.TextureCoordinates[vertIndex] = snapshot.TextureCoordinate.Value;
            }
        }

        /// <summary>
        /// 删除新增的面（撤销时调用）
        /// 按索引从后向前删除，避免索引偏移导致错位
        /// </summary>
        private void RemoveAddedFaces(Dictionary<uint, BMLogFaceSnapshot> addedFaces)
        {
            if (addedFaces.Count == 0) return;

            // 按当前索引降序排列，从后向前删除
            var sorted = new List<(uint Id, int Index)>(addedFaces.Count);
            foreach (var id in addedFaces.Keys)
            {
                if (_idToFaceIndex.TryGetValue(id, out var index))
                    sorted.Add((id, index));
            }
            sorted.Sort((a, b) => b.Index.CompareTo(a.Index));

            foreach (var (id, index) in sorted)
            {
                if (index < 0 || index >= _mesh.Faces.Count)
                    continue;

                _mesh.Faces.RemoveAt(index);

                // 移除该面的ID映射
                _idToFaceIndex.Remove(id);
                _faceIndexToId.Remove(index);

                // 更新所有索引 > index 的面的ID映射（索引减1）
                DecrementFaceIdMappingsAfterIndex(index);
            }
        }

        /// <summary>
        /// 删除新增的顶点（撤销时调用）
        /// 按索引从后向前删除，避免索引偏移导致错位
        /// 同时移除关联的法线、颜色、纹理坐标
        /// </summary>
        private void RemoveAddedVerts(Dictionary<uint, BMLogVertSnapshot> addedVerts)
        {
            if (addedVerts.Count == 0) return;

            // 按当前索引降序排列
            var sorted = new List<(uint Id, int Index)>(addedVerts.Count);
            foreach (var id in addedVerts.Keys)
            {
                if (_idToVertIndex.TryGetValue(id, out var index))
                    sorted.Add((id, index));
            }
            sorted.Sort((a, b) => a.Index.CompareTo(b.Index));

            // 从后向前删除
            for (int i = sorted.Count - 1; i >= 0; i--)
            {
                var (id, index) = sorted[i];
                if (index < 0 || index >= _mesh.Vertices.Count)
                    continue;

                bool hadNormals = _mesh.HasVertexNormals;
                bool hadColors = _mesh.HasVertexColors;
                bool hadUVs = _mesh.HasTextureCoordinates;

                _mesh.Vertices.RemoveAt(index);
                if (hadNormals && index < _mesh.Normals.Count)
                    _mesh.Normals.RemoveAt(index);
                if (hadColors && index < _mesh.Colors.Count)
                    _mesh.Colors.RemoveAt(index);
                if (hadUVs && index < _mesh.TextureCoordinates.Count)
                    _mesh.TextureCoordinates.RemoveAt(index);

                // 移除该顶点的ID映射
                _idToVertIndex.Remove(id);
                _vertIndexToId.Remove(index);

                // 更新所有索引 > index 的顶点ID映射（索引减1）
                DecrementVertIdMappingsAfterIndex(index);
            }
        }

        /// <summary>
        /// 添加回删除的顶点（撤销时调用）
        /// 顶点追加到末尾，重建ID映射
        /// </summary>
        private void AddDeletedVerts(Dictionary<uint, BMLogVertSnapshot> deletedVerts)
        {
            foreach (var (vertId, snapshot) in deletedVerts)
            {
                bool hadNormals = _mesh.HasVertexNormals;
                bool hadColors = _mesh.HasVertexColors;
                bool hadUVs = _mesh.HasTextureCoordinates;

                int newIdx = _mesh.Vertices.AddVertex(snapshot.Position);
                if (hadNormals)
                    _mesh.Normals.AddNormal(snapshot.Normal);
                if (hadColors && snapshot.Color.HasValue)
                    _mesh.Colors.AddColor(snapshot.Color.Value);
                else if (hadColors)
                    _mesh.Colors.AddColor(default);
                if (hadUVs && snapshot.TextureCoordinate.HasValue)
                    _mesh.TextureCoordinates.AddTextureCoordinate(snapshot.TextureCoordinate.Value);
                else if (hadUVs)
                    _mesh.TextureCoordinates.AddTextureCoordinate(default);

                // 重建ID映射
                _idToVertIndex[vertId] = newIdx;
                _vertIndexToId[newIdx] = vertId;
            }
        }

        /// <summary>
        /// 添加回删除的面（撤销时调用）
        /// 使用快照中的顶点持久化ID重映射到当前顶点索引
        /// </summary>
        private void AddDeletedFaces(Dictionary<uint, BMLogFaceSnapshot> deletedFaces)
        {
            foreach (var (faceId, snapshot) in deletedFaces)
            {
                var remappedIndices = RemapFaceVertexIds(snapshot.VertexIds);
                var face = CreateMeshFace(snapshot.FaceType, remappedIndices);
                face.Normal = snapshot.Normal;
                int newIdx = _mesh.Faces.AddFace(face);

                // 重建面ID映射
                _idToFaceIndex[faceId] = newIdx;
                _faceIndexToId[newIdx] = faceId;
            }
        }

        /// <summary>
        /// 删除之前恢复的顶点（重做时调用）
        /// 逻辑与 RemoveAddedVerts 相同
        /// </summary>
        private void RemoveDeletedVerts(Dictionary<uint, BMLogVertSnapshot> deletedVerts)
        {
            RemoveAddedVerts(deletedVerts);
        }

        /// <summary>
        /// 删除之前恢复的面（重做时调用）
        /// 逻辑与 RemoveAddedFaces 相同
        /// </summary>
        private void RemoveDeletedFaces(Dictionary<uint, BMLogFaceSnapshot> deletedFaces)
        {
            RemoveAddedFaces(deletedFaces);
        }

        /// <summary>
        /// 添加之前删除的顶点（重做时调用）
        /// 逻辑与 AddDeletedVerts 相同
        /// </summary>
        private void AddAddedVerts(Dictionary<uint, BMLogVertSnapshot> addedVerts)
        {
            AddDeletedVerts(addedVerts);
        }

        /// <summary>
        /// 添加之前删除的面（重做时调用）
        /// 逻辑与 AddDeletedFaces 相同
        /// </summary>
        private void AddAddedFaces(Dictionary<uint, BMLogFaceSnapshot> addedFaces)
        {
            AddDeletedFaces(addedFaces);
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 确保当前有操作正在记录
        /// </summary>
        private void EnsureRecording()
        {
            if (_currentEntry is null)
                throw new InvalidOperationException("请先调用 BeginOperation 开始记录操作");
        }

        /// <summary>
        /// 自动捕获顶点修改后的快照
        /// 对于 ModifiedVertsOld 中有记录但 ModifiedVertsNew 中没有的顶点，
        /// 从网格当前状态捕获修改后的快照
        /// </summary>
        private void AutoCaptureModifiedVertSnapshots()
        {
            if (_currentEntry is null) return;

            var idsToCapture = new List<uint>();
            foreach (var vertId in _currentEntry.ModifiedVertsOld.Keys)
            {
                if (!_currentEntry.ModifiedVertsNew.ContainsKey(vertId))
                    idsToCapture.Add(vertId);
            }

            foreach (var vertId in idsToCapture)
            {
                if (!_idToVertIndex.TryGetValue(vertId, out var vertIndex))
                    continue;
                if (vertIndex < 0 || vertIndex >= _mesh.Vertices.Count)
                    continue;

                var newSnapshot = BMLogVertSnapshot.Capture(_mesh, vertIndex);
                _currentEntry.ModifiedVertsNew[vertId] = newSnapshot;
            }
        }

        /// <summary>
        /// 自动捕获面修改后的快照
        /// 对于 ModifiedFacesOld 中有记录但 ModifiedFacesNew 中没有的面，
        /// 从网格当前状态捕获修改后的快照（包含顶点持久化ID）
        /// </summary>
        private void AutoCaptureModifiedFaceSnapshots()
        {
            if (_currentEntry is null) return;

            var idsToCapture = new List<uint>();
            foreach (var faceId in _currentEntry.ModifiedFacesOld.Keys)
            {
                if (!_currentEntry.ModifiedFacesNew.ContainsKey(faceId))
                    idsToCapture.Add(faceId);
            }

            foreach (var faceId in idsToCapture)
            {
                if (!_idToFaceIndex.TryGetValue(faceId, out var faceIndex))
                    continue;
                if (faceIndex < 0 || faceIndex >= _mesh.Faces.Count)
                    continue;

                var newSnapshot = CaptureFaceSnapshotWithVertIds(faceIndex);
                _currentEntry.ModifiedFacesNew[faceId] = newSnapshot;
            }
        }

        /// <summary>
        /// 移除实际未发生变更的顶点修改记录
        /// 比较修改前后的快照，若完全相等则从两个字典中同时移除
        /// </summary>
        private void RemoveUnchangedVertModifications()
        {
            if (_currentEntry is null) return;

            var unchangedIds = new List<uint>();
            foreach (var (vertId, oldSnapshot) in _currentEntry.ModifiedVertsOld)
            {
                if (_currentEntry.ModifiedVertsNew.TryGetValue(vertId, out var newSnapshot)
                    && oldSnapshot.Equals(newSnapshot))
                {
                    unchangedIds.Add(vertId);
                }
            }

            foreach (var vertId in unchangedIds)
            {
                _currentEntry.ModifiedVertsOld.Remove(vertId);
                _currentEntry.ModifiedVertsNew.Remove(vertId);
            }
        }

        /// <summary>
        /// 移除实际未发生变更的面修改记录
        /// 比较修改前后的快照，若完全相等则从两个字典中同时移除
        /// </summary>
        private void RemoveUnchangedFaceModifications()
        {
            if (_currentEntry is null) return;

            var unchangedIds = new List<uint>();
            foreach (var (faceId, oldSnapshot) in _currentEntry.ModifiedFacesOld)
            {
                if (_currentEntry.ModifiedFacesNew.TryGetValue(faceId, out var newSnapshot)
                    && oldSnapshot.Equals(newSnapshot))
                {
                    unchangedIds.Add(faceId);
                }
            }

            foreach (var faceId in unchangedIds)
            {
                _currentEntry.ModifiedFacesOld.Remove(faceId);
                _currentEntry.ModifiedFacesNew.Remove(faceId);
            }
        }

        /// <summary>
        /// 使用当前ID映射补充面快照的顶点持久化ID
        /// </summary>
        /// <param name="snapshot">原始面快照</param>
        /// <returns>包含顶点ID的面快照</returns>
        private BMLogFaceSnapshot EnrichFaceSnapshotWithVertIds(in BMLogFaceSnapshot snapshot)
        {
            if (snapshot.VertexIds.Length > 0)
                return snapshot;

            var vertexIds = new uint[snapshot.VertexIndices.Length];
            for (int i = 0; i < snapshot.VertexIndices.Length; i++)
            {
                _vertIndexToId.TryGetValue(snapshot.VertexIndices[i], out vertexIds[i]);
            }
            return snapshot.WithVertexIds(vertexIds);
        }

        /// <summary>
        /// 从网格捕获面快照并补充顶点持久化ID
        /// </summary>
        /// <param name="faceIndex">面索引</param>
        /// <returns>包含顶点ID的面快照</returns>
        private BMLogFaceSnapshot CaptureFaceSnapshotWithVertIds(int faceIndex)
        {
            var snapshot = BMLogFaceSnapshot.Capture(_mesh, faceIndex);
            return EnrichFaceSnapshotWithVertIds(in snapshot);
        }

        /// <summary>
        /// 使用顶点持久化ID重映射到当前顶点索引
        /// </summary>
        /// <param name="vertexIds">顶点持久化ID数组</param>
        /// <returns>当前顶点索引数组</returns>
        /// <exception cref="InvalidOperationException">顶点ID不存在于映射中时抛出</exception>
        private int[] RemapFaceVertexIds(uint[] vertexIds)
        {
            var indices = new int[vertexIds.Length];
            for (int i = 0; i < vertexIds.Length; i++)
            {
                if (!_idToVertIndex.TryGetValue(vertexIds[i], out indices[i]))
                    throw new InvalidOperationException($"顶点ID {vertexIds[i]} 不存在于ID映射中，无法重映射面顶点索引");
            }
            return indices;
        }

        /// <summary>
        /// 根据面类型和顶点索引创建对应的 MeshFace 子类实例
        /// </summary>
        /// <param name="faceType">面类型</param>
        /// <param name="vertexIndices">顶点索引数组</param>
        /// <returns>新的 MeshFace 实例</returns>
        /// <exception cref="ArgumentOutOfRangeException">面类型无效时抛出</exception>
        private static MeshFace CreateMeshFace(MeshFaceType faceType, int[] vertexIndices)
        {
            return faceType switch
            {
                MeshFaceType.Triangle => new TriFace(vertexIndices[0], vertexIndices[1], vertexIndices[2]),
                MeshFaceType.Quad => new QuadFace(vertexIndices[0], vertexIndices[1], vertexIndices[2], vertexIndices[3]),
                MeshFaceType.Ngon => new NgonFace(vertexIndices),
                _ => throw new ArgumentOutOfRangeException(nameof(faceType), $"未知的面类型: {faceType}")
            };
        }

        /// <summary>
        /// 递减指定索引之后的所有顶点ID映射（删除顶点后调用）
        /// </summary>
        /// <param name="removedIndex">被删除的顶点索引</param>
        private void DecrementVertIdMappingsAfterIndex(int removedIndex)
        {
            var keysToUpdate = new List<uint>();
            foreach (var (id, idx) in _idToVertIndex)
            {
                if (idx > removedIndex)
                    keysToUpdate.Add(id);
            }
            foreach (var id in keysToUpdate)
            {
                _idToVertIndex[id]--;
            }
            // 重建索引→ID映射
            _vertIndexToId.Clear();
            foreach (var (id, idx) in _idToVertIndex)
            {
                _vertIndexToId[idx] = id;
            }
        }

        /// <summary>
        /// 递减指定索引之后的所有面ID映射（删除面后调用）
        /// </summary>
        /// <param name="removedIndex">被删除的面索引</param>
        private void DecrementFaceIdMappingsAfterIndex(int removedIndex)
        {
            var keysToUpdate = new List<uint>();
            foreach (var (id, idx) in _idToFaceIndex)
            {
                if (idx > removedIndex)
                    keysToUpdate.Add(id);
            }
            foreach (var id in keysToUpdate)
            {
                _idToFaceIndex[id]--;
            }
            // 重建索引→ID映射
            _faceIndexToId.Clear();
            foreach (var (id, idx) in _idToFaceIndex)
            {
                _faceIndexToId[idx] = id;
            }
        }

        #endregion
    }
}
