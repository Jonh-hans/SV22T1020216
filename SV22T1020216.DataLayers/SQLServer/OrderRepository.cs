using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.Sales;

namespace SV22T1020216.DataLayers.SQLServer
{
    public class OrderRepository : BaseRepository, IOrderRepository
    {
        public OrderRepository(string connectionString) : base(connectionString) { }

        // =====================================================================
        // DANH SÁCH ĐƠN HÀNG (Admin — tìm kiếm tổng quát)
        // =====================================================================

        public async Task<PagedResult<OrderSearchInfo>> ListAsync(OrderSearchInput input)
        {
            using var conn = OpenConnection();
            var sql = @"
                SELECT  o.OrderID, o.CustomerID, o.OrderTime,
                        o.DeliveryProvince, o.DeliveryAddress,
                        o.EmployeeID, o.AcceptTime,
                        o.ShipperID, o.ShippedTime, o.FinishedTime, o.Status,
                        ISNULL(c.CustomerName,'') AS CustomerName,
                        ISNULL(c.Phone,'')        AS CustomerPhone,
                        ISNULL(e.FullName,'')     AS EmployeeName,
                        ISNULL((SELECT SUM(Quantity*SalePrice)
                                FROM OrderDetails
                                WHERE OrderID = o.OrderID), 0) AS SumOfPrice
                FROM    Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                WHERE   (@SearchValue = N'' OR c.CustomerName LIKE @SearchValue)
                    AND (@Status   = 0    OR o.Status    = @Status)
                    AND (@DateFrom IS NULL OR o.OrderTime >= @DateFrom)
                    AND (@DateTo   IS NULL OR o.OrderTime <= @DateTo)
                ORDER BY o.OrderTime DESC
                OFFSET  @Offset ROWS
                FETCH NEXT @PageSize ROWS ONLY;

                SELECT COUNT(*)
                FROM   Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                WHERE  (@SearchValue = N'' OR c.CustomerName LIKE @SearchValue)
                   AND (@Status   = 0    OR o.Status    = @Status)
                   AND (@DateFrom IS NULL OR o.OrderTime >= @DateFrom)
                   AND (@DateTo   IS NULL OR o.OrderTime <= @DateTo);";

            var p = new
            {
                Offset      = (input.Page - 1) * input.PageSize,
                input.PageSize,
                SearchValue = string.IsNullOrEmpty(input.SearchValue) ? "" : $"%{input.SearchValue}%",
                Status      = (int)input.Status,
                input.DateFrom,
                input.DateTo
            };
            using var multi = await conn.QueryMultipleAsync(sql, p);
            return new PagedResult<OrderSearchInfo>
            {
                Page = input.Page, PageSize = input.PageSize,
                DataItems = (await multi.ReadAsync<OrderSearchInfo>()).ToList(),
                RowCount  = await multi.ReadFirstAsync<int>()
            };
        }

        // =====================================================================
        // DANH SÁCH ĐƠN HÀNG CỦA MỘT KHÁCH (Shop — "My Orders")
        // Luôn đọc thẳng từ DB → trạng thái Admin thay đổi sẽ hiển thị ngay
        // =====================================================================

        public async Task<PagedResult<OrderSearchInfo>> ListByCustomerAsync(
            int customerID, int page, int pageSize)
        {
            using var conn = OpenConnection();
            var sql = @"
                SELECT  o.OrderID, o.CustomerID, o.OrderTime,
                        o.DeliveryProvince, o.DeliveryAddress,
                        o.EmployeeID, o.AcceptTime,
                        o.ShipperID, o.ShippedTime, o.FinishedTime, o.Status,
                        ISNULL(c.CustomerName,'') AS CustomerName,
                        ISNULL(c.Phone,'')        AS CustomerPhone,
                        ISNULL(e.FullName,'')     AS EmployeeName,
                        ISNULL(s.ShipperName,'')  AS ShipperName,
                        ISNULL((SELECT SUM(Quantity*SalePrice)
                                FROM OrderDetails
                                WHERE OrderID = o.OrderID), 0) AS SumOfPrice
                FROM    Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Shippers  s ON o.ShipperID  = s.ShipperID
                WHERE   o.CustomerID = @customerID
                ORDER BY o.OrderTime DESC
                OFFSET  @Offset ROWS
                FETCH NEXT @PageSize ROWS ONLY;

                SELECT COUNT(*)
                FROM   Orders
                WHERE  CustomerID = @customerID;";

            using var multi = await conn.QueryMultipleAsync(sql,
                new { customerID, Offset = (page - 1) * pageSize, PageSize = pageSize });
            return new PagedResult<OrderSearchInfo>
            {
                Page = page, PageSize = pageSize,
                DataItems = (await multi.ReadAsync<OrderSearchInfo>()).ToList(),
                RowCount  = await multi.ReadFirstAsync<int>()
            };
        }

        // =====================================================================
        // LẤY CHI TIẾT ĐƠN HÀNG — Admin (không filter customer)
        // =====================================================================

        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var conn = OpenConnection();
            var sql = @"
                SELECT  o.*,
                        ISNULL(c.CustomerName,'')   AS CustomerName,
                        ISNULL(c.ContactName,'')    AS CustomerContactName,
                        ISNULL(c.Email,'')          AS CustomerEmail,
                        ISNULL(c.Phone,'')          AS CustomerPhone,
                        ISNULL(c.Address,'')        AS CustomerAddress,
                        ISNULL(e.FullName,'')       AS EmployeeName,
                        ISNULL(s.ShipperName,'')    AS ShipperName,
                        ISNULL(s.Phone,'')          AS ShipperPhone
                FROM    Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Shippers  s ON o.ShipperID  = s.ShipperID
                WHERE   o.OrderID = @orderID";
            return await conn.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { orderID });
        }

        // =====================================================================
        // LẤY CHI TIẾT ĐƠN HÀNG VỚI BẢO MẬT (Shop — phải cùng customerID)
        // Đảm bảo khách chỉ xem được đơn hàng của chính mình.
        // =====================================================================

        public async Task<OrderViewInfo?> GetByCustomerAsync(int orderID, int customerID)
        {
            using var conn = OpenConnection();
            var sql = @"
                SELECT  o.*,
                        ISNULL(c.CustomerName,'')   AS CustomerName,
                        ISNULL(c.ContactName,'')    AS CustomerContactName,
                        ISNULL(c.Email,'')          AS CustomerEmail,
                        ISNULL(c.Phone,'')          AS CustomerPhone,
                        ISNULL(c.Address,'')        AS CustomerAddress,
                        ISNULL(e.FullName,'')       AS EmployeeName,
                        ISNULL(s.ShipperName,'')    AS ShipperName,
                        ISNULL(s.Phone,'')          AS ShipperPhone
                FROM    Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Shippers  s ON o.ShipperID  = s.ShipperID
                WHERE   o.OrderID    = @orderID
                  AND   o.CustomerID = @customerID"; // BẢO MẬT: chỉ trả về đơn hàng của chính khách
            return await conn.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { orderID, customerID });
        }

        // =====================================================================
        // CHI TIẾT ĐƠN HÀNG + PRODUCTS — 1 round-trip (QueryMultiple)
        // Dùng cho trang Detail đơn hàng của Shop
        // =====================================================================

        /// <summary>
        /// Lấy header đơn hàng + toàn bộ OrderDetails trong 1 lần gọi DB.
        /// Đồng thời verify customerID để bảo mật (trả null nếu không khớp).
        /// </summary>
        public async Task<CustomerOrderDetail?> GetOrderWithDetailsAsync(int orderID, int customerID)
        {
            using var conn = OpenConnection();
            var sql = @"
                -- Query 1: Header đơn hàng (bảo mật theo customerID)
                SELECT  o.*,
                        ISNULL(c.CustomerName,'')   AS CustomerName,
                        ISNULL(c.ContactName,'')    AS CustomerContactName,
                        ISNULL(c.Email,'')          AS CustomerEmail,
                        ISNULL(c.Phone,'')          AS CustomerPhone,
                        ISNULL(c.Address,'')        AS CustomerAddress,
                        ISNULL(e.FullName,'')       AS EmployeeName,
                        ISNULL(s.ShipperName,'')    AS ShipperName,
                        ISNULL(s.Phone,'')          AS ShipperPhone
                FROM    Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Shippers  s ON o.ShipperID  = s.ShipperID
                WHERE   o.OrderID    = @orderID
                  AND   o.CustomerID = @customerID;

                -- Query 2: Chi tiết sản phẩm (JOIN Products để lấy tên, ảnh, đơn vị)
                SELECT  od.OrderID, od.ProductID, od.Quantity, od.SalePrice,
                        p.ProductName, p.Unit,
                        ISNULL(p.Photo,'nophoto.png') AS Photo
                FROM    OrderDetails od
                JOIN    Products p ON od.ProductID = p.ProductID
                WHERE   od.OrderID = @orderID
                ORDER BY p.ProductName;";

            using var multi = await conn.QueryMultipleAsync(sql, new { orderID, customerID });

            var header = await multi.ReadFirstOrDefaultAsync<CustomerOrderDetail>();
            if (header == null) return null; // không tìm thấy hoặc không có quyền

            header.Details = (await multi.ReadAsync<OrderDetailViewInfo>()).ToList();
            return header;
        }

        // =====================================================================
        // WRITE — ADMIN CRUD
        // =====================================================================

        public async Task<int> AddAsync(Order data)
        {
            using var conn = OpenConnection();
            var sql = @"
                INSERT INTO Orders(CustomerID,OrderTime,DeliveryProvince,DeliveryAddress,
                                   EmployeeID,AcceptTime,ShipperID,ShippedTime,FinishedTime,Status)
                VALUES(@CustomerID,@OrderTime,@DeliveryProvince,@DeliveryAddress,
                       @EmployeeID,@AcceptTime,@ShipperID,@ShippedTime,@FinishedTime,@Status);
                SELECT SCOPE_IDENTITY();";
            return (int)await conn.ExecuteScalarAsync<decimal>(sql, data);
        }

        public async Task<bool> UpdateAsync(Order data)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                @"UPDATE Orders
                  SET CustomerID=@CustomerID, OrderTime=@OrderTime,
                      DeliveryProvince=@DeliveryProvince, DeliveryAddress=@DeliveryAddress,
                      EmployeeID=@EmployeeID, AcceptTime=@AcceptTime,
                      ShipperID=@ShipperID, ShippedTime=@ShippedTime,
                      FinishedTime=@FinishedTime, Status=@Status
                  WHERE OrderID=@OrderID", data) > 0;
        }

        /// <summary>
        /// Chuyển trạng thái đơn hàng theo kiểu atomic:
        /// UPDATE chỉ thành công khi Status hiện tại = expectedStatus.
        /// Tránh race condition khi nhiều nhân viên cùng xử lý 1 đơn hàng.
        /// Trả về false nếu đơn đã bị thay đổi trạng thái bởi người khác.
        /// </summary>
        public async Task<bool> UpdateStatusAsync(int orderID,
            OrderStatusEnum newStatus,
            OrderStatusEnum expectedStatus,
            int? employeeID   = null,
            int? shipperID    = null,
            DateTime? acceptTime   = null,
            DateTime? shippedTime  = null,
            DateTime? finishedTime = null)
        {
            using var conn = OpenConnection();
            var affected = await conn.ExecuteAsync(@"
                UPDATE Orders
                SET    Status       = @newStatus,
                       EmployeeID   = COALESCE(@employeeID,   EmployeeID),
                       ShipperID    = COALESCE(@shipperID,    ShipperID),
                       AcceptTime   = COALESCE(@acceptTime,   AcceptTime),
                       ShippedTime  = COALESCE(@shippedTime,  ShippedTime),
                       FinishedTime = COALESCE(@finishedTime, FinishedTime)
                WHERE  OrderID = @orderID
                  AND  Status  = @expectedStatus",
                new { orderID, newStatus = (int)newStatus,
                      expectedStatus = (int)expectedStatus,
                      employeeID, shipperID,
                      acceptTime, shippedTime, finishedTime });

            return affected > 0;
        }

        public async Task<bool> DeleteAsync(int orderID)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var tx = conn.BeginTransaction();
            try
            {
                await conn.ExecuteAsync(
                    "DELETE FROM OrderDetails WHERE OrderID=@orderID",
                    new { orderID }, tx);
                int affected = await conn.ExecuteAsync(
                    @"DELETE FROM Orders
                      WHERE OrderID = @orderID
                        AND Status IN (-2, -1, 1)",
                    new { orderID }, tx);
                tx.Commit();
                return affected > 0;
            }
            catch
            {
                try { tx.Rollback(); } catch { }
                throw;
            }
        }

        // =====================================================================
        // ĐẶT HÀNG VỚI TRANSACTION
        // =====================================================================

        public async Task<int> PlaceOrderAsync(Order order, List<OrderDetail> details)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var transaction = conn.BeginTransaction();
            try
            {
                var insertOrderSql = @"
                    INSERT INTO Orders
                        (CustomerID,OrderTime,DeliveryProvince,DeliveryAddress,
                         EmployeeID,AcceptTime,ShipperID,ShippedTime,FinishedTime,Status)
                    VALUES
                        (@CustomerID,@OrderTime,@DeliveryProvince,@DeliveryAddress,
                         @EmployeeID,@AcceptTime,@ShipperID,@ShippedTime,@FinishedTime,@Status);
                    SELECT SCOPE_IDENTITY();";

                int orderId = (int)await conn.ExecuteScalarAsync<decimal>(
                    insertOrderSql, order, transaction);

                if (orderId <= 0)
                    throw new Exception("INSERT Orders thất bại — ID không hợp lệ.");

                var insertDetailSql = @"
                    INSERT INTO OrderDetails(OrderID,ProductID,Quantity,SalePrice)
                    VALUES(@OrderID,@ProductID,@Quantity,@SalePrice);";

                foreach (var item in details)
                {
                    item.OrderID = orderId;
                    int affected = await conn.ExecuteAsync(insertDetailSql, item, transaction);
                    if (affected == 0)
                        throw new Exception($"INSERT OrderDetails thất bại — ProductID={item.ProductID}.");
                }

                transaction.Commit();
                return orderId;
            }
            catch
            {
                try { transaction.Rollback(); } catch { }
                throw;
            }
        }

        // =====================================================================
        // ORDER DETAILS
        // =====================================================================

        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var conn = OpenConnection();
            return (await conn.QueryAsync<OrderDetailViewInfo>(
                @"SELECT od.OrderID, od.ProductID, od.Quantity, od.SalePrice,
                         p.ProductName, p.Unit, ISNULL(p.Photo,'nophoto.png') AS Photo
                  FROM   OrderDetails od
                  JOIN   Products p ON od.ProductID = p.ProductID
                  WHERE  od.OrderID = @orderID
                  ORDER BY p.ProductName", new { orderID })).ToList();
        }

        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var conn = OpenConnection();
            return await conn.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(
                @"SELECT od.OrderID, od.ProductID, od.Quantity, od.SalePrice,
                         p.ProductName, p.Unit, ISNULL(p.Photo,'nophoto.png') AS Photo
                  FROM   OrderDetails od
                  JOIN   Products p ON od.ProductID = p.ProductID
                  WHERE  od.OrderID=@orderID AND od.ProductID=@productID",
                new { orderID, productID });
        }

        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var conn = OpenConnection();
            var existing = await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT Quantity FROM OrderDetails WHERE OrderID=@OrderID AND ProductID=@ProductID", data);
            if (existing.HasValue)
                return await conn.ExecuteAsync(
                    "UPDATE OrderDetails SET Quantity=@q, SalePrice=@SalePrice WHERE OrderID=@OrderID AND ProductID=@ProductID",
                    new { q = existing.Value + data.Quantity, data.SalePrice, data.OrderID, data.ProductID }) > 0;
            return await conn.ExecuteAsync(
                "INSERT INTO OrderDetails(OrderID,ProductID,Quantity,SalePrice) VALUES(@OrderID,@ProductID,@Quantity,@SalePrice)",
                data) > 0;
        }

        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "UPDATE OrderDetails SET Quantity=@Quantity,SalePrice=@SalePrice WHERE OrderID=@OrderID AND ProductID=@ProductID",
                data) > 0;
        }

        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "DELETE FROM OrderDetails WHERE OrderID=@orderID AND ProductID=@productID",
                new { orderID, productID }) > 0;
        }
    }
}
