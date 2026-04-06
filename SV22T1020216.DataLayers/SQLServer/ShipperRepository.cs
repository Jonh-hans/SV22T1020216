using Dapper;
using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.Partner;

namespace SV22T1020216.DataLayers.SQLServer
{
    public class ShipperRepository : BaseRepository, IGenericRepository<Shipper>
    {
        public ShipperRepository(string connectionString) : base(connectionString) { }

        public async Task<PagedResult<Shipper>> ListAsync(PaginationSearchInput input)
        {
            using var conn = OpenConnection();
            var sql = @"
                SELECT * FROM (
                    SELECT  ROW_NUMBER() OVER(ORDER BY ShipperName) AS RowNumber,
                            ShipperID, ShipperName, Phone
                    FROM    Shippers
                    WHERE   (@SearchValue = N'' OR ShipperName LIKE @SearchValue)
                ) AS t
                WHERE  (@PageSize = 0)
                    OR (RowNumber BETWEEN (@Page-1)*@PageSize+1 AND @Page*@PageSize)
                ORDER BY RowNumber;

                SELECT COUNT(*) FROM Shippers
                WHERE (@SearchValue = N'' OR ShipperName LIKE @SearchValue);";

            var p = new
            {
                input.Page, input.PageSize,
                SearchValue = string.IsNullOrEmpty(input.SearchValue) ? "" : $"%{input.SearchValue}%"
            };
            using var multi = await conn.QueryMultipleAsync(sql, p);
            return new PagedResult<Shipper>
            {
                Page = input.Page, PageSize = input.PageSize,
                DataItems = (await multi.ReadAsync<Shipper>()).ToList(),
                RowCount  = await multi.ReadFirstAsync<int>()
            };
        }

        public async Task<Shipper?> GetAsync(int id)
        {
            using var conn = OpenConnection();
            return await conn.QueryFirstOrDefaultAsync<Shipper>(
                "SELECT * FROM Shippers WHERE ShipperID=@id", new { id });
        }

        public async Task<int> AddAsync(Shipper data)
        {
            using var conn = OpenConnection();
            var sql = @"INSERT INTO Shippers(ShipperName,Phone)
                        VALUES(@ShipperName,@Phone);
                        SELECT SCOPE_IDENTITY();";
            return (int)await conn.ExecuteScalarAsync<decimal>(sql, data);
        }

        public async Task<bool> UpdateAsync(Shipper data)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "UPDATE Shippers SET ShipperName=@ShipperName, Phone=@Phone WHERE ShipperID=@ShipperID",
                data) > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "DELETE FROM Shippers WHERE ShipperID=@id", new { id }) > 0;
        }

        public async Task<bool> IsUsed(int id)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Orders WHERE ShipperID=@id", new { id }) > 0;
        }
    }
}
