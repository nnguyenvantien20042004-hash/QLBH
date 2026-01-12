using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBH.Models;
using QLBH.ViewModels;
using System;
using System.Linq;
using System.IO;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme")]
    public class TonKhoController : Controller
    {
        private readonly TPTshop2025Context _context;

        public TonKhoController(TPTshop2025Context context)
        {
            _context = context;
        }

        // ===================== INDEX ==========================
        public IActionResult Index()
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            DateOnly tomorrow = today.AddDays(1);

            var items = _context.HangHoas
                .Include(h => h.MaLoaiNavigation)
                .Include(h => h.MaNccNavigation)
                .Where(h =>
                    h.SoLuong > 0 &&
                    h.NgayHetHan != null &&
                    h.NgayHetHan <= tomorrow &&
                    h.NgayHetHan >= today
                )
                .OrderBy(h => h.NgayHetHan)
                .ToList();

            return View(items);
        }

        // ===================== CREATE ==========================
        public IActionResult Create()
        {
            LoadDropdown();
            return View(new HangHoaAdminVM());
        }

        [HttpPost]
        public IActionResult Create(HangHoaAdminVM model)
        {
            if (!ModelState.IsValid)
            {
                LoadDropdown();
                return View(model);
            }

            var hh = new HangHoa
            {
                TenHh = model.TenHh,
                TenAlias = model.TenAlias,
                MaLoai = model.MaLoai,
                MoTaDonVi = model.MoTaDonVi,
                DonGia = model.DonGia,
                NgaySx = model.NgaySx,
                NgayHetHan = model.NgayHetHan,
                SoLuong = model.SoLuong,
                GiamGia = model.GiamGia,
                SoLanXem = model.SoLanXem,
                MoTa = model.MoTa,
                MaNcc = model.MaNcc
            };

            if (model.HinhUpload != null)
            {
                string fileName = Guid.NewGuid() + Path.GetExtension(model.HinhUpload.FileName);
                var path = Path.Combine("wwwroot/images/hanghoa", fileName);

                using (var stream = System.IO.File.Create(path))
                    model.HinhUpload.CopyTo(stream);

                hh.Hinh = fileName;
            }

            _context.HangHoas.Add(hh);
            _context.SaveChanges();

            TempData["msg"] = "Thêm sản phẩm thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ===================== EDIT ==========================
        public IActionResult Edit(int id)
        {
            var hh = _context.HangHoas.Find(id);
            if (hh == null) return NotFound();

            var vm = new HangHoaAdminVM
            {
                MaHh = hh.MaHh,
                TenHh = hh.TenHh,
                TenAlias = hh.TenAlias,
                MaLoai = hh.MaLoai,
                MoTaDonVi = hh.MoTaDonVi,
                DonGia = hh.DonGia,
                NgaySx = hh.NgaySx,
                NgayHetHan = hh.NgayHetHan,
                SoLuong = hh.SoLuong,
                HinhCu = hh.Hinh,
                GiamGia = hh.GiamGia,
                SoLanXem = hh.SoLanXem,
                MoTa = hh.MoTa,
                MaNcc = hh.MaNcc
            };

            LoadDropdown();
            return View(vm);
        }

        [HttpPost]
        public IActionResult Edit(int id, HangHoaAdminVM model)
        {
            var hh = _context.HangHoas.Find(id);
            if (hh == null) return NotFound();

            if (!ModelState.IsValid)
            {
                LoadDropdown();
                return View(model);
            }

            hh.TenHh = model.TenHh;
            hh.TenAlias = model.TenAlias;
            hh.MaLoai = model.MaLoai;
            hh.MoTaDonVi = model.MoTaDonVi;
            hh.DonGia = model.DonGia;
            hh.NgaySx = model.NgaySx;
            hh.NgayHetHan = model.NgayHetHan;
            hh.SoLuong = model.SoLuong;
            hh.GiamGia = model.GiamGia;
            hh.SoLanXem = model.SoLanXem;
            hh.MoTa = model.MoTa;
            hh.MaNcc = model.MaNcc;

            if (model.HinhUpload != null)
            {
                string fileName = Guid.NewGuid() + Path.GetExtension(model.HinhUpload.FileName);
                var path = Path.Combine("wwwroot/images/hanghoa", fileName);

                using (var stream = System.IO.File.Create(path))
                    model.HinhUpload.CopyTo(stream);

                hh.Hinh = fileName;
            }

            _context.SaveChanges();

            TempData["msg"] = "Cập nhật thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ===================== DELETE ==========================
        public IActionResult Delete(int id)
        {
            var hh = _context.HangHoas
                .Include(h => h.MaLoaiNavigation)
                .Include(h => h.MaNccNavigation)
                .FirstOrDefault(h => h.MaHh == id);

            if (hh == null) return NotFound();

            return View(hh);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            var hh = _context.HangHoas.Find(id);
            if (hh == null) return NotFound();

            _context.HangHoas.Remove(hh);
            _context.SaveChanges();

            TempData["msg"] = "Xóa sản phẩm thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ===================== HELPER ==========================
        private void LoadDropdown()
        {
            ViewBag.MaLoai = new SelectList(_context.Loais, "MaLoai", "TenLoai");
            ViewBag.MaNcc = new SelectList(_context.NhaCungCaps, "MaNcc", "TenCongTy");
        }
        // ===================== GIẢM GIÁ NHANH ==========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult GiamGiaNhanh(int id, double percent = 30)
        {
            var hh = _context.HangHoas.Find(id);
            if (hh == null) return NotFound();

            if (percent < 0) percent = 0;
            if (percent > 100) percent = 100;

            // Giảm THÊM percent %, không vượt quá 100%
            var newDiscount = hh.GiamGia + percent;
            if (newDiscount > 100) newDiscount = 100;

            hh.GiamGia = newDiscount;
            _context.SaveChanges();

            TempData["msg"] = $"Đã giảm thêm {percent}% (tổng giảm: {newDiscount}%) cho '{hh.TenHh}'";
            return RedirectToAction(nameof(Index));
        }

    }
}
