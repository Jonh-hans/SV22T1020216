using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Sales;
using SV22T1020216.Shop;
using SV22T1020216.Shop.Models;

namespace SV22T1020216.Shop.Controllers
{
    public class CartController : Controller
    {
        private const string CART_KEY        = "ShoppingCart";
        private const string SUCCESS_KEY     = "OrderSuccess";

        // =====================================================================
        // HELPER — đọc / ghi giỏ hàng từ Session
        // =====================================================================

        private ShoppingCart GetCart()
            => HttpContext.Session.GetObject<ShoppingCart>(CART_KEY) ?? new ShoppingCart();

        private void SaveCart(ShoppingCart cart)
            => HttpContext.Session.SetObject(CART_KEY, cart);

        private void ClearCartSession()
            => HttpContext.Session.Remove(CART_KEY);

        // =====================================================================
        // GET COUNT — trả JSON cho badge navbar (gọi 1 lần qua JS sau load)
        // =====================================================================

        [HttpGet]
        public IActionResult GetCount()
        {
            var cart = GetCart();
            return Json(new { count = cart.TotalItems });
        }

        // =====================================================================
        // 1. THÊM VÀO GIỎ HÀNG
        //    Nhận request từ nút "Thêm vào giỏ" trên trang danh sách/chi tiết
        // =====================================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            if (quantity < 1) quantity = 1;

            // Lấy thông tin sản phẩm từ DB để snapshot giá, tên, ảnh
            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
                return Json(new { success = false, message = "Sản phẩm không tồn tại" });

            var cart = GetCart();
            cart.AddItem(new CartItem
            {
                ProductID   = product.ProductID,
                ProductName = product.ProductName,
                Unit        = product.Unit,
                Photo       = product.Photo ?? "nophoto.png",
                Price       = product.Price,
                Quantity    = quantity
            });
            SaveCart(cart);

            // Trả JSON để AJAX cập nhật badge số lượng trên navbar
            return Json(new
            {
                success      = true,
                message      = $"Đã thêm \"{product.ProductName}\" vào giỏ hàng",
                cartCount    = cart.TotalItems,
                cartAmount   = cart.TotalAmount.ToString("N0")
            });
        }

        // =====================================================================
        // 2. XEM GIỎ HÀNG
        // =====================================================================

        [HttpGet]
        public IActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        // =====================================================================
        // 3. CẬP NHẬT SỐ LƯỢNG
        // =====================================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateQuantity(int productId, int quantity)
        {
            var cart = GetCart();
            cart.UpdateQuantity(productId, quantity);
            SaveCart(cart);

            // Trả JSON để AJAX cập nhật subtotal + total mà không reload trang
            var item      = cart.Items.FirstOrDefault(i => i.ProductID == productId);
            decimal sub   = item?.SubTotal ?? 0;
            return Json(new
            {
                success     = true,
                subTotal    = sub.ToString("N0"),
                totalAmount = cart.TotalAmount.ToString("N0"),
                totalItems  = cart.TotalItems,
                removed     = item == null   // true nếu bị xóa vì qty=0
            });
        }

        // =====================================================================
        // 4. XÓA MỘT SẢN PHẨM KHỎI GIỎ
        // =====================================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveItem(int productId)
        {
            var cart = GetCart();
            var item = cart.Items.FirstOrDefault(i => i.ProductID == productId);
            cart.RemoveItem(productId);
            SaveCart(cart);
            if (item != null)
                TempData["CartSuccess"] = $"Đã xóa \"{item.ProductName}\" khỏi giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }

        // =====================================================================
        // 5. XÓA TOÀN BỘ GIỎ HÀNG
        // =====================================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ClearCart()
        {
            ClearCartSession();
            TempData["CartSuccess"] = "Đã xóa toàn bộ giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }

        // =====================================================================
        // 6. TRANG CHECKOUT — nhập địa chỉ giao hàng
        //    Bắt buộc đăng nhập
        // =====================================================================

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCart();
            if (cart.IsEmpty)
            {
                TempData["CartError"] = "Giỏ hàng đang trống. Vui lòng thêm sản phẩm trước khi đặt hàng.";
                return RedirectToAction(nameof(Index));
            }

            // Prefill địa chỉ mặc định từ thông tin khách hàng
            var customer = await PartnerDataService.GetCustomerAsync(ShopContext.CustomerID);

            var vm = new CheckoutViewModel
            {
                Cart      = cart,
                Provinces = await GetProvinceList(customer?.Province),
                Input     = new CheckoutInput
                {
                    ReceiverName     = customer?.ContactName ?? customer?.CustomerName ?? "",
                    ReceiverPhone    = customer?.Phone       ?? "",
                    DeliveryProvince = customer?.Province    ?? "",
                    DeliveryAddress  = customer?.Address     ?? ""
                }
            };

            return View(vm);
        }

        // =====================================================================
        // 7. XỬ LÝ ĐẶT HÀNG — ghi DB với Transaction
        //    Đây là action quan trọng nhất theo yêu cầu của giảng viên
        // =====================================================================

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(CheckoutInput input)
        {
            var cart = GetCart();

            // ── Validate giỏ hàng ────────────────────────────────────────────
            if (cart.IsEmpty)
            {
                TempData["CartError"] = "Giỏ hàng đang trống.";
                return RedirectToAction(nameof(Index));
            }

            // ── Validate form ────────────────────────────────────────────────
            if (!ModelState.IsValid)
            {
                var vm = new CheckoutViewModel
                {
                    Cart      = cart,
                    Provinces = await GetProvinceList(input.DeliveryProvince),
                    Input     = input
                };
                return View("Checkout", vm);
            }

            // ── Chuẩn bị dữ liệu đơn hàng ───────────────────────────────────
            int customerId = ShopContext.CustomerID;

            var order = new Order
            {
                CustomerID       = customerId > 0 ? customerId : null,
                DeliveryProvince = input.DeliveryProvince,
                DeliveryAddress  = $"{input.DeliveryAddress}, {input.DeliveryProvince}",
                // OrderTime, Status, các field nullable được set trong SalesDataService
            };

            // Chuyển CartItem → OrderDetail (snapshot giá tại thời điểm đặt)
            var details = cart.Items.Select(item => new OrderDetail
            {
                ProductID = item.ProductID,
                Quantity  = item.Quantity,
                SalePrice = item.Price   // giá đã snapshot từ lúc thêm vào giỏ
            }).ToList();

            // ── GHI DB VỚI TRANSACTION ───────────────────────────────────────
            //    SalesDataService.PlaceOrderAsync() gọi xuống
            //    OrderRepository.PlaceOrderAsync() — nơi Transaction thực sự
            //    được mở, INSERT Orders, INSERT N dòng OrderDetails, rồi Commit.
            //    Nếu bất kỳ bước nào lỗi → Rollback, exception được ném lên đây.
            try
            {
                int newOrderId = await SalesDataService.PlaceOrderAsync(order, details);

                // ── Lưu thông tin để hiển thị trang Success ──────────────────
                var successInfo = new OrderSuccessViewModel
                {
                    OrderID          = newOrderId,
                    OrderTime        = DateTime.Now,
                    ReceiverName     = input.ReceiverName,
                    DeliveryAddress  = input.DeliveryAddress,
                    DeliveryProvince = input.DeliveryProvince,
                    TotalAmount      = cart.TotalAmount,
                    TotalItems       = cart.TotalItems,
                    OrderedItems     = cart.Items.ToList() // snapshot trước khi xóa
                };
                HttpContext.Session.SetObject(SUCCESS_KEY, successInfo);

                // ── Làm sạch giỏ hàng sau khi đặt hàng thành công ───────────
                ClearCartSession();

                // ── Chuyển hướng sang trang thành công ───────────────────────
                return RedirectToAction(nameof(OrderSuccess));
            }
            catch (Exception ex)
            {
                // Rollback đã xảy ra trong Repository, chỉ cần hiển thị lỗi
                ModelState.AddModelError("",
                    $"Đã xảy ra lỗi khi đặt hàng: {ex.Message}. Vui lòng thử lại.");

                var vm = new CheckoutViewModel
                {
                    Cart      = cart,
                    Provinces = await GetProvinceList(input.DeliveryProvince),
                    Input     = input
                };
                return View("Checkout", vm);
            }
        }

        // =====================================================================
        // 8. TRANG ĐẶT HÀNG THÀNH CÔNG
        // =====================================================================

        [HttpGet]
        public IActionResult OrderSuccess()
        {
            var vm = HttpContext.Session.GetObject<OrderSuccessViewModel>(SUCCESS_KEY);
            if (vm == null)
                return RedirectToAction("Index", "Home");

            // Xóa session success sau khi hiển thị (tránh F5 hiện lại)
            HttpContext.Session.Remove(SUCCESS_KEY);
            return View(vm);
        }

        // =====================================================================
        // HELPER — tỉnh thành
        // =====================================================================

        private async Task<List<SelectListItem>> GetProvinceList(string? selected = null)
        {
            var list = new List<SelectListItem>
            {
                new() { Value = "", Text = "-- Chọn tỉnh / thành phố --" }
            };
            var provinces = await DictionaryDataService.ListProvincesAsync();
            foreach (var p in provinces)
                list.Add(new SelectListItem
                {
                    Value    = p.ProvinceName,
                    Text     = p.ProvinceName,
                    Selected = p.ProvinceName == selected
                });
            return list;
        }
    }
}
