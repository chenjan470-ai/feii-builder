namespace Feii.Shared.Errors
{
    /// <summary>
    /// 错误处理策略类型
    /// </summary>
    public enum ErrorHandlingPolicyType
    {
        Retry = 0,
        Fallback = 1,
        Aggregate = 2
    }

    /// <summary>
    /// 错误处理策略配置
    /// </summary>
    public class ErrorHandlingPolicy
    {
        public ErrorHandlingPolicyType PolicyType { get; }
        public int MaxRetryCount { get; }
        public TimeSpan RetryDelay { get; }
        public double RetryBackoffFactor { get; }
        public TimeSpan MaxRetryDelay { get; }
        public bool FallbackOnException { get; }
        public int AggregateMaxErrors { get; }
        public bool StopOnFirstError { get; }

        /// <summary>
        /// 创建重试策略
        /// </summary>
        public static ErrorHandlingPolicy Retry(
            int maxRetryCount = 3,
            TimeSpan? retryDelay = null,
            double backoffFactor = 1.0,
            TimeSpan? maxRetryDelay = null)
        {
            return new ErrorHandlingPolicy(
                ErrorHandlingPolicyType.Retry,
                maxRetryCount,
                retryDelay ?? TimeSpan.FromMilliseconds(100),
                backoffFactor,
                maxRetryDelay ?? TimeSpan.FromMinutes(1),
                false,
                0,
                false
            );
        }

        /// <summary>
        /// 创建降级策略
        /// </summary>
        public static ErrorHandlingPolicy Fallback(bool fallbackOnException = true)
        {
            return new ErrorHandlingPolicy(
                ErrorHandlingPolicyType.Fallback,
                0,
                TimeSpan.Zero,
                1.0,
                TimeSpan.Zero,
                fallbackOnException,
                0,
                false
            );
        }

        /// <summary>
        /// 创建聚合策略
        /// </summary>
        public static ErrorHandlingPolicy Aggregate(int maxErrors = 0, bool stopOnFirstError = false)
        {
            return new ErrorHandlingPolicy(
                ErrorHandlingPolicyType.Aggregate,
                0,
                TimeSpan.Zero,
                1.0,
                TimeSpan.Zero,
                false,
                maxErrors,
                stopOnFirstError
            );
        }

        private ErrorHandlingPolicy(
            ErrorHandlingPolicyType policyType,
            int maxRetryCount,
            TimeSpan retryDelay,
            double retryBackoffFactor,
            TimeSpan maxRetryDelay,
            bool fallbackOnException,
            int aggregateMaxErrors,
            bool stopOnFirstError)
        {
            PolicyType = policyType;
            MaxRetryCount = maxRetryCount;
            RetryDelay = retryDelay;
            RetryBackoffFactor = retryBackoffFactor;
            MaxRetryDelay = maxRetryDelay;
            FallbackOnException = fallbackOnException;
            AggregateMaxErrors = aggregateMaxErrors;
            StopOnFirstError = stopOnFirstError;
        }
    }
}
