using SV22T1020216.Models.Catalog;
using SV22T1020216.Models.Common;

namespace SV22T1020216.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu cho mặt hàng
    /// </summary>
    public interface IProductRepository
    {
        Task<PagedResult<Product>> ListAsync(ProductSearchInput input);
        Task<Product?> GetAsync(int productID);
        Task<int> AddAsync(Product data);
        Task<bool> UpdateAsync(Product data);
        Task<bool> DeleteAsync(int productID);
        Task<bool> IsUsedAsync(int productID);

        /// <summary>
        /// Kiểm tra tên mặt hàng đã tồn tại chưa (bỏ qua productID hiện tại khi cập nhật)
        /// </summary>
        Task<bool> IsDuplicateNameAsync(string productName, int productID = 0);

        Task<List<ProductAttribute>> ListAttributesAsync(int productID);
        Task<ProductAttribute?> GetAttributeAsync(long attributeID);
        Task<long> AddAttributeAsync(ProductAttribute data);
        Task<bool> UpdateAttributeAsync(ProductAttribute data);
        Task<bool> DeleteAttributeAsync(long attributeID);

        Task<List<ProductPhoto>> ListPhotoAsync(int productID);
        Task<ProductPhoto?> GetPhotoAsync(long photoID);
        Task<long> AddPhotoAsync(ProductPhoto data);
        Task<bool> UpdatePhotoAsync(ProductPhoto data);
        Task<bool> DeletePhotoAsync(long photoID);
    }
}
