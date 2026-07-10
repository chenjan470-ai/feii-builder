using Feii.Core.Geometry.Breps;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 布尔运算类型枚举
    /// 定义在Advanced命名空间，用于高级几何运算
    /// </summary>
    public enum BooleanOperation
    {
        Union = 0,
        Intersection = 1,
        Difference = 2,
        SymmetricDifference = 3
    }

    /// <summary>
    /// Brep布尔运算操作器
    /// 实现 IBooleanOperator 接口，委托给内部的 BrepBooleanCore 执行
    /// 使用完整的布尔运算算法：AutoFuzzy、网格回退、多策略面分类
    /// </summary>
    public class BrepBoolean : IBooleanOperator
    {
        private double _tolerance = Precision.Confusion;
        private readonly BrepBooleanCore _core = new();

        public double Tolerance
        {
            get => _tolerance;
            set
            {
                _tolerance = Math.Max(0, value);
                _core.Tolerance = _tolerance;
            }
        }

        /// <summary>
        /// 布尔运算配置选项
        /// </summary>
        public BooleanOperationOptions Options
        {
            get => _core.Options;
            set => _core.Options = value;
        }

        public Result<Brep> Union(Brep first, Brep second)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(second);

            var result = _core.BooleanUnion(first, second);
            if (result is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔并集失败");

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 使用自定义选项执行布尔并集
        /// </summary>
        public Result<Brep> Union(Brep first, Brep second, BooleanOperationOptions options)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(second);

            var result = _core.BooleanUnion(first, second, options);
            if (result is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔并集失败");

            return Result<Brep>.Success(result);
        }

        public Result<Brep> Intersection(Brep first, Brep second)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(second);

            var result = _core.BooleanIntersection(first, second);
            if (result is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔交集失败");

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 使用自定义选项执行布尔交集
        /// </summary>
        public Result<Brep> Intersection(Brep first, Brep second, BooleanOperationOptions options)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(second);

            var result = _core.BooleanIntersection(first, second, options);
            if (result is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔交集失败");

            return Result<Brep>.Success(result);
        }

        public Result<Brep> Difference(Brep first, Brep second)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(second);

            var result = _core.BooleanDifference(first, second);
            if (result is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔差集失败");

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 使用自定义选项执行布尔差集
        /// </summary>
        public Result<Brep> Difference(Brep first, Brep second, BooleanOperationOptions options)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(second);

            var result = _core.BooleanDifference(first, second, options);
            if (result is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔差集失败");

            return Result<Brep>.Success(result);
        }

        public static Result<Brep[]> Split(Brep brep, Brep cutter)
        {
            ArgumentNullException.ThrowIfNull(brep);
            ArgumentNullException.ThrowIfNull(cutter);

            var core = new BrepBooleanCore();
            var results = core.SplitBrep(brep, cutter);
            if (results is null || results.Length == 0)
                return Result<Brep[]>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔分割失败");

            return Result<Brep[]>.Success(results);
        }

        /// <summary>
        /// 对称差集（XOR）：(A - B) ∪ (B - A)
        /// </summary>
        public Result<Brep> SymmetricDifference(Brep first, Brep second)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(second);

            var result = _core.BooleanSymmetricDifference(first, second);
            if (result is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔对称差集失败");

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 使用自定义选项执行布尔对称差集
        /// </summary>
        public Result<Brep> SymmetricDifference(Brep first, Brep second, BooleanOperationOptions options)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(second);

            var result = _core.BooleanSymmetricDifference(first, second, options);
            if (result is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔对称差集失败");

            return Result<Brep>.Success(result);
        }

        public Result<Brep[]> BooleanUnion(Brep[] breps)
        {
            ArgumentNullException.ThrowIfNull(breps);

            if (breps.Length < 2)
                return Result<Brep[]>.Failure(ErrorCodes.Geom.InvalidGeometry, "至少需要两个Brep进行并集运算");

            Brep current = breps[0];
            for (int i = 1; i < breps.Length; i++)
            {
                var unionResult = Union(current, breps[i]);
                if (!unionResult.IsSuccess)
                    return Result<Brep[]>.Failure(ErrorCodes.Geom.BooleanFailed, $"Brep[{i}]并集失败");
                current = unionResult.Value!;
            }

            return Result<Brep[]>.Success([current]);
        }

        public Result<Brep[]> BooleanDifference(Brep first, Brep[] second)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(second);

            Brep current = first;
            foreach (var cutter in second)
            {
                var diffResult = Difference(current, cutter);
                if (!diffResult.IsSuccess)
                    return Result<Brep[]>.Failure(ErrorCodes.Geom.BooleanFailed, "布尔差集失败");
                current = diffResult.Value!;
            }

            return Result<Brep[]>.Success([current]);
        }

        public Result<Brep[]> BooleanIntersection(Brep first, Brep second)
        {
            var result = Intersection(first, second);
            if (!result.IsSuccess)
                return Result<Brep[]>.Failure(ErrorCodes.Geom.BooleanFailed, result.Message ?? "布尔交集失败");

            return Result<Brep[]>.Success([result.Value!]);
        }
    }
}
