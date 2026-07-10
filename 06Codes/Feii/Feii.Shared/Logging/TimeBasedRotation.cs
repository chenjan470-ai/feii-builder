namespace Feii.Shared.Logging
{

    /// <summary>
    /// 基于时间的日志轮转策略
    /// </summary>
    public sealed class TimeBasedRotation : ILogRotationPolicy
    {
        private readonly TimeSpan _interval;
        private DateTime _nextRotationTime;

        public string Name => "TimeBased";

        /// <summary>
        /// 初始化基于时间的轮转策略
        /// </summary>
        /// <param name="interval">轮转间隔，默认24小时</param>
        public TimeBasedRotation(TimeSpan? interval = null)
        {
            _interval = interval ?? TimeSpan.FromHours(24);
            _nextRotationTime = CalculateNextRotationTime();
        }

        public bool ShouldRotate(string filePath)
        {
            return DateTime.Now >= _nextRotationTime;
        }

        public void Rotate(string filePath)
        {
            if (!File.Exists(filePath)) return;

            var dir = Path.GetDirectoryName(filePath);
            var baseName = Path.GetFileNameWithoutExtension(filePath);
            var ext = Path.GetExtension(filePath);
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var rotatedName = $"{baseName}_{timestamp}{ext}";
            var rotatedPath = string.IsNullOrEmpty(dir) ? rotatedName : Path.Combine(dir, rotatedName);

            try
            {
                File.Move(filePath, rotatedPath);
            }
            catch
            {
            }

            _nextRotationTime = CalculateNextRotationTime();
        }

        private DateTime CalculateNextRotationTime()
        {
            return DateTime.Now + _interval;
        }
    }

}
