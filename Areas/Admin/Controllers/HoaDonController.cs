using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH.Models;
using System;
using System.Linq;
using System.Globalization;
using System.Text;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme")]
    public class HoaDonController : Controller
    {
        private readonly TPTshop2025Context _context;

        private const string STOCK_FLAG = "[TRU_KHO]";

        public HoaDonController(TPTshop2025Context ctx)
        {
            _context = ctx;
        }

        // ================== STOCK HELPERS ==================
        private bool IsStockDeducted(HoaDon hd)
            => !string.IsNullOrEmpty(hd.GhiChu)
               && hd.GhiChu.Contains(STOCK_FLAG, StringComparison.OrdinalIgnoreCase);

        private void MarkStockDeducted(HoaDon hd)
        {
            if (IsStockDeducted(hd)) return;

            hd.GhiChu = string.IsNullOrWhiteSpace(hd.GhiChu)
                ? STOCK_FLAG
                : (hd.GhiChu.Trim() + " | " + STOCK_FLAG);
        }

        private void RemoveStockFlag(HoaDon hd)
        {
            if (string.IsNullOrEmpty(hd.GhiChu)) return;

            hd.GhiChu = hd.GhiChu
                .Replace(STOCK_FLAG, "", StringComparison.OrdinalIgnoreCase)
                .Replace("||", "|")
                .Replace("| |", "|")
                .Trim(' ', '|');
        }

        private void LoadDetailsIfNeeded(HoaDon hd)
        {
            // đảm bảo ChiTietHds có
            _context.Entry(hd).Collection(x => x.ChiTietHds).Load();
        }

        private void EnsureStockDeducted(HoaDon hd)
        {
            // RULE cậu: 0 hoặc 1 mới trừ kho
            if (!(hd.MaTrangThai == 0 || hd.MaTrangThai == 1)) return;

            if (IsStockDeducted(hd)) return;

            LoadDetailsIfNeeded(hd);

            foreach (var ct in hd.ChiTietHds)
            {
                if (ct.SoLuong <= 0) continue;

                var hh = _context.HangHoas.FirstOrDefault(x => x.MaHh == ct.MaHh);
                if (hh == null) continue;

                int soLuongMua = ct.SoLuong;
                int tonKho = hh.SoLuong;

                if (tonKho < soLuongMua)
                    throw new InvalidOperationException(
                        $"Không đủ tồn kho cho [{hh.TenHh}] (còn {tonKho}, cần {soLuongMua}).");

                hh.SoLuong = tonKho - soLuongMua;
            }

            MarkStockDeducted(hd);
        }

        private void RestoreStockIfDeducted(HoaDon hd)
        {
            if (!IsStockDeducted(hd)) return;

            LoadDetailsIfNeeded(hd);

            foreach (var ct in hd.ChiTietHds)
            {
                if (ct.SoLuong <= 0) continue;

                var hh = _context.HangHoas.FirstOrDefault(x => x.MaHh == ct.MaHh);
                if (hh != null) hh.SoLuong += ct.SoLuong;
            }

            RemoveStockFlag(hd);
        }

        // ================== MONEY HELPERS ==================

        // bỏ dấu để match chắc chắn
        private static string RemoveDiacritics(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var normalized = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();

            foreach (var ch in normalized)
            {
                var uc = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (uc != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        // ✅ Dương khi trạng thái “đã thu tiền / hoàn tất”
        // (không phụ thuộc mã 1/4 nữa, vì DB của cậu có thể khác)
        private bool IsPositiveStatus(int maTrangThai)
        {
            var ten = _context.TrangThais
                .AsNoTracking()
                .Where(t => t.MaTrangThai == maTrangThai)
                .Select(t => t.TenTrangThai)
                .FirstOrDefault() ?? "";

            var key = RemoveDiacritics(ten).ToLowerInvariant();

            return key.Contains("thanh toan")
                || key.Contains("da thanh toan")
                || key.Contains("nhan hang")
                || key.Contains("hoan tat")
                || key.Contains("thanh cong");
        }

        // giamgia có thể là:
        // - 0..1 (0.1)
        // - 1..100 (10)
        // - >100 (tiền/sp)
        private decimal CalcLineTotalAbs(ChiTietHd ct)
        {
            decimal donGia = Convert.ToDecimal(ct.DonGia);
            int soLuong = ct.SoLuong < 0 ? 0 : ct.SoLuong;
            decimal giam = Convert.ToDecimal(ct.GiamGia);

            if (soLuong == 0) return 0m;

            decimal line;
            if (giam <= 0)
            {
                line = donGia * soLuong;
            }
            else if (giam > 0 && giam < 1)
            {
                line = donGia * soLuong * (1m - giam);
            }
            else if (giam >= 1 && giam <= 100)
            {
                line = donGia * soLuong * (1m - (giam / 100m));
            }
            else
            {
                line = (donGia - giam) * soLuong;
            }

            if (line < 0) line = 0;
            return line;
        }

        private decimal ComputeOrderTotalAbs(HoaDon hd)
        {
            LoadDetailsIfNeeded(hd);

            decimal items = 0m;
            foreach (var ct in hd.ChiTietHds)
                items += CalcLineTotalAbs(ct);

            decimal ship = Convert.ToDecimal(hd.PhiVanChuyen);
            var total = items + ship;

            if (total < 0) total = 0;
            return total;
        }

        // ✅ LUÔN tính lại tổng rồi set dấu theo trạng thái (fix triệt để)
        private void EnsureMoneyByStatus(HoaDon hd)
        {
            var abs = ComputeOrderTotalAbs(hd);
            hd.TongTien = IsPositiveStatus(hd.MaTrangThai) ? abs : -abs;

            // ép EF hiểu là có đổi (phòng trường hợp mapping weird)
            _context.Entry(hd).Property(x => x.TongTien).IsModified = true;
        }

        // ========== DANH SÁCH ĐƠN HÀNG ==========
        public IActionResult Index(string? search, int? maTrangThai, int page = 1, int pageSize = 10)
        {
            if (!HasPermission("Xem"))
                return Forbid();

            var query = _context.HoaDons
                .Include(h => h.MaKhNavigation)
                .Include(h => h.MaTrangThaiNavigation)
                .Include(h => h.ChiTietHds).ThenInclude(ct => ct.MaHhNavigation)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(h =>
                    h.MaHd.ToString().Contains(search) ||
                    h.MaKh.Contains(search) ||
                    h.MaKhNavigation.HoTen.Contains(search));
            }

            if (maTrangThai.HasValue)
                query = query.Where(h => h.MaTrangThai == maTrangThai.Value);

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages && totalPages > 0) page = totalPages;

            var items = query
                .OrderByDescending(h => h.NgayDat)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.Search = search;
            ViewBag.MaTrangThai = maTrangThai;

            ViewBag.TrangThaiAll = _context.TrangThais
                .OrderBy(t => t.MaTrangThai)
                .ToList();

            return View(items);
        }

        // ========== CHI TIẾT ==========
        public IActionResult Details(int id)
        {
            if (!HasPermission("Xem"))
                return Forbid();

            var hd = _context.HoaDons
                .Include(h => h.MaKhNavigation)
                .Include(h => h.MaTrangThaiNavigation)
                .Include(h => h.ChiTietHds).ThenInclude(ct => ct.MaHhNavigation)
                .FirstOrDefault(h => h.MaHd == id);

            if (hd == null) return NotFound();
            return View(hd);
        }

        // ========== EDIT ==========
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!HasPermission("Sua"))
                return Forbid();

            var hd = _context.HoaDons
                .Include(h => h.MaKhNavigation)
                .Include(h => h.MaTrangThaiNavigation)
                .FirstOrDefault(h => h.MaHd == id);

            if (hd == null) return NotFound();

            ViewBag.TrangThaiAll = _context.TrangThais.OrderBy(t => t.MaTrangThai).ToList();
            return View(hd);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, HoaDon model)
        {
            if (!HasPermission("Sua"))
                return Forbid();

            var hd = _context.HoaDons
                .Include(x => x.ChiTietHds)
                .FirstOrDefault(h => h.MaHd == id);

            if (hd == null) return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.TrangThaiAll = _context.TrangThais.OrderBy(t => t.MaTrangThai).ToList();
                return View(model);
            }

            using var tx = _context.Database.BeginTransaction();
            try
            {
                bool wasDeducted = IsStockDeducted(hd);

                hd.HoTen = model.HoTen;
                hd.DiaChi = model.DiaChi;
                hd.CachThanhToan = model.CachThanhToan;
                hd.CachVanChuyen = model.CachVanChuyen;
                hd.PhiVanChuyen = model.PhiVanChuyen;
                hd.GhiChu = model.GhiChu;

                hd.MaTrangThai = model.MaTrangThai;

                // ===== KHO =====
                if (hd.MaTrangThai == 0 || hd.MaTrangThai == 1)
                    EnsureStockDeducted(hd);
                else if (hd.MaTrangThai == -1)
                    RestoreStockIfDeducted(hd);
                else if (wasDeducted)
                    MarkStockDeducted(hd);

                // ===== TIỀN =====
                EnsureMoneyByStatus(hd);

                var maNv = User.FindFirst("MaNv")?.Value;
                if (!string.IsNullOrEmpty(maNv))
                    hd.MaNv = maNv;

                var tt = _context.TrangThais.FirstOrDefault(t => t.MaTrangThai == hd.MaTrangThai);
                if (tt != null &&
                    (tt.TenTrangThai.Contains("giao", StringComparison.OrdinalIgnoreCase)
                     || tt.TenTrangThai.Contains("hoàn tất", StringComparison.OrdinalIgnoreCase)))
                {
                    if (!hd.NgayGiao.HasValue)
                        hd.NgayGiao = DateTime.Now;
                }

                _context.SaveChanges();
                tx.Commit();

                TempData["Success"] = $"Đã cập nhật lại hóa đơn #{id}.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                tx.Rollback();
                TempData["msg"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ========== UPDATE STATUS (TỪ LIST) ==========
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStatus(int id, int maTrangThai)
        {
            if (!HasPermission("Sua"))
                return Forbid();

            var hd = _context.HoaDons
                .Include(h => h.ChiTietHds)
                .FirstOrDefault(h => h.MaHd == id);

            if (hd == null) return NotFound();

            using var tx = _context.Database.BeginTransaction();
            try
            {
                bool wasDeducted = IsStockDeducted(hd);

                hd.MaTrangThai = maTrangThai;

                // ===== KHO =====
                if (maTrangThai == 0 || maTrangThai == 1)
                    EnsureStockDeducted(hd);
                else if (maTrangThai == -1)
                    RestoreStockIfDeducted(hd);
                else if (wasDeducted)
                    MarkStockDeducted(hd);

                // ===== TIỀN =====
                EnsureMoneyByStatus(hd);

                _context.SaveChanges();
                tx.Commit();

                TempData["msg"] = $"Đã cập nhật trạng thái đơn #{id}.";
                return RedirectToAction(nameof(Index), new { page = 1 });
            }
            catch (Exception ex)
            {
                tx.Rollback();
                TempData["msg"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ========== CHECK PERMISSION ==========
        private bool HasPermission(string action)
        {
            var maPb = User.FindFirst("MaPb")?.Value;
            if (string.IsNullOrEmpty(maPb)) return false;

            if (maPb == "QL") return true;

            var trang = _context.TrangWebs.FirstOrDefault(t => t.TenTrang == "Quản lý Đơn hàng");
            if (trang == null) return false;

            var pq = _context.PhanQuyens.FirstOrDefault(p => p.MaPb == maPb && p.MaTrang == trang.MaTrang);
            if (pq == null) return false;

            return action switch
            {
                "Xem" => pq.Xem,
                "Them" => pq.Them,
                "Sua" => pq.Sua,
                "Xoa" => pq.Xoa,
                _ => false
            };
        }
    }
}
