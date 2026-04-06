using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.DataLayers.SQLServer;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.HR;

namespace SV22T1020216.BusinessLayer
{
    public static class HRDataService
    {
        private static IEmployeeRepository GetDB() => new EmployeeRepository(Configuration.ConnectionString);

        public static async Task<PagedResult<Employee>> ListEmployeesAsync(PaginationSearchInput input)
            => await GetDB().ListAsync(input);

        public static async Task<Employee?> GetEmployeeAsync(int employeeID)
            => await GetDB().GetAsync(employeeID);

        public static async Task<int> AddEmployeeAsync(Employee data)
            => await GetDB().AddAsync(data);

        public static async Task<bool> UpdateEmployeeAsync(Employee data)
            => await GetDB().UpdateAsync(data);

        public static async Task<bool> DeleteEmployeeAsync(int employeeID)
        {
            var db = GetDB();
            if (await db.IsUsed(employeeID)) return false;
            return await db.DeleteAsync(employeeID);
        }

        public static async Task<bool> IsUsedEmployeeAsync(int employeeID)
            => await GetDB().IsUsed(employeeID);

        public static async Task<bool> ValidateEmployeeEmailAsync(string email, int employeeID = 0)
            => await GetDB().ValidateEmailAsync(email, employeeID);

        /// <summary>Đổi mật khẩu nhân viên theo ID (dùng trong EmployeeController)</summary>
        public static async Task<bool> ChangePasswordAsync(int employeeID, string newPassword)
            => await GetDB().ChangePasswordAsync(employeeID, newPassword);

        /// <summary>Đổi mật khẩu tài khoản đang đăng nhập (dùng trong AccountController)</summary>
        public static async Task<bool> ChangePasswordAsync(int employeeID, string oldPassword, string newPassword)
        {
            var db = GetDB();
            var emp = await db.GetAsync(employeeID);
            if (emp == null) return false;

            // Xác minh mật khẩu cũ bằng cách thử Authorize
            var authRepo = new EmployeeAccountRepository(Configuration.ConnectionString);
            var account  = await authRepo.Authorize(emp.Email, oldPassword);
            if (account == null) return false;

            return await db.ChangePasswordAsync(employeeID, newPassword);
        }
    }
}
