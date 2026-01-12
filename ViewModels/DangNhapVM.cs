using System.ComponentModel.DataAnnotations;

namespace QLBH.ViewModels
{
    public class DangNhapVM
    {
        [Required(ErrorMessage = "Mã khách hàng bắt buộc")]
        public string MaKh { get; set; }

        [Required(ErrorMessage = "Mật khẩu bắt buộc")]
        [DataType(DataType.Password)]
        public string MatKhau { get; set; }

        public bool GhiNho { get; set; }
    }
}
