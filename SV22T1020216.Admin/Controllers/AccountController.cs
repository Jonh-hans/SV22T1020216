using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Security;
using System.Security.Claims;

namespace SV22T1020216.Admin.Controllers
{
    public class AccountController : Controller
    {
        // 1. Đăng nhập
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email = "", string password = "")
        {
            ViewBag.Email = email;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Vui lòng nhập email và mật khẩu");
                return View();
            }

            // Xác thực tài khoản qua BusinessLayer
            var userAccount = await UserAccountDataService.AuthorizeAsync(email, password, UserTypes.Employee);
            if (userAccount == null)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng");
                return View();
            }

            // Tạo claims để lưu thông tin đăng nhập vào Cookie
            var claims = new List<Claim>()
            {
                new Claim(nameof(userAccount.UserId),    userAccount.UserId),
                new Claim(nameof(userAccount.UserName),  userAccount.UserName),
                new Claim(nameof(userAccount.DisplayName), userAccount.DisplayName),
                new Claim(nameof(userAccount.Email),     userAccount.Email),
                new Claim(nameof(userAccount.Photo),     userAccount.Photo),
                new Claim(nameof(userAccount.RoleNames), userAccount.RoleNames),
            };
            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

            await HttpContext.SignInAsync(claimsPrincipal);

            return RedirectToAction("Index", "Home");
        }

        // 2. Đăng xuất
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        // 3. Đổi mật khẩu (cho tài khoản đang đăng nhập)
        [HttpGet]
        public IActionResult ChangePassword()
        {
            ViewBag.Title = "Đổi mật khẩu";
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword = "", string newPassword = "", string confirmPassword = "")
        {
            ViewBag.Title = "Đổi mật khẩu";

            var userId = User.FindFirst("UserId")?.Value ?? "";
            if (!int.TryParse(userId, out int employeeId))
            {
                ModelState.AddModelError("", "Không xác định được tài khoản đang đăng nhập");
                return View();
            }

            if (string.IsNullOrWhiteSpace(oldPassword))
                ModelState.AddModelError(nameof(oldPassword), "Vui lòng nhập mật khẩu cũ");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError(nameof(newPassword), "Vui lòng nhập mật khẩu mới");
            else if (newPassword.Length < 6)
                ModelState.AddModelError(nameof(newPassword), "Mật khẩu mới phải có ít nhất 6 ký tự");

            if (newPassword != confirmPassword)
                ModelState.AddModelError(nameof(confirmPassword), "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid)
                return View();

            var result = await HRDataService.ChangePasswordAsync(employeeId, oldPassword, newPassword);
            if (!result)
            {
                ModelState.AddModelError(nameof(oldPassword), "Mật khẩu cũ không đúng");
                return View();
            }

            ViewBag.Message = "Đổi mật khẩu thành công!";
            return View();
        }
    }
}
