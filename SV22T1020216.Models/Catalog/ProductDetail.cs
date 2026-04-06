namespace SV22T1020216.Models.Catalog
{
    /// <summary>
    /// DTO tổng hợp cho trang chi tiết sản phẩm (Shop).
    /// Được load bằng 1 lần gọi DB (QueryMultiple với 4 SELECT).
    /// </summary>
    public class ProductDetail : Product
    {
        /// <summary>Tên loại hàng (JOIN từ Categories)</summary>
        public string CategoryName { get; set; } = "";

        /// <summary>Tên nhà cung cấp (JOIN từ Suppliers)</summary>
        public string SupplierName { get; set; } = "";

        /// <summary>Danh sách ảnh đang hiện (IsHidden = 0), sắp theo DisplayOrder</summary>
        public List<ProductPhoto> Photos { get; set; } = new();

        /// <summary>Danh sách thuộc tính kỹ thuật, sắp theo DisplayOrder</summary>
        public List<ProductAttribute> Attributes { get; set; } = new();

        /// <summary>Sản phẩm liên quan cùng Category (tối đa 8)</summary>
        public List<Product> RelatedProducts { get; set; } = new();

        // ── Computed helpers ─────────────────────────────────────────

        /// <summary>
        /// Ảnh đại diện: ưu tiên ảnh đầu tiên trong gallery, fallback về Photo chính
        /// </summary>
        public string MainPhoto
        {
            get
            {
                if (Photos.Count > 0) return Photos[0].Photo;
                return string.IsNullOrEmpty(Photo) ? "nophoto.png" : Photo;
            }
        }

        /// <summary>Có nhiều hơn 1 ảnh (hiển thị gallery thumbnail)</summary>
        public bool HasGallery => Photos.Count > 1;

        /// <summary>Có thuộc tính kỹ thuật</summary>
        public bool HasAttributes => Attributes.Count > 0;
    }
}
