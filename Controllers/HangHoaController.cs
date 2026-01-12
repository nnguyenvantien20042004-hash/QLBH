using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH.Models;
using QLBH.ViewModels;
using System;
using System.Linq;
using System.Collections.Generic;

namespace QLBH.Controllers
{
    public class HangHoaController : Controller
    {
        private readonly TPTshop2025Context db;

        public HangHoaController(TPTshop2025Context context)
        {
            db = context;
        }

        // ===============================
        // HELPER
        // ===============================
        private string FixImg(string? h)
        {
            if (string.IsNullOrWhiteSpace(h)) return "/images/no-image.png";
            h = h.Trim().Replace("\\", "/");

            if (h.StartsWith("http", StringComparison.OrdinalIgnoreCase) || h.StartsWith("/"))
                return h;

            if (h.StartsWith("images/", StringComparison.OrdinalIgnoreCase))
                return "/" + h;

            if (h.StartsWith("hanghoa/", StringComparison.OrdinalIgnoreCase))
                return "/images/" + h;

            return "/images/hanghoa/" + h;
        }

        private static decimal ClampPercent(decimal p)
        {
            if (p < 0) return 0;
            if (p > 100) return 100;
            return p;
        }

        // ===============================
        // DANH SÁCH SẢN PHẨM
        // ===============================
        public IActionResult Index(
            int? maloai,
            string? search,
            string? sort,
            int? max,
            int page = 1,
            int pageSize = 9)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            var query = db.HangHoas
                .Include(h => h.MaLoaiNavigation)
                .Where(h => h.SoLuong > 0 &&
                            (h.NgayHetHan == null || h.NgayHetHan >= today))
                .AsQueryable();

            if (maloai.HasValue)
                query = query.Where(h => h.MaLoai == maloai.Value);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(h => h.TenHh.Contains(search));
            }

            if (max.HasValue && max.Value > 0)
                query = query.Where(h => h.DonGia <= max.Value);

            switch (sort)
            {
                case "price_asc": query = query.OrderBy(h => h.DonGia); break;
                case "price_desc": query = query.OrderByDescending(h => h.DonGia); break;
                case "name": query = query.OrderBy(h => h.TenHh); break;
                default: query = query.OrderBy(h => h.MaHh); break;
            }

            if (page < 1) page = 1;

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (totalPages == 0) totalPages = 1;
            if (page > totalPages) page = totalPages;

            ViewBag.TotalItems = totalItems;

            var raw = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new
                {
                    p.MaHh,
                    p.TenHh,
                    p.DonGia,
                    p.GiamGia,
                    p.Hinh,
                    p.MoTa,
                    TenLoai = p.MaLoaiNavigation.TenLoai
                })
                .ToList();

            var hangHoas = raw.Select(p =>
            {
                var donGia = (decimal)p.DonGia;
                var giamPt = ClampPercent((decimal)p.GiamGia);
                var giaSau = donGia * (1 - giamPt / 100m);
                if (giaSau < 0) giaSau = 0;

                return new HangHoaVM
                {
                    MaHh = p.MaHh,
                    TenHh = p.TenHh,
                    DonGia = donGia,
                    GiamGiaPhanTram = giamPt,
                    GiaSauGiam = giaSau,
                    Hinh = FixImg(p.Hinh),
                    MoTaNgan = p.MoTa ?? "",
                    TenLoai = p.TenLoai
                };
            }).ToList();

            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.CurrentSort = sort;
            ViewBag.CurrentSearch = search;
            ViewBag.CurrentMax = max;
            ViewBag.CurrentMaLoai = maloai;

            return View(hangHoas);
        }

        // ===============================
        // CHI TIẾT SẢN PHẨM + ĐÁNH GIÁ
        // ===============================
        public IActionResult Detail(int id)
        {
            var data = db.HangHoas
                .Include(p => p.MaLoaiNavigation)
                .SingleOrDefault(p => p.MaHh == id);

            if (data == null)
            {
                TempData["Message"] = $"Không thấy sản phẩm có mã {id}";
                return Redirect("/404");
            }

            var donGia = (decimal)data.DonGia;
            var giamPt = ClampPercent((decimal)data.GiamGia);
            var giaSau = donGia * (1 - giamPt / 100m);
            if (giaSau < 0) giaSau = 0;

            // ===== ĐÁNH GIÁ THEO SẢN PHẨM (⭐ CAO → THẤP) =====
            var danhGia = db.DanhGia
                .Where(x => x.MaHh == id)
                .OrderByDescending(x => x.SoSao)
                .ThenByDescending(x => x.NgayDanhGia)
                .ToList();

            ViewBag.DanhGia = danhGia;
            ViewBag.SoLuotDanhGia = danhGia.Count;

            // ===== TÍNH TRUNG BÌNH SAO =====
            decimal diemTb = 0;
            if (danhGia.Any())
            {
                diemTb = Math.Round(
                    (decimal)danhGia.Average(x => x.SoSao),
                    1
                );
            }

            var result = new ChiTietHangHoaVM
            {
                MaHh = data.MaHh,
                TenHh = data.TenHh,

                DonGia = donGia,
                GiamGiaPhanTram = giamPt,
                GiaSauGiam = giaSau,

                ChiTiet = data.MoTa ?? string.Empty,
                Hinh = FixImg(data.Hinh),
                MoTaNgan = data.MoTaDonVi ?? string.Empty,
                TenLoai = data.MaLoaiNavigation.TenLoai,
                SoLuongTon = data.SoLuong,

                // ⭐ SAO TRUNG BÌNH CHUẨN
                DiemDanhGia = diemTb
            };

            return View(result);
        }
    }
}
