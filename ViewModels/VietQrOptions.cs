namespace QLBH.ViewModels
{
    public class VietQrOptions
    {
        public int AcqId { get; set; }
        public string AccountNo { get; set; } = "";
        public string AccountName { get; set; } = "";
        public string Template { get; set; } = "compact2";
        public string ClientId { get; set; } = "";
        public string ApiKey { get; set; } = "";
    }
}
