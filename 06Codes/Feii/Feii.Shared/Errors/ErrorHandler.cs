using System.Diagnostics;
using System.Text;
using Feii.Shared.Logging;

namespace Feii.Shared.Errors
{
    /// <summary>
    /// 错误上下文信息，记录错误发生时的环境信息
    /// </summary>
    public class ErrorContext
    {
        /// <summary>错误发生时间戳</summary>
        public DateTime Timestamp { get; }

        /// <summary>错误发生的线程 ID</summary>
        public int ThreadId { get; }

        /// <summary>调用栈信息</summary>
        public string? StackTrace { get; }

        /// <summary>操作名称</summary>
        public string? OperationName { get; }

        /// <summary>重试次数</summary>
        public int RetryCount { get; }

        /// <summary>附加数据</summary>
        public Dictionary<string, object>? AdditionalData { get; }

        public ErrorContext(string? operationName = null, int retryCount = 0,
            Dictionary<string, object>? additionalData = null)
        {
            Timestamp = DateTime.UtcNow;
            ThreadId = Environment.CurrentManagedThreadId;
            StackTrace = new StackTrace(true).ToString();
            OperationName = operationName;
            RetryCount = retryCount;
            AdditionalData = additionalData;
        }

        public override string ToString()
        {
            var parts = new List<string>
            {
                $"Time: {Timestamp:yyyy-MM-dd HH:mm:ss.fff}",
                $"Thread: {ThreadId}"
            };

            if (!string.IsNullOrEmpty(OperationName))
            {
                parts.Add($"Operation: {OperationName}");
            }

            if (RetryCount > 0)
            {
                parts.Add($"RetryCount: {RetryCount}");
            }

            return string.Join(", ", parts);
        }
    }

    /// <summary>
    /// 错误处理器，提供错误处理策略（重试、降级、聚合）
    /// </summary>
    public class ErrorHandler : IErrorHandler
    {
        private static readonly ILogger _logger = LoggerFactory.GetStaticLogger(nameof(ErrorHandler));
        private readonly List<IError> _errors = new();
        private readonly List<(IError Error, ErrorContext Context)> _errorWithContexts = new();
        private readonly object _lock = new();
        private readonly int _maxRetryCount;
        private readonly TimeSpan _retryDelay;

        public ErrorHandler(int maxRetryCount = 3, TimeSpan? retryDelay = null)
        {
            _maxRetryCount = maxRetryCount;
            _retryDelay = retryDelay ?? TimeSpan.FromMilliseconds(100);
        }

        /// <summary>
        /// 处理错误，将其记录到错误列表中
        /// </summary>
        public void Handle(IError error)
        {
            lock (_lock)
            {
                _errors.Add(error);
            }
        }

        /// <summary>
        /// 处理错误并记录上下文信息
        /// </summary>
        public void HandleWithContext(IError error, ErrorContext context)
        {
            lock (_lock)
            {
                _errors.Add(error);
                _errorWithContexts.Add((error, context));
            }
        }

        /// <summary>
        /// 异步处理错误
        /// </summary>
        public async Task HandleAsync(IError error)
        {
            await Task.Run(() => Handle(error));
        }

        /// <summary>
        /// 使用指定策略执行操作
        /// </summary>
        public Result<T> ExecuteWithPolicy<T>(
            Func<Result<T>> operation,
            ErrorHandlingPolicy policy,
            string? operationName = null)
        {
            return policy.PolicyType switch
            {
                ErrorHandlingPolicyType.Retry => ExecuteRetryWithPolicy(operation, policy, operationName),
                ErrorHandlingPolicyType.Fallback => ExecuteFallbackWithPolicy(operation, policy, operationName),
                ErrorHandlingPolicyType.Aggregate => ExecuteAggregateWithPolicy(operation, policy, operationName),
                _ => Result<T>.Failure(
                    ErrorCodes.Shared.InternalError,
                    $"未知的策略类型: {policy.PolicyType}",
                    "ErrorHandler"
                )
            };
        }

        /// <summary>
        /// 使用指定策略执行操作，支持降级操作
        /// </summary>
        public Result<T> ExecuteWithPolicyAndFallback<T>(
            Func<Result<T>> operation,
            ErrorHandlingPolicy policy,
            Func<Result<T>> fallback,
            string? operationName = null)
        {
            var result = ExecuteWithPolicy(operation, policy, operationName);

            if (result.IsSuccess)
            {
                return result;
            }

            var fallbackResult = fallback();

            if (fallbackResult.IsSuccess)
            {
                var context = new ErrorContext(operationName);
                HandleWithContext(result.Error!, context);
            }

            return fallbackResult;
        }

        /// <summary>
        /// 使用重试策略执行操作
        /// </summary>
        public Result<T> Retry<T>(Func<Result<T>> operation, string? errorCode = null)
        {
            var policy = ErrorHandlingPolicy.Retry(_maxRetryCount, _retryDelay);
            return ExecuteRetryWithPolicy(operation, policy, null);
        }

        /// <summary>
        /// 使用降级策略执行操作
        /// </summary>
        public static Result<T> Fallback<T>(Func<Result<T>> primary, Func<Result<T>> fallback)
        {
            var result = primary();
            if (result.IsSuccess)
            {
                return result;
            }

            return fallback();
        }

        /// <summary>
        /// 执行重试策略（内部方法），实现指数退避算法
        /// </summary>
        private Result<T> ExecuteRetryWithPolicy<T>(
            Func<Result<T>> operation,
            ErrorHandlingPolicy policy,
            string? operationName)
        {
            IError? lastError = null;
            Exception? lastException = null;

            for (var attempt = 0; attempt < policy.MaxRetryCount; attempt++)
            {
                try
                {
                    var result = operation();
                    if (result.IsSuccess)
                    {
                        if (attempt > 0)
                        {
                            var context = new ErrorContext(operationName, attempt);
                            _logger.LogInfo($"[{operationName ?? "Retry"}] 第 {attempt + 1} 次尝试成功");
                        }
                        return result;
                    }

                    lastError = result.Error;

                    if (attempt == policy.MaxRetryCount - 1)
                    {
                        var context = new ErrorContext(operationName, attempt);
                        var error = new Error(
                            result.Error?.ErrorCode ?? ErrorCodes.Shared.InternalError,
                            result.Error?.Message ?? "操作失败",
                            result.Error?.Source ?? "ErrorHandler",
                            result.Error?.Severity ?? ErrorSeverity.Error,
                            result.Error
                        );
                        HandleWithContext(error, context);
                        return Result<T>.Failure(error);
                    }
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    lastError = new Error(
                        ErrorCodes.Shared.InternalError,
                        ex.Message,
                        "ErrorHandler",
                        ErrorSeverity.Error
                    );

                    if (attempt == policy.MaxRetryCount - 1)
                    {
                        var context = new ErrorContext(operationName, attempt);
                        var error = new Error(
                            ErrorCodes.Shared.InternalError,
                            $"操作在 {policy.MaxRetryCount} 次重试后仍然失败: {ex.Message}",
                            "ErrorHandler",
                            ErrorSeverity.Error,
                            lastError
                        );
                        HandleWithContext(error, context);
                        return Result<T>.Failure(error);
                    }
                }

                if (attempt < policy.MaxRetryCount - 1)
                {
                    var delay = CalculateRetryDelay(policy, attempt);
                    _logger.LogError($"[{operationName ?? "Retry"}] 第 {attempt + 1} 次失败，{delay.TotalMilliseconds}ms 后重试");
                    Thread.Sleep(delay);
                }
            }

            return Result<T>.Failure(
                lastError?.ErrorCode ?? ErrorCodes.Shared.InternalError,
                lastException?.Message ?? lastError?.Message ?? "操作失败，已达到最大重试次数",
                "ErrorHandler"
            );
        }

        /// <summary>
        /// 计算重试延迟时间（指数退避算法）
        /// </summary>
        private static TimeSpan CalculateRetryDelay(ErrorHandlingPolicy policy, int retryCount)
        {
            if (policy.RetryBackoffFactor <= 0)
            {
                return policy.RetryDelay;
            }

            var delayMs = policy.RetryDelay.TotalMilliseconds * Math.Pow(policy.RetryBackoffFactor, retryCount);
            var maxDelayMs = policy.MaxRetryDelay.TotalMilliseconds;

            if (delayMs > maxDelayMs)
            {
                delayMs = maxDelayMs;
            }

            return TimeSpan.FromMilliseconds(delayMs);
        }

        /// <summary>
        /// 执行降级策略（内部方法）
        /// </summary>
        private Result<T> ExecuteFallbackWithPolicy<T>(
            Func<Result<T>> operation,
            ErrorHandlingPolicy policy,
            string? operationName)
        {
            try
            {
                var result = operation();
                if (result.IsSuccess)
                {
                    return result;
                }

                var context = new ErrorContext(operationName);
                HandleWithContext(result.Error!, context);

                return result;
            }
            catch (Exception ex) when (policy.FallbackOnException)
            {
                var error = new Error(
                    ErrorCodes.Shared.InternalError,
                    ex.Message,
                    "ErrorHandler",
                    ErrorSeverity.Error
                );
                var context = new ErrorContext(operationName);
                HandleWithContext(error, context);

                return Result<T>.Failure(error);
            }
        }

        /// <summary>
        /// 执行聚合策略（内部方法）
        /// </summary>
        private Result<T> ExecuteAggregateWithPolicy<T>(
            Func<Result<T>> operation,
            ErrorHandlingPolicy policy,
            string? operationName)
        {
            var errors = new List<IError>();

            try
            {
                var result = operation();

                if (result.IsSuccess)
                {
                    return result;
                }

                if (result.Error != null)
                {
                    errors.Add(result.Error);
                }

                if (policy.StopOnFirstError)
                {
                    var context = new ErrorContext(operationName);
                    HandleWithContext(result.Error!, context);
                    return result;
                }
            }
            catch (Exception ex)
            {
                var error = new Error(
                    ErrorCodes.Shared.InternalError,
                    ex.Message,
                    "ErrorHandler",
                    ErrorSeverity.Error
                );
                errors.Add(error);

                if (policy.StopOnFirstError)
                {
                    var context = new ErrorContext(operationName);
                    HandleWithContext(error, context);
                    return Result<T>.Failure(error);
                }
            }

            if (errors.Count == 0)
            {
                return Result<T>.Failure(
                    ErrorCodes.Shared.InternalError,
                    "聚合策略执行失败，但未收集到任何错误",
                    "ErrorHandler"
                );
            }

            if (policy.AggregateMaxErrors > 0 && errors.Count > policy.AggregateMaxErrors)
            {
                errors = errors.Take(policy.AggregateMaxErrors).ToList();
            }

            var aggregateError = new AggregateError(errors);
            var aggregateContext = new ErrorContext(operationName, additionalData:
                new Dictionary<string, object> { ["ErrorCount"] = errors.Count });
            HandleWithContext(aggregateError, aggregateContext);

            return Result<T>.Failure(aggregateError);
        }

        /// <summary>
        /// 批量执行多个操作并聚合结果
        /// </summary>
        public AggregateResult<T> ExecuteAggregate<T>(
            IEnumerable<Func<Result<T>>> operations,
            ErrorHandlingPolicy policy,
            string? operationName = null)
        {
            var successValues = new List<T>();
            var errors = new List<IError>();
            var operationList = operations.ToList();

            foreach (var operation in operationList)
            {
                try
                {
                    var result = operation();

                    if (result.IsSuccess && result.Value != null)
                    {
                        successValues.Add(result.Value);
                    }
                    else if (result.Error != null)
                    {
                        errors.Add(result.Error);

                        if (policy.StopOnFirstError)
                        {
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    var error = new Error(
                        ErrorCodes.Shared.InternalError,
                        ex.Message,
                        "ErrorHandler",
                        ErrorSeverity.Error
                    );
                    errors.Add(error);

                    if (policy.StopOnFirstError)
                    {
                        break;
                    }
                }

                if (policy.AggregateMaxErrors > 0 && errors.Count >= policy.AggregateMaxErrors)
                {
                    break;
                }
            }

            if (errors.Count > 0)
            {
                var aggregateError = new AggregateError(errors);
                var context = new ErrorContext(operationName, additionalData:
                    new Dictionary<string, object>
                    {
                        ["SuccessCount"] = successValues.Count,
                        ["ErrorCount"] = errors.Count
                    });
                HandleWithContext(aggregateError, context);
            }

            return new AggregateResult<T>(successValues, errors);
        }

        /// <summary>
        /// 获取所有已处理的错误列表
        /// </summary>
        public IReadOnlyList<IError> GetErrors()
        {
            lock (_lock)
            {
                return _errors.ToList();
            }
        }

        /// <summary>
        /// 获取所有带上下文的错误列表
        /// </summary>
        public IReadOnlyList<(IError Error, ErrorContext Context)> GetErrorsWithContext()
        {
            lock (_lock)
            {
                return _errorWithContexts.ToList();
            }
        }

        /// <summary>
        /// 清除所有已处理的错误
        /// </summary>
        public void ClearErrors()
        {
            lock (_lock)
            {
                _errors.Clear();
                _errorWithContexts.Clear();
            }
        }

        /// <summary>
        /// 获取错误链（从指定错误开始，遍历所有 InnerError）
        /// </summary>
        public static IReadOnlyList<IError> GetErrorChain(IError error)
        {
            var chain = new List<IError>();
            var current = error;

            while (current != null)
            {
                chain.Add(current);
                current = current.InnerError;
            }

            return chain;
        }

        /// <summary>
        /// 格式化错误链为可读字符串
        /// </summary>
        public static string FormatErrorChain(IError error)
        {
            var chain = GetErrorChain(error);
            var sb = new StringBuilder();

            for (var i = 0; i < chain.Count; i++)
            {
                var indent = new string(' ', i * 2);
                var e = chain[i];
                sb.AppendLine($"{indent}[{i}] {e.ErrorCode}: {e.Message}");

                if (!string.IsNullOrEmpty(e.Source))
                {
                    sb.AppendLine($"{indent}    Source: {e.Source}");
                }

                sb.AppendLine($"{indent}    Severity: {e.Severity}");
                sb.AppendLine($"{indent}    Time: {e.Timestamp:yyyy-MM-dd HH:mm:ss.fff}");
            }

            return sb.ToString();
        }
    }

    /// <summary>
    /// 聚合操作结果，包含成功值列表和错误列表
    /// </summary>
    public class AggregateResult<T>
    {
        /// <summary>成功的值列表</summary>
        public IReadOnlyList<T> SuccessValues { get; }

        /// <summary>错误列表</summary>
        public IReadOnlyList<IError> Errors { get; }

        /// <summary>是否有错误</summary>
        public bool HasErrors => Errors.Count > 0;

        /// <summary>是否全部成功</summary>
        public bool IsAllSuccess => Errors.Count == 0;

        public AggregateResult(IReadOnlyList<T> successValues, IReadOnlyList<IError> errors)
        {
            SuccessValues = successValues ?? Array.Empty<T>();
            Errors = errors ?? Array.Empty<IError>();
        }
    }
}
