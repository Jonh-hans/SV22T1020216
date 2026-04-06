using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.Partner;

namespace SV22T1020216.Admin.Controllers
{
    [Authorize]
    public class CustomerController : Controller
    {
        private const int PAGE_SIZE = 20;
        private const string SEARCH_CONDITION = "CustomerSearchCondition";

        // 1. Danh sách
        public IActionResult Index()
        {
            var condition = ApplicationContext.GetSessionData<PaginationSearchInput>(SEARCH_CONDITION);
            if (condition == null)
                condition = new PaginationSearchInput() { Page = 1, PageSize = PAGE_SIZE, SearchValue = "" };
            return View(condition);
        }

        // Action Search (AJAX PartialView)
        public async Task<IActionResult> Search(PaginationSearchInput condition)
        {
            ApplicationContext.SetSessionData(SEARCH_CONDITION, condition);
            var result = await PartnerDataService.ListCustomersAsync(condition);
            return View(result);
        }

        // 2. Giao diện Bổ sung
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung Khách hàng";
            ViewBag.Provinces = await SelectListHelper.Provinces();
            var model = new Customer() { CustomerID = 0, IsLocked = false };
            return View("Edit", model);
        }

        // 3. Giao diện Cập nhật
        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Title = "Cập nhật thông tin Khách hàng";
            ViewBag.Provinces = await SelectListHelper.Provinces();
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        // 4. Lưu dữ liệu
        [HttpPost]
        public async Task<IActionResult> SaveData(Customer data)
        {
            ViewBag.Title = data.CustomerID == 0 ? "Bổ sung Khách hàng" : "Cập nhật thông tin Khách hàng";
            ViewBag.Provinces = await SelectListHelper.Provinces();

            if (string.IsNullOrWhiteSpace(data.CustomerName))
                ModelState.AddModelError(nameof(data.CustomerName), "Tên khách hàng không được để trống");
            if (string.IsNullOrWhiteSpace(data.ContactName))
                ModelState.AddModelError(nameof(data.ContactName), "Tên giao dịch không được để trống");
            if (string.IsNullOrWhiteSpace(data.Email))
                ModelState.AddModelError(nameof(data.Email), "Email không được để trống");
            else if (!await PartnerDataService.ValidatelCustomerEmailAsync(data.Email, data.CustomerID))
                ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng bởi khách hàng khác");

            if (!ModelState.IsValid)
                return View("Edit", data);

            try
            {
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Province)) data.Province = "";

                if (data.CustomerID == 0)
                    await PartnerDataService.AddCustomerAsync(data);
                else
                    await PartnerDataService.UpdateCustomerAsync(data);

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("", "Lưu dữ liệu thất bại, vui lòng thử lại");
                return View("Edit", data);
            }
        }

        // 5. Giao diện Xóa
        public async Task<IActionResult> Delete(int id = 0)
        {
            ViewBag.Title = "Xóa Khách hàng";
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        // 6. Thực hiện Xóa
        [HttpPost]
        public async Task<IActionResult> DeleteConfirm(int id = 0)
        {
            var result = await PartnerDataService.DeleteCustomerAsync(id);
            if (!result)
                TempData["ErrorMessage"] = "Không thể xóa khách hàng này vì có dữ liệu liên quan";
            return RedirectToAction("Index");
        }

        // 7. Đổi mật khẩu khách hàng
        public async Task<IActionResult> ChangePassword(int id = 0)
        {
            ViewBag.Title = "Đổi mật khẩu Khách hàng";
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePassword(int id = 0, string newPassword = "", string confirmPassword = "")
        {
            ViewBag.Title = "Đổi mật khẩu Khách hàng";
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError(nameof(newPassword), "Mật khẩu mới không được để trống");
            else if (newPassword.Length < 6)
                ModelState.AddModelError(nameof(newPassword), "Mật khẩu mới phải có ít nhất 6 ký tự");

            if (newPassword != confirmPassword)
                ModelState.AddModelError(nameof(confirmPassword), "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid)
                return View("ChangePassword", model);

            try
            {
                await PartnerDataService.ChangeCustomerPasswordAsync(id, newPassword);
                TempData["SuccessMessage"] = "Đổi mật khẩu thành công";
                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("", "Đổi mật khẩu thất bại, vui lòng thử lại");
                return View("ChangePassword", model);
            }
        }
    }
}
