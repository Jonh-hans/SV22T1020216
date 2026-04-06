using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.Partner;

namespace SV22T1020216.Admin.Controllers
{
    [Authorize]
    public class ShipperController : Controller
    {
        private const int PAGE_SIZE = 20;
        private const string SEARCH_CONDITION = "ShipperSearchCondition";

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
            var result = await PartnerDataService.ListShippersAsync(condition);
            return View(result);
        }

        // 2. Giao diện Bổ sung
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Người giao hàng";
            var model = new Shipper() { ShipperID = 0 };
            return View("Edit", model);
        }

        // 3. Giao diện Cập nhật
        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Title = "Cập nhật Người giao hàng";
            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        // 4. Lưu dữ liệu
        [HttpPost]
        public async Task<IActionResult> SaveData(Shipper data)
        {
            ViewBag.Title = data.ShipperID == 0 ? "Bổ sung Người giao hàng" : "Cập nhật Người giao hàng";

            if (string.IsNullOrWhiteSpace(data.ShipperName))
                ModelState.AddModelError(nameof(data.ShipperName), "Tên người giao hàng không được để trống");

            if (!ModelState.IsValid)
                return View("Edit", data);

            try
            {
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";

                if (data.ShipperID == 0)
                    await PartnerDataService.AddShipperAsync(data);
                else
                    await PartnerDataService.UpdateShipperAsync(data);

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
            ViewBag.Title = "Xóa Người giao hàng";
            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        // 6. Thực hiện Xóa
        [HttpPost]
        public async Task<IActionResult> DeleteConfirm(int id = 0)
        {
            var result = await PartnerDataService.DeleteShipperAsync(id);
            if (!result)
                TempData["ErrorMessage"] = "Không thể xóa người giao hàng này vì có dữ liệu liên quan";
            return RedirectToAction("Index");
        }
    }
}
