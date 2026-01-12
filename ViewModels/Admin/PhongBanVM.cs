using Microsoft.AspNetCore.Mvc.Rendering;
using QLBH.Models;
using System;
using System.Collections.Generic;

namespace QLBH.ViewModels.Admin
{
    public class PhongBanItemVM
    {
        public string MaPb { get; set; }
        public string TenPb { get; set; }
        public string ThongTin { get; set; }
    }

    public class PhongBanEditVM
    {
        public string MaPb { get; set; }
        public string TenPb { get; set; }
        public string ThongTin { get; set; }
    }

    // For assignment page
    public class PhanCongItemVM
    {
        public string MaNv { get; set; }
        public string HoTen { get; set; }
        public bool Assigned { get; set; }   // checkbox hiện tại (nếu true sẽ tạo phân công mới)
        public DateTime? NgayPc { get; set; } // ngày phân công (nếu Assigned true)
        public bool HieuLuc { get; set; }    // nếu checked => active
    }

    public class PhanCongEditVM
    {
        public string MaPb { get; set; }
        public string TenPb { get; set; }
        // danh sách tất cả nhân viên để chọn
        public List<PhanCongItemVM> Items { get; set; } = new();
    }
}
