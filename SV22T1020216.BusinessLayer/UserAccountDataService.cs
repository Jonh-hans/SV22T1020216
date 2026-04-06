using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.DataLayers.SQLServer;
using SV22T1020216.Models.Security;

namespace SV22T1020216.BusinessLayer
{
    public enum UserTypes
    {
        Employee,
        Customer
    }

    public static class UserAccountDataService
    {
        public static async Task<UserAccount?> AuthorizeAsync(string userName, string password, UserTypes userType)
        {
            IUserAccountRepository repo = userType == UserTypes.Employee
                ? new EmployeeAccountRepository(Configuration.ConnectionString)
                : new CustomerAccountRepository(Configuration.ConnectionString);

            return await repo.Authorize(userName, password);
        }

        public static async Task<bool> ChangePasswordAsync(string userName, string newPassword, UserTypes userType)
        {
            IUserAccountRepository repo = userType == UserTypes.Employee
                ? new EmployeeAccountRepository(Configuration.ConnectionString)
                : new CustomerAccountRepository(Configuration.ConnectionString);

            return await repo.ChangePassword(userName, newPassword);
        }
    }
}
