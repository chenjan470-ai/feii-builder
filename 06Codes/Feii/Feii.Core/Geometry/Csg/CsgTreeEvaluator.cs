using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Advanced;
using Feii.Shared.Errors;
using Feii.Shared.Logging;

namespace Feii.Core.Geometry.Csg
{
    /// <summary>
    /// CSG树评估器
    /// 对标 OpenSCAD CSGTreeEvaluator
    /// 递归评估CSG树，调用现有布尔运算引擎生成最终几何体
    /// </summary>
    public class CsgTreeEvaluator
    {
        private readonly BrepBoolean _booleanOperator = new();
        private readonly AdaptiveTolerance _adaptiveTolerance = new();
        private readonly ILogger? _logger;

        /// <summary>布尔运算容差</summary>
        public double Tolerance
        {
            get => _booleanOperator.Tolerance;
            set => _booleanOperator.Tolerance = value;
        }

        /// <summary>自适应容差系统</summary>
        public AdaptiveTolerance AdaptiveTolerance => _adaptiveTolerance;

        /// <summary>布尔运算选项</summary>
        public BooleanOperationOptions BooleanOptions
        {
            get => _booleanOperator.Options;
            set => _booleanOperator.Options = value;
        }

        /// <summary>
        /// 构造CSG树评估器
        /// </summary>
        /// <param name="logger">日志记录器（可选）</param>
        public CsgTreeEvaluator(ILogger? logger = null)
        {
            _logger = logger;
        }

        /// <summary>
        /// 评估CSG树，生成最终几何体
        /// 对标 OpenSCAD CSGTreeEvaluator::buildCSGTree
        /// </summary>
        /// <param name="tree">CSG树</param>
        /// <returns>评估后的几何体（Brep）</returns>
        public Result<Brep> Evaluate(CsgTree tree)
        {
            ArgumentNullException.ThrowIfNull(tree);

            if (tree.Root.IsEmptySet)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "CSG树根节点为空集");

            return EvaluateNode(tree.Root);
        }

        /// <summary>
        /// 评估单个节点
        /// </summary>
        private Result<Brep> EvaluateNode(CsgNode node)
        {
            // 叶子节点：直接获取几何体
            if (node is CsgLeaf leaf)
            {
                var geometry = leaf.GetTransformedGeometry();
                if (geometry is null)
                    return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "叶子节点几何体为空");

                return Result<Brep>.Success(geometry);
            }

            // 操作节点：递归评估并执行布尔运算
            if (node is CsgOperation operation)
            {
                // 递归评估左右孩子
                var leftResult = EvaluateNode(operation.Left);
                if (!leftResult.IsSuccess)
                    return leftResult;

                var rightResult = EvaluateNode(operation.Right);
                if (!rightResult.IsSuccess)
                    return rightResult;

                var leftBrep = leftResult.Value;
                var rightBrep = rightResult.Value;

                if (leftBrep is null || rightBrep is null)
                    return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "布尔运算几何体为空");

                // 根据操作类型执行布尔运算
                return ExecuteBooleanOperation(operation.OperationType, leftBrep, rightBrep);
            }

            return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "未知节点类型");
        }

        /// <summary>
        /// 执行布尔运算
        /// </summary>
        private Result<Brep> ExecuteBooleanOperation(CsgOperationType operationType, Brep left, Brep right)
        {
            // 使用自适应容差
            var tolerance = _adaptiveTolerance.CurrentTolerance;

            _booleanOperator.Tolerance = tolerance;

            Result<Brep> result;

            switch (operationType)
            {
                case CsgOperationType.Union:
                    result = _booleanOperator.Union(left, right, BooleanOptions);
                    _logger?.LogInfo($"CSG Union: tolerance={tolerance}, success={result.IsSuccess}");
                    break;

                case CsgOperationType.Intersection:
                    result = _booleanOperator.Intersection(left, right, BooleanOptions);
                    _logger?.LogInfo($"CSG Intersection: tolerance={tolerance}, success={result.IsSuccess}");
                    break;

                case CsgOperationType.Difference:
                    result = _booleanOperator.Difference(left, right, BooleanOptions);
                    _logger?.LogInfo($"CSG Difference: tolerance={tolerance}, success={result.IsSuccess}");
                    break;

                default:
                    return Result<Brep>.Failure(ErrorCodes.Shared.InvalidOperation, "未知的布尔运算类型");
            }

            return result;
        }

        /// <summary>
        /// 评估CSG树并返回多个结果（用于调试）
        /// </summary>
        /// <param name="tree">CSG树</param>
        /// <returns>评估过程和最终结果</returns>
        public CsgEvaluationResult EvaluateWithDebug(CsgTree tree)
        {
            var result = new CsgEvaluationResult();
            EvaluateNodeWithDebug(tree.Root, result);
            return result;
        }

        /// <summary>
        /// 评估节点并记录调试信息
        /// </summary>
        private void EvaluateNodeWithDebug(CsgNode node, CsgEvaluationResult result)
        {
            result.NodeCount++;

            if (node is CsgLeaf leaf)
            {
                result.LeafCount++;
                if (leaf.Geometry is not null)
                    result.TotalFaceCount += leaf.Geometry.FaceCount;
            }
            else if (node is CsgOperation operation)
            {
                result.OperationCount++;
                EvaluateNodeWithDebug(operation.Left, result);
                EvaluateNodeWithDebug(operation.Right, result);
            }
        }

        /// <summary>
        /// 优化CSG树（剪枝、合并等）
        /// </summary>
        public CsgTree Optimize(CsgTree tree)
        {
            var optimizedRoot = OptimizeNode(tree.Root);
            return new CsgTree(optimizedRoot);
        }

        /// <summary>
        /// 优化节点
        /// </summary>
        private static CsgNode OptimizeNode(CsgNode node)
        {
            if (node is CsgOperation operation)
            {
                var optimizedLeft = OptimizeNode(operation.Left);
                var optimizedRight = OptimizeNode(operation.Right);

                // 剪枝优化：重新应用剪枝规则
                return CsgOperation.Create(operation.OperationType, optimizedLeft, optimizedRight);
            }

            return node;
        }
    }

    /// <summary>
    /// CSG评估结果（用于调试）
    /// </summary>
    public class CsgEvaluationResult
    {
        /// <summary>总节点数</summary>
        public int NodeCount { get; set; }

        /// <summary>叶子节点数</summary>
        public int LeafCount { get; set; }

        /// <summary>操作节点数</summary>
        public int OperationCount { get; set; }

        /// <summary>总面数（所有叶子节点）</summary>
        public int TotalFaceCount { get; set; }

        /// <summary>最终几何体（如果成功）</summary>
        public Brep? FinalGeometry { get; set; }

        /// <summary>是否成功</summary>
        public bool IsSuccess => FinalGeometry is not null;

        /// <summary>错误信息（如果失败）</summary>
        public string? ErrorMessage { get; set; }
    }
}