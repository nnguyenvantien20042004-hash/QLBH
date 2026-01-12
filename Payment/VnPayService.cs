using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace QLBH.Payment
{
    public class VnPayService : IVnPayService
    {
        private readonly VnPayConfig _config;

        public VnPayService(IConfiguration configuration)
        {
            _config = new VnPayConfig
            {
                TmnCode = configuration["VnPay:TmnCode"]?.Trim(),
                HashSecret = configuration["VnPay:HashSecret"]?.Trim(),
                BaseUrl = configuration["VnPay:BaseUrl"]?.Trim(),
                ReturnUrl = configuration["VnPay:ReturnUrl"]?.Trim()
            };
        }

        // Hàm encode giống kiểu VNPAY dùng trong demo (form-url-encoded)
        private static string Encode(string? s)
            => WebUtility.UrlEncode(s ?? string.Empty);

        // ============================
        // Tạo URL thanh toán sang VNPAY
        // ============================
        public string CreatePaymentUrl(VnPayRequest model, HttpContext context)
        {
            var vnpParams = new SortedDictionary<string, string>
            {
                { "vnp_Version",   "2.1.0" },
                { "vnp_Command",   "pay" },
                { "vnp_TmnCode",   _config.TmnCode! },
                { "vnp_Amount",    ((long)(model.Amount * 100)).ToString() },
                { "vnp_CurrCode",  "VND" },
                { "vnp_TxnRef",    model.OrderId },
                { "vnp_OrderInfo", model.OrderInfo },
                { "vnp_OrderType", "other" },
                { "vnp_Locale",    "vn" },
                { "vnp_ReturnUrl", _config.ReturnUrl! },
                { "vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss") }
            };

            var ip = context.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            vnpParams["vnp_IpAddr"] = ip;

            // Chuỗi dùng để ký: key = UrlEncode(value)
            var signData = string.Join("&", vnpParams.Select(p =>
                $"{p.Key}={Encode(p.Value)}"));

            var secureHash = HmacSHA512(_config.HashSecret!, signData);

            // Query gửi đi cũng giống hệt chuỗi signData (đã encode)
            var query = signData;

            var fullUrl = $"{_config.BaseUrl}?{query}&vnp_SecureHash={secureHash}";

            Console.WriteLine("=== VNPAY SIGN DATA (REQUEST) ===");
            Console.WriteLine(signData);
            Console.WriteLine("=== VNPAY SECURE HASH (REQUEST) ===");
            Console.WriteLine(secureHash);
            Console.WriteLine("=== VNPAY FULL URL ===");
            Console.WriteLine(fullUrl);

            return fullUrl;
        }

        // ===============================================
        // Kiểm tra chữ ký khi VNPAY redirect về ReturnUrl
        // ===============================================
        public VnPayResponse PaymentExecute(IQueryCollection collection)
        {
            var vnpData = new SortedDictionary<string, string>();

            foreach (var (key, value) in collection)
            {
                if (key.StartsWith("vnp_") &&
                    key != "vnp_SecureHash" &&
                    key != "vnp_SecureHashType")
                {
                    vnpData[key] = value.ToString();
                }
            }

            var vnpSecureHash = collection["vnp_SecureHash"].ToString();

            // Build lại chuỗi ký đúng chuẩn: encode value
            var signData = string.Join("&", vnpData.Select(p =>
                $"{p.Key}={Encode(p.Value)}"));

            var myHash = HmacSHA512(_config.HashSecret!, signData);

            Console.WriteLine("=== VNPAY SIGN DATA (RETURN) ===");
            Console.WriteLine(signData);
            Console.WriteLine("=== SECURE HASH VNPAY ===");
            Console.WriteLine(vnpSecureHash);
            Console.WriteLine("=== SECURE HASH LOCAL ===");
            Console.WriteLine(myHash);

            var response = new VnPayResponse
            {
                OrderId = vnpData.GetValueOrDefault("vnp_TxnRef"),
                TransactionNo = vnpData.GetValueOrDefault("vnp_TransactionNo"),
                ResponseCode = vnpData.GetValueOrDefault("vnp_ResponseCode"),
            };

            if (!string.Equals(vnpSecureHash, myHash, StringComparison.OrdinalIgnoreCase))
            {
                response.ResponseCode = "97";
                response.Message = "Sai chữ ký bảo mật";
                return response;
            }

            response.Message = response.Success
                ? "Thanh toán thành công"
                : "Thanh toán thất bại";

            return response;
        }

        // HMAC SHA512 – HEX UPPERCASE
        private string HmacSHA512(string key, string input)
        {
            using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(key));
            var bytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(input));
            return BitConverter.ToString(bytes).Replace("-", "").ToUpper();
        }
    }
}
