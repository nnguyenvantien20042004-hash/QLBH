using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QLBH.ViewModels.Admin
{
    public class NhanVienAdminItemVM
    {
        public string MaNv { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }

        public string MaPb { get; set; }   // phòng ban hiện tại
        public string TenPb { get; set; }
        public int TrangThai { get; set; }
    }

    public class NhanVienAdminEditVM
    {
        public string MaNv { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string MatKhau { get; set; }

        public string MaPb { get; set; }
        public List<SelectListItem> PhongBans { get; set; } = new();
    }
}
