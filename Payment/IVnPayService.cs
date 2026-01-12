using Microsoft.AspNetCore.Http;

namespace QLBH.Payment
{
    public interface IVnPayService
    {
        string CreatePaymentUrl(VnPayRequest model, HttpContext context);
        VnPayResponse PaymentExecute(IQueryCollection collection);
    }
}
