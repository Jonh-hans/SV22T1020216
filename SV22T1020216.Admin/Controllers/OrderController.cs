using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Sales;

namespace SV22T1020216.Admin.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private const int PAGE_SIZE = 20;
        private const string SEARCH_CONDITION = "OrderSearchCondition";
        private const string SHOPPING_CART = "ShoppingCart";

        // =========================================================
        // 1. TÌM KIẾM VÀ HIỂN THỊ ĐƠN HÀNG
        // =========================================================

        public IActionResult Index()
        {
            var condition = ApplicationContext.GetSessionData<OrderSearchInput>(SEARCH_CONDITION);
            if (condition == null)
                condition = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = PAGE_SIZE,
                    SearchValue = "",
                    Status = 0,
                    DateFrom = null,
                    DateTo = null
                };
            return View(condition);
        }

        // Trả về PartialView (Layout = null) cho AJAX
        public async Task<IActionResult> Search(OrderSearchInput condition)
        {
            ApplicationContext.SetSessionData(SEARCH_CONDITION, condition);
            var result = await SalesDataService.ListOrdersAsync(condition);
            return View(result);
        }

        // =========================================================
        // 2. KHỞI TẠO ĐƠN HÀNG VÀ QUẢN LÝ GIỎ HÀNG (CART)
        // =========================================================

        public async Task<IActionResult> Create(string? searchValue = "", int page = 1)
        {
            ViewBag.Title = "Lập đơn hàng mới";

            var productSearch = new ProductSearchInput()
            {
                Page        = page,
                PageSize    = 5,
                SearchValue = searchValue ?? "",
                CategoryID  = 0, SupplierID = 0,
                MinPrice    = 0, MaxPrice   = 0
            };

            // 3 queries chạy song song thay vì tuần tự (~3x nhanh hơn)
            var t1 = CatalogDataService.ListProductsAsync(productSearch);
            var t2 = SelectListHelper.CustomerList();
            var t3 = SelectListHelper.Provinces();
            await Task.WhenAll(t1, t2, t3);

            ViewBag.Products    = t1.Result;
            ViewBag.SearchValue = searchValue;
            ViewBag.Customers   = t2.Result;
            ViewBag.Provinces   = t3.Result;

            return View(GetCart());
        }

        // Thêm sản phẩm vào giỏ
        [HttpPost]
        public async Task<IActionResult> AddToCart(int productId = 0, int quantity = 1, decimal salePrice = 0)
        {
            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
                return Json(new { success = false, message = "Sản phẩm không tồn tại" });

            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item == null)
            {
                cart.Add(new OrderDetail()
                {
                    ProductID = productId,
                    Quantity = quantity,
                    SalePrice = salePrice > 0 ? salePrice : product.Price
                });
            }
            else
            {
                item.Quantity += quantity;
                if (salePrice > 0) item.SalePrice = salePrice;
            }
            SaveCart(cart);
            return Json(new { success = true });
        }

        // Cập nhật mặt hàng trong giỏ (mở bằng modal)
        public async Task<IActionResult> EditCartItem(int productId = 0)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item == null)
                return Content("Không tìm thấy mặt hàng trong giỏ hàng");

            var product = await CatalogDataService.GetProductAsync(productId);
            ViewBag.ProductName = product?.ProductName ?? "";
            ViewBag.Unit = product?.Unit ?? "";
            ViewBag.Photo = product?.Photo ?? "nophoto.png";
            return View(item);
        }

        [HttpPost]
        public IActionResult UpdateCartItem(int productId = 0, int quantity = 1, decimal salePrice = 0)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item != null)
            {
                item.Quantity = quantity < 1 ? 1 : quantity;
                item.SalePrice = salePrice;
            }
            SaveCart(cart);
            return RedirectToAction("Create");
        }

        // Xóa 1 mặt hàng khỏi giỏ (mở bằng modal xác nhận)
        public async Task<IActionResult> DeleteCartItem(int productId = 0)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item == null)
                return Content("Không tìm thấy mặt hàng trong giỏ hàng");

            var product = await CatalogDataService.GetProductAsync(productId);
            ViewBag.ProductName = product?.ProductName ?? "";
            return View(item);
        }

        [HttpPost]
        public IActionResult ConfirmDeleteCartItem(int productId = 0)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item != null)
                cart.Remove(item);
            SaveCart(cart);
            return RedirectToAction("Create");
        }

        // Xóa toàn bộ giỏ hàng (mở bằng modal xác nhận)
        public IActionResult ClearCart()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ConfirmClearCart()
        {
            SaveCart(new List<OrderDetail>());
            return RedirectToAction("Create");
        }

        [HttpPost]
        public async Task<IActionResult> InitOrder(int customerId = 0,
            string deliveryProvince = "", string deliveryAddress = "")
        {
            var cart = GetCart();
            if (cart.Count == 0)
            {
                TempData["ErrorMessage"] = "Giỏ hàng đang trống. Vui lòng thêm mặt hàng trước khi lập đơn";
                return RedirectToAction("Create");
            }

            var order = new Order()
            {
                CustomerID       = customerId > 0 ? customerId : null,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress  = deliveryAddress,
                Status           = OrderStatusEnum.New,
                OrderTime        = DateTime.Now
            };

            // Dùng PlaceOrderAsync — INSERT Orders + tất cả OrderDetails
            // trong 1 Transaction, không phải N+1 queries riêng lẻ
            int orderId = await SalesDataService.PlaceOrderAsync(order, cart);

            SaveCart(new List<OrderDetail>());
            return RedirectToAction("Detail", new { id = orderId });
        }

        // =========================================================
        // 3. CHI TIẾT VÀ XỬ LÝ TRẠNG THÁI (VÒNG ĐỜI ĐƠN HÀNG)
        // =========================================================

        public async Task<IActionResult> Detail(int id = 0)
        {
            ViewBag.Title = "Quản lý chi tiết đơn hàng";
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction("Index");

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.Details = details;
            return View(order);
        }

        // Xóa đơn hàng (mở modal xác nhận)
        public async Task<IActionResult> Delete(int id = 0)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("Không tìm thấy đơn hàng");
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteConfirm(int id = 0)
        {
            await SalesDataService.DeleteOrderAsync(id);
            return RedirectToAction("Index");
        }

        // --- CÁC NÚT BẤM CHUYỂN TRẠNG THÁI (mở bằng modal) ---

        // Duyệt đơn hàng
        public async Task<IActionResult> Accept(int id = 0)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("Không tìm thấy đơn hàng");
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> AcceptConfirm(int id = 0)
        {
            var employeeIdStr = User.FindFirst("UserId")?.Value ?? "0";
            int.TryParse(employeeIdStr, out int employeeId);

            await SalesDataService.AcceptOrderAsync(id, employeeId);
            return RedirectToAction("Detail", new { id });
        }

        // Giao hàng - chọn shipper
        public async Task<IActionResult> Shipping(int id = 0)
        {
            ViewBag.Title = "Chuyển giao hàng";
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("Không tìm thấy đơn hàng");

            ViewBag.Shippers = await SelectListHelper.Shippers();
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> ShippingConfirm(int id = 0, int shipperId = 0)
        {
            if (shipperId <= 0)
            {
                var order = await SalesDataService.GetOrderAsync(id);
                ViewBag.Shippers = await SelectListHelper.Shippers();
                ViewBag.ErrorMessage = "Vui lòng chọn người giao hàng";
                return View("Shipping", order);
            }
            await SalesDataService.ShipOrderAsync(id, shipperId);
            return RedirectToAction("Detail", new { id });
        }

        // Hoàn tất đơn hàng
        public async Task<IActionResult> Finish(int id = 0)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("Không tìm thấy đơn hàng");
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> FinishConfirm(int id = 0)
        {
            await SalesDataService.CompleteOrderAsync(id);
            return RedirectToAction("Detail", new { id });
        }

        // Từ chối đơn hàng
        public async Task<IActionResult> Reject(int id = 0)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("Không tìm thấy đơn hàng");
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> RejectConfirm(int id = 0)
        {
            var employeeIdStr = User.FindFirst("UserId")?.Value ?? "0";
            int.TryParse(employeeIdStr, out int employeeId);

            await SalesDataService.RejectOrderAsync(id, employeeId);
            return RedirectToAction("Detail", new { id });
        }

        // Hủy đơn hàng
        public async Task<IActionResult> Cancel(int id = 0)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("Không tìm thấy đơn hàng");
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> CancelConfirm(int id = 0)
        {
            await SalesDataService.CancelOrderAsync(id);
            return RedirectToAction("Detail", new { id });
        }

        // Cập nhật mặt hàng trong chi tiết đơn hàng
        public async Task<IActionResult> EditDetailItem(int id = 0, int productId = 0)
        {
            var item = await SalesDataService.GetDetailAsync(id, productId);
            if (item == null)
                return Content("Không tìm thấy chi tiết đơn hàng");

            ViewBag.OrderID = id;
            return View("EditCartItem", item);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateDetailItem(int orderId = 0, int productId = 0, int quantity = 1, decimal salePrice = 0)
        {
            var data = new OrderDetail()
            {
                OrderID = orderId,
                ProductID = productId,
                Quantity = quantity < 1 ? 1 : quantity,
                SalePrice = salePrice
            };
            await SalesDataService.UpdateDetailAsync(data);
            return RedirectToAction("Detail", new { id = orderId });
        }

        public async Task<IActionResult> DeleteDetailItem(int id = 0, int productId = 0)
        {
            await SalesDataService.DeleteDetailAsync(id, productId);
            return RedirectToAction("Detail", new { id });
        }

        // =========================================================
        // HELPER: Quản lý giỏ hàng trong Session
        // =========================================================

        private List<OrderDetail> GetCart()
        {
            return ApplicationContext.GetSessionData<List<OrderDetail>>(SHOPPING_CART)
                   ?? new List<OrderDetail>();
        }

        private void SaveCart(List<OrderDetail> cart)
        {
            ApplicationContext.SetSessionData(SHOPPING_CART, cart);
        }
    }
}
