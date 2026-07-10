using Feii.Core.Geometry.Breps;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Csg
{
    /// <summary>
    /// CSG操作节点
    /// 对标 OpenSCAD CSGOperation
    /// 表示布尔运算节点（Union/Intersection/Difference），包含左右两个孩子节点
    /// </summary>
    public class CsgOperation : CsgNode
    {
        private readonly CsgOperationType _operationType;
        private readonly CsgNode _left;
        private readonly CsgNode _right;

        /// <summary>操作类型（Union/Intersection/Difference）</summary>
        public CsgOperationType OperationType => _operationType;

        /// <summary>左孩子节点</summary>
        public CsgNode Left => _left;

        /// <summary>右孩子节点</summary>
        public CsgNode Right => _right;

        /// <summary>
        /// 构造CSG操作节点
        /// </summary>
        /// <param name="operationType">操作类型</param>
        /// <param name="left">左孩子节点</param>
        /// <param name="right">右孩子节点</param>
        /// <param name="label">节点标签</param>
        public CsgOperation(CsgOperationType operationType, CsgNode left, CsgNode right, string? label = null)
        {
            _operationType = operationType;
            _left = left ?? throw new ArgumentNullException(nameof(left));
            _right = right ?? throw new ArgumentNullException(nameof(right));
            _label = label ?? $"{operationType}({left.Label ?? "L"}, {right.Label ?? "R"})";
            InitBoundingBox();
        }

        /// <summary>
        /// 静态工厂方法：创建CSG操作节点（带剪枝优化）
        /// 对标 OpenSCAD CSGOperation::createCSGNode
        /// </summary>
        /// <param name="operationType">操作类型</param>
        /// <param name="left">左孩子节点</param>
        /// <param name="right">右孩子节点</param>
        /// <returns>优化后的CSG节点</returns>
        public static CsgNode Create(CsgOperationType operationType, CsgNode? left, CsgNode? right)
        {
            // 剪枝优化：处理空节点
            if (left is null && right is null)
                return CreateEmptySet();
            
            if (left is null)
                return right!;
            
            if (right is null)
                return left;

            // 剪枝优化：处理空集
            if (right.IsEmptySet)
            {
                if (operationType == CsgOperationType.Union || operationType == CsgOperationType.Difference)
                    return left;
                else
                    return right;
            }

            if (left.IsEmptySet)
            {
                if (operationType == CsgOperationType.Union)
                    return right;
                else
                    return left;
            }

            // 创建操作节点
            return new CsgOperation(operationType, left, right);
        }

        /// <summary>
        /// 初始化包围盒
        /// 对标 OpenSCAD CSGOperation::initBoundingBox
        /// 根据操作类型计算包围盒：
        /// - Union：两个孩子包围盒的并集
        /// - Intersection：两个孩子包围盒的交集
        /// - Difference：左孩子包围盒（减去右孩子可能缩小，但保守估计使用左孩子）
        /// </summary>
        protected override void InitBoundingBox()
        {
            var leftBbox = _left.BoundingBox;
            var rightBbox = _right.BoundingBox;

            if (!leftBbox.IsValid || !rightBbox.IsValid)
            {
                _boundingBox = BoundingBox.Unset;
                return;
            }

            switch (_operationType)
            {
                case CsgOperationType.Union:
                    // 并集：包围盒合并
                    _boundingBox = leftBbox.Union(rightBbox);
                    break;

                case CsgOperationType.Intersection:
                    // 交集：包围盒相交（保守估计）
                    _boundingBox = leftBbox.Intersection(rightBbox);
                    break;

                case CsgOperationType.Difference:
                    // 差集：使用左孩子包围盒（保守估计）
                    _boundingBox = leftBbox;
                    break;

                default:
                    _boundingBox = BoundingBox.Unset;
                    break;
            }
        }

        /// <summary>
        /// 转换为字符串表示
        /// </summary>
        public override string Dump()
        {
            var opStr = _operationType switch
            {
                CsgOperationType.Union => "union",
                CsgOperationType.Intersection => "intersection",
                CsgOperationType.Difference => "difference",
                _ => "unknown"
            };

            return $"{opStr}({_left.Dump()}, {_right.Dump()})";
        }

        /// <summary>
        /// 是否为空集
        /// 对于Intersection操作，如果包围盒无效则为空集
        /// </summary>
        public override bool IsEmptySet =>
            _operationType == CsgOperationType.Intersection && !_boundingBox.IsValid;
    }
}