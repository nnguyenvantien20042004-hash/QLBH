using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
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
    public class NhaCungCapController : Controller
    {
        private readonly TPTshop2025Context _context;
        private readonly IWebHostEnvironment _env;

        public NhaCungCapController(TPTshop2025Context ctx, IWebHostEnvironment env)
        {
            _context = ctx;
            _env = env;
        }

        // ============= INDEX + SEARCH + PAGING =============
        public IActionResult Index(string search, int page = 1, int pageSize = 10)
        {
            if (!HasPermission("Xem"))
                return Forbid();

            var query = _context.NhaCungCaps.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(n =>
                    n.MaNcc.Contains(search) ||
                    n.TenCongTy.Contains(search) ||
                    n.Email.Contains(search));
            }

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            var items = query
                .OrderBy(n => n.MaNcc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.Search = search;

            // quyền để view ẩn/hiện nút
            ViewBag.CanCreate = HasPermission("Them");
            ViewBag.CanEdit = HasPermission("Sua");
            ViewBag.CanDelete = HasPermission("Xoa");

            return View(items);
        }

        // ============= CREATE =============
        public IActionResult Create()
        {
            if (!HasPermission("Them"))
                return Forbid();

            return View(new NhaCungCap());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(NhaCungCap model, IFormFile? LogoUpload)
        {
            if (!HasPermission("Them"))
                return Forbid();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (LogoUpload != null && LogoUpload.Length > 0)
            {
                model.Logo = SaveLogo(LogoUpload);
            }

            _context.NhaCungCaps.Add(model);
            _context.SaveChanges();

            TempData["msg"] = "Thêm nhà cung cấp thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ============= EDIT =============
        public IActionResult Edit(string id)
        {
            if (!HasPermission("Sua"))
                return Forbid();

            if (id == null) return NotFound();

            var ncc = _context.NhaCungCaps.Find(id);
            if (ncc == null) return NotFound();

            return View(ncc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(string id, NhaCungCap model, IFormFile? LogoUpload)
        {
            if (!HasPermission("Sua"))
                return Forbid();

            if (id != model.MaNcc) return NotFound();

            var ncc = _context.NhaCungCaps.Find(id);
            if (ncc == null) return NotFound();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            ncc.TenCongTy = model.TenCongTy;
            ncc.NguoiLienLac = model.NguoiLienLac;
            ncc.Email = model.Email;
            ncc.DienThoai = model.DienThoai;
            ncc.DiaChi = model.DiaChi;
            ncc.MoTa = model.MoTa;

            if (LogoUpload != null && LogoUpload.Length > 0)
            {
                ncc.Logo = SaveLogo(LogoUpload);
            }

            _context.SaveChanges();

            TempData["msg"] = "Cập nhật nhà cung cấp thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ============= DELETE =============
        public IActionResult Delete(string id)
        {
            if (!HasPermission("Xoa"))
                return Forbid();

            if (id == null) return NotFound();

            var ncc = _context.NhaCungCaps.FirstOrDefault(n => n.MaNcc == id);
            if (ncc == null) return NotFound();

            return View(ncc);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(string id)
        {
            if (!HasPermission("Xoa"))
                return Forbid();

            var ncc = _context.NhaCungCaps.Find(id);
            if (ncc == null) return NotFound();

            _context.NhaCungCaps.Remove(ncc);
            _context.SaveChanges();

            TempData["msg"] = "Xóa nhà cung cấp thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ============= SAVE LOGO =============
        private string SaveLogo(IFormFile file)
        {
            var folder = Path.Combine(_env.WebRootPath, "images", "ncc");
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            var name = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            var path = Path.Combine(folder, name);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            return name;
        }

        // ============= CHECK PERMISSION =============
        private bool HasPermission(string action)
        {
            // lấy mã phòng ban từ claim
            var maPb = User.FindFirst("MaPb")?.Value;
            if (string.IsNullOrEmpty(maPb)) return false;

            // Quản lý luôn full quyền
            if (maPb == "QL") return true;

            // TenTrang trong bảng TrangWeb: "Quản lý nhà cung cấp"
            var trang = _context.TrangWebs
                .FirstOrDefault(t => t.TenTrang == "Quản lý nhà cung cấp");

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
