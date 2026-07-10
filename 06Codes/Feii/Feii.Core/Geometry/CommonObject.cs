namespace Feii.Core.Geometry
{
    /// <summary>
    /// 通用对象根类
    /// 对标 Rhino.Runtime.CommonObject
    /// 提供用户数据、用户字符串等通用功能
    /// </summary>
    public abstract class CommonObject : IDisposable
    {
        private readonly Dictionary<string, string> _userStrings = new();
        private readonly Dictionary<string, object?> _userData = new();
        private bool _disposed;

        /// <summary>
        /// 对象是否有效
        /// </summary>
        public virtual bool IsValid => true;

        /// <summary>
        /// 是否已被释放
        /// </summary>
        public bool Disposed => _disposed;

        /// <summary>
        /// 是否有用户数据
        /// </summary>
        public bool HasUserData => _userData.Count > 0;

        /// <summary>
        /// 用户字符串数量
        /// </summary>
        public int UserStringCount => _userStrings.Count;

        /// <summary>
        /// 附加用户字符串
        /// </summary>
        /// <param name="key">键</param>
        /// <param name="value">值，null时删除该键</param>
        /// <returns>是否成功</returns>
        public bool SetUserString(string key, string? value)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (value == null)
            {
                _userStrings.Remove(key);
            }
            else
            {
                _userStrings[key] = value;
            }
            return true;
        }

        /// <summary>
        /// 获取用户字符串
        /// </summary>
        /// <param name="key">键</param>
        /// <returns>值，未找到返回null</returns>
        public string? GetUserString(string key)
        {
            return _userStrings.TryGetValue(key, out var value) ? value : null;
        }

        /// <summary>
        /// 获取所有用户字符串
        /// </summary>
        /// <returns>用户字符串字典的副本</returns>
        public Dictionary<string, string> GetUserStrings()
        {
            return new Dictionary<string, string>(_userStrings);
        }

        /// <summary>
        /// 删除用户字符串
        /// </summary>
        /// <param name="key">键</param>
        /// <returns>是否成功删除</returns>
        public bool DeleteUserString(string key)
        {
            return _userStrings.Remove(key);
        }

        /// <summary>
        /// 删除所有用户字符串
        /// </summary>
        public void DeleteAllUserStrings()
        {
            _userStrings.Clear();
        }

        /// <summary>
        /// 附加用户数据
        /// </summary>
        /// <param name="key">键</param>
        /// <param name="data">数据</param>
        public void SetUserData(string key, object? data)
        {
            _userData[key] = data;
        }

        /// <summary>
        /// 获取用户数据
        /// </summary>
        /// <param name="key">键</param>
        /// <returns>数据，未找到返回null</returns>
        public object? GetUserData(string key)
        {
            return _userData.TryGetValue(key, out var data) ? data : null;
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        /// <param name="disposing">是否主动释放</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _userStrings.Clear();
                    _userData.Clear();
                }
                _disposed = true;
            }
        }

        /// <summary>
        /// 析构函数
        /// </summary>
        ~CommonObject()
        {
            Dispose(false);
        }
    }
}
