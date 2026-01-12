using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH.Models;
using QLBH.ViewModels.Admin;
using System;
using System.Globalization;
using System.Linq;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme")]
    public class DashboardController : Controller
    {
        private readonly TPTshop2025Context _context;

        public DashboardController(TPTshop2025Context context)
        {
            _context = context;
        }

        public IActionResult Index(DateTime? fromDate, DateTime? toDate)
        {
            var vm = new DashboardVM();

            // ================== KHOẢNG LỌC NGÀY ==================
            // Nếu chưa chọn -> mặc định 12 tháng gần nhất
            var today = DateTime.Today;
            if (!toDate.HasValue)
                toDate = today;
            if (!fromDate.HasValue)
            {
                // Lùi 11 tháng, lấy ngày đầu tháng
                var tmp = new DateTime(today.Year, today.Month, 1).AddMonths(-11);
                fromDate = tmp;
            }

            vm.FromDate = fromDate;
            vm.ToDate = toDate;

            // Hóa đơn trong khoảng [fromDate, toDate]
            var filteredOrders = _context.HoaDons
                .Where(h => h.NgayDat >= fromDate.Value
                         && h.NgayDat < toDate.Value.AddDays(1))
                .Include(h => h.ChiTietHds)
                    .ThenInclude(ct => ct.MaHhNavigation)
                .Include(h => h.MaKhNavigation)
                .AsQueryable();

            // ================== TỔNG QUAN HỆ THỐNG ==================

            // Tổng đơn hàng trong khoảng lọc
            vm.TotalOrders = filteredOrders.Count();

            // Tổng khách hàng (toàn hệ thống)
            vm.TotalCustomers = _context.KhachHangs.Count();

            // Tổng sản phẩm, loại, nhà cung cấp (toàn hệ thống)
            vm.TotalProducts = _context.HangHoas.Count();
            vm.TotalCategories = _context.Loais.Count();
            vm.TotalSuppliers = _context.NhaCungCaps.Count();

            // Đơn hàng theo trạng thái (trong khoảng lọc)
            vm.OrdersPending = filteredOrders.Count(h => h.MaTrangThai == 1);
            vm.OrdersPaid = filteredOrders.Count(h => h.MaTrangThai == 2);
            vm.OrdersCanceled = filteredOrders.Count(h => h.MaTrangThai == 3);

            // ================== DOANH THU THEO KHOẢNG LỌC ==================
            var ctQuery = filteredOrders.SelectMany(h => h.ChiTietHds);

            double itemsRevenue = 0;
            double shipRevenue = 0;

            if (ctQuery.Any())
            {
                itemsRevenue = ctQuery.Sum(ct =>
                    ct.SoLuong * ct.DonGia * (1 - ct.GiamGia));
            }

            if (filteredOrders.Any())
            {
                shipRevenue = filteredOrders.Sum(h => h.PhiVanChuyen);
            }

            vm.TotalRevenue = Math.Round(itemsRevenue + shipRevenue, 2);

            // ================== DOANH THU HÔM NAY / TUẦN / THÁNG (toàn hệ thống) ==================

            // Doanh thu hôm nay
            vm.RevenueToday = _context.HoaDons
                .Where(h => h.NgayDat.Date == today)
                .SelectMany(h => h.ChiTietHds)
                .Sum(ct => ct.SoLuong * ct.DonGia * (1 - ct.GiamGia));

            // Doanh thu tuần này
            var weekStart = today.AddDays(-(int)today.DayOfWeek + 1);   // thứ 2
            vm.RevenueThisWeek = _context.HoaDons
                .Where(h => h.NgayDat >= weekStart)
                .SelectMany(h => h.ChiTietHds)
                .Sum(ct => ct.SoLuong * ct.DonGia * (1 - ct.GiamGia));

            // Doanh thu tháng này
            var monthStart = new DateTime(today.Year, today.Month, 1);
            vm.RevenueThisMonth = _context.HoaDons
                .Where(h => h.NgayDat >= monthStart)
                .SelectMany(h => h.ChiTietHds)
                .Sum(ct => ct.SoLuong * ct.DonGia * (1 - ct.GiamGia));

            // ================== SẢN PHẨM BÁN CHẠY NHẤT (TRONG TOÀN HỆ THỐNG) ==================
            vm.BestSeller = _context.ChiTietHds
                .GroupBy(ct => ct.MaHh)
                .Select(g => new BestSellerVM
                {
                    MaHh = g.Key,
                    TenHh = g.First().MaHhNavigation.TenHh,
                    SoLuongBan = g.Sum(x => x.SoLuong)
                })
                .OrderByDescending(x => x.SoLuongBan)
                .FirstOrDefault();

            // ================== TOP 5 SẢN PHẨM & KHÁCH HÀNG TRONG KHOẢNG LỌC ==================

            vm.TopProducts = filteredOrders
                .SelectMany(h => h.ChiTietHds)
                .GroupBy(ct => ct.MaHh)
                .Select(g => new TopProductVM
                {
                    MaHh = g.Key,
                    TenHh = g.First().MaHhNavigation.TenHh,
                    SoLuongBan = g.Sum(x => x.SoLuong),
                    DoanhThu = g.Sum(x => x.SoLuong * x.DonGia * (1 - x.GiamGia))
                })
                .OrderByDescending(x => x.SoLuongBan)
                .Take(5)
                .ToList();

            vm.TopCustomers = filteredOrders
                .GroupBy(h => h.MaKh)
                .Select(g => new TopCustomerVM
                {
                    MaKh = g.Key,
                    HoTen = g.First().MaKhNavigation.HoTen,
                    SoDon = g.Count(),
                    TongTien = g.Sum(h =>
                        h.ChiTietHds.Sum(ct => ct.SoLuong * ct.DonGia * (1 - ct.GiamGia))
                        + h.PhiVanChuyen)
                })
                .OrderByDescending(x => x.TongTien)
                .Take(5)
                .ToList();

            // ================== DOANH THU 12 THÁNG GẦN NHẤT (CHO BIỂU ĐỒ) ==================
            var now = DateTime.Now;
            var chartStart = new DateTime(now.Year, now.Month, 1).AddMonths(-11);

            var monthly = _context.HoaDons
                .Where(h => h.NgayDat >= chartStart)
                .Include(h => h.ChiTietHds)
                .AsEnumerable()
                .GroupBy(h => new { h.NgayDat.Year, h.NgayDat.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g =>
                {
                    double itemsRev = g.Sum(h => h.ChiTietHds
                        .Sum(ct => ct.SoLuong * ct.DonGia * (1 - ct.GiamGia)));
                    double shipRev = g.Sum(h => h.PhiVanChuyen);

                    return new
                    {
                        g.Key.Year,
                        g.Key.Month,
                        Revenue = Math.Round(itemsRev + shipRev, 2),
                        Orders = g.Count()
                    };
                })
                .ToList();

            // Fill 12 điểm trên chart
            for (int i = 0; i < 12; i++)
            {
                var dt = chartStart.AddMonths(i);
                var f = monthly.FirstOrDefault(m => m.Year == dt.Year && m.Month == dt.Month);

                vm.Labels.Add(dt.ToString("MMM yyyy", CultureInfo.InvariantCulture));
                vm.RevenueData.Add(f?.Revenue ?? 0);
                vm.OrdersData.Add(f?.Orders ?? 0);
            }

            return View(vm);
        }
    }
}
