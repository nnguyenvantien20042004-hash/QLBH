using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using QLBH.Models;
using QLBH.ViewModels.Admin;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme", Roles = "QL")] // chỉ QL được chỉnh phân quyền
    public class PhanQuyenController : Controller
    {
        private readonly TPTshop2025Context _context;

        public PhanQuyenController(TPTshop2025Context context)
        {
            _context = context;
        }

        // GET: /Admin/PhanQuyen?maPb=QL
        [HttpGet]
        public IActionResult Index(string maPb)
        {
            var vm = new PhanQuyenEditVM();

            // 1. Load danh sách phòng ban cho dropdown
            var pbs = _context.PhongBans
                .OrderBy(p => p.MaPb)
                .ToList();

            vm.PhongBans = pbs.Select(p => new SelectListItem
            {
                Value = p.MaPb,
                Text = $"{p.MaPb} - {p.TenPb}",
                Selected = (p.MaPb == maPb)
            }).ToList();

            // Nếu chưa chọn phòng ban thì mặc định lấy cái đầu tiên
            if (string.IsNullOrEmpty(maPb) && pbs.Any())
            {
                maPb = pbs.First().MaPb;
                vm.PhongBans.First().Selected = true;
            }

            vm.MaPb = maPb;
            vm.TenPb = pbs.FirstOrDefault(p => p.MaPb == maPb)?.TenPb;

            if (string.IsNullOrEmpty(maPb))
            {
                // chưa có phòng ban nào
                return View(vm);
            }

            // 2. Lấy tất cả TrangWeb
            var trangWebList = _context.TrangWebs
                .OrderBy(t => t.MaTrang)
                .ToList();

            // 3. Lấy PhanQuyen hiện có của phòng ban này
            var qs = _context.PhanQuyens
                .Where(p => p.MaPb == maPb)
                .ToList();

            foreach (var tw in trangWebList)
            {
                var pq = qs.FirstOrDefault(p => p.MaTrang == tw.MaTrang);

                vm.Items.Add(new PhanQuyenItemVM
                {
                    MaTrang = tw.MaTrang,
                    TenTrang = tw.TenTrang,
                    Them = pq?.Them ?? false,
                    Sua = pq?.Sua ?? false,
                    Xoa = pq?.Xoa ?? false,
                    Xem = pq?.Xem ?? false
                });
            }

            return View(vm);
        }

        // POST: /Admin/PhanQuyen
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(PhanQuyenEditVM model)
        {
            if (string.IsNullOrEmpty(model.MaPb))
            {
                TempData["Error"] = "Chưa chọn phòng ban.";
                return RedirectToAction(nameof(Index));
            }

            // Lấy toàn bộ phân quyền hiện tại của phòng ban
            var existing = _context.PhanQuyens
                .Where(p => p.MaPb == model.MaPb)
                .ToList();

            foreach (var item in model.Items)
            {
                var pq = existing.FirstOrDefault(p => p.MaTrang == item.MaTrang);

                // Nếu tất cả checkbox đều false
                bool allFalse = !item.Them && !item.Sua && !item.Xoa && !item.Xem;

                if (pq == null)
                {
                    if (!allFalse)
                    {
                        // tạo mới phân quyền
                        pq = new PhanQuyen
                        {
                            MaPb = model.MaPb,
                            MaTrang = item.MaTrang,
                            Them = item.Them,
                            Sua = item.Sua,
                            Xoa = item.Xoa,
                            Xem = item.Xem
                        };
                        _context.PhanQuyens.Add(pq);
                    }
                }
                else
                {
                    if (allFalse)
                    {
                        // tất cả false => xoá luôn bản ghi
                        _context.PhanQuyens.Remove(pq);
                    }
                    else
                    {
                        // cập nhật
                        pq.Them = item.Them;
                        pq.Sua = item.Sua;
                        pq.Xoa = item.Xoa;
                        pq.Xem = item.Xem;
                    }
                }
            }

            _context.SaveChanges();

            TempData["Success"] = $"Lưu phân quyền cho phòng ban {model.MaPb} thành công.";

            return RedirectToAction(nameof(Index), new { maPb = model.MaPb });
        }
    }
}
