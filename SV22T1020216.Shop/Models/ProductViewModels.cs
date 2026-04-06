using SV22T1020216.Models.Catalog;
using SV22T1020216.Models.Common;

namespace SV22T1020216.Shop.Models
{
    /// <summary>
    /// ViewModel cho trang danh sách sản phẩm — gom điều kiện lọc + kết quả + categories.
    /// Tất cả được load trong 1 round-trip nhờ Task.WhenAll.
    /// </summary>
    public class ProductListViewModel
    {
        public ProductSearchInput          SearchInput { get; set; } = new();
        public PagedResult<Product>        Result      { get; set; } = new();
        public List<Category>              Categories  { get; set; } = new();
        public string                      ViewMode    { get; set; } = "grid";

        // Shortcuts
        public List<Product> Products   => Result.DataItems;
        public int           TotalCount => Result.RowCount;
        public int           PageCount  => Result.PageCount;
        public int           CurrentPage => Result.Page;
    }
}
