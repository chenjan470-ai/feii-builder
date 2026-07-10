using System.Diagnostics;
using Feii.Shared.Logging;

namespace Feii.Shared.Errors
{
    public static class FeiiAssert
    {
        private static readonly ILogger _logger = LoggerFactory.GetStaticLogger(nameof(FeiiAssert));

        /// <summary>是否启用断言（只读，线程安全）</summary>
        public static readonly bool ConfigErrorRecoveryEnableAssert = true;

        /// <summary>是否启用日志记录（只读，线程安全）</summary>
        public static readonly bool ConfigErrorRecoveryEnableLog = true;

        [Conditional("DEBUG")]
        public static void Paranoid(bool condition, string message)
        {
            if (condition) return;
            if (ConfigErrorRecoveryEnableLog)
                _logger.LogDebug($"[FEII_PARANOID] {message}");
        }

        public static void Hard(bool condition, string message)
        {
            if (condition) return;
            if (ConfigErrorRecoveryEnableAssert)
                Debug.Assert(false, $"[FEII_HARD] {message}");
            if (ConfigErrorRecoveryEnableLog)
                _logger.LogError($"[FEII_HARD] {message}");
        }

        public static void UserError(bool condition, string message)
        {
            if (condition) return;
            if (ConfigErrorRecoveryEnableAssert)
                Debug.Assert(false, $"[FEII_USER_ERROR] {message}");
            if (ConfigErrorRecoveryEnableLog)
                _logger.LogError($"[FEII_USER_ERROR] {message}");
        }
    }
}
