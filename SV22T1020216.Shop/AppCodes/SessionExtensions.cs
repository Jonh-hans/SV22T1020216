using System.Text.Json;

namespace SV22T1020216.Shop
{
    /// <summary>
    /// Extension methods để lưu/đọc object phức tạp trong Session (serialize JSON)
    /// </summary>
    public static class SessionExtensions
    {
        public static void SetObject<T>(this ISession session, string key, T value)
            => session.SetString(key, JsonSerializer.Serialize(value));

        public static T? GetObject<T>(this ISession session, string key)
        {
            var data = session.GetString(key);
            return data == null ? default : JsonSerializer.Deserialize<T>(data);
        }
    }
}
