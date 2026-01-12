using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLBH.Models;
using QLBH.ViewModels;
using System.Linq;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme")]
    public class HomeController : Controller
    {
        private readonly TPTshop2025Context _context;

        public HomeController(TPTshop2025Context context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var vm = new AdminDashboardVM();

            vm.SoHangHoa = _context.HangHoas.Count();
            vm.SoKhachHang = _context.KhachHangs.Count();
            vm.SoDonHang = _context.HoaDons.Count();

            // ✅ QUY ƯỚC CỦA CẬU:
            // 4 = đã giao hàng / nhận hàng thành công
            // => đơn chưa giao là tất cả trạng thái KHÁC 4
            vm.SoDonChuaGiao = _context.HoaDons.Count(h => h.MaTrangThai != 4);

            // Nếu muốn loại luôn đơn hủy (-1) khỏi "chưa giao" thì dùng dòng này thay thế:
            // vm.SoDonChuaGiao = _context.HoaDons.Count(h => h.MaTrangThai != 4 && h.MaTrangThai != -1);

            return View(vm);
        }
    }
}
