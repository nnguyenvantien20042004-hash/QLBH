using System;
using System.Collections.Generic;

namespace QLBH.ViewModels.Admin
{
    public class DashboardVM
    {
        public int TotalOrders { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalProducts { get; set; }
        public int TotalCategories { get; set; }
        public int TotalSuppliers { get; set; }

        public int OrdersPending { get; set; }
        public int OrdersPaid { get; set; }
        public int OrdersCanceled { get; set; }

        public double TotalRevenue { get; set; }
        public double RevenueToday { get; set; }
        public double RevenueThisWeek { get; set; }
        public double RevenueThisMonth { get; set; }

        public BestSellerVM BestSeller { get; set; }

        public List<string> Labels { get; set; } = new();
        public List<double> RevenueData { get; set; } = new();
        public List<int> OrdersData { get; set; } = new();
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        public List<TopProductVM> TopProducts { get; set; } = new();
        public List<TopCustomerVM> TopCustomers { get; set; } = new();
    }

    public class BestSellerVM
    {
        public int MaHh { get; set; }
        public string TenHh { get; set; }
        public int SoLuongBan { get; set; }
    }
    public class TopProductVM
    {
        public int MaHh { get; set; }
        public string TenHh { get; set; }
        public int SoLuongBan { get; set; }
        public double DoanhThu { get; set; }
    }
    public class TopCustomerVM
    {
        public string MaKh { get; set; }
        public string HoTen { get; set; }
        public int SoDon { get; set; }
        public double TongTien { get; set; }
    }
}
