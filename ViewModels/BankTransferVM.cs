namespace QLBH.ViewModels
{
    public class BankTransferVM
    {
        public int MaHd { get; set; }
        public long Amount { get; set; }
        public string AddInfo { get; set; } = "";
        public string QrImageUrl { get; set; } = "";
        public string AccountNo { get; set; } = "";
        public string AccountName { get; set; } = "";
        public int AcqId { get; set; }
    }
}
