using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH.Models;
using QLBH.ViewModels.Admin;
using System;
using System.Linq;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme", Roles = "QL")] // chỉ QL được vào trang quản lý phòng ban
    public class PhongBanController : Controller
    {
        private readonly TPTshop2025Context _context;

        public PhongBanController(TPTshop2025Context context)
        {
            _context = context;
        }

        // GET: /Admin/PhongBan
        public IActionResult Index()
        {
            var list = _context.PhongBans
                .OrderBy(p => p.MaPb)
                .Select(p => new PhongBanItemVM
                {
                    MaPb = p.MaPb,
                    TenPb = p.TenPb,
                    ThongTin = p.ThongTin
                })
                .ToList();

            return View(list);
        }

        // GET: Create
        public IActionResult Create()
        {
            return View(new PhongBanEditVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(PhongBanEditVM model)
        {
            if (!ModelState.IsValid) return View(model);

            // kiểm tra trùng MaPb
            if (_context.PhongBans.Any(x => x.MaPb == model.MaPb))
            {
                ModelState.AddModelError(nameof(model.MaPb), "Mã phòng ban đã tồn tại.");
                return View(model);
            }

            var pb = new PhongBan
            {
                MaPb = model.MaPb,
                TenPb = model.TenPb,
                ThongTin = model.ThongTin
            };

            _context.PhongBans.Add(pb);
            _context.SaveChanges();

            TempData["Success"] = "Thêm phòng ban thành công.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Edit
        public IActionResult Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var pb = _context.PhongBans.Find(id);
            if (pb == null) return NotFound();

            var vm = new PhongBanEditVM
            {
                MaPb = pb.MaPb,
                TenPb = pb.TenPb,
                ThongTin = pb.ThongTin
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(string id, PhongBanEditVM model)
        {
            if (id != model.MaPb) return NotFound();

            if (!ModelState.IsValid) return View(model);

            var pb = _context.PhongBans.Find(id);
            if (pb == null) return NotFound();

            pb.TenPb = model.TenPb;
            pb.ThongTin = model.ThongTin;

            _context.SaveChanges();

            TempData["Success"] = "Cập nhật phòng ban thành công.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Delete
        public IActionResult Delete(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var pb = _context.PhongBans.Find(id);
            if (pb == null) return NotFound();

            var vm = new PhongBanItemVM
            {
                MaPb = pb.MaPb,
                TenPb = pb.TenPb,
                ThongTin = pb.ThongTin
            };

            return View(vm);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(string id)
        {
            var pb = _context.PhongBans.Find(id);
            if (pb == null) return NotFound();

            // trước khi xóa, xóa phân công liên quan (nếu muốn)
            var pcs = _context.PhanCongs.Where(p => p.MaPb == id).ToList();
            if (pcs.Any())
            {
                _context.PhanCongs.RemoveRange(pcs);
            }

            _context.PhongBans.Remove(pb);
            _context.SaveChanges();

            TempData["Success"] = "Xóa phòng ban thành công.";
            return RedirectToAction(nameof(Index));
        }

        // ========== PHÂN CÔNG ==========
        // GET: /Admin/PhongBan/PhanCong?maPb=QL
        public IActionResult PhanCong(string maPb)
        {
            if (string.IsNullOrEmpty(maPb)) return RedirectToAction(nameof(Index));

            var pb = _context.PhongBans.Find(maPb);
            if (pb == null) return NotFound();

            // tất cả nhân viên
            var nvs = _context.NhanViens
                .OrderBy(n => n.MaNv)
                .ToList();

            // các phân công hiện có (mới nhất/hieuLuc) cho nhân viên
            var pcs = _context.PhanCongs
                .Where(p => p.HieuLuc == true)
                .GroupBy(p => p.MaNv)
                .Select(g => g.OrderByDescending(x => x.NgayPc).FirstOrDefault())
                .ToList();

            var vm = new PhanCongEditVM
            {
                MaPb = pb.MaPb,
                TenPb = pb.TenPb
            };

            foreach (var nv in nvs)
            {
                var assignedToThisPb = pcs.FirstOrDefault(x => x.MaNv == nv.MaNv && x.MaPb == maPb) != null;
                var lastPcForNv = _context.PhanCongs
                    .Where(p => p.MaNv == nv.MaNv)
                    .OrderByDescending(p => p.NgayPc)
                    .FirstOrDefault();

                vm.Items.Add(new PhanCongItemVM
                {
                    MaNv = nv.MaNv,
                    HoTen = nv.HoTen,
                    Assigned = assignedToThisPb,
                    NgayPc = assignedToThisPb ? lastPcForNv?.NgayPc ?? DateTime.Now : (DateTime?)null,
                    HieuLuc = assignedToThisPb
                });
            }

            return View(vm);
        }

        // POST: /Admin/PhongBan/PhanCong
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PhanCong(PhanCongEditVM model)
        {
            if (string.IsNullOrEmpty(model.MaPb)) return RedirectToAction(nameof(Index));

            var pb = _context.PhongBans.Find(model.MaPb);
            if (pb == null) return NotFound();

            // Xử lý từng nhân viên: nếu checkbox Assigned true -> tạo 1 PhanCong mới (và disable các PhanCong cũ nếu cần)
            // Nếu checkbox Assigned false và có PhanCong hiện tại -> chúng ta có thể set HieuLuc = false (hủy phân công)
            foreach (var item in model.Items)
            {
                var nvMa = item.MaNv;
                var lastPc = _context.PhanCongs
                    .Where(p => p.MaNv == nvMa && p.HieuLuc == true)
                    .OrderByDescending(p => p.NgayPc)
                    .FirstOrDefault();

                if (item.Assigned)
                {
                    // nếu nhân viên đã có phân công active chính xác phòng ban này thì update ngày/note nếu cần, bỏ qua
                    if (lastPc != null && lastPc.MaPb == model.MaPb)
                    {
                        // update ngày phân công nếu thay đổi
                        lastPc.NgayPc = item.NgayPc ?? DateTime.Now;
                        lastPc.HieuLuc = item.HieuLuc;
                        // giữ nguyên
                    }
                    else
                    {
                        // disable các phân công cũ (set HieuLuc=false)
                        if (lastPc != null)
                        {
                            lastPc.HieuLuc = false;
                        }

                        // tạo phân công mới active
                        var newPc = new PhanCong
                        {
                            MaNv = nvMa,
                            MaPb = model.MaPb,
                            NgayPc = item.NgayPc ?? DateTime.Now,
                            HieuLuc = item.HieuLuc
                        };
                        _context.PhanCongs.Add(newPc);
                    }
                }
                else
                {
                    // nếu unchecked và lastPc tồn tại và đang là phòng ban này => disable
                    if (lastPc != null && lastPc.MaPb == model.MaPb)
                    {
                        lastPc.HieuLuc = false;
                    }
                }
            }

            _context.SaveChanges();
            TempData["Success"] = $"Lưu phân công cho phòng ban {model.MaPb} thành công.";
            return RedirectToAction(nameof(Index));
        }
    }
}
