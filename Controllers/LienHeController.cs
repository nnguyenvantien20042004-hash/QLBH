using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QLBH.Models;
using QLBH.ViewModels;
using System;
using System.Linq;

namespace QLBH.Controllers
{
    public class LienHeController : Controller
    {
        private readonly TPTshop2025Context _context;

        public LienHeController(TPTshop2025Context context)
        {
            _context = context;
        }

        private void LoadChuDe(LienHeVM vm)
        {
            // Nếu scaffold của cậu tên khác (ChuDes / Chude / TenCd...), đổi đúng theo model
            vm.ChuDeOptions = _context.ChuDes
                .Select(x => new SelectListItem
                {
                    Value = x.MaCd.ToString(),
                    Text = x.TenCd
                })
                .ToList();
        }

        [HttpGet]
        public IActionResult Index()
        {
            var vm = new LienHeVM();
            LoadChuDe(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(LienHeVM vm)
        {
            if (!ModelState.IsValid)
            {
                LoadChuDe(vm);
                return View(vm);
            }

            // Tạo MaGY (PK nvarchar(50)) — không identity nên phải tự sinh
            var maGy = "GY" + DateTime.Now.ToString("yyyyMMddHHmmssfff");

            var entity = new GopY
            {
                MaGy = maGy,
                MaCd = vm.MaCd,
                NoiDung = vm.NoiDung,

                NgayGy = DateOnly.FromDateTime(DateTime.Now),   // hoặc DateTime.Today

                HoTen = string.IsNullOrWhiteSpace(vm.HoTen) ? null : vm.HoTen.Trim(),
                Email = string.IsNullOrWhiteSpace(vm.Email) ? null : vm.Email.Trim(),
                DienThoai = string.IsNullOrWhiteSpace(vm.DienThoai) ? null : vm.DienThoai.Trim(),

                CanTraLoi = vm.CanTraLoi,

                // Phần admin trả lời sau
                TraLoi = null,
                NgayTl = null
            };

            _context.Gopies.Add(entity); // nếu DbSet của cậu tên khác (GopYs/GopY), đổi lại
            _context.SaveChanges();

            TempData["Success"] = "Đã gửi góp ý thành công. Cảm ơn bạn!";
            return RedirectToAction(nameof(Index));
        }
    }
}
