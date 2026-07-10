using System.Text;

namespace Feii.Shared.Platforms
{
    /// <summary>
    /// 控制台编码管理器，确保控制台输出使用 UTF-8 编码
    /// </summary>
    public static class ConsoleEncodingManager
    {
        private static readonly Encoding Utf8Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        /// <summary>
        /// 当前控制台输出编码是否为 UTF-8
        /// </summary>
        public static bool IsUtf8Encoding =>
            Console.OutputEncoding is not null &&
            Console.OutputEncoding.CodePage == Utf8Encoding.CodePage;

        /// <summary>
        /// 确保 Console.OutputEncoding 设置为 UTF-8
        /// </summary>
        public static void EnsureUtf8Encoding()
        {
            if (!IsUtf8Encoding)
            {
                Console.OutputEncoding = Utf8Encoding;
            }
        }
    }
}
