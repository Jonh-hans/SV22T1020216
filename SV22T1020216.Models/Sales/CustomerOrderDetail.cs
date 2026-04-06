namespace SV22T1020216.Models.Sales
{
    /// <summary>
    /// DTO dùng cho trang chi tiết đơn hàng của khách (Shop).
    /// Kế thừa OrderViewInfo (header) và gom thêm danh sách OrderDetails.
    /// Được load bằng 1 lần gọi DB duy nhất (QueryMultiple).
    /// </summary>
    public class CustomerOrderDetail : OrderViewInfo
    {
        /// <summary>
        /// Danh sách mặt hàng trong đơn hàng (JOIN với Products)
        /// </summary>
        public List<OrderDetailViewInfo> Details { get; set; } = new();

        // ── Computed helpers ─────────────────────────────────────────
        public decimal TotalAmount => Details.Sum(d => d.TotalPrice);
        public int     TotalItems  => Details.Sum(d => d.Quantity);

        /// <summary>Khách có thể hủy không? (chỉ khi New hoặc Accepted)</summary>
        public bool CanCancel =>
            Status == OrderStatusEnum.New ||
            Status == OrderStatusEnum.Accepted;

        /// <summary>Đơn hàng đã kết thúc (thành công / hủy / từ chối)</summary>
        public bool IsFinished =>
            Status == OrderStatusEnum.Completed ||
            Status == OrderStatusEnum.Cancelled ||
            Status == OrderStatusEnum.Rejected;

        // ── Computed dùng trong View (không cần switch lặp lại) ──────

        public string StatusBadgeClass => Status switch
        {
            OrderStatusEnum.New       => "badge-status-new",
            OrderStatusEnum.Accepted  => "badge-status-accepted",
            OrderStatusEnum.Shipping  => "badge-status-shipping",
            OrderStatusEnum.Completed => "badge-status-completed",
            OrderStatusEnum.Cancelled => "badge-status-cancelled",
            OrderStatusEnum.Rejected  => "badge-status-rejected",
            _                         => "badge-status-new"
        };

        public string StatusText => Status switch
        {
            OrderStatusEnum.New       => "Chờ xác nhận",
            OrderStatusEnum.Accepted  => "Đã xác nhận",
            OrderStatusEnum.Shipping  => "Đang giao hàng",
            OrderStatusEnum.Completed => "Đã hoàn thành",
            OrderStatusEnum.Cancelled => "Đã hủy",
            OrderStatusEnum.Rejected  => "Bị từ chối",
            _                         => "Không xác định"
        };

        public string StatusIcon => Status switch
        {
            OrderStatusEnum.New       => "bi-clock",
            OrderStatusEnum.Accepted  => "bi-check-circle",
            OrderStatusEnum.Shipping  => "bi-truck",
            OrderStatusEnum.Completed => "bi-bag-check",
            OrderStatusEnum.Cancelled => "bi-x-circle",
            OrderStatusEnum.Rejected  => "bi-slash-circle",
            _                         => "bi-question-circle"
        };
    }
}
