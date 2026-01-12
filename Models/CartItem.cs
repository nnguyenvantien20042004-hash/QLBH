using System.ComponentModel.DataAnnotations.Schema;

namespace QLBH.Models
{
    public class CartItem
    {
        public int MaHh { get; set; }
        public string TenHh { get; set; } = "";
        public string Hinh { get; set; } = "";

        // ✅ Dùng decimal để tính tiền
        public decimal DonGia { get; set; }

        // ✅ Admin nhập % => giỏ lưu % luôn (0..99)
        public decimal GiamGiaPhanTram { get; set; }

        public int SoLuong { get; set; }

        [NotMapped]
        public int SoLuongTon { get; set; }

        // ✅ Giá sau giảm theo %
        [NotMapped]
        public decimal DonGiaSauGiam
        {
            get
            {
                var pt = GiamGiaPhanTram;
                if (pt < 0) pt = 0;
                if (pt > 99) pt = 99;
                return DonGia * (100m - pt) / 100m;
            }
        }

        // ✅ Thành tiền
        [NotMapped]
        public decimal ThanhTien => DonGiaSauGiam * SoLuong;
    }
}
