using SV22T1020216.Models.HR;

namespace SV22T1020216.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu trên Employee
    /// </summary>
    public interface IEmployeeRepository : IGenericRepository<Employee>
    {
        /// <summary>
        /// Kiểm tra xem email của nhân viên có hợp lệ không
        /// </summary>
        Task<bool> ValidateEmailAsync(string email, int id = 0);

        /// <summary>
        /// Đổi mật khẩu nhân viên
        /// </summary>
        Task<bool> ChangePasswordAsync(int employeeID, string newPassword);
    }
}
