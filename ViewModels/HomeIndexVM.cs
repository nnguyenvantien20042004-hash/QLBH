namespace QLBH.ViewModels
{
    public class HomeProductVM
    {
        public int MaHh { get; set; }
        public string TenHh { get; set; } = "";
        public decimal DonGia { get; set; }

        // ✅ GIẢM GIÁ THEO %
        public decimal GiamGiaPhanTram { get; set; }   // 0..99
        public decimal GiaSauGiam { get; set; }        // DonGia * (100-pt)/100

        public string? Hinh { get; set; }
        public string? MoTaNgan { get; set; }
        public int MaLoai { get; set; }
        public string TenLoai { get; set; } = "";
    }

    public class HomeCategoryTabVM
    {
        public int MaLoai { get; set; }
        public string TenLoai { get; set; } = "";
        public List<HomeProductVM> Products { get; set; } = new();
    }

    public class HomeIndexVM
    {
        public List<HomeCategoryTabVM> Tabs { get; set; } = new();  // các tab theo Loại
        public List<HomeProductVM> AllProducts { get; set; } = new();
        public List<HomeProductVM> BestSellers { get; set; } = new(); // tạm lấy "nổi bật"
        public List<HomeProductVM> CarouselProducts { get; set; } = new();

        // số liệu phần Fact
        public int SoKhachHang { get; set; }
        public int SoHangHoa { get; set; }
        public int SoDonHang { get; set; }
    }
}
