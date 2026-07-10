using System.Security.Cryptography;

namespace Feii.Shared.Config
{

    /// <summary>
    /// 配置文件加密器，使用 AES-256 算法对敏感配置文件进行加密/解密
    /// <para>
    /// 设计参考 Godot 的加密配置文件机制：通过 AES-256-CBC 加密保护敏感配置数据，
    /// 使用 PBKDF2 从密码派生密钥，文件头部附加魔数标识加密状态
    /// </para>
    /// </summary>
    public class ConfigEncryption
    {
        /// <summary>加密文件的魔数标识，用于判断文件是否已加密</summary>
        private static readonly byte[] s_magicHeader = [0x46, 0x45, 0x49, 0x49, 0x45, 0x4E, 0x43, 0x52]; // "FEIIENCR"

        /// <summary>PBKDF2 迭代次数，符合 OWASP 2023 推荐的最低标准</summary>
        private const int Pbkdf2Iterations = 600_000;

        /// <summary>AES 密钥长度（256 位 = 32 字节）</summary>
        private const int AesKeySize = 256;

        /// <summary>AES 块大小（128 位 = 16 字节）</summary>
        private const int AesBlockSize = 16;

        /// <summary>PBKDF2 盐值长度</summary>
        private const int SaltSize = 32;

        private readonly Lock _lock = new();

        /// <summary>
        /// 使用 AES-256-CBC 加密字节数组
        /// </summary>
        /// <param name="data">待加密的原始数据</param>
        /// <param name="key">AES-256 密钥（必须为 32 字节）</param>
        /// <returns>加密后的数据，格式为 [IV(16字节) + 密文 + PKCS7填充]</returns>
        /// <exception cref="ArgumentNullException">data 或 key 为 null</exception>
        /// <exception cref="ArgumentException">key 长度不为 32 字节</exception>
        public static byte[] Encrypt(byte[] data, byte[] key)
        {
            ArgumentNullException.ThrowIfNull(data);
            ArgumentNullException.ThrowIfNull(key);

            if (key.Length != AesKeySize / 8)
            {
                throw new ArgumentException($"AES-256 密钥长度必须为 {AesKeySize / 8} 字节，当前为 {key.Length} 字节", nameof(key));
            }

            using var aes = Aes.Create();
            aes.KeySize = AesKeySize;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key;
            aes.GenerateIV();

            using var encryptor = aes.CreateEncryptor();
            var encrypted = encryptor.TransformFinalBlock(data, 0, data.Length);

            // 输出格式：[IV(16字节) + 密文]
            var result = new byte[aes.IV.Length + encrypted.Length];
            Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
            Buffer.BlockCopy(encrypted, 0, result, aes.IV.Length, encrypted.Length);

            return result;
        }

        /// <summary>
        /// 使用 AES-256-CBC 解密字节数组
        /// </summary>
        /// <param name="data">待解密的数据，格式为 [IV(16字节) + 密文]</param>
        /// <param name="key">AES-256 密钥（必须为 32 字节）</param>
        /// <returns>解密后的原始数据</returns>
        /// <exception cref="ArgumentNullException">data 或 key 为 null</exception>
        /// <exception cref="ArgumentException">key 长度不为 32 字节，或数据长度不足</exception>
        /// <exception cref="CryptographicException">解密失败，密钥错误或数据损坏</exception>
        public static byte[] Decrypt(byte[] data, byte[] key)
        {
            ArgumentNullException.ThrowIfNull(data);
            ArgumentNullException.ThrowIfNull(key);

            if (key.Length != AesKeySize / 8)
            {
                throw new ArgumentException($"AES-256 密钥长度必须为 {AesKeySize / 8} 字节，当前为 {key.Length} 字节", nameof(key));
            }

            if (data.Length < AesBlockSize + 1)
            {
                throw new ArgumentException($"加密数据长度不足，至少需要 {AesBlockSize + 1} 字节（IV + 密文），当前为 {data.Length} 字节", nameof(data));
            }

            var iv = new byte[AesBlockSize];
            var ciphertext = new byte[data.Length - AesBlockSize];
            Buffer.BlockCopy(data, 0, iv, 0, AesBlockSize);
            Buffer.BlockCopy(data, AesBlockSize, ciphertext, 0, ciphertext.Length);

            using var aes = Aes.Create();
            aes.KeySize = AesKeySize;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key;
            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor();
            return decryptor.TransformFinalBlock(ciphertext, 0, ciphertext.Length);
        }

        /// <summary>
        /// 加密配置文件，在文件头部写入魔数标识
        /// </summary>
        /// <param name="filePath">待加密的配置文件路径</param>
        /// <param name="key">AES-256 密钥（必须为 32 字节）</param>
        /// <exception cref="ArgumentNullException">filePath 或 key 为 null</exception>
        /// <exception cref="FileNotFoundException">配置文件不存在</exception>
        /// <exception cref="InvalidOperationException">文件已处于加密状态</exception>
        public void EncryptConfigFile(string filePath, byte[] key)
        {
            ArgumentNullException.ThrowIfNull(filePath);
            ArgumentNullException.ThrowIfNull(key);

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"配置文件不存在：{filePath}", filePath);
            }

            lock (_lock)
            {
                if (IsEncrypted(filePath))
                {
                    throw new InvalidOperationException($"文件已处于加密状态：{filePath}");
                }

                var plainData = File.ReadAllBytes(filePath);
                var encryptedData = Encrypt(plainData, key);

                // 输出格式：[魔数(8字节) + 加密数据(IV + 密文)]
                var result = new byte[s_magicHeader.Length + encryptedData.Length];
                Buffer.BlockCopy(s_magicHeader, 0, result, 0, s_magicHeader.Length);
                Buffer.BlockCopy(encryptedData, 0, result, s_magicHeader.Length, encryptedData.Length);

                File.WriteAllBytes(filePath, result);
            }
        }

        /// <summary>
        /// 解密配置文件，移除文件头部的魔数标识
        /// </summary>
        /// <param name="filePath">待解密的配置文件路径</param>
        /// <param name="key">AES-256 密钥（必须为 32 字节）</param>
        /// <exception cref="ArgumentNullException">filePath 或 key 为 null</exception>
        /// <exception cref="FileNotFoundException">配置文件不存在</exception>
        /// <exception cref="InvalidOperationException">文件未处于加密状态</exception>
        /// <exception cref="CryptographicException">解密失败，密钥错误或数据损坏</exception>
        public void DecryptConfigFile(string filePath, byte[] key)
        {
            ArgumentNullException.ThrowIfNull(filePath);
            ArgumentNullException.ThrowIfNull(key);

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"配置文件不存在：{filePath}", filePath);
            }

            lock (_lock)
            {
                if (!IsEncrypted(filePath))
                {
                    throw new InvalidOperationException($"文件未处于加密状态：{filePath}");
                }

                var fileData = File.ReadAllBytes(filePath);
                var encryptedData = new byte[fileData.Length - s_magicHeader.Length];
                Buffer.BlockCopy(fileData, s_magicHeader.Length, encryptedData, 0, encryptedData.Length);

                var plainData = Decrypt(encryptedData, key);
                File.WriteAllBytes(filePath, plainData);
            }
        }

        /// <summary>
        /// 生成新的 AES-256 随机密钥
        /// </summary>
        /// <returns>32 字节的 AES-256 密钥</returns>
        public static byte[] GenerateKey()
        {
            return RandomNumberGenerator.GetBytes(AesKeySize / 8);
        }

        /// <summary>
        /// 使用 PBKDF2 算法从密码派生 AES-256 密钥
        /// </summary>
        /// <param name="password">用户密码</param>
        /// <param name="salt">盐值（建议至少 16 字节）</param>
        /// <returns>32 字节的 AES-256 密钥</returns>
        /// <exception cref="ArgumentNullException">password 或 salt 为 null</exception>
        /// <exception cref="ArgumentException">salt 长度为 0</exception>
        public static byte[] DeriveKeyFromPassword(string password, byte[] salt)
        {
            ArgumentNullException.ThrowIfNull(password);
            ArgumentNullException.ThrowIfNull(salt);

            if (salt.Length == 0)
            {
                throw new ArgumentException("盐值长度不能为 0", nameof(salt));
            }

            return Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Pbkdf2Iterations,
                HashAlgorithmName.SHA256,
                AesKeySize / 8);
        }

        /// <summary>
        /// 生成随机盐值
        /// </summary>
        /// <returns>32 字节的随机盐值</returns>
        public static byte[] GenerateSalt()
        {
            return RandomNumberGenerator.GetBytes(SaltSize);
        }

        /// <summary>
        /// 检查文件是否已加密（通过头部魔数判断）
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <returns>文件已加密返回 true，否则返回 false</returns>
        /// <exception cref="ArgumentNullException">filePath 为 null</exception>
        public static bool IsEncrypted(string filePath)
        {
            ArgumentNullException.ThrowIfNull(filePath);

            if (!File.Exists(filePath))
            {
                return false;
            }

            try
            {
                var header = new byte[s_magicHeader.Length];
                using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                var bytesRead = stream.Read(header, 0, s_magicHeader.Length);

                if (bytesRead < s_magicHeader.Length)
                {
                    return false;
                }

                return header.AsSpan().SequenceEqual(s_magicHeader);
            }
            catch (IOException)
            {
                return false;
            }
        }
    }

}
