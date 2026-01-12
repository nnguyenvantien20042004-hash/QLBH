using System;
using System.ComponentModel.DataAnnotations;

namespace QLBH.ViewModels
{
    public class ProfileVM
    {
        [Display(Name = "Mã khách hàng")]
        public string MaKh { get; set; }

        [Required, StringLength(50)]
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

        [Required, EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }
    }
}
