namespace Feii.Shared.Logging
{

    /// <summary>
    /// 基于文件大小的日志轮转策略
    /// </summary>
    public sealed class SizeBasedRotation : ILogRotationPolicy
    {
        private readonly long _maxSizeBytes;

        public string Name => "SizeBased";

        /// <summary>
        /// 初始化基于大小的轮转策略
        /// </summary>
        /// <param name="maxSizeBytes">单个日志文件最大字节数，默认 10MB</param>
        public SizeBasedRotation(long maxSizeBytes = 10 * 1024 * 1024)
        {
            if (maxSizeBytes <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxSizeBytes), "最大文件大小必须大于0");
            _maxSizeBytes = maxSizeBytes;
        }

        public bool ShouldRotate(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return false;
                var info = new FileInfo(filePath);
                return info.Length >= _maxSizeBytes;
            }
            catch
            {
                return false;
            }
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
        }
    }

}
