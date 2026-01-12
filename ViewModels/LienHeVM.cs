using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace QLBH.ViewModels
{
    public class LienHeVM
    {
        [Required(ErrorMessage = "Vui lòng chọn chủ đề")]
        public int MaCd { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nội dung góp ý")]
        public string NoiDung { get; set; } = "";

        // Các cột này DB cho phép null, nên để optional
        public string? HoTen { get; set; }
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }
        public string? DienThoai { get; set; }

        public bool CanTraLoi { get; set; } = false;

        // dropdown chủ đề
        public List<SelectListItem> ChuDeOptions { get; set; } = new();
    }
}
