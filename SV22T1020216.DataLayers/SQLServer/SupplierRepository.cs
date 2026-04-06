using Dapper;
using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.Partner;

namespace SV22T1020216.DataLayers.SQLServer
{
    public class SupplierRepository : BaseRepository, IGenericRepository<Supplier>
    {
        public SupplierRepository(string connectionString) : base(connectionString) { }

        public async Task<PagedResult<Supplier>> ListAsync(PaginationSearchInput input)
        {
            using var conn = OpenConnection();
            var sql = @"
                SELECT * FROM (
                    SELECT  ROW_NUMBER() OVER(ORDER BY SupplierName) AS RowNumber,
                            SupplierID, SupplierName, ContactName,
                            Province, Address, Phone, Email
                    FROM    Suppliers
                    WHERE   (@SearchValue = N''
                             OR SupplierName LIKE @SearchValue
                             OR ContactName  LIKE @SearchValue)
                ) AS t
                WHERE  (@PageSize = 0)
                    OR (RowNumber BETWEEN (@Page-1)*@PageSize+1 AND @Page*@PageSize)
                ORDER BY RowNumber;

                SELECT COUNT(*) FROM Suppliers
                WHERE (@SearchValue = N'' OR SupplierName LIKE @SearchValue OR ContactName LIKE @SearchValue);";

            var p = new
            {
                input.Page, input.PageSize,
                SearchValue = string.IsNullOrEmpty(input.SearchValue) ? "" : $"%{input.SearchValue}%"
            };
            using var multi = await conn.QueryMultipleAsync(sql, p);
            return new PagedResult<Supplier>
            {
                Page = input.Page, PageSize = input.PageSize,
                DataItems = (await multi.ReadAsync<Supplier>()).ToList(),
                RowCount  = await multi.ReadFirstAsync<int>()
            };
        }

        public async Task<Supplier?> GetAsync(int id)
        {
            using var conn = OpenConnection();
            return await conn.QueryFirstOrDefaultAsync<Supplier>(
                "SELECT * FROM Suppliers WHERE SupplierID=@id", new { id });
        }

        public async Task<int> AddAsync(Supplier data)
        {
            using var conn = OpenConnection();
            var sql = @"INSERT INTO Suppliers(SupplierName,ContactName,Province,Address,Phone,Email)
                        VALUES(@SupplierName,@ContactName,@Province,@Address,@Phone,@Email);
                        SELECT SCOPE_IDENTITY();";
            return (int)await conn.ExecuteScalarAsync<decimal>(sql, data);
        }

        public async Task<bool> UpdateAsync(Supplier data)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                @"UPDATE Suppliers SET SupplierName=@SupplierName, ContactName=@ContactName,
                  Province=@Province, Address=@Address, Phone=@Phone, Email=@Email
                  WHERE SupplierID=@SupplierID", data) > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "DELETE FROM Suppliers WHERE SupplierID=@id", new { id }) > 0;
        }

        public async Task<bool> IsUsed(int id)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Products WHERE SupplierID=@id", new { id }) > 0;
        }
    }
}
