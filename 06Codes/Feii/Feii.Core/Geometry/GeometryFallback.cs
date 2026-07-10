using Feii.Shared.Errors;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 几何操作容错降级工具类
    /// 提供几何运算失败时的降级方案，避免完全失败
    /// 借鉴9.4.2优化建议：Result&lt;T&gt;模式 + 容错降级
    /// </summary>
    public static class GeometryFallback
    {
        /// <summary>
        /// 带容错降级的几何操作执行
        /// 主操作失败时自动尝试降级方案
        /// </summary>
        /// <typeparam name="T">结果类型</typeparam>
        /// <param name="primary">主操作</param>
        /// <param name="fallback">降级操作</param>
        /// <param name="errorCode">失败时的错误码</param>
        /// <param name="operationName">操作名称（用于错误消息）</param>
        /// <returns>操作结果</returns>
        public static Result<T> ExecuteWithFallback<T>(
            Func<Result<T>> primary,
            Func<Result<T>> fallback,
            string errorCode,
            string operationName)
        {
            var result = primary();
            if (result.IsSuccess)
                return result;

            var fallbackResult = fallback();
            if (fallbackResult.IsSuccess)
                return fallbackResult;

            return Result<T>.Failure(errorCode,
                $"{operationName}：主操作和降级操作均失败",
                nameof(GeometryFallback));
        }

        /// <summary>
        /// 带容差放宽的几何操作执行
        /// 主容差失败时自动放宽容差重试
        /// </summary>
        /// <typeparam name="T">结果类型</typeparam>
        /// <param name="operation">操作函数（接受容差参数）</param>
        /// <param name="primaryTolerance">主容差</param>
        /// <param name="maxTolerance">最大容差（放宽上限）</param>
        /// <param name="errorCode">失败时的错误码</param>
        /// <param name="operationName">操作名称</param>
        /// <returns>操作结果</returns>
        public static Result<T> ExecuteWithToleranceRelaxation<T>(
            Func<double, Result<T>> operation,
            double primaryTolerance,
            double maxTolerance,
            string errorCode,
            string operationName)
        {
            var result = operation(primaryTolerance);
            if (result.IsSuccess)
                return result;

            if (maxTolerance > primaryTolerance)
            {
                var relaxedResult = operation(maxTolerance);
                if (relaxedResult.IsSuccess)
                    return relaxedResult;
            }

            return Result<T>.Failure(errorCode,
                $"{operationName}：在容差{primaryTolerance}和{maxTolerance}下均失败",
                nameof(GeometryFallback));
        }

        /// <summary>
        /// 安全几何操作执行
        /// 捕获异常并转换为Result，避免异常开销
        /// </summary>
        public static Result<T> SafeExecute<T>(
            Func<T> operation,
            string errorCode,
            string operationName)
        {
            try
            {
                var value = operation();
                return Result<T>.Success(value);
            }
            catch (ArgumentException ex)
            {
                return Result<T>.Failure(ErrorCodes.Geom.InvalidGeometry,
                    $"{operationName}：参数无效 - {ex.Message}",
                    nameof(GeometryFallback));
            }
            catch (InvalidOperationException ex)
            {
                return Result<T>.Failure(errorCode,
                    $"{operationName}：操作无效 - {ex.Message}",
                    nameof(GeometryFallback));
            }
            catch (Exception ex)
            {
                return Result<T>.Failure(ErrorCodes.Shared.InternalError,
                    $"{operationName}：内部错误 - {ex.Message}",
                    nameof(GeometryFallback));
            }
        }
    }
}
