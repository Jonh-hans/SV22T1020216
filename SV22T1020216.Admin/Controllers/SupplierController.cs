using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.Partner;

namespace SV22T1020216.Admin.Controllers
{
    [Authorize]
    public class SupplierController : Controller
    {
        private const int PAGE_SIZE = 20;
        private const string SEARCH_CONDITION = "SupplierSearchCondition";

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
            var result = await PartnerDataService.ListSuppliersAsync(condition);
            return View(result);
        }

        // 2. Giao diện Bổ sung
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung Nhà cung cấp";
            ViewBag.Provinces = await SelectListHelper.Provinces();
            var model = new Supplier() { SupplierID = 0 };
            return View("Edit", model);
        }

        // 3. Giao diện Cập nhật
        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Title = "Cập nhật thông tin Nhà cung cấp";
            ViewBag.Provinces = await SelectListHelper.Provinces();
            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        // 4. Lưu dữ liệu
        [HttpPost]
        public async Task<IActionResult> SaveData(Supplier data)
        {
            ViewBag.Title = data.SupplierID == 0 ? "Bổ sung Nhà cung cấp" : "Cập nhật thông tin Nhà cung cấp";
            ViewBag.Provinces = await SelectListHelper.Provinces();

            if (string.IsNullOrWhiteSpace(data.SupplierName))
                ModelState.AddModelError(nameof(data.SupplierName), "Tên nhà cung cấp không được để trống");
            if (string.IsNullOrWhiteSpace(data.ContactName))
                ModelState.AddModelError(nameof(data.ContactName), "Tên giao dịch không được để trống");

            if (!ModelState.IsValid)
                return View("Edit", data);

            try
            {
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Email)) data.Email = "";
                if (string.IsNullOrEmpty(data.Province)) data.Province = "";

                if (data.SupplierID == 0)
                    await PartnerDataService.AddSupplierAsync(data);
                else
                    await PartnerDataService.UpdateSupplierAsync(data);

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
            ViewBag.Title = "Xóa Nhà cung cấp";
            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        // 6. Thực hiện Xóa
        [HttpPost]
        public async Task<IActionResult> DeleteConfirm(int id = 0)
        {
            var result = await PartnerDataService.DeleteSupplierAsync(id);
            if (!result)
                TempData["ErrorMessage"] = "Không thể xóa nhà cung cấp này vì có dữ liệu liên quan";
            return RedirectToAction("Index");
        }
    }
}
