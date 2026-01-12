using System;

namespace QLBH.Helpers
{
    public static class VietQrHelper
    {
        public static string BuildQrImageUrl(int acqId, string accountNo, string template,
                                            long amount, string addInfo, string accountName)
        {
            // Quick Link: https://img.vietqr.io/image/<BANK_ID>-<ACCOUNT_NO>-<TEMPLATE>.png?amount=...&addInfo=...&accountName=...
            // Encode để không vỡ link khi có dấu cách/ký tự đặc biệt
            var add = Uri.EscapeDataString(addInfo ?? "");
            var name = Uri.EscapeDataString(accountName ?? "");

            return $"https://img.vietqr.io/image/{acqId}-{accountNo}-{template}.png" +
                   $"?amount={amount}&addInfo={add}&accountName={name}";
        }
    }
}
