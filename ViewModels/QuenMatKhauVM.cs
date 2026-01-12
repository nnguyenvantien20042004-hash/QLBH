using System.ComponentModel.DataAnnotations;

namespace QLBH.ViewModels
{
    public class QuenMatKhauVM
    {
        [Required(ErrorMessage = "Vui lòng nhập mã khách hàng")]
        [Display(Name = "Mã khách hàng")]
        public string MaKh { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress]
        [Display(Name = "Email đã đăng ký")]
        public string Email { get; set; }
    }
}
