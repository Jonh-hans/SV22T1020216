using SV22T1020216.Models.Common;
using SV22T1020216.Models.Sales;

namespace SV22T1020216.Shop.Models
{
    /// <summary>
    /// ViewModel cho trang "My Orders" — bọc PagedResult để truyền vào View
    /// </summary>
    public class MyOrdersViewModel
    {
        public PagedResult<OrderSearchInfo> Result    { get; set; } = new();
        public int                          CurrentPage => Result.Page;
        public int                          PageCount   => Result.PageCount;
        public int                          TotalOrders => Result.RowCount;
        public List<OrderSearchInfo>        Orders      => Result.DataItems;
    }
}
