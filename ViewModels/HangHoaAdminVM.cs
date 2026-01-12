using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using QLBH.Models;

namespace QLBH.ViewModels
{
    public class HangHoaAdminVM
    {
        public int MaHh { get; set; }

        // Tên hàng hóa
        [Required, StringLength(50)]
        [Display(Name = "Tên hàng hóa")]
        public string TenHh { get; set; } = string.Empty;

        // Alias dùng cho SEO
        [Display(Name = "Tên alias")]
        public string? TenAlias { get; set; }

        // Loại hàng (rau, củ, trái cây…)
        [Display(Name = "Loại hàng")]
        public int MaLoai { get; set; }

        // Mô tả đơn vị (kg, bó, túi 500g,…)
        [Display(Name = "Mô tả đơn vị")]
        public string? MoTaDonVi { get; set; }

        // Giá bán
        [Display(Name = "Đơn giá")]
        [Range(0, double.MaxValue)]
        public double? DonGia { get; set; }

        // Ảnh cũ hiển thị khi Edit
        [Display(Name = "Ảnh hiện tại")]
        public string? HinhCu { get; set; }

        // Ngày sản xuất / thu hoạch (DateOnly → đúng với DATE SQL)
        [Display(Name = "Ngày sản xuất / Thu hoạch")]
        public DateTime NgaySx { get; set; } = DateTime.Now;

        // Giảm giá
        [Display(Name = "Giảm giá (%)")]
        [Range(0, 100, ErrorMessage = "Giảm giá phải từ 0 đến 100%")]
        public double GiamGia { get; set; } = 0;


        // Số lần xem
        [Display(Name = "Số lần xem")]
        public int SoLanXem { get; set; } = 0;

        // Mô tả chi tiết
        [Display(Name = "Mô tả chi tiết")]
        public string? MoTa { get; set; }

        // Nhà cung cấp
        [Display(Name = "Nhà cung cấp")]
        public string MaNcc { get; set; } = string.Empty;

        // Upload hình mới
        [Display(Name = "Ảnh minh họa")]
        public IFormFile? HinhUpload { get; set; }

        // 🥬 Thuộc tính mới cho mô hình bán rau củ
        [Display(Name = "Ngày hết hạn")]
        public DateOnly? NgayHetHan { get; set; }

        [Display(Name = "Số lượng tồn kho")]
        [Range(0, int.MaxValue, ErrorMessage = "Số lượng phải >= 0")]
        public int SoLuong { get; set; } = 0;
    }

    public class HangHoaListVM
    {
        public IEnumerable<HangHoa> Items { get; set; } = new List<HangHoa>();
        public int Page { get; set; }
        public int TotalPages { get; set; }
    }
}
