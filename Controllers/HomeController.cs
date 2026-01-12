using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH.Models;
using QLBH.ViewModels;
using System.Linq;

namespace QLBH.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly TPTshop2025Context _context;

        public HomeController(ILogger<HomeController> logger, TPTshop2025Context context)
        {
            _logger = logger;
            _context = context;
        }

        public IActionResult Index()
        {
            // helper convert double? -> decimal
            static decimal ToDec(object? v)
                => v == null ? 0m : Convert.ToDecimal(v);

            static decimal ClampPercent(decimal pt)
            {
                if (pt < 0) return 0m;
                if (pt > 99) return 99m;
                return pt;
            }

            static decimal CalcGiaSauGiam(decimal donGia, decimal giamPt)
                => donGia * (100m - giamPt) / 100m;

            // Lấy vài loại để làm tab
            var loais = _context.Loais
                .AsNoTracking()
                .OrderBy(x => x.MaLoai)
                .Take(4)
                .ToList();

            // Base query (có Loai)
            var hhBase = _context.HangHoas
                .AsNoTracking()
                .Include(x => x.MaLoaiNavigation);

            // ===== All products (8 sp mới nhất) =====
            var allProductsRaw = hhBase
                .OrderByDescending(x => x.MaHh)
                .Take(8)
                .Select(x => new
                {
                    x.MaHh,
                    x.TenHh,
                    x.DonGia,     // float/double?
                    x.GiamGia,    // float/double? => % giảm
                    x.Hinh,
                    x.MoTaDonVi,
                    x.MoTa,
                    x.MaLoai,
                    TenLoai = x.MaLoaiNavigation.TenLoai
                })
                .ToList();

            var allProducts = allProductsRaw
                .Select(x =>
                {
                    var donGia = ToDec(x.DonGia);
                    var giamPt = ClampPercent(ToDec(x.GiamGia));
                    var giaSau = CalcGiaSauGiam(donGia, giamPt);

                    return new HomeProductVM
                    {
                        MaHh = x.MaHh,
                        TenHh = x.TenHh ?? "",
                        DonGia = donGia,
                        GiamGiaPhanTram = giamPt,
                        GiaSauGiam = giaSau,
                        Hinh = x.Hinh,
                        MoTaNgan = x.MoTaDonVi ?? x.MoTa,
                        MaLoai = x.MaLoai,
                        TenLoai = x.TenLoai ?? ""
                    };
                })
                .ToList();

            // ===== Tabs theo loại =====
            var tabs = loais.Select(l =>
            {
                var raw = _context.HangHoas
                    .AsNoTracking()
                    .Where(h => h.MaLoai == l.MaLoai)
                    .OrderByDescending(h => h.MaHh)
                    .Take(8)
                    .Select(x => new
                    {
                        x.MaHh,
                        x.TenHh,
                        x.DonGia,
                        x.GiamGia,
                        x.Hinh,
                        x.MoTaDonVi,
                        x.MoTa,
                        x.MaLoai
                    })
                    .ToList();

                var prods = raw.Select(x =>
                {
                    var donGia = ToDec(x.DonGia);
                    var giamPt = ClampPercent(ToDec(x.GiamGia));
                    var giaSau = CalcGiaSauGiam(donGia, giamPt);

                    return new HomeProductVM
                    {
                        MaHh = x.MaHh,
                        TenHh = x.TenHh ?? "",
                        DonGia = donGia,
                        GiamGiaPhanTram = giamPt,
                        GiaSauGiam = giaSau,
                        Hinh = x.Hinh,
                        MoTaNgan = x.MoTaDonVi ?? x.MoTa,
                        MaLoai = x.MaLoai,
                        TenLoai = l.TenLoai ?? ""
                    };
                }).ToList();

                return new HomeCategoryTabVM
                {
                    MaLoai = l.MaLoai,
                    TenLoai = l.TenLoai ?? "",
                    Products = prods
                };
            }).ToList();

            // ===== BestSellers (tạm theo giá cao) =====
            var bestRaw = hhBase
                .OrderByDescending(x => x.DonGia)
                .Take(6)
                .Select(x => new
                {
                    x.MaHh,
                    x.TenHh,
                    x.DonGia,
                    x.GiamGia,
                    x.Hinh,
                    x.MaLoai,
                    TenLoai = x.MaLoaiNavigation.TenLoai
                })
                .ToList();

            var best = bestRaw.Select(x =>
            {
                var donGia = ToDec(x.DonGia);
                var giamPt = ClampPercent(ToDec(x.GiamGia));
                var giaSau = CalcGiaSauGiam(donGia, giamPt);

                return new HomeProductVM
                {
                    MaHh = x.MaHh,
                    TenHh = x.TenHh ?? "",
                    DonGia = donGia,
                    GiamGiaPhanTram = giamPt,
                    GiaSauGiam = giaSau,
                    Hinh = x.Hinh,
                    MaLoai = x.MaLoai,
                    TenLoai = x.TenLoai ?? ""
                };
            }).ToList();

            // ===== Carousel (8 sp mới nhất) =====
            var carouselRaw = hhBase
                .OrderByDescending(x => x.MaHh)
                .Take(8)
                .Select(x => new
                {
                    x.MaHh,
                    x.TenHh,
                    x.DonGia,
                    x.GiamGia,
                    x.Hinh,
                    x.MaLoai,
                    TenLoai = x.MaLoaiNavigation.TenLoai
                })
                .ToList();

            var carousel = carouselRaw.Select(x =>
            {
                var donGia = ToDec(x.DonGia);
                var giamPt = ClampPercent(ToDec(x.GiamGia));
                var giaSau = CalcGiaSauGiam(donGia, giamPt);

                return new HomeProductVM
                {
                    MaHh = x.MaHh,
                    TenHh = x.TenHh ?? "",
                    DonGia = donGia,
                    GiamGiaPhanTram = giamPt,
                    GiaSauGiam = giaSau,
                    Hinh = x.Hinh,
                    MaLoai = x.MaLoai,
                    TenLoai = x.TenLoai ?? ""
                };
            }).ToList();

            var vm = new HomeIndexVM
            {
                Tabs = tabs,
                AllProducts = allProducts,
                BestSellers = best,
                CarouselProducts = carousel,

                SoHangHoa = _context.HangHoas.Count(),
                SoKhachHang = _context.KhachHangs.Count(),
                SoDonHang = _context.HoaDons.Count()
            };

            return View(vm);
        }


        [Route("/404")]
        public IActionResult PageNotFound() => View();

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
            => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
