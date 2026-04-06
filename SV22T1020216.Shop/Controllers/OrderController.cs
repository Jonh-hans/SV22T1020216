using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Shop;
using SV22T1020216.Shop.Models;

namespace SV22T1020216.Shop.Controllers
{
    /// <summary>
    /// Quản lý đơn hàng từ phía khách hàng.
    /// Tất cả actions đều yêu cầu đăng nhập và tự động xác minh quyền sở hữu.
    /// </summary>
    [Authorize]
    public class OrderController : Controller
    {
        private const int PAGE_SIZE = 8;

        // =====================================================================
        // 1. MY ORDERS — Danh sách đơn hàng
        //
        // Luôn đọc trực tiếp từ DB → không cache → trạng thái Admin thay đổi
        // sẽ hiển thị ngay khi khách F5 trang.
        // =====================================================================

        public async Task<IActionResult> Index(int page = 1)
        {
            int customerId = ShopContext.CustomerID;
            if (customerId <= 0)
                return RedirectToAction("Login", "Account");

            // Query thẳng DB — đây là điểm then chốt của yêu cầu "2 chiều DB <-> UI"
            var result = await SalesDataService.ListOrdersByCustomerAsync(
                customerId, page, PAGE_SIZE);

            var vm = new MyOrdersViewModel { Result = result };
            return View(vm);
        }

        // =====================================================================
        // 2. CHI TIẾT ĐƠN HÀNG
        //
        // 1 round-trip: lấy header + OrderDetails + Products cùng lúc.
        // CustomerID được xác minh trong SQL — không thể xem đơn người khác.
        // =====================================================================

        public async Task<IActionResult> Detail(int id = 0)
        {
            if (id <= 0) return RedirectToAction(nameof(Index));

            int customerId = ShopContext.CustomerID;

            // 1 lần gọi DB — Query 1 header + Query 2 details
            var detail = await SalesDataService.GetOrderWithDetailsAsync(id, customerId);

            if (detail == null)
            {
                // Không tìm thấy hoặc không có quyền — trả 404 thân thiện
                TempData["OrderError"] = $"Không tìm thấy đơn hàng #{id} hoặc bạn không có quyền xem đơn hàng này.";
                return RedirectToAction(nameof(Index));
            }

            return View(detail);
        }

        // =====================================================================
        // 3. HỦY ĐƠN HÀNG (khách tự hủy)
        //
        // Chỉ cho phép khi Status = New hoặc Accepted.
        // Cập nhật thẳng DB → Admin thấy ngay, khách thấy ngay khi tải lại.
        // =====================================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id = 0)
        {
            if (id <= 0) return RedirectToAction(nameof(Index));

            int customerId = ShopContext.CustomerID;

            var (success, message) = await SalesDataService.CustomerCancelOrderAsync(id, customerId);

            if (success)
                TempData["OrderSuccess"] = message;
            else
                TempData["OrderError"] = message;

            return RedirectToAction(nameof(Detail), new { id });
        }
    }
}
