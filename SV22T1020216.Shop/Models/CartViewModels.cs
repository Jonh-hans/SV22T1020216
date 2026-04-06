using System.ComponentModel.DataAnnotations;

namespace SV22T1020216.Shop.Models
{
    // =========================================================================
    // GIỎ HÀNG — lưu trong Session
    // =========================================================================

    /// <summary>
    /// Một dòng trong giỏ hàng — lưu trữ trong Session
    /// </summary>
    public class CartItem
    {
        public int     ProductID   { get; set; }
        public string  ProductName { get; set; } = "";
        public string  Unit        { get; set; } = "";
        public string  Photo       { get; set; } = "";
        public decimal Price       { get; set; }  // giá tại thời điểm thêm vào giỏ
        public int     Quantity    { get; set; }

        // Computed — không lưu vào session (tính lại khi đọc)
        public decimal SubTotal => Price * Quantity;
    }

    /// <summary>
    /// Toàn bộ giỏ hàng — một List<CartItem> được serialize vào Session
    /// </summary>
    public class ShoppingCart
    {
        public List<CartItem> Items { get; set; } = new();

        // ── Computed properties ──────────────────────────────────────
        public int     TotalItems    => Items.Sum(i => i.Quantity);
        public decimal TotalAmount   => Items.Sum(i => i.SubTotal);
        public bool    IsEmpty       => Items.Count == 0;
        public int     DistinctCount => Items.Count;

        // ── Thao tác giỏ hàng ───────────────────────────────────────

        /// <summary>Thêm sản phẩm vào giỏ. Nếu đã có thì cộng thêm số lượng.</summary>
        public void AddItem(CartItem item)
        {
            var existing = Items.FirstOrDefault(i => i.ProductID == item.ProductID);
            if (existing != null)
                existing.Quantity += item.Quantity;
            else
                Items.Add(item);
        }

        /// <summary>Cập nhật số lượng một sản phẩm. Nếu qty <= 0 thì xóa.</summary>
        public void UpdateQuantity(int productId, int quantity)
        {
            var item = Items.FirstOrDefault(i => i.ProductID == productId);
            if (item == null) return;
            if (quantity <= 0)
                Items.Remove(item);
            else
                item.Quantity = quantity;
        }

        /// <summary>Xóa một sản phẩm khỏi giỏ</summary>
        public void RemoveItem(int productId)
        {
            Items.RemoveAll(i => i.ProductID == productId);
        }

        /// <summary>Làm sạch toàn bộ giỏ hàng</summary>
        public void Clear() => Items.Clear();
    }

    // =========================================================================
    // CHECKOUT — form nhập thông tin giao hàng
    // =========================================================================

    /// <summary>
    /// ViewModel cho trang Checkout — thông tin giao hàng của đơn hàng
    /// </summary>
    public class CheckoutInput
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận")]
        [Display(Name = "Họ và tên người nhận")]
        public string ReceiverName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Display(Name = "Số điện thoại")]
        public string ReceiverPhone { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng chọn tỉnh / thành phố")]
        [Display(Name = "Tỉnh / Thành phố")]
        public string DeliveryProvince { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
        [Display(Name = "Địa chỉ giao hàng")]
        public string DeliveryAddress { get; set; } = "";

        [Display(Name = "Ghi chú đơn hàng")]
        public string Note { get; set; } = "";
    }

    /// <summary>
    /// ViewModel cho trang Checkout — gom form + giỏ hàng + tỉnh thành
    /// </summary>
    public class CheckoutViewModel
    {
        public CheckoutInput          Input      { get; set; } = new();
        public ShoppingCart           Cart       { get; set; } = new();
        public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>
                                      Provinces  { get; set; } = new();
    }

    // =========================================================================
    // ORDER SUCCESS — hiển thị sau khi đặt hàng thành công
    // =========================================================================

    /// <summary>
    /// ViewModel cho trang xác nhận đặt hàng thành công
    /// </summary>
    public class OrderSuccessViewModel
    {
        public int      OrderID         { get; set; }
        public DateTime OrderTime       { get; set; }
        public string   ReceiverName    { get; set; } = "";
        public string   DeliveryAddress { get; set; } = "";
        public string   DeliveryProvince { get; set; } = "";
        public decimal  TotalAmount     { get; set; }
        public int      TotalItems      { get; set; }

        /// <summary>Thông tin từng mặt hàng đã đặt (snapshot tại thời điểm đặt)</summary>
        public List<CartItem> OrderedItems { get; set; } = new();
    }
}
