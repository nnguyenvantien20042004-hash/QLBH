namespace QLBH.Payment
{
    public class VnPayResponse
    {
        public string OrderId { get; set; }
        public string TransactionNo { get; set; }
        public string ResponseCode { get; set; }
        public string Message { get; set; }

        public bool Success => ResponseCode == "00";
    }
}
