using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Security;
using System.Security.Claims;

namespace SV22T1020216.Admin.Controllers
{
    public class AccountController : Controller
    {
        // =====================================================================
        // 1. ĐĂNG NHẬP
        // =====================================================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            // Nếu đã đăng nhập thì chuyển thẳng về trang chủ
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string email = "", string password = "")
        {
            ViewBag.Email = email;

            if (string.IsNullOrWhiteSpace(email))
                ModelState.AddModelError(nameof(email), "Vui lòng nhập email");

            if (string.IsNullOrWhiteSpace(password))
                ModelState.AddModelError(nameof(password), "Vui lòng nhập mật khẩu");

            if (!ModelState.IsValid)
                return View();

            // Xác thực — password plain-text, BusinessLayer/DataLayer sẽ hash nội bộ
            var userAccount = await UserAccountDataService.AuthorizeAsync(email, password, UserTypes.Employee);
            if (userAccount == null)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng");
                return View();
            }

            // Tạo claims lưu vào Cookie
            var claims = new List<Claim>
            {
                new Claim(nameof(userAccount.UserId),      userAccount.UserId),
                new Claim(nameof(userAccount.UserName),    userAccount.UserName),
                new Claim(nameof(userAccount.DisplayName), userAccount.DisplayName),
                new Claim(nameof(userAccount.Email),       userAccount.Email),
                new Claim(nameof(userAccount.Photo),       userAccount.Photo),
                new Claim(nameof(userAccount.RoleNames),   userAccount.RoleNames),
            };
            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

            await HttpContext.SignInAsync(claimsPrincipal);

            return RedirectToAction("Index", "Home");
        }

        // =====================================================================
        // 2. ĐĂNG XUẤT
        // =====================================================================

        [Authorize]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        // =====================================================================
        // 3. ĐỔI MẬT KHẨU (tài khoản đang đăng nhập)
        // =====================================================================

        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            ViewBag.Title = "Đổi mật khẩu";
            return View();
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ChangePassword(
            string oldPassword = "",
            string newPassword = "",
            string confirmPassword = "")
        {
            ViewBag.Title = "Đổi mật khẩu";

            // Lấy EmployeeID từ cookie claim
            var userIdStr = User.FindFirst("UserId")?.Value ?? "";
            if (!int.TryParse(userIdStr, out int employeeId))
            {
                ModelState.AddModelError("", "Không xác định được tài khoản đang đăng nhập");
                return View();
            }

            // Validate đầu vào
            if (string.IsNullOrWhiteSpace(oldPassword))
                ModelState.AddModelError(nameof(oldPassword), "Vui lòng nhập mật khẩu hiện tại");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError(nameof(newPassword), "Vui lòng nhập mật khẩu mới");
            else if (newPassword.Length < 6)
                ModelState.AddModelError(nameof(newPassword), "Mật khẩu mới phải có ít nhất 6 ký tự");

            if (!string.IsNullOrWhiteSpace(newPassword) && newPassword == oldPassword)
                ModelState.AddModelError(nameof(newPassword), "Mật khẩu mới phải khác mật khẩu cũ");

            if (newPassword != confirmPassword)
                ModelState.AddModelError(nameof(confirmPassword), "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid)
                return View();

            // Xác minh mật khẩu cũ + đổi sang mật khẩu mới (đều plain-text, BusinessLayer hash nội bộ)
            var result = await HRDataService.ChangePasswordAsync(employeeId, oldPassword, newPassword);
            if (!result)
            {
                ModelState.AddModelError(nameof(oldPassword), "Mật khẩu hiện tại không đúng");
                return View();
            }

            ViewBag.Message = "Đổi mật khẩu thành công!";
            return View();
        }
    }
}