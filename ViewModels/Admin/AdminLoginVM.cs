namespace QLBH.ViewModels.Admin
{
    public class AdminLoginVM
    {
        public string MaNvOrEmail { get; set; }   // cho phép nhập mã NV hoặc Email
        public string MatKhau { get; set; }
        public bool RememberMe { get; set; }
    }
}
