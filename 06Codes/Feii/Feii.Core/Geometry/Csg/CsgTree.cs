using Feii.Core.Geometry.Breps;
using Feii.Shared.Errors;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Feii.Core.Geometry.Csg
{
    /// <summary>
    /// CSG树管理类
    /// 对标 OpenSCAD CSGTree
    /// 提供CSG树的构建、序列化、反序列化、评估等功能
    /// </summary>
    public class CsgTree
    {
        private readonly CsgNode _root;
        private readonly Dictionary<int, CsgNode> _nodeIndex = new();
        private int _nextIndex;

        /// <summary>CSG树的根节点</summary>
        public CsgNode Root => _root;

        /// <summary>节点数量</summary>
        public int NodeCount => _nodeIndex.Count;

        /// <summary>
        /// 构造CSG树
        /// </summary>
        /// <param name="root">根节点</param>
        public CsgTree(CsgNode root)
        {
            _root = root ?? throw new ArgumentNullException(nameof(root));
            BuildIndex(_root);
        }

        /// <summary>
        /// 构建节点索引（用于快速查找）
        /// </summary>
        private void BuildIndex(CsgNode node)
        {
            _nodeIndex[_nextIndex++] = node;

            if (node is CsgOperation operation)
            {
                BuildIndex(operation.Left);
                BuildIndex(operation.Right);
            }
        }

        /// <summary>
        /// 获取节点深度
        /// </summary>
        public int GetDepth(CsgNode? node = null)
        {
            node ??= _root;
            return CalculateDepth(node);
        }

        /// <summary>
        /// 计算节点深度
        /// </summary>
        private static int CalculateDepth(CsgNode node)
        {
            if (node is CsgOperation operation)
            {
                var leftDepth = CalculateDepth(operation.Left);
                var rightDepth = CalculateDepth(operation.Right);
                return 1 + Math.Max(leftDepth, rightDepth);
            }

            return 0; // 叶子节点深度为0
        }

        /// <summary>
        /// 获取所有叶子节点
        /// </summary>
        public List<CsgLeaf> GetLeaves()
        {
            var leaves = new List<CsgLeaf>();
            CollectLeaves(_root, leaves);
            return leaves;
        }

        /// <summary>
        /// 收集叶子节点
        /// </summary>
        private static void CollectLeaves(CsgNode node, List<CsgLeaf> leaves)
        {
            if (node is CsgLeaf leaf)
            {
                leaves.Add(leaf);
            }
            else if (node is CsgOperation operation)
            {
                CollectLeaves(operation.Left, leaves);
                CollectLeaves(operation.Right, leaves);
            }
        }

        /// <summary>
        /// 获取所有操作节点
        /// </summary>
        public List<CsgOperation> GetOperations()
        {
            var operations = new List<CsgOperation>();
            CollectOperations(_root, operations);
            return operations;
        }

        /// <summary>
        /// 收集操作节点
        /// </summary>
        private static void CollectOperations(CsgNode node, List<CsgOperation> operations)
        {
            if (node is CsgOperation operation)
            {
                operations.Add(operation);
                CollectOperations(operation.Left, operations);
                CollectOperations(operation.Right, operations);
            }
        }

        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// 序列化为JSON字符串
        /// </summary>
        public string ToJson()
        {
            var dto = SerializeNode(_root);
            return JsonSerializer.Serialize(dto, _jsonOptions);
        }

        /// <summary>
        /// 从JSON字符串反序列化
        /// </summary>
        public static Result<CsgTree> FromJson(string json)
        {
            try
            {
                var dto = JsonSerializer.Deserialize<CsgNodeDto>(json, _jsonOptions);

                if (dto is null)
                    return Result<CsgTree>.Failure(ErrorCodes.Geom.InvalidGeometry, "反序列化失败：JSON数据无效");

                var root = DeserializeNode(dto);
                return Result<CsgTree>.Success(new CsgTree(root));
            }
            catch (Exception ex)
            {
                return Result<CsgTree>.Failure(ErrorCodes.Geom.InvalidGeometry, $"反序列化失败：{ex.Message}");
            }
        }

        /// <summary>
        /// 序列化节点为DTO
        /// </summary>
        private static CsgNodeDto SerializeNode(CsgNode node)
        {
            if (node is CsgLeaf leaf)
            {
                return new CsgNodeDto
                {
                    Type = "Leaf",
                    Label = leaf.Label,
                    Flags = leaf.Flags,
                    BoundingBox = leaf.BoundingBox.IsValid
                        ? new BoundingBoxDto
                        {
                            MinX = leaf.BoundingBox.Min.X,
                            MinY = leaf.BoundingBox.Min.Y,
                            MinZ = leaf.BoundingBox.Min.Z,
                            MaxX = leaf.BoundingBox.Max.X,
                            MaxY = leaf.BoundingBox.Max.Y,
                            MaxZ = leaf.BoundingBox.Max.Z
                        }
                        : null,
                    HasGeometry = leaf.Geometry is not null
                };
            }
            else if (node is CsgOperation operation)
            {
                return new CsgNodeDto
                {
                    Type = "Operation",
                    OperationType = operation.OperationType,
                    Label = operation.Label,
                    Flags = operation.Flags,
                    Left = SerializeNode(operation.Left),
                    Right = SerializeNode(operation.Right)
                };
            }

            return new CsgNodeDto { Type = "Unknown" };
        }

        /// <summary>
        /// 从DTO反序列化节点
        /// 注意：此方法仅反序列化树结构，不包含几何体数据
        /// </summary>
        private static CsgNode DeserializeNode(CsgNodeDto dto)
        {
            if (dto.Type == "Leaf")
            {
                return new CsgLeaf(null, dto.Label);
            }
            else if (dto.Type == "Operation")
            {
                var left = DeserializeNode(dto.Left!);
                var right = DeserializeNode(dto.Right!);
                return new CsgOperation(dto.OperationType!.Value, left, right, dto.Label);
            }

            return CsgNode.CreateEmptySet();
        }

        /// <summary>
        /// 转换为字符串表示（用于调试）
        /// </summary>
        public string Dump()
        {
            return _root.Dump();
        }

        /// <summary>
        /// 克隆CSG树
        /// </summary>
        public CsgTree Clone()
        {
            var clonedRoot = CloneNode(_root);
            return new CsgTree(clonedRoot);
        }

        /// <summary>
        /// 克隆节点
        /// </summary>
        private static CsgNode CloneNode(CsgNode node)
        {
            if (node is CsgLeaf leaf)
            {
                var clonedGeometry = leaf.Geometry?.Duplicate() as Brep;
                return new CsgLeaf(clonedGeometry, leaf.Label, leaf.Transform);
            }
            else if (node is CsgOperation operation)
            {
                var clonedLeft = CloneNode(operation.Left);
                var clonedRight = CloneNode(operation.Right);
                return new CsgOperation(operation.OperationType, clonedLeft, clonedRight, operation.Label);
            }

            return CsgNode.CreateEmptySet();
        }
    }

    /// <summary>
    /// CSG节点DTO（用于序列化）
    /// </summary>
    internal class CsgNodeDto
    {
        public string Type { get; set; } = "Unknown";
        public CsgOperationType? OperationType { get; set; }
        public string? Label { get; set; }
        public CsgNodeFlags Flags { get; set; }
        public BoundingBoxDto? BoundingBox { get; set; }
        public bool HasGeometry { get; set; }
        public CsgNodeDto? Left { get; set; }
        public CsgNodeDto? Right { get; set; }
    }

    /// <summary>
    /// 包围盒DTO（用于序列化）
    /// </summary>
    internal class BoundingBoxDto
    {
        public double MinX { get; set; }
        public double MinY { get; set; }
        public double MinZ { get; set; }
        public double MaxX { get; set; }
        public double MaxY { get; set; }
        public double MaxZ { get; set; }
    }
}