using Dapper;
using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.Models.Catalog;
using SV22T1020216.Models.Common;

namespace SV22T1020216.DataLayers.SQLServer
{
    public class ProductRepository : BaseRepository, IProductRepository
    {
        public ProductRepository(string connectionString) : base(connectionString) { }

        // =====================================================================
        // DANH SÁCH SẢN PHẨM — Admin thấy CẢ sản phẩm ngừng bán
        // =====================================================================

        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            using var conn = OpenConnection();
            var sql = @"
                SELECT * FROM (
                    SELECT  ROW_NUMBER() OVER(ORDER BY ProductName) AS RowNumber,
                            ProductID, ProductName, ProductDescription,
                            SupplierID, CategoryID, Unit, Price, Photo, IsSelling
                    FROM    Products
                    WHERE   (@SearchValue = N'' OR ProductName LIKE @SearchValue)
                        AND (@CategoryID  = 0   OR CategoryID  = @CategoryID)
                        AND (@SupplierID  = 0   OR SupplierID  = @SupplierID)
                        AND (@MinPrice    = 0   OR Price       >= @MinPrice)
                        AND (@MaxPrice    = 0   OR Price       <= @MaxPrice)
                ) AS t
                WHERE  (@PageSize = 0)
                    OR (RowNumber BETWEEN (@Page-1)*@PageSize+1 AND @Page*@PageSize)
                ORDER BY RowNumber;

                SELECT COUNT(*) FROM Products
                WHERE  (@SearchValue = N'' OR ProductName LIKE @SearchValue)
                   AND (@CategoryID  = 0   OR CategoryID  = @CategoryID)
                   AND (@SupplierID  = 0   OR SupplierID  = @SupplierID)
                   AND (@MinPrice    = 0   OR Price       >= @MinPrice)
                   AND (@MaxPrice    = 0   OR Price       <= @MaxPrice);";

            var p = new
            {
                input.Page,
                input.PageSize,
                SearchValue = string.IsNullOrEmpty(input.SearchValue)
                    ? "" : $"%{input.SearchValue}%",
                input.CategoryID,
                input.SupplierID,
                input.MinPrice,
                input.MaxPrice
            };
            using var multi = await conn.QueryMultipleAsync(sql, p);
            return new PagedResult<Product>
            {
                Page      = input.Page,
                PageSize  = input.PageSize,
                DataItems = (await multi.ReadAsync<Product>()).ToList(),
                RowCount  = await multi.ReadFirstAsync<int>()
            };
        }

        // =====================================================================
        // LẤY 1 SẢN PHẨM — Admin thấy cả sản phẩm ngừng bán
        // =====================================================================

        public async Task<Product?> GetAsync(int productID)
        {
            using var conn = OpenConnection();
            return await conn.QueryFirstOrDefaultAsync<Product>(
                "SELECT * FROM Products WHERE ProductID = @productID",
                new { productID });
        }

        // =====================================================================
        // CHI TIẾT SẢN PHẨM (dùng cho Shop)
        // =====================================================================

        public async Task<ProductDetail?> GetDetailAsync(int productID)
        {
            using var conn = OpenConnection();
            var sql = @"
                SELECT  p.*,
                        ISNULL(c.CategoryName, '') AS CategoryName,
                        ISNULL(s.SupplierName,  '') AS SupplierName
                FROM    Products p
                LEFT JOIN Categories c ON p.CategoryID = c.CategoryID
                LEFT JOIN Suppliers  s ON p.SupplierID = s.SupplierID
                WHERE   p.ProductID = @productID AND p.IsSelling = 1;

                SELECT  PhotoID, ProductID, Photo, Description, DisplayOrder, IsHidden
                FROM    ProductPhotos
                WHERE   ProductID = @productID AND IsHidden = 0
                ORDER BY DisplayOrder;

                SELECT  AttributeID, ProductID, AttributeName, AttributeValue, DisplayOrder
                FROM    ProductAttributes
                WHERE   ProductID = @productID
                ORDER BY DisplayOrder;

                SELECT TOP 8
                        ProductID, ProductName, Price, Photo, Unit
                FROM    Products
                WHERE   CategoryID = (SELECT CategoryID FROM Products WHERE ProductID = @productID)
                  AND   ProductID  <> @productID
                  AND   IsSelling  = 1
                ORDER BY NEWID();";

            using var multi = await conn.QueryMultipleAsync(sql, new { productID });

            var product = await multi.ReadFirstOrDefaultAsync<ProductDetail>();
            if (product == null) return null;

            product.Photos          = (await multi.ReadAsync<ProductPhoto>()).ToList();
            product.Attributes      = (await multi.ReadAsync<ProductAttribute>()).ToList();
            product.RelatedProducts = (await multi.ReadAsync<Product>()).ToList();

            return product;
        }

        // =====================================================================
        // WRITE
        // =====================================================================

        public async Task<int> AddAsync(Product data)
        {
            using var conn = OpenConnection();
            var sql = @"
                INSERT INTO Products(ProductName,ProductDescription,SupplierID,CategoryID,Unit,Price,Photo,IsSelling)
                VALUES(@ProductName,@ProductDescription,@SupplierID,@CategoryID,@Unit,@Price,@Photo,@IsSelling);
                SELECT SCOPE_IDENTITY();";
            return (int)await conn.ExecuteScalarAsync<decimal>(sql, data);
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                @"UPDATE Products
                  SET ProductName=@ProductName, ProductDescription=@ProductDescription,
                      SupplierID=@SupplierID, CategoryID=@CategoryID,
                      Unit=@Unit, Price=@Price, Photo=@Photo, IsSelling=@IsSelling
                  WHERE ProductID=@ProductID", data) > 0;
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            using var conn = OpenConnection();
            await conn.ExecuteAsync("DELETE FROM ProductPhotos     WHERE ProductID=@productID", new { productID });
            await conn.ExecuteAsync("DELETE FROM ProductAttributes WHERE ProductID=@productID", new { productID });
            return await conn.ExecuteAsync(
                "DELETE FROM Products WHERE ProductID=@productID", new { productID }) > 0;
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM OrderDetails WHERE ProductID=@productID",
                new { productID }) > 0;
        }


        public async Task<bool> IsDuplicateNameAsync(string productName, int productID = 0)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) FROM Products
                  WHERE ProductName = @productName AND ProductID <> @productID",
                new { productName, productID }) > 0;
        }

        // =====================================================================
        // ATTRIBUTES
        // =====================================================================

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var conn = OpenConnection();
            return (await conn.QueryAsync<ProductAttribute>(
                "SELECT * FROM ProductAttributes WHERE ProductID=@productID ORDER BY DisplayOrder",
                new { productID })).ToList();
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var conn = OpenConnection();
            return await conn.QueryFirstOrDefaultAsync<ProductAttribute>(
                "SELECT * FROM ProductAttributes WHERE AttributeID=@attributeID",
                new { attributeID });
        }

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using var conn = OpenConnection();
            var sql = @"
                INSERT INTO ProductAttributes(ProductID,AttributeName,AttributeValue,DisplayOrder)
                VALUES(@ProductID,@AttributeName,@AttributeValue,@DisplayOrder);
                SELECT SCOPE_IDENTITY();";
            return (long)await conn.ExecuteScalarAsync<decimal>(sql, data);
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                @"UPDATE ProductAttributes
                  SET AttributeName=@AttributeName, AttributeValue=@AttributeValue,
                      DisplayOrder=@DisplayOrder
                  WHERE AttributeID=@AttributeID", data) > 0;
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "DELETE FROM ProductAttributes WHERE AttributeID=@attributeID",
                new { attributeID }) > 0;
        }

        // =====================================================================
        // PHOTOS
        // =====================================================================

        public async Task<List<ProductPhoto>> ListPhotoAsync(int productID)
        {
            using var conn = OpenConnection();
            return (await conn.QueryAsync<ProductPhoto>(
                "SELECT * FROM ProductPhotos WHERE ProductID=@productID ORDER BY DisplayOrder",
                new { productID })).ToList();
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using var conn = OpenConnection();
            return await conn.QueryFirstOrDefaultAsync<ProductPhoto>(
                "SELECT * FROM ProductPhotos WHERE PhotoID=@photoID",
                new { photoID });
        }

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using var conn = OpenConnection();
            var sql = @"
                INSERT INTO ProductPhotos(ProductID,Photo,Description,DisplayOrder,IsHidden)
                VALUES(@ProductID,@Photo,@Description,@DisplayOrder,@IsHidden);
                SELECT SCOPE_IDENTITY();";
            return (long)await conn.ExecuteScalarAsync<decimal>(sql, data);
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                @"UPDATE ProductPhotos
                  SET Photo=@Photo, Description=@Description,
                      DisplayOrder=@DisplayOrder, IsHidden=@IsHidden
                  WHERE PhotoID=@PhotoID", data) > 0;
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "DELETE FROM ProductPhotos WHERE PhotoID=@photoID",
                new { photoID }) > 0;
        }
    }
}
