using System.ComponentModel.DataAnnotations;

namespace QLBH.ViewModels
{
    public class ContactVM
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100)]
        public string HoTen { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(150)]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập nội dung")]
        [StringLength(2000)]
        public string NoiDung { get; set; } = "";
    }
}
