using System.ComponentModel.DataAnnotations;

namespace SV22T1020216.Shop.Models
{
    /// <summary>
    /// ViewModel cho form đăng ký tài khoản khách hàng
    /// </summary>
    public class RegisterInput
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [Display(Name = "Họ và tên")]
        public string CustomerName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập tên giao dịch")]
        [Display(Name = "Tên giao dịch")]
        public string ContactName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; } = "";

        [Display(Name = "Địa chỉ")]
        public string Address { get; set; } = "";

        [Display(Name = "Tỉnh / Thành phố")]
        public string Province { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu")]
        [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp")]
        [Display(Name = "Xác nhận mật khẩu")]
        public string ConfirmPassword { get; set; } = "";

        [Range(typeof(bool), "true", "true", ErrorMessage = "Vui lòng đồng ý với Điều khoản sử dụng")]
        [Display(Name = "Đồng ý điều khoản")]
        public bool AgreeTerms { get; set; } = false;
    }
}
