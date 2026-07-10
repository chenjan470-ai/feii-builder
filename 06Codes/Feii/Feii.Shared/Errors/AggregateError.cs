namespace Feii.Shared.Errors
{
    /// <summary>
    /// 聚合错误类，包含多个错误信息
    /// </summary>
    public class AggregateError : IError
    {
        private readonly List<IError> _errors;

        public string ErrorCode => _errors.Count > 0
            ? _errors[0].ErrorCode
            : ErrorCodes.Shared.InternalError;

        public string Message => $"共 {_errors.Count} 个错误: {string.Join("; ", _errors.Select(e => e.Message))}";

        public string Source => "ErrorHandler";

        public ErrorSeverity Severity => _errors.Count == 0
            ? ErrorSeverity.Error
            : _errors.Max(e => e.Severity);

        public DateTime Timestamp { get; }

        public IError? InnerError => null;

        public Guid? PartId => _errors.Count > 0 ? _errors[0].PartId : null;

        /// <summary>包含的错误列表</summary>
        public IReadOnlyList<IError> Errors => _errors;

        /// <summary>错误数量</summary>
        public int ErrorCount => _errors.Count;

        public AggregateError(IEnumerable<IError> errors)
        {
            _errors = new List<IError>(errors ?? throw new ArgumentNullException(nameof(errors)));
            Timestamp = DateTime.UtcNow;
        }

        /// <summary>
        /// 添加错误到聚合列表
        /// </summary>
        public void AddError(IError error)
        {
            if (error != null)
            {
                _errors.Add(error);
            }
        }

        /// <summary>
        /// 按严重级别筛选错误
        /// </summary>
        public IEnumerable<IError> GetErrorsBySeverity(ErrorSeverity severity)
        {
            return _errors.Where(e => e.Severity == severity);
        }

        /// <summary>
        /// 按来源筛选错误
        /// </summary>
        public IEnumerable<IError> GetErrorsBySource(string source)
        {
            return _errors.Where(e => e.Source == source);
        }

        public override string ToString()
        {
            return $"[AggregateError] {Message}";
        }
    }
}
