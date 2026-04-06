using Dapper;
using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.Models.Catalog;
using SV22T1020216.Models.Common;

namespace SV22T1020216.DataLayers.SQLServer
{
    public class CategoryRepository : BaseRepository, IGenericRepository<Category>
    {
        public CategoryRepository(string connectionString) : base(connectionString) { }

        public async Task<PagedResult<Category>> ListAsync(PaginationSearchInput input)
        {
            using var conn = OpenConnection();
            var sql = @"
                SELECT * FROM (
                    SELECT  ROW_NUMBER() OVER(ORDER BY CategoryName) AS RowNumber,
                            CategoryID, CategoryName, Description, Photo
                    FROM    Categories
                    WHERE   (@SearchValue = N'' OR CategoryName LIKE @SearchValue)
                ) AS t
                WHERE  (@PageSize = 0)
                    OR (RowNumber BETWEEN (@Page-1)*@PageSize+1 AND @Page*@PageSize)
                ORDER BY RowNumber;

                SELECT COUNT(*) FROM Categories
                WHERE (@SearchValue = N'' OR CategoryName LIKE @SearchValue);";

            var p = new
            {
                input.Page,
                input.PageSize,
                SearchValue = string.IsNullOrEmpty(input.SearchValue) ? "" : $"%{input.SearchValue}%"
            };
            using var multi = await conn.QueryMultipleAsync(sql, p);
            return new PagedResult<Category>
            {
                Page      = input.Page,
                PageSize  = input.PageSize,
                DataItems = (await multi.ReadAsync<Category>()).ToList(),
                RowCount  = await multi.ReadFirstAsync<int>()
            };
        }

        public async Task<Category?> GetAsync(int id)
        {
            using var conn = OpenConnection();
            return await conn.QueryFirstOrDefaultAsync<Category>(
                "SELECT * FROM Categories WHERE CategoryID = @id", new { id });
        }

        public async Task<int> AddAsync(Category data)
        {
            using var conn = OpenConnection();
            var sql = @"INSERT INTO Categories(CategoryName, Description, Photo)
                        VALUES(@CategoryName, @Description, @Photo);
                        SELECT SCOPE_IDENTITY();";
            return (int)await conn.ExecuteScalarAsync<decimal>(sql, data);
        }

        public async Task<bool> UpdateAsync(Category data)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "UPDATE Categories SET CategoryName=@CategoryName, Description=@Description, Photo=@Photo WHERE CategoryID=@CategoryID",
                data) > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "DELETE FROM Categories WHERE CategoryID=@id", new { id }) > 0;
        }

        // Tên method khớp ĐÚNG với interface gốc: IsUsed (không có Async)
        public async Task<bool> IsUsed(int id)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Products WHERE CategoryID=@id", new { id }) > 0;
        }
    }
}
