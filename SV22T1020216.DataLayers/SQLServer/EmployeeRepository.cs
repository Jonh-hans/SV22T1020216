using Dapper;
using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.HR;

namespace SV22T1020216.DataLayers.SQLServer
{
    public class EmployeeRepository : BaseRepository, IEmployeeRepository
    {
        public EmployeeRepository(string connectionString) : base(connectionString) { }

        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            using var conn = OpenConnection();
            var sql = @"
                SELECT * FROM (
                    SELECT  ROW_NUMBER() OVER(ORDER BY FullName) AS RowNumber,
                            EmployeeID, FullName, BirthDate,
                            Address, Phone, Email, Photo, IsWorking, RoleNames
                    FROM    Employees
                    WHERE   (@SearchValue = N''
                             OR FullName LIKE @SearchValue
                             OR Email    LIKE @SearchValue)
                ) AS t
                WHERE  (@PageSize = 0)
                    OR (RowNumber BETWEEN (@Page-1)*@PageSize+1 AND @Page*@PageSize)
                ORDER BY RowNumber;

                SELECT COUNT(*) FROM Employees
                WHERE (@SearchValue = N'' OR FullName LIKE @SearchValue OR Email LIKE @SearchValue);";

            var p = new
            {
                input.Page, input.PageSize,
                SearchValue = string.IsNullOrEmpty(input.SearchValue) ? "" : $"%{input.SearchValue}%"
            };
            using var multi = await conn.QueryMultipleAsync(sql, p);
            return new PagedResult<Employee>
            {
                Page = input.Page, PageSize = input.PageSize,
                DataItems = (await multi.ReadAsync<Employee>()).ToList(),
                RowCount  = await multi.ReadFirstAsync<int>()
            };
        }

        public async Task<Employee?> GetAsync(int id)
        {
            using var conn = OpenConnection();
            return await conn.QueryFirstOrDefaultAsync<Employee>(
                "SELECT * FROM Employees WHERE EmployeeID=@id", new { id });
        }

        public async Task<int> AddAsync(Employee data)
        {
            // Mật khẩu mặc định "123456" được hash trước khi lưu
            var defaultPassword = PasswordHelper.Hash("123456");

            using var conn = OpenConnection();
            var sql = @"
                INSERT INTO Employees(FullName,BirthDate,Address,Phone,Email,Password,Photo,IsWorking,RoleNames)
                VALUES(@FullName,@BirthDate,@Address,@Phone,@Email,@Password,@Photo,@IsWorking,@RoleNames);
                SELECT SCOPE_IDENTITY();";
            return (int)await conn.ExecuteScalarAsync<decimal>(sql, new
            {
                data.FullName,
                data.BirthDate,
                Address   = data.Address   ?? "",
                Phone     = data.Phone     ?? "",
                data.Email,
                Password  = defaultPassword,
                Photo     = data.Photo     ?? "nophoto.png",
                IsWorking = data.IsWorking ?? true,
                RoleNames = data.RoleNames ?? ""
            });
        }

        public async Task<bool> UpdateAsync(Employee data)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                @"UPDATE Employees
                  SET FullName=@FullName, BirthDate=@BirthDate, Address=@Address,
                      Phone=@Phone, Email=@Email, Photo=@Photo, IsWorking=@IsWorking,
                      RoleNames=@RoleNames
                  WHERE EmployeeID=@EmployeeID",
                new
                {
                    data.FullName, data.BirthDate,
                    Address   = data.Address   ?? "",
                    Phone     = data.Phone     ?? "",
                    data.Email,
                    Photo     = data.Photo     ?? "nophoto.png",
                    IsWorking = data.IsWorking ?? true,
                    RoleNames = data.RoleNames ?? "",
                    data.EmployeeID
                }) > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "DELETE FROM Employees WHERE EmployeeID=@id", new { id }) > 0;
        }

        public async Task<bool> IsUsed(int id)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Orders WHERE EmployeeID=@id", new { id }) > 0;
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Employees WHERE Email=@email AND EmployeeID<>@id",
                new { email, id }) == 0;
        }

        /// <summary>
        /// Đổi mật khẩu theo EmployeeID (dùng cho EmployeeController — admin reset pass).
        /// newPassword là plain-text, sẽ được hash trước khi lưu.
        /// </summary>
        public async Task<bool> ChangePasswordAsync(int employeeID, string newPassword)
        {
            var hashedPassword = PasswordHelper.Hash(newPassword);

            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "UPDATE Employees SET Password=@hashedPassword WHERE EmployeeID=@employeeID",
                new { hashedPassword, employeeID }) > 0;
        }
    }
}
