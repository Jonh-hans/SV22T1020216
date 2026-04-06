using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.HR;

namespace SV22T1020216.Admin.Controllers
{
    [Authorize]
    public class EmployeeController : Controller
    {
        private const int PAGE_SIZE = 20;
        private const string SEARCH_CONDITION = "EmployeeSearchCondition";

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
            var result = await HRDataService.ListEmployeesAsync(condition);
            return View(result);
        }

        // 2. Bổ sung
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên";
            var model = new Employee()
            {
                EmployeeID = 0,
                IsWorking = true
            };
            return View("Edit", model);
        }

        // 3. Cập nhật
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        // 4. Lưu dữ liệu
        [HttpPost]
        public async Task<IActionResult> SaveData(Employee data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.EmployeeID == 0 ? "Bổ sung nhân viên" : "Cập nhật thông tin nhân viên";

                if (string.IsNullOrWhiteSpace(data.FullName))
                    ModelState.AddModelError(nameof(data.FullName), "Vui lòng nhập họ tên nhân viên");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email nhân viên");
                else if (!await HRDataService.ValidateEmployeeEmailAsync(data.Email, data.EmployeeID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng bởi nhân viên khác");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                // Xử lý upload ảnh
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/employees", fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";

                if (data.EmployeeID == 0)
                    await HRDataService.AddEmployeeAsync(data);
                else
                    await HRDataService.UpdateEmployeeAsync(data);

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("", "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng thử lại");
                return View("Edit", data);
            }
        }

        // 5. Giao diện Xóa
        public async Task<IActionResult> Delete(int id = 0)
        {
            ViewBag.Title = "Xóa Nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        // 6. Thực hiện Xóa
        [HttpPost]
        public async Task<IActionResult> DeleteConfirm(int id = 0)
        {
            var result = await HRDataService.DeleteEmployeeAsync(id);
            if (!result)
                TempData["ErrorMessage"] = "Không thể xóa nhân viên này vì có dữ liệu liên quan";
            return RedirectToAction("Index");
        }

        // 7. Đổi mật khẩu nhân viên
        public async Task<IActionResult> ChangePassword(int id = 0)
        {
            ViewBag.Title = "Đổi mật khẩu Nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePassword(int id = 0, string newPassword = "", string confirmPassword = "")
        {
            ViewBag.Title = "Đổi mật khẩu Nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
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
                await HRDataService.ChangePasswordAsync(id, newPassword);
                TempData["SuccessMessage"] = "Đổi mật khẩu thành công";
                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("", "Đổi mật khẩu thất bại, vui lòng thử lại");
                return View("ChangePassword", model);
            }
        }

        // 8. Phân quyền nhân viên
        public async Task<IActionResult> ChangeRole(int id = 0)
        {
            ViewBag.Title = "Phân quyền Nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveRole(int id = 0, string roleNames = "")
        {
            ViewBag.Title = "Phân quyền Nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            try
            {
                model.RoleNames = roleNames;
                await HRDataService.UpdateEmployeeAsync(model);
                TempData["SuccessMessage"] = "Cập nhật phân quyền thành công";
                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("", "Cập nhật phân quyền thất bại, vui lòng thử lại");
                return View("ChangeRole", model);
            }
        }
    }
}
