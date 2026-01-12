using System;
using System.ComponentModel.DataAnnotations;

namespace QLBH.ViewModels
{
    public class DangKyVM
    {
        [Required(ErrorMessage = "Mã khách hàng / tên đăng nhập bắt buộc")]
        [StringLength(20)]
        [Display(Name = "Mã khách hàng / Tên đăng nhập")]
        public string MaKh { get; set; } = string.Empty;


        [Required(ErrorMessage = "Họ tên bắt buộc")]
        [StringLength(50)]
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; }

        [Display(Name = "Giới tính")]
        public bool GioiTinh { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Ngày sinh")]
        public DateTime? NgaySinh { get; set; }

        [StringLength(60)]
        [Display(Name = "Địa chỉ")]
        public string DiaChi { get; set; }

        [Phone]
        [Display(Name = "Điện thoại")]
        public string DienThoai { get; set; }

        [Required(ErrorMessage = "Email bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(50)]
        public string Email { get; set; }

        [Required(ErrorMessage = "Mật khẩu bắt buộc")]
        [DataType(DataType.Password)]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Mật khẩu từ 3 đến 50 ký tự")]
        [Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu")]
        [DataType(DataType.Password)]
        [Display(Name = "Nhập lại mật khẩu")]
        [Compare("MatKhau", ErrorMessage = "Mật khẩu nhập lại không khớp")]
        public string NhapLaiMatKhau { get; set; }
    }
}
