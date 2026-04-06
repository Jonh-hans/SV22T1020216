using System.Security.Cryptography;
using System.Text;

namespace SV22T1020216.DataLayers
{
    /// <summary>
    /// Tiện ích mã hóa mật khẩu bằng MD5.
    /// Mật khẩu nhân viên/khách hàng nhập vào (plain text) luôn được
    /// hash trước khi so sánh với DB hoặc lưu vào DB.
    /// </summary>
    public static class PasswordHelper
    {
        /// <summary>
        /// Hash chuỗi plain-text sang MD5 (32 ký tự hex, chữ thường).
        /// </summary>
        public static string Hash(string plainText)
        {
            if (string.IsNullOrEmpty(plainText))
                return string.Empty;

            var bytes = MD5.HashData(Encoding.UTF8.GetBytes(plainText));
            return Convert.ToHexString(bytes).ToLowerInvariant(); // 32 hex chars
        }
    }
}
