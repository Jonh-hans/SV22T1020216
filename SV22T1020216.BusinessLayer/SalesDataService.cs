using SV22T1020216.DataLayers.SQLServer;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.Sales;

namespace SV22T1020216.BusinessLayer
{
    public static class SalesDataService
    {
        private static OrderRepository GetDB()
            => new OrderRepository(Configuration.ConnectionString);

        // =====================================================================
        // ADMIN — ĐỌC
        // =====================================================================

        public static async Task<PagedResult<OrderSearchInfo>> ListOrdersAsync(OrderSearchInput input)
            => await GetDB().ListAsync(input);

        public static async Task<OrderViewInfo?> GetOrderAsync(int orderID)
            => await GetDB().GetAsync(orderID);

        // =====================================================================
        // SHOP — ĐỌC (luôn đọc thẳng từ DB, không cache)
        //
        // Quan trọng: KHÔNG dùng Session/Cache ở đây.
        // Mỗi request tới trang My Orders đều gọi DB trực tiếp.
        // → Khi Admin thay đổi Status trong DB, khách tải lại trang
        //   sẽ thấy ngay trạng thái mới.
        // =====================================================================

        /// <summary>
        /// Lấy danh sách đơn hàng của một khách hàng cụ thể.
        /// Query thẳng DB mỗi lần — không cache — đảm bảo Status luôn mới nhất.
        /// </summary>
        public static async Task<PagedResult<OrderSearchInfo>> ListOrdersByCustomerAsync(
            int customerID, int page = 1, int pageSize = 10)
            => await GetDB().ListByCustomerAsync(customerID, page, pageSize);

        /// <summary>
        /// Lấy header đơn hàng (kèm xác minh quyền sở hữu).
        /// Trả null nếu orderID không tồn tại hoặc không thuộc customerID.
        /// </summary>
        public static async Task<OrderViewInfo?> GetOrderByCustomerAsync(int orderID, int customerID)
            => await GetDB().GetByCustomerAsync(orderID, customerID);

        /// <summary>
        /// Lấy header + toàn bộ OrderDetails trong 1 round-trip duy nhất.
        /// Đồng thời xác minh quyền sở hữu (customerID phải khớp).
        /// Query thẳng DB — Status phản ánh giá trị thực tế từ Admin.
        /// </summary>
        public static async Task<CustomerOrderDetail?> GetOrderWithDetailsAsync(
            int orderID, int customerID)
            => await GetDB().GetOrderWithDetailsAsync(orderID, customerID);

        // =====================================================================
        // SHOP — GHI (đặt hàng có Transaction)
        // =====================================================================

        public static async Task<int> PlaceOrderAsync(Order order, List<OrderDetail> details)
        {
            if (details == null || details.Count == 0)
                throw new ArgumentException("Giỏ hàng trống.");

            order.Status       = OrderStatusEnum.New;
            order.OrderTime    = DateTime.Now;
            order.EmployeeID   = null;
            order.AcceptTime   = null;
            order.ShipperID    = null;
            order.ShippedTime  = null;
            order.FinishedTime = null;

            return await GetDB().PlaceOrderAsync(order, details);
        }

        // =====================================================================
        // ADMIN — GHI
        // =====================================================================

        public static async Task<int> AddOrderAsync(Order data)
        {
            data.Status    = OrderStatusEnum.New;
            data.OrderTime = DateTime.Now;
            return await GetDB().AddAsync(data);
        }

        public static async Task<bool> UpdateOrderAsync(Order data)
            => await GetDB().UpdateAsync(data);

        public static async Task<bool> DeleteOrderAsync(int orderID)
            => await GetDB().DeleteAsync(orderID);

        // =====================================================================
        // TRẠNG THÁI ĐƠN HÀNG
        // =====================================================================

        public static async Task<bool> AcceptOrderAsync(int orderID, int employeeID)
        {
            // Atomic: chỉ UPDATE nếu Status hiện tại vẫn là New
            // Tránh race condition khi 2 nhân viên cùng duyệt 1 đơn
            return await GetDB().UpdateStatusAsync(
                orderID,
                newStatus:      OrderStatusEnum.Accepted,
                expectedStatus: OrderStatusEnum.New,
                employeeID:     employeeID,
                acceptTime:     DateTime.Now);
        }

        public static async Task<bool> RejectOrderAsync(int orderID, int employeeID)
        {
            return await GetDB().UpdateStatusAsync(
                orderID,
                newStatus:      OrderStatusEnum.Rejected,
                expectedStatus: OrderStatusEnum.New,
                employeeID:     employeeID,
                finishedTime:   DateTime.Now);
        }

        public static async Task<bool> CancelOrderAsync(int orderID)
        {
            // Thử cancel từ New trước, nếu không được thì thử từ Accepted
            // Mỗi lần UpdateStatusAsync là 1 atomic UPDATE với WHERE Status = expected
            var now = DateTime.Now;
            if (await GetDB().UpdateStatusAsync(orderID,
                    OrderStatusEnum.Cancelled, OrderStatusEnum.New,
                    finishedTime: now))
                return true;
            return await GetDB().UpdateStatusAsync(orderID,
                    OrderStatusEnum.Cancelled, OrderStatusEnum.Accepted,
                    finishedTime: now);
        }

        /// <summary>
        /// Khách hàng tự hủy đơn — chỉ cho phép khi trạng thái còn New hoặc Accepted
        /// và customerID phải khớp với đơn hàng.
        /// </summary>
        public static async Task<(bool Success, string Message)> CustomerCancelOrderAsync(
            int orderID, int customerID)
        {
            // Lấy đơn hàng kèm xác minh quyền sở hữu
            var order = await GetDB().GetByCustomerAsync(orderID, customerID);
            if (order == null)
                return (false, "Không tìm thấy đơn hàng.");

            if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Accepted)
                return (false, $"Không thể hủy đơn hàng đang ở trạng thái \"{order.Status.GetDescription()}\".");

            // Atomic cancel - kiểm tra status tại thời điểm UPDATE
            var now2 = DateTime.Now;
            bool ok = await GetDB().UpdateStatusAsync(order.OrderID,
                          OrderStatusEnum.Cancelled, OrderStatusEnum.New, finishedTime: now2)
                      || await GetDB().UpdateStatusAsync(order.OrderID,
                          OrderStatusEnum.Cancelled, OrderStatusEnum.Accepted, finishedTime: now2);
            return ok
                ? (true, "Đơn hàng đã được hủy thành công.")
                : (false, "Hủy đơn thất bại. Vui lòng thử lại.");
        }

        public static async Task<bool> ShipOrderAsync(int orderID, int shipperID)
        {
            return await GetDB().UpdateStatusAsync(
                orderID,
                newStatus:      OrderStatusEnum.Shipping,
                expectedStatus: OrderStatusEnum.Accepted,
                shipperID:      shipperID,
                shippedTime:    DateTime.Now);
        }

        public static async Task<bool> CompleteOrderAsync(int orderID)
        {
            return await GetDB().UpdateStatusAsync(
                orderID,
                newStatus:      OrderStatusEnum.Completed,
                expectedStatus: OrderStatusEnum.Shipping,
                finishedTime:   DateTime.Now);
        }

        // =====================================================================
        // ORDER DETAILS
        // =====================================================================

        public static async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
            => await GetDB().ListDetailsAsync(orderID);

        public static async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
            => await GetDB().GetDetailAsync(orderID, productID);

        public static async Task<bool> AddDetailAsync(OrderDetail data)
            => await GetDB().AddDetailAsync(data);

        public static async Task<bool> UpdateDetailAsync(OrderDetail data)
            => await GetDB().UpdateDetailAsync(data);

        public static async Task<bool> DeleteDetailAsync(int orderID, int productID)
            => await GetDB().DeleteDetailAsync(orderID, productID);
    }
}
