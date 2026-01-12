namespace QLBH.ViewModels
{
    public class HangHoaVM
    {
        public int MaHh { get; set; }
        public string TenHh { get; set; } = "";
        public decimal DonGia { get; set; }

        // ✅ GIẢM GIÁ THEO % (Admin nhập %)
        public decimal GiamGiaPhanTram { get; set; }

        // ✅ Alias để view cũ gọi item.GiamGia vẫn chạy
        public decimal GiamGia
        {
            get => GiamGiaPhanTram;
            set => GiamGiaPhanTram = value;
        }

        public decimal GiaSauGiam { get; set; }

        public string Hinh { get; set; } = "";
        public string MoTaNgan { get; set; } = "";
        public string TenLoai { get; set; } = "";
    }

    public class ChiTietHangHoaVM
    {
        public int MaHh { get; set; }
        public string TenHh { get; set; } = "";
        public decimal DonGia { get; set; }

        public decimal GiamGiaPhanTram { get; set; }
        public decimal GiamGia
        {
            get => GiamGiaPhanTram;
            set => GiamGiaPhanTram = value;
        }

        public decimal GiaSauGiam { get; set; }

        public string ChiTiet { get; set; } = "";
        public string Hinh { get; set; } = "";
        public string MoTaNgan { get; set; } = "";
        public string TenLoai { get; set; } = "";
        public int SoLuongTon { get; set; }
        public decimal DiemDanhGia { get; set; }
    }
}
