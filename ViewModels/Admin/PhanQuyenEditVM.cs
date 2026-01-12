using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QLBH.ViewModels.Admin
{
    public class PhanQuyenEditVM
    {
        public string MaPb { get; set; }      // phòng ban đang chỉnh
        public string TenPb { get; set; }

        public List<SelectListItem> PhongBans { get; set; } = new();

        public List<PhanQuyenItemVM> Items { get; set; } = new();
    }
}
