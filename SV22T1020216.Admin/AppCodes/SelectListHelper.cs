using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.Sales;

namespace SV22T1020216.Admin
{
    public static class SelectListHelper
    {
        // ── Cache các danh sách ít thay đổi ──────────────────────────────
        // Categories: cache 10 phút (Admin có thể thêm/sửa)
        private static List<SelectListItem>? _categories;
        private static DateTime _categoriesTime = DateTime.MinValue;

        // Suppliers: cache 10 phút
        private static List<SelectListItem>? _suppliers;
        private static DateTime _suppliersTime = DateTime.MinValue;

        // Shippers: cache 10 phút
        private static List<SelectListItem>? _shippers;
        private static DateTime _shippersTime = DateTime.MinValue;

        private const int CACHE_MINUTES = 10;

        private static bool IsValid(DateTime t)
            => (DateTime.Now - t).TotalMinutes < CACHE_MINUTES;

        // Xóa cache khi Admin thêm/sửa/xóa (gọi từ Controller tương ứng)
        public static void InvalidateCategories() => _categories = null;
        public static void InvalidateSuppliers()  => _suppliers  = null;
        public static void InvalidateShippers()   => _shippers   = null;

        // ── Provinces — cache vĩnh viễn qua DictionaryDataService ────────
        public static async Task<List<SelectListItem>> Provinces()
        {
            var list = new List<SelectListItem>
            {
                new() { Value = "", Text = "-- Tỉnh/Thành phố --" }
            };
            foreach (var p in await DictionaryDataService.ListProvincesAsync())
                list.Add(new() { Value = p.ProvinceName, Text = p.ProvinceName });
            return list;
        }

        // ── Categories — cache 10 phút ────────────────────────────────────
        public static async Task<List<SelectListItem>> Categories()
        {
            if (_categories != null && IsValid(_categoriesTime))
                return _categories;

            var list = new List<SelectListItem>
            {
                new() { Value = "0", Text = "-- Loại hàng --" }
            };
            var result = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput { Page = 1, PageSize = 0, SearchValue = "" });
            foreach (var c in result.DataItems)
                list.Add(new() { Value = c.CategoryID.ToString(), Text = c.CategoryName });

            _categories     = list;
            _categoriesTime = DateTime.Now;
            return _categories;
        }

        // ── Suppliers — cache 10 phút ─────────────────────────────────────
        public static async Task<List<SelectListItem>> Suppliers()
        {
            if (_suppliers != null && IsValid(_suppliersTime))
                return _suppliers;

            var list = new List<SelectListItem>
            {
                new() { Value = "0", Text = "-- Nhà cung cấp --" }
            };
            var result = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput { Page = 1, PageSize = 0, SearchValue = "" });
            foreach (var s in result.DataItems)
                list.Add(new() { Value = s.SupplierID.ToString(), Text = s.SupplierName });

            _suppliers     = list;
            _suppliersTime = DateTime.Now;
            return _suppliers;
        }

        // ── Shippers — cache 10 phút ──────────────────────────────────────
        public static async Task<List<SelectListItem>> Shippers()
        {
            if (_shippers != null && IsValid(_shippersTime))
                return _shippers;

            var list = new List<SelectListItem>
            {
                new() { Value = "0", Text = "-- Chọn người giao hàng --" }
            };
            var result = await PartnerDataService.ListShippersAsync(
                new PaginationSearchInput { Page = 1, PageSize = 0, SearchValue = "" });
            foreach (var s in result.DataItems)
                list.Add(new() { Value = s.ShipperID.ToString(),
                                 Text  = $"{s.ShipperName} - {s.Phone}" });

            _shippers     = list;
            _shippersTime = DateTime.Now;
            return _shippers;
        }

        // ── Customers — không cache (danh sách động, thay đổi thường xuyên)
        public static async Task<List<SelectListItem>> CustomerList()
        {
            var list = new List<SelectListItem>
            {
                new() { Value = "0", Text = "-- Khách vãng lai --" }
            };
            var result = await PartnerDataService.ListCustomersAsync(
                new PaginationSearchInput { Page = 1, PageSize = 0, SearchValue = "" });
            foreach (var c in result.DataItems)
                list.Add(new() { Value = c.CustomerID.ToString(),
                                 Text  = $"{c.CustomerName} ({c.ContactName})" });
            return list;
        }

        // ── OrderStatus — không cần async, dữ liệu tĩnh ──────────────────
        public static List<SelectListItem> OrderStatus() => new()
        {
            new() { Value = "0",                                             Text = "-- Tất cả trạng thái --" },
            new() { Value = ((int)OrderStatusEnum.New).ToString(),           Text = "Chờ duyệt" },
            new() { Value = ((int)OrderStatusEnum.Accepted).ToString(),      Text = "Đã duyệt" },
            new() { Value = ((int)OrderStatusEnum.Shipping).ToString(),      Text = "Đang giao hàng" },
            new() { Value = ((int)OrderStatusEnum.Completed).ToString(),     Text = "Hoàn tất" },
            new() { Value = ((int)OrderStatusEnum.Rejected).ToString(),      Text = "Bị từ chối" },
            new() { Value = ((int)OrderStatusEnum.Cancelled).ToString(),     Text = "Đã hủy" },
        };

        // ── Helper: load Categories + Suppliers song song (dùng trong Product) ──
        public static async Task<(List<SelectListItem> cats, List<SelectListItem> sups)>
            CategoriesAndSuppliers()
        {
            var t1 = Categories();
            var t2 = Suppliers();
            await Task.WhenAll(t1, t2);
            return (t1.Result, t2.Result);
        }
    }
}
