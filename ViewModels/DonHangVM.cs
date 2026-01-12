namespace QLBH.ViewModels
{
    public class DonHangVM
    {
        public int MaHd { get; set; }
        public DateTime NgayDat { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        public double TongTien { get; set; }
        public int SoLuongSanPham { get; set; }
    }
}
