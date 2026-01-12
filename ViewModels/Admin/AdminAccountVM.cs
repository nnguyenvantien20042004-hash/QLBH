using System.ComponentModel.DataAnnotations;

namespace QLBH.ViewModels.Admin
{
    public class AdminProfileVM
    {
        [Display(Name = "Mã nhân viên")]
        public string MaNv { get; set; } = null!;

        [Display(Name = "Họ tên")]
        [Required(ErrorMessage = "Họ tên không được để trống")]
        public string? HoTen { get; set; }

        [Display(Name = "Email")]
        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }

        [Display(Name = "Mã phòng ban")]
        public string? MaPb { get; set; }

        [Display(Name = "Phòng ban")]
        public string? TenPb { get; set; }
    }

    public class AdminChangePasswordVM
    {
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
        [Display(Name = "Mật khẩu hiện tại")]
        public string MatKhauCu { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [Display(Name = "Mật khẩu mới")]
        public string MatKhauMoi { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu mới")]
        [Display(Name = "Xác nhận mật khẩu mới")]
        [Compare("MatKhauMoi", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string XacNhanMatKhauMoi { get; set; } = null!;
    }
}
