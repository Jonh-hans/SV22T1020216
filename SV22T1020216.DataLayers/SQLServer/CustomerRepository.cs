using Dapper;
using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.Partner;

namespace SV22T1020216.DataLayers.SQLServer
{
    public class CustomerRepository : BaseRepository, ICustomerRepository
    {
        public CustomerRepository(string connectionString) : base(connectionString) { }

        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var conn = OpenConnection();
            var sql = @"
                SELECT * FROM (
                    SELECT  ROW_NUMBER() OVER(ORDER BY CustomerName) AS RowNumber,
                            CustomerID, CustomerName, ContactName,
                            Province, Address, Phone, Email, IsLocked
                    FROM    Customers
                    WHERE   (@SearchValue = N''
                             OR CustomerName LIKE @SearchValue
                             OR ContactName  LIKE @SearchValue
                             OR Email        LIKE @SearchValue)
                ) AS t
                WHERE  (@PageSize = 0)
                    OR (RowNumber BETWEEN (@Page-1)*@PageSize+1 AND @Page*@PageSize)
                ORDER BY RowNumber;

                SELECT COUNT(*) FROM Customers
                WHERE (@SearchValue = N''
                       OR CustomerName LIKE @SearchValue
                       OR ContactName  LIKE @SearchValue
                       OR Email        LIKE @SearchValue);";

            var p = new
            {
                input.Page, input.PageSize,
                SearchValue = string.IsNullOrEmpty(input.SearchValue) ? "" : $"%{input.SearchValue}%"
            };
            using var multi = await conn.QueryMultipleAsync(sql, p);
            return new PagedResult<Customer>
            {
                Page = input.Page, PageSize = input.PageSize,
                DataItems = (await multi.ReadAsync<Customer>()).ToList(),
                RowCount  = await multi.ReadFirstAsync<int>()
            };
        }

        public async Task<Customer?> GetAsync(int id)
        {
            using var conn = OpenConnection();
            return await conn.QueryFirstOrDefaultAsync<Customer>(
                "SELECT * FROM Customers WHERE CustomerID=@id", new { id });
        }

        public async Task<int> AddAsync(Customer data)
        {
            using var conn = OpenConnection();
            var sql = @"INSERT INTO Customers(CustomerName,ContactName,Province,Address,Phone,Email,Password,IsLocked)
                        VALUES(@CustomerName,@ContactName,@Province,@Address,@Phone,@Email,@DefaultPassword,@IsLocked);
                        SELECT SCOPE_IDENTITY();";
            return (int)await conn.ExecuteScalarAsync<decimal>(sql, new
            {
                data.CustomerName, data.ContactName,
                Province        = data.Province ?? "",
                Address         = data.Address  ?? "",
                Phone           = data.Phone    ?? "",
                data.Email,
                DefaultPassword = PasswordHelper.Hash("123456"),
                IsLocked        = data.IsLocked ?? false
            });
        }

        public async Task<bool> UpdateAsync(Customer data)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                @"UPDATE Customers
                  SET CustomerName=@CustomerName, ContactName=@ContactName,
                      Province=@Province, Address=@Address,
                      Phone=@Phone, Email=@Email, IsLocked=@IsLocked
                  WHERE CustomerID=@CustomerID",
                new
                {
                    data.CustomerName, data.ContactName,
                    Province = data.Province ?? "",
                    Address  = data.Address  ?? "",
                    Phone    = data.Phone    ?? "",
                    data.Email,
                    IsLocked   = data.IsLocked ?? false,
                    data.CustomerID
                }) > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "DELETE FROM Customers WHERE CustomerID=@id", new { id }) > 0;
        }

        public async Task<bool> IsUsed(int id)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Orders WHERE CustomerID=@id", new { id }) > 0;
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Customers WHERE Email=@email AND CustomerID<>@id",
                new { email, id }) == 0;
        }

        // Dùng cho CustomerController.SavePassword
        public async Task<bool> ChangePasswordAsync(int customerID, string newPassword)
        {
            var hashedPassword = PasswordHelper.Hash(newPassword);
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "UPDATE Customers SET Password=@hashedPassword WHERE CustomerID=@customerID",
                new { hashedPassword, customerID }) > 0;
        }
    }
}
