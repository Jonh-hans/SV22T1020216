using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.Sales;
using System.Globalization;

namespace SV22T1020216.Admin.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private const int PAGE_SIZE = 20;
        private const string SEARCH_CONDITION = "OrderSearchCondition";
        private const string SHOPPING_CART    = "ShoppingCart";

        // =========================================================
        // 1. TÌM KIẾM VÀ HIỂN THỊ ĐƠN HÀNG
        // =========================================================

        public IActionResult Index()
        {
            var condition = ApplicationContext.GetSessionData<OrderSearchInput>(SEARCH_CONDITION);
            if (condition == null)
                condition = new OrderSearchInput
                {
                    Page        = 1,
                    PageSize    = PAGE_SIZE,
                    SearchValue = "",
                    Status      = 0,
                    DateFrom    = null,
                    DateTo      = null
                };
            return View(condition);
        }

        public async Task<IActionResult> Search(OrderSearchInput condition)
        {
            // Giới hạn ngày tìm kiếm không vượt quá hôm nay
            var today = DateTime.Today;
            if (condition.DateFrom.HasValue && condition.DateFrom.Value > today)
                condition.DateFrom = today;
            if (condition.DateTo.HasValue && condition.DateTo.Value > today)
                condition.DateTo = today;

            // DateTo: set time = 23:59:59 để bao gồm toàn bộ ngày được chọn
            if (condition.DateTo.HasValue)
                condition.DateTo = condition.DateTo.Value.Date.AddDays(1).AddSeconds(-1);

            ApplicationContext.SetSessionData(SEARCH_CONDITION, condition);
            var result = await SalesDataService.ListOrdersAsync(condition);
            return View(result);
        }

        // =========================================================
        // 2. GIỎ HÀNG VÀ LẬP ĐƠN HÀNG
        // =========================================================

        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Lập đơn hàng mới";

            // Chỉ cần Provinces — Customers dùng live-search AJAX, Products dùng AJAX
            ViewBag.Provinces = await SelectListHelper.Provinces();

            // Load tên sản phẩm cho từng item trong giỏ hàng
            var cart = GetCart();
            if (cart.Any())
            {
                var cartProductTasks = cart.Select(item => CatalogDataService.GetProductAsync(item.ProductID));
                var cartProductList  = await Task.WhenAll(cartProductTasks);
                ViewBag.CartProducts = cart.Zip(cartProductList)
                    .Where(x => x.Second != null)
                    .ToDictionary(x => x.First.ProductID, x => x.Second!);
            }

            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> AddToCart(int productId = 0, int quantity = 1)
        {
            // Đọc salePrice từ Request.Form và parse bằng InvariantCulture
            // tránh AutoNumeric gửi "1.000" bị parse sai do culture vi-VN
            decimal salePrice = 0;
            var salePriceStr = Request.Form["salePrice"].FirstOrDefault() ?? "";
            decimal.TryParse(salePriceStr, NumberStyles.Any, CultureInfo.InvariantCulture, out salePrice);

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
                return Json(new { success = false, message = "Sản phẩm không tồn tại" });

            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item == null)
            {
                cart.Add(new OrderDetail
                {
                    ProductID = productId,
                    Quantity  = quantity < 1 ? 1 : quantity,
                    SalePrice = salePrice > 0 ? salePrice : product.Price
                });
            }
            else
            {
                item.Quantity += quantity < 1 ? 1 : quantity;
                if (salePrice > 0) item.SalePrice = salePrice;
            }
            SaveCart(cart);
            return Json(new { success = true });
        }

        public async Task<IActionResult> EditCartItem(int productId = 0)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item == null)
                return Content("Không tìm thấy mặt hàng trong giỏ hàng");

            var product = await CatalogDataService.GetProductAsync(productId);
            ViewBag.ProductName = product?.ProductName ?? "";
            ViewBag.Unit        = product?.Unit        ?? "";
            ViewBag.Photo       = product?.Photo       ?? "nophoto.png";
            return View(item);
        }

        [HttpPost]
        public IActionResult UpdateCartItem(int productId = 0, int quantity = 1)
        {
            // Parse salePrice bằng InvariantCulture
            decimal salePrice = 0;
            decimal.TryParse(Request.Form["salePrice"].FirstOrDefault() ?? "",
                NumberStyles.Any, CultureInfo.InvariantCulture, out salePrice);

            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item != null)
            {
                item.Quantity  = quantity < 1 ? 1 : quantity;
                item.SalePrice = salePrice > 0 ? salePrice : item.SalePrice;
            }
            SaveCart(cart);
            return RedirectToAction("Create");
        }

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
            if (item != null) cart.Remove(item);
            SaveCart(cart);
            return RedirectToAction("Create");
        }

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

            var order = new Order
            {
                CustomerID       = customerId > 0 ? customerId : null,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress  = deliveryAddress,
                Status           = OrderStatusEnum.New,
                OrderTime        = DateTime.Now
            };

            int orderId = await SalesDataService.PlaceOrderAsync(order, cart);
            SaveCart(new List<OrderDetail>());
            TempData["SuccessMessage"] = $"Đã lập đơn hàng #{orderId} thành công!";
            return RedirectToAction("Detail", new { id = orderId });
        }

        // =========================================================
        // 3. CHI TIẾT VÀ XỬ LÝ TRẠNG THÁI
        // =========================================================

        public async Task<IActionResult> Detail(int id = 0)
        {
            ViewBag.Title = "Chi tiết đơn hàng";
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction("Index");

            ViewBag.Details = await SalesDataService.ListDetailsAsync(id);
            return View(order);
        }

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
            TempData["SuccessMessage"] = "Đã xóa đơn hàng thành công!";
            return RedirectToAction("Index");
        }

        // --- DUYỆT ---
        public async Task<IActionResult> Accept(int id = 0)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return Content("Không tìm thấy đơn hàng");
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> AcceptConfirm(int id = 0)
        {
            int.TryParse(User.FindFirst("UserId")?.Value ?? "0", out int employeeId);
            bool ok = await SalesDataService.AcceptOrderAsync(id, employeeId);
            if (!ok) TempData["ErrorMessage"] = "Không thể duyệt đơn hàng. Đơn hàng không ở trạng thái chờ duyệt.";
            else     TempData["SuccessMessage"] = "Đã duyệt đơn hàng thành công!";
            return RedirectToAction("Detail", new { id });
        }

        // --- GIAO HÀNG ---
        public async Task<IActionResult> Shipping(int id = 0)
        {
            ViewBag.Title    = "Chuyển giao hàng";
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return Content("Không tìm thấy đơn hàng");
            ViewBag.Shippers = await SelectListHelper.Shippers();
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> ShippingConfirm(int id = 0, int shipperId = 0)
        {
            if (shipperId <= 0)
            {
                var order = await SalesDataService.GetOrderAsync(id);
                ViewBag.Shippers     = await SelectListHelper.Shippers();
                ViewBag.ErrorMessage = "Vui lòng chọn người giao hàng";
                return View("Shipping", order);
            }
            bool ok = await SalesDataService.ShipOrderAsync(id, shipperId);
            if (!ok) TempData["ErrorMessage"] = "Không thể chuyển giao. Đơn hàng chưa được duyệt.";
            else     TempData["SuccessMessage"] = "Đã chuyển giao hàng cho shipper thành công!";
            return RedirectToAction("Detail", new { id });
        }

        // --- HOÀN TẤT ---
        public async Task<IActionResult> Finish(int id = 0)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return Content("Không tìm thấy đơn hàng");
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> FinishConfirm(int id = 0)
        {
            bool ok = await SalesDataService.CompleteOrderAsync(id);
            if (!ok) TempData["ErrorMessage"] = "Không thể hoàn tất. Đơn hàng chưa trong trạng thái đang giao.";
            else     TempData["SuccessMessage"] = "Đã hoàn tất đơn hàng thành công!";
            return RedirectToAction("Detail", new { id });
        }

        // --- TỪ CHỐI ---
        public async Task<IActionResult> Reject(int id = 0)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return Content("Không tìm thấy đơn hàng");
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> RejectConfirm(int id = 0)
        {
            int.TryParse(User.FindFirst("UserId")?.Value ?? "0", out int employeeId);
            bool ok = await SalesDataService.RejectOrderAsync(id, employeeId);
            if (!ok) TempData["ErrorMessage"] = "Không thể từ chối. Đơn hàng không ở trạng thái chờ duyệt.";
            else     TempData["SuccessMessage"] = "Đã từ chối đơn hàng!";
            return RedirectToAction("Detail", new { id });
        }

        // --- HỦY ---
        public async Task<IActionResult> Cancel(int id = 0)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return Content("Không tìm thấy đơn hàng");
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> CancelConfirm(int id = 0)
        {
            bool ok = await SalesDataService.CancelOrderAsync(id);
            if (!ok) TempData["ErrorMessage"] = "Không thể hủy. Đơn hàng đã qua trạng thái cho phép hủy.";
            else     TempData["SuccessMessage"] = "Đã hủy đơn hàng!";
            return RedirectToAction("Detail", new { id });
        }

        // --- SỬA / XÓA DÒNG CHI TIẾT (chỉ khi đơn còn New) ---
        public async Task<IActionResult> EditDetailItem(int id = 0, int productId = 0)
        {
            var item = await SalesDataService.GetDetailAsync(id, productId);
            if (item == null) return Content("Không tìm thấy chi tiết đơn hàng");
            ViewBag.OrderID = id;
            return View("EditCartItem", item);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateDetailItem(int orderId = 0, int productId = 0, int quantity = 1)
        {
            decimal salePrice = 0;
            decimal.TryParse(Request.Form["salePrice"].FirstOrDefault() ?? "",
                NumberStyles.Any, CultureInfo.InvariantCulture, out salePrice);

            var data = new OrderDetail
            {
                OrderID   = orderId,
                ProductID = productId,
                Quantity  = quantity < 1 ? 1 : quantity,
                SalePrice = salePrice
            };
            await SalesDataService.UpdateDetailAsync(data);
            return RedirectToAction("Detail", new { id = orderId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteDetailItem(int id = 0, int productId = 0)
        {
            await SalesDataService.DeleteDetailAsync(id, productId);
            return RedirectToAction("Detail", new { id });
        }



        // API: Tìm kiếm sản phẩm cho live-search (trả JSON)
        public async Task<IActionResult> SearchProducts(string q = "", int page = 1)
        {
            var result = await CatalogDataService.ListProductsAsync(new ProductSearchInput
            {
                Page        = page,
                PageSize    = 9,
                SearchValue = q,
                CategoryID  = 0, SupplierID = 0,
                MinPrice    = 0, MaxPrice   = 0
            });
            var data = new
            {
                items = result.DataItems.Select(p => new
                {
                    p.ProductID,
                    p.ProductName,
                    p.Unit,
                    Price     = (long)p.Price,
                    Photo     = string.IsNullOrEmpty(p.Photo) ? "nophoto.png" : p.Photo
                }),
                result.Page,
                result.PageCount,
                result.RowCount,
                SearchValue = q
            };
            return Json(data);
        }

        // API: Tìm kiếm khách hàng cho live-search (trả JSON)
        public async Task<IActionResult> SearchCustomers(string q = "")
        {
            var result = await PartnerDataService.ListCustomersAsync(new PaginationSearchInput
            {
                Page        = 1,
                PageSize    = 10,
                SearchValue = q
            });
            var data = result.DataItems.Select(c => new
            {
                c.CustomerID,
                c.CustomerName,
                c.ContactName,
                c.Phone,
                c.Email,
                c.Province,
                c.Address
            });
            return Json(data);
        }

        // =========================================================
        // HELPER
        // =========================================================

        private List<OrderDetail> GetCart()
            => ApplicationContext.GetSessionData<List<OrderDetail>>(SHOPPING_CART)
               ?? new List<OrderDetail>();

        private void SaveCart(List<OrderDetail> cart)
            => ApplicationContext.SetSessionData(SHOPPING_CART, cart);
    }
}
