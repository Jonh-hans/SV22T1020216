using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using SV22T1020216.Models.Security;
using System.Security.Claims;

namespace SV22T1020216.Shop
{
    /// <summary>
    /// Lớp helper lấy thông tin người dùng đang đăng nhập từ Cookie Claims
    /// </summary>
    public static class ShopContext
    {
        private static IHttpContextAccessor? _accessor;

        public static void Configure(IHttpContextAccessor accessor)
        {
            _accessor = accessor;
        }

        private static HttpContext? Context => _accessor?.HttpContext;

        /// <summary>Lấy thông tin tài khoản đang đăng nhập</summary>
        public static UserAccount? CurrentCustomer
        {
            get
            {
                var user = Context?.User;
                if (user == null || !user.Identity!.IsAuthenticated)
                    return null;

                return new UserAccount
                {
                    UserId      = user.FindFirstValue("UserId")      ?? "",
                    UserName    = user.FindFirstValue("UserName")    ?? "",
                    DisplayName = user.FindFirstValue("DisplayName") ?? "",
                    Email       = user.FindFirstValue("Email")       ?? "",
                    Photo       = user.FindFirstValue("Photo")       ?? "",
                    RoleNames   = user.FindFirstValue("RoleNames")   ?? ""
                };
            }
        }

        /// <summary>Kiểm tra đã đăng nhập chưa</summary>
        public static bool IsAuthenticated
            => Context?.User?.Identity?.IsAuthenticated == true;

        /// <summary>Lấy CustomerID của người dùng đang đăng nhập</summary>
        public static int CustomerID
        {
            get
            {
                var idStr = Context?.User?.FindFirstValue("UserId") ?? "0";
                return int.TryParse(idStr, out int id) ? id : 0;
            }
        }

        /// <summary>Tạo ClaimsPrincipal từ UserAccount để lưu vào Cookie</summary>
        public static ClaimsPrincipal CreatePrincipal(UserAccount account)
        {
            var claims = new List<Claim>
            {
                new(nameof(account.UserId),      account.UserId),
                new(nameof(account.UserName),    account.UserName),
                new(nameof(account.DisplayName), account.DisplayName),
                new(nameof(account.Email),       account.Email),
                new(nameof(account.Photo),       account.Photo),
                new(nameof(account.RoleNames),   account.RoleNames),
            };
            var identity  = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(identity);
        }
    }
}
