using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH.Models;
using QLBH.ViewModels;
using Microsoft.AspNetCore.Http;
using System;
using System.Linq;
using System.Globalization;
using System.Text;

namespace QLBH.Controllers
{
    public class DonHangController : Controller
    {
        private readonly TPTshop2025Context _db;

        public DonHangController(TPTshop2025Context db)
        {
            _db = db;
        }

        private string? GetMaKh()
            => HttpContext.Session.GetString("MaKh") ?? HttpContext.Session.GetString("MaKH");

        // Bỏ dấu để match theo tên trạng thái chắc chắn
        private static string RemoveDiacritics(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var normalized = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var ch in normalized)
            {
                var uc = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (uc != UnicodeCategory.NonSpacingMark) sb.Append(ch);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        // ✅ Rule cho phép đánh giá: chỉ khi đơn đã hoàn tất / nhận hàng / đã thanh toán
        // (cậu có thể chỉnh theo đúng mã trạng thái trong DB nếu muốn)
        private bool IsOrderEligibleToRate(HoaDon hd)
        {
            var ten = hd.MaTrangThaiNavigation?.TenTrangThai ?? "";
            var key = RemoveDiacritics(ten).ToLowerInvariant();

            return key.Contains("da thanh toan")
                || key.Contains("thanh toan")
                || key.Contains("nhan hang")
                || key.Contains("hoan tat")
                || key.Contains("thanh cong");
        }

        // ===============================
        // DANH SÁCH ĐƠN HÀNG
        // ===============================
        public IActionResult Index()
        {
            var maKh = GetMaKh();
            if (string.IsNullOrEmpty(maKh))
                return RedirectToAction("Login", "Account");

            var ds = _db.HoaDons
                .Where(h => h.MaKh == maKh)
                .Include(h => h.ChiTietHds)
                .Include(h => h.MaTrangThaiNavigation)
                .OrderByDescending(h => h.NgayDat)
                .Select(h => new DonHangVM
                {
                    MaHd = h.MaHd,
                    NgayDat = h.NgayDat,
                    TrangThai = h.MaTrangThaiNavigation != null ? h.MaTrangThaiNavigation.TenTrangThai : "Không rõ",
                    SoLuongSanPham = h.ChiTietHds.Sum(ct => ct.SoLuong),

                    // ✅ Lấy đúng TongTien (đã được set âm/dương theo rule)
                    // Nếu DonHangVM.TongTien là double:
                    TongTien = (double)(h.TongTien ?? 0m)
                })
                .ToList();

            return View(ds);
        }

        // ===============================
        // CHI TIẾT ĐƠN HÀNG
        // ===============================
        public IActionResult Details(int id)
        {
            var maKh = GetMaKh();
            if (string.IsNullOrEmpty(maKh))
                return RedirectToAction("Login", "Account");

            var hd = _db.HoaDons
                .Where(h => h.MaHd == id && h.MaKh == maKh)
                .Include(h => h.MaTrangThaiNavigation)
                .Include(h => h.ChiTietHds)
                    .ThenInclude(ct => ct.MaHhNavigation)
                .FirstOrDefault();

            if (hd == null) return NotFound();

            // ✅ để View biết có cho đánh giá không (ẩn/hiện form)
            ViewBag.CanRateOrder = IsOrderEligibleToRate(hd);

            // ===== ĐÁNH GIÁ THEO ĐƠN =====
            ViewBag.DanhGia = _db.DanhGia
                .Where(x => x.MaHd == id)
                .ToList();

            // ===== TRUNG BÌNH SAO THEO SẢN PHẨM =====
            ViewBag.TrungBinhSao = _db.DanhGia
                .GroupBy(x => x.MaHh)
                .Select(g => new
                {
                    MaHh = g.Key,
                    Avg = g.Average(x => x.SoSao)
                })
                .ToList();

            return View(hd);
        }

        // ===============================
        // ĐÁNH GIÁ SẢN PHẨM (CHỈ NGƯỜI ĐÃ MUA)
        // ===============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DanhGia(int maHd, int maHh, int soSao, string? noiDung)
        {
            var maKh = GetMaKh();
            if (string.IsNullOrEmpty(maKh))
                return RedirectToAction("Login", "Account");

            // 1) ✅ Đơn phải thuộc đúng khách
            var hd = _db.HoaDons
                .Include(h => h.MaTrangThaiNavigation)
                .Include(h => h.ChiTietHds)
                .FirstOrDefault(h => h.MaHd == maHd && h.MaKh == maKh);

            if (hd == null)
            {
                TempData["Error"] = "Bạn không có quyền đánh giá đơn hàng này.";
                return RedirectToAction("Index");
            }

            // 2) ✅ Sản phẩm phải nằm trong đơn
            bool hasProduct = hd.ChiTietHds.Any(ct => ct.MaHh == maHh);
            if (!hasProduct)
            {
                TempData["Error"] = "Sản phẩm này không thuộc đơn hàng của bạn.";
                return RedirectToAction("Details", new { id = maHd });
            }

            // 3) ✅ Chỉ cho đánh giá khi đơn đủ điều kiện (đã thanh toán/nhận hàng/hoàn tất)
            if (!IsOrderEligibleToRate(hd))
            {
                TempData["Error"] = "Chỉ có thể đánh giá khi đơn hàng đã hoàn tất/đã thanh toán.";
                return RedirectToAction("Details", new { id = maHd });
            }

            // 4) ❌ Không cho đánh giá lại
            bool daDanhGia = _db.DanhGia.Any(x => x.MaHd == maHd && x.MaHh == maHh);
            if (daDanhGia)
            {
                TempData["Error"] = "Sản phẩm này đã được đánh giá.";
                return RedirectToAction("Details", new { id = maHd });
            }

            // 5) Validate sao
            if (soSao < 1) soSao = 1;
            if (soSao > 5) soSao = 5;

            var dg = new DanhGium
            {
                MaHd = maHd,
                MaHh = maHh,
                SoSao = soSao,
                NoiDung = noiDung,
                NgayDanhGia = DateTime.Now
            };

            _db.DanhGia.Add(dg);
            _db.SaveChanges();

            TempData["Success"] = "Cảm ơn bạn đã đánh giá sản phẩm ⭐";
            return RedirectToAction("Details", new { id = maHd });
        }
    }
}
