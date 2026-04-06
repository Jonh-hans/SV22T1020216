using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.DataLayers.SQLServer;
using SV22T1020216.Models.Catalog;
using SV22T1020216.Models.Common;

namespace SV22T1020216.BusinessLayer
{
    public static class CatalogDataService
    {
        private static IProductRepository GetProductDB()
            => new ProductRepository(Configuration.ConnectionString);

        private static IGenericRepository<Category> GetCategoryDB()
            => new CategoryRepository(Configuration.ConnectionString);

        // =====================================================================
        // CATEGORY CACHE
        // Categories gần như không thay đổi → cache in-memory 5 phút
        // Mỗi request trang Product/Index tiết kiệm được 1 round-trip DB
        // =====================================================================

        private static List<Category>? _categoryCache;
        private static DateTime _categoryCacheTime = DateTime.MinValue;
        private const int CATEGORY_CACHE_MINUTES = 5;

        public static void InvalidateCategoryCache()
        {
            _categoryCache = null;
        }

        public static async Task<PagedResult<Category>> ListCategoriesAsync(PaginationSearchInput input)
            => await GetCategoryDB().ListAsync(input);

        public static async Task<List<Category>> GetAllCategoriesAsync()
        {
            // Trả về cache nếu còn hợp lệ
            if (_categoryCache != null &&
                (DateTime.Now - _categoryCacheTime).TotalMinutes < CATEGORY_CACHE_MINUTES)
                return _categoryCache;

            var result = await GetCategoryDB().ListAsync(
                new PaginationSearchInput { Page = 1, PageSize = 0, SearchValue = "" });

            _categoryCache      = result.DataItems;
            _categoryCacheTime  = DateTime.Now;
            return _categoryCache;
        }

        public static async Task<Category?> GetCategoryAsync(int categoryID)
            => await GetCategoryDB().GetAsync(categoryID);

        public static async Task<int> AddCategoryAsync(Category data)
            => await GetCategoryDB().AddAsync(data);

        public static async Task<bool> UpdateCategoryAsync(Category data)
            => await GetCategoryDB().UpdateAsync(data);

        public static async Task<bool> DeleteCategoryAsync(int categoryID)
        {
            var db = GetCategoryDB();
            if (await db.IsUsed(categoryID)) return false;
            return await db.DeleteAsync(categoryID);
        }

        public static async Task<bool> IsUsedCategoryAsync(int categoryID)
            => await GetCategoryDB().IsUsed(categoryID);

        // =====================================================================
        // PRODUCT — DANH SÁCH
        // =====================================================================

        public static async Task<PagedResult<Product>> ListProductsAsync(ProductSearchInput input)
            => await GetProductDB().ListAsync(input);

        /// <summary>
        /// Tối ưu cho trang Index Shop: dùng Task.WhenAll để gọi đồng thời
        /// ListProducts và GetAllCategories — tổng cộng 2 round-trips song song
        /// thay vì 2 round-trips tuần tự.
        /// </summary>
        public static async Task<(PagedResult<Product> Products, List<Category> Categories)>
            ListProductsWithCategoriesAsync(ProductSearchInput input)
        {
            // Chạy song song 2 query, không chờ nhau
            var productsTask   = GetProductDB().ListAsync(input);
            var categoriesTask = GetAllCategoriesAsync();

            await Task.WhenAll(productsTask, categoriesTask);

            return (productsTask.Result, categoriesTask.Result);
        }

        // =====================================================================
        // PRODUCT — CHI TIẾT (1 round-trip duy nhất)
        // =====================================================================

        public static async Task<Product?> GetProductAsync(int productID)
            => await GetProductDB().GetAsync(productID);

        /// <summary>
        /// Lấy chi tiết đầy đủ: Product + Photos + Attributes + Related
        /// Chỉ 1 lần gọi DB nhờ QueryMultiple với 4 câu SELECT trong 1 batch.
        /// </summary>
        public static async Task<ProductDetail?> GetProductDetailAsync(int productID)
            => await ((ProductRepository)GetProductDB()).GetDetailAsync(productID);

        // =====================================================================
        // PRODUCT — WRITE (Admin)
        // =====================================================================

        public static async Task<int> AddProductAsync(Product data)
            => await GetProductDB().AddAsync(data);

        public static async Task<bool> UpdateProductAsync(Product data)
            => await GetProductDB().UpdateAsync(data);

        public static async Task<bool> DeleteProductAsync(int productID)
        {
            var db = GetProductDB();
            if (await db.IsUsedAsync(productID)) return false;
            return await db.DeleteAsync(productID);
        }

        public static async Task<bool> IsUsedProductAsync(int productID)
            => await GetProductDB().IsUsedAsync(productID);

        public static async Task<bool> IsProductNameDuplicateAsync(string productName, int productID = 0)
            => await GetProductDB().IsDuplicateNameAsync(productName, productID);


        // =====================================================================
        // PRODUCT ATTRIBUTES
        // =====================================================================

        public static async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
            => await GetProductDB().ListAttributesAsync(productID);

        public static async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
            => await GetProductDB().GetAttributeAsync(attributeID);

        public static async Task<long> AddAttributeAsync(ProductAttribute data)
            => await GetProductDB().AddAttributeAsync(data);

        public static async Task<bool> UpdateAttributeAsync(ProductAttribute data)
            => await GetProductDB().UpdateAttributeAsync(data);

        public static async Task<bool> DeleteAttributeAsync(long attributeID)
            => await GetProductDB().DeleteAttributeAsync(attributeID);

        // =====================================================================
        // PRODUCT PHOTOS
        // =====================================================================

        public static async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
            => await GetProductDB().ListPhotoAsync(productID);

        public static async Task<ProductPhoto?> GetPhotoAsync(long photoID)
            => await GetProductDB().GetPhotoAsync(photoID);

        public static async Task<long> AddPhotoAsync(ProductPhoto data)
            => await GetProductDB().AddPhotoAsync(data);

        public static async Task<bool> UpdatePhotoAsync(ProductPhoto data)
            => await GetProductDB().UpdatePhotoAsync(data);

        public static async Task<bool> DeletePhotoAsync(long photoID)
            => await GetProductDB().DeletePhotoAsync(photoID);
    }
}
