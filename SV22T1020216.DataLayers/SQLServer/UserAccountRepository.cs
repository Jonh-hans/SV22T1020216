using Dapper;
using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.Models.Security;

namespace SV22T1020216.DataLayers.SQLServer
{
    /// <summary>Repository xác thực tài khoản nhân viên</summary>
    public class EmployeeAccountRepository : BaseRepository, IUserAccountRepository
    {
        public EmployeeAccountRepository(string connectionString) : base(connectionString) { }

        public async Task<UserAccount?> Authorize(string userName, string password)
        {
            using var conn = OpenConnection();
            return await conn.QueryFirstOrDefaultAsync<UserAccount>(
                @"SELECT EmployeeID AS UserId,
                         Email      AS UserName,
                         FullName   AS DisplayName,
                         Email,
                         ISNULL(Photo,'') AS Photo,
                         ISNULL(RoleNames,'') AS RoleNames
                  FROM   Employees
                  WHERE  Email=@userName AND Password=@password AND IsWorking=1",
                new { userName, password });
        }

        public async Task<bool> ChangePassword(string userName, string password)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "UPDATE Employees SET Password=@password WHERE Email=@userName",
                new { userName, password }) > 0;
        }
    }

    /// <summary>Repository xác thực tài khoản khách hàng</summary>
    public class CustomerAccountRepository : BaseRepository, IUserAccountRepository
    {
        public CustomerAccountRepository(string connectionString) : base(connectionString) { }

        public async Task<UserAccount?> Authorize(string userName, string password)
        {
            using var conn = OpenConnection();
            return await conn.QueryFirstOrDefaultAsync<UserAccount>(
                @"SELECT CustomerID   AS UserId,
                         Email        AS UserName,
                         CustomerName AS DisplayName,
                         Email,
                         '' AS Photo,
                         '' AS RoleNames
                  FROM   Customers
                  WHERE  Email=@userName AND Password=@password AND IsLocked=0",
                new { userName, password });
        }

        public async Task<bool> ChangePassword(string userName, string password)
        {
            using var conn = OpenConnection();
            return await conn.ExecuteAsync(
                "UPDATE Customers SET Password=@password WHERE Email=@userName",
                new { userName, password }) > 0;
        }
    }
}
