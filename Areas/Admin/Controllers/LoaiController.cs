using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH.Models;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme")]
    public class LoaiController : Controller
    {
        private readonly TPTshop2025Context _context;
        private readonly IWebHostEnvironment _env;

        public LoaiController(TPTshop2025Context ctx, IWebHostEnvironment env)
        {
            _context = ctx;
            _env = env;
        }

        // ==================== INDEX + SEARCH + PAGING ====================
        public IActionResult Index(string search, int page = 1, int pageSize = 10)
        {
            // chỉ được xem nếu có quyền Xem
            if (!HasPermission("Xem"))
                return Forbid();

            var query = _context.Loais.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(l => l.TenLoai.Contains(search));
            }

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            var items = query.OrderBy(l => l.MaLoai)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize)
                             .ToList();

            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.Search = search;

            // quyền để view biết có hiển thị nút không
            ViewBag.CanCreate = HasPermission("Them");
            ViewBag.CanEdit = HasPermission("Sua");
            ViewBag.CanDelete = HasPermission("Xoa");

            return View(items);
        }

        // ==================== CREATE ====================
        public IActionResult Create()
        {
            if (!HasPermission("Them"))
                return Forbid();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Loai model, IFormFile? HinhUpload)
        {
            if (!HasPermission("Them"))
                return Forbid();

            if (!ModelState.IsValid)
                return View(model);

            if (HinhUpload != null)
            {
                model.Hinh = SaveImage(HinhUpload);
            }

            _context.Loais.Add(model);
            _context.SaveChanges();

            TempData["msg"] = "Thêm loại thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ==================== EDIT ====================
        public IActionResult Edit(int id)
        {
            if (!HasPermission("Sua"))
                return Forbid();

            var loai = _context.Loais.Find(id);
            if (loai == null) return NotFound();
            return View(loai);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Loai model, IFormFile? HinhUpload)
        {
            if (!HasPermission("Sua"))
                return Forbid();

            var loai = _context.Loais.Find(id);
            if (loai == null) return NotFound();

            loai.TenLoai = model.TenLoai;
            loai.MoTa = model.MoTa;

            if (HinhUpload != null)
            {
                loai.Hinh = SaveImage(HinhUpload);
            }

            _context.SaveChanges();

            TempData["msg"] = "Cập nhật loại thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ==================== DELETE ====================
        public IActionResult Delete(int id)
        {
            if (!HasPermission("Xoa"))
                return Forbid();

            var loai = _context.Loais.Find(id);
            if (loai == null) return NotFound();
            return View(loai);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            if (!HasPermission("Xoa"))
                return Forbid();

            var loai = _context.Loais.Find(id);
            if (loai == null) return NotFound();

            _context.Loais.Remove(loai);
            _context.SaveChanges();

            TempData["msg"] = "Xóa loại thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ==================== SAVE IMAGE ====================
        private string SaveImage(IFormFile file)
        {
            var folder = Path.Combine(_env.WebRootPath, "images", "loai");
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            var name = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            var path = Path.Combine(folder, name);

            using (var stream = new FileStream(path, FileMode.Create))
                file.CopyTo(stream);

            return name;
        }

        // ==================== CHECK PERMISSION ====================
        private bool HasPermission(string action)
        {
            // lấy mã phòng ban từ claim
            var maPb = User.FindFirst("MaPb")?.Value;
            if (string.IsNullOrEmpty(maPb)) return false;

            // Quản lý luôn full quyền
            if (maPb == "QL") return true;

            // Tên trang trong bảng TrangWeb của em: "Quản lý loại hàng"
            var trang = _context.TrangWebs
                .FirstOrDefault(t => t.TenTrang == "Quản lý loại hàng");

            if (trang == null) return false;

            var pq = _context.PhanQuyens
                .FirstOrDefault(p => p.MaPb == maPb && p.MaTrang == trang.MaTrang);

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
