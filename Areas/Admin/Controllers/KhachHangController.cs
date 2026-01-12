using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLBH.Models;
using System.Linq;
using System.Security.Claims;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme")]
    public class KhachHangController : Controller
    {
        private readonly TPTshop2025Context _context;

        public KhachHangController(TPTshop2025Context ctx)
        {
            _context = ctx;
        }

        // ========== INDEX + SEARCH + PAGING ==========
        public IActionResult Index(string search, int page = 1, int pageSize = 10)
        {
            // kiểm tra quyền Xem
            if (!HasPermission("Xem"))
                return Forbid();

            var query = _context.KhachHangs.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(k =>
                    k.MaKh.Contains(search) ||
                    k.HoTen.Contains(search) ||
                    k.Email.Contains(search) ||
                    k.DienThoai.Contains(search));
            }

            int totalItems = query.Count();
            int totalPages = (int)System.Math.Ceiling(totalItems / (double)pageSize);

            var items = query
                .OrderByDescending(k => k.MaKh)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.Search = search;

            // quyền cho view ẩn/hiện nút
            ViewBag.CanEdit = HasPermission("Sua");
            ViewBag.CanDelete = HasPermission("Xoa");

            return View(items);
        }

        // ========== DETAILS ==========
        public IActionResult Details(string id)
        {
            if (!HasPermission("Xem"))
                return Forbid();

            if (id == null) return NotFound();

            var kh = _context.KhachHangs.FirstOrDefault(k => k.MaKh == id);
            if (kh == null) return NotFound();

            return View(kh);
        }

        // ========== EDIT ==========
        public IActionResult Edit(string id)
        {
            if (!HasPermission("Sua"))
                return Forbid();

            if (id == null) return NotFound();
            var kh = _context.KhachHangs.FirstOrDefault(k => k.MaKh == id);
            if (kh == null) return NotFound();
            return View(kh);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(string id, KhachHang model)
        {
            if (!HasPermission("Sua"))
                return Forbid();

            if (id != model.MaKh) return NotFound();

            var kh = _context.KhachHangs.FirstOrDefault(k => k.MaKh == id);
            if (kh == null) return NotFound();

            if (!ModelState.IsValid)
                return View(model);

            kh.HoTen = model.HoTen;
            kh.GioiTinh = model.GioiTinh;
            kh.NgaySinh = model.NgaySinh;
            kh.DiaChi = model.DiaChi;
            kh.Email = model.Email;
            kh.DienThoai = model.DienThoai;

            _context.SaveChanges();

            TempData["msg"] = "Cập nhật khách hàng thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ========== DELETE ==========
        public IActionResult Delete(string id)
        {
            if (!HasPermission("Xoa"))
                return Forbid();

            if (id == null) return NotFound();

            var kh = _context.KhachHangs.FirstOrDefault(k => k.MaKh == id);
            if (kh == null) return NotFound();

            return View(kh);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(string id)
        {
            if (!HasPermission("Xoa"))
                return Forbid();

            var kh = _context.KhachHangs.FirstOrDefault(k => k.MaKh == id);
            if (kh == null) return NotFound();

            _context.KhachHangs.Remove(kh);
            _context.SaveChanges();

            TempData["msg"] = "Xóa khách hàng thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ========== CHECK PERMISSION ==========
        private bool HasPermission(string action)
        {
            // lấy mã phòng ban từ claim
            var maPb = User.FindFirst("MaPb")?.Value;
            if (string.IsNullOrEmpty(maPb)) return false;

            // QL luôn full quyền
            if (maPb == "QL") return true;

            // Tên trang trong DB, sửa theo đúng giá trị trong bảng TrangWeb của em nếu khác
            var trang = _context.TrangWebs.FirstOrDefault(t => t.TenTrang == "Quản lý khách hàng");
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
