using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QLBH.Models;
using QLBH.ViewModels.Admin;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme", Roles = "QL")] // chỉ quản lý được vào
    public class NhanVienController : Controller
    {
        private readonly TPTshop2025Context _context;

        public NhanVienController(TPTshop2025Context context)
        {
            _context = context;
        }

        // GET: /Admin/NhanVien
        public IActionResult Index()
        {
            // lấy dữ liệu ra memory cho dễ xử lý
            var nvs = _context.NhanViens.ToList();
            var pcs = _context.PhanCongs
                .Where(p => p.HieuLuc == true || p.HieuLuc == null)
                .ToList();
            var pbs = _context.PhongBans.ToList();

            var list = new List<NhanVienAdminItemVM>();

            foreach (var nv in nvs)
            {
                // phân công hiện tại (nếu có) – lấy bản mới nhất
                var pc = pcs
                    .Where(p => p.MaNv == nv.MaNv)
                    .OrderByDescending(p => p.NgayPc ?? DateTime.MinValue)
                    .FirstOrDefault();

                var pb = pc != null ? pbs.FirstOrDefault(x => x.MaPb == pc.MaPb) : null;

                list.Add(new NhanVienAdminItemVM
                {
                    MaNv = nv.MaNv,
                    HoTen = nv.HoTen,
                    Email = nv.Email,
                    MaPb = pb?.MaPb,
                    TenPb = pb?.TenPb ?? "Chưa phân công",
                    TrangThai = nv.TrangThai
                });
            }

            return View(list);
        }
        public IActionResult Approve(string id)
        {
            var nv = _context.NhanViens.FirstOrDefault(x => x.MaNv == id);
            if (nv == null) return NotFound();

            // đổi trạng thái
            nv.TrangThai = 1;

            // mặc định sau khi duyệt => phòng ban BH (hoặc để QL chọn)
            var pc = new PhanCong
            {
                MaNv = nv.MaNv,
                MaPb = "BH",     // hoặc để QL chọn khi sửa – tùy em
                NgayPc = DateTime.Now,
                HieuLuc = true
            };
            _context.PhanCongs.Add(pc);

            _context.SaveChanges();

            TempData["Success"] = $"Duyệt tài khoản {nv.HoTen} thành công.";
            return RedirectToAction("Index");
        }
        public IActionResult Lock(string id)
        {
            var nv = _context.NhanViens.FirstOrDefault(x => x.MaNv == id);
            if (nv == null) return NotFound();

            nv.TrangThai = 2;
            _context.SaveChanges();

            TempData["Success"] = "Đã khóa tài khoản.";
            return RedirectToAction(nameof(Index));
        }
        public IActionResult Unlock(string id)
        {
            var nv = _context.NhanViens.FirstOrDefault(x => x.MaNv == id);
            if (nv == null) return NotFound();

            nv.TrangThai = 1;
            _context.SaveChanges();

            TempData["Success"] = "Đã mở khóa tài khoản.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/NhanVien/Create
        [HttpGet]
        public IActionResult Create()
        {
            var vm = new NhanVienAdminEditVM();
            LoadPhongBan(vm);
            return View(vm);
        }

        // POST: /Admin/NhanVien/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(NhanVienAdminEditVM model)
        {
            if (!ModelState.IsValid)
            {
                LoadPhongBan(model);
                return View(model);
            }

            // kiểm tra trùng mã NV
            if (_context.NhanViens.Any(x => x.MaNv == model.MaNv))
            {
                ModelState.AddModelError(nameof(model.MaNv), "Mã nhân viên đã tồn tại.");
                LoadPhongBan(model);
                return View(model);
            }

            var nv = new NhanVien
            {
                MaNv = model.MaNv,
                HoTen = model.HoTen,
                Email = model.Email,
                MatKhau = model.MatKhau
            };

            _context.NhanViens.Add(nv);

            // nếu chọn phòng ban thì tạo luôn PhanCong
            if (!string.IsNullOrEmpty(model.MaPb))
            {
                var pc = new PhanCong
                {
                    MaNv = nv.MaNv,
                    MaPb = model.MaPb,
                    NgayPc = DateTime.Now,
                    HieuLuc = true
                };
                _context.PhanCongs.Add(pc);
            }

            _context.SaveChanges();
            TempData["Success"] = "Thêm nhân viên thành công.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/NhanVien/Edit/NVQL
        [HttpGet]
        public IActionResult Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var nv = _context.NhanViens.FirstOrDefault(x => x.MaNv == id);
            if (nv == null) return NotFound();

            var pc = _context.PhanCongs
                .Where(p => p.MaNv == id && (p.HieuLuc == true || p.HieuLuc == null))
                .OrderByDescending(p => p.NgayPc ?? DateTime.MinValue)
                .FirstOrDefault();

            var vm = new NhanVienAdminEditVM
            {
                MaNv = nv.MaNv,
                HoTen = nv.HoTen,
                Email = nv.Email,
                MatKhau = nv.MatKhau,
                MaPb = pc?.MaPb
            };

            LoadPhongBan(vm);

            return View(vm);
        }

        // POST: /Admin/NhanVien/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(NhanVienAdminEditVM model)
        {
            if (!ModelState.IsValid)
            {
                LoadPhongBan(model);
                return View(model);
            }

            var nv = _context.NhanViens.FirstOrDefault(x => x.MaNv == model.MaNv);
            if (nv == null) return NotFound();

            nv.HoTen = model.HoTen;
            nv.Email = model.Email;
            nv.MatKhau = model.MatKhau;

            // xử lý phân công: disable cũ, tạo mới
            var pcs = _context.PhanCongs.Where(p => p.MaNv == model.MaNv).ToList();
            foreach (var pc in pcs)
            {
                pc.HieuLuc = false;
            }

            if (!string.IsNullOrEmpty(model.MaPb))
            {
                var pcNew = new PhanCong
                {
                    MaNv = model.MaNv,
                    MaPb = model.MaPb,
                    NgayPc = DateTime.Now,
                    HieuLuc = true
                };
                _context.PhanCongs.Add(pcNew);
            }

            _context.SaveChanges();
            TempData["Success"] = "Cập nhật nhân viên thành công.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/NhanVien/Delete/NVQL
        [HttpGet]
        public IActionResult Delete(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var nv = _context.NhanViens.FirstOrDefault(x => x.MaNv == id);
            if (nv == null) return NotFound();

            return View(nv);
        }

        // POST: /Admin/NhanVien/DeleteConfirmed
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(string maNv)
        {
            var nv = _context.NhanViens.FirstOrDefault(x => x.MaNv == maNv);
            if (nv == null) return NotFound();

            // xóa phân công trước
            var pcs = _context.PhanCongs.Where(p => p.MaNv == maNv).ToList();
            _context.PhanCongs.RemoveRange(pcs);

            _context.NhanViens.Remove(nv);
            _context.SaveChanges();

            TempData["Success"] = "Xóa nhân viên thành công.";
            return RedirectToAction(nameof(Index));
        }

        // ========== helper ==========
        private void LoadPhongBan(NhanVienAdminEditVM vm)
        {
            var pbs = _context.PhongBans
                .OrderBy(p => p.MaPb)
                .ToList();

            vm.PhongBans = pbs.Select(p => new SelectListItem
            {
                Value = p.MaPb,
                Text = $"{p.MaPb} - {p.TenPb}",
                Selected = p.MaPb == vm.MaPb
            }).ToList();
        }
    }
}
