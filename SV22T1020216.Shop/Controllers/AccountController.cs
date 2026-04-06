using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Partner;
using SV22T1020216.Shop;
using SV22T1020216.Shop.Models;

namespace SV22T1020216.Shop.Controllers
{
    public class AccountController : Controller
    {
        // =====================================================================
        // 1. ĐĂNG KÝ TÀI KHOẢN MỚI
        // =====================================================================

        [HttpGet]
        public async Task<IActionResult> Register()
        {
            // Nếu đã đăng nhập thì về trang chủ
            if (ShopContext.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            ViewBag.Provinces = await GetProvinceList();
            return View(new RegisterInput());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterInput model)
        {
            ViewBag.Provinces = await GetProvinceList();

            if (!ModelState.IsValid)
                return View(model);

            // Kiểm tra email đã tồn tại chưa
            bool emailOk = await PartnerDataService.ValidatelCustomerEmailAsync(model.Email, 0);
            if (!emailOk)
            {
                ModelState.AddModelError(nameof(model.Email), "Email này đã được sử dụng bởi tài khoản khác");
                return View(model);
            }

            try
            {
                var customer = new Customer
                {
                    CustomerName = model.CustomerName,
                    ContactName  = model.ContactName,
                    Email        = model.Email,
                    Phone        = model.Phone,
                    Address      = model.Address,
                    Province     = model.Province,
                    IsLocked     = false
                };

                // Thêm khách hàng mới (mật khẩu mặc định 123456 từ CustomerRepository)
                int newId = await PartnerDataService.AddCustomerAsync(customer);

                // Sau khi đăng ký xong, cập nhật lại mật khẩu thật
                await PartnerDataService.ChangeCustomerPasswordAsync(newId, model.Password);

                TempData["RegisterSuccess"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                return RedirectToAction(nameof(Login));
            }
            catch
            {
                ModelState.AddModelError("", "Đã xảy ra lỗi trong quá trình đăng ký. Vui lòng thử lại.");
                return View(model);
            }
        }

        // =====================================================================
        // 2. ĐĂNG NHẬP
        // =====================================================================

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (ShopContext.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginInput());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginInput model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            // Xác thực tài khoản
            var account = await UserAccountDataService.AuthorizeAsync(model.Email, model.Password, UserTypes.Customer);
            if (account == null)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng");
                return View(model);
            }

            // Lưu thông tin đăng nhập vào Cookie
            var principal = ShopContext.CreatePrincipal(account);
            var authProps = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc   = model.RememberMe
                    ? DateTimeOffset.UtcNow.AddDays(30)
                    : DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProps);

            // Quay về trang trước hoặc trang chủ
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        // =====================================================================
        // 3. ĐĂNG XUẤT
        // =====================================================================

        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        // =====================================================================
        // 4. THÔNG TIN CÁ NHÂN
        // =====================================================================

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            int customerId = ShopContext.CustomerID;
            var customer   = await PartnerDataService.GetCustomerAsync(customerId);
            if (customer == null)
                return RedirectToAction(nameof(Login));

            ViewBag.Provinces = await GetProvinceList(customer.Province);

            var model = new ProfileInput
            {
                CustomerID   = customer.CustomerID,
                CustomerName = customer.CustomerName,
                ContactName  = customer.ContactName,
                Email        = customer.Email,
                Phone        = customer.Phone   ?? "",
                Address      = customer.Address ?? "",
                Province     = customer.Province ?? ""
            };

            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileInput model)
        {
            ViewBag.Provinces = await GetProvinceList(model.Province);

            if (!ModelState.IsValid)
                return View(model);

            // Kiểm tra email có bị trùng với người khác không
            bool emailOk = await PartnerDataService.ValidatelCustomerEmailAsync(model.Email, model.CustomerID);
            if (!emailOk)
            {
                ModelState.AddModelError(nameof(model.Email), "Email này đã được sử dụng bởi tài khoản khác");
                return View(model);
            }

            try
            {
                var customer = new Customer
                {
                    CustomerID   = model.CustomerID,
                    CustomerName = model.CustomerName,
                    ContactName  = model.ContactName,
                    Email        = model.Email,
                    Phone        = model.Phone,
                    Address      = model.Address,
                    Province     = model.Province,
                    IsLocked     = false
                };

                await PartnerDataService.UpdateCustomerAsync(customer);
                TempData["ProfileSuccess"] = "Cập nhật thông tin thành công!";
                return RedirectToAction(nameof(Profile));
            }
            catch
            {
                ModelState.AddModelError("", "Đã xảy ra lỗi. Vui lòng thử lại.");
                return View(model);
            }
        }

        // =====================================================================
        // 5. ĐỔI MẬT KHẨU
        // =====================================================================

        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            var model = new ChangePasswordInput
            {
                CustomerID = ShopContext.CustomerID
            };
            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordInput model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Xác minh mật khẩu cũ bằng cách thử đăng nhập lại
            var currentCustomer = await PartnerDataService.GetCustomerAsync(model.CustomerID);
            if (currentCustomer == null)
                return RedirectToAction(nameof(Login));

            var verify = await UserAccountDataService.AuthorizeAsync(
                currentCustomer.Email, model.OldPassword, UserTypes.Customer);

            if (verify == null)
            {
                ModelState.AddModelError(nameof(model.OldPassword), "Mật khẩu hiện tại không đúng");
                return View(model);
            }

            if (model.NewPassword == model.OldPassword)
            {
                ModelState.AddModelError(nameof(model.NewPassword), "Mật khẩu mới phải khác mật khẩu hiện tại");
                return View(model);
            }

            try
            {
                await PartnerDataService.ChangeCustomerPasswordAsync(model.CustomerID, model.NewPassword);
                TempData["PasswordSuccess"] = "Đổi mật khẩu thành công!";
                return RedirectToAction(nameof(ChangePassword));
            }
            catch
            {
                ModelState.AddModelError("", "Đã xảy ra lỗi. Vui lòng thử lại.");
                return View(model);
            }
        }

        // =====================================================================
        // HELPER
        // =====================================================================

        private async Task<List<SelectListItem>> GetProvinceList(string? selected = null)
        {
            var list = new List<SelectListItem>
            {
                new SelectListItem { Value = "", Text = "-- Chọn tỉnh / thành phố --" }
            };

            var provinces = await DictionaryDataService.ListProvincesAsync();
            foreach (var p in provinces)
            {
                list.Add(new SelectListItem
                {
                    Value    = p.ProvinceName,
                    Text     = p.ProvinceName,
                    Selected = p.ProvinceName == selected
                });
            }
            return list;
        }
    }
}
