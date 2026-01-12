using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using QLBH.Helpers;
using QLBH.Models;
using QLBH.Payment;
using QLBH.Services;
using QLBH.ViewModels;
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace QLBH.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly TPTshop2025Context _context;
        private readonly IVnPayService _vnPayService;
        private readonly CartService _cart;
        private readonly VietQrOptions _vietQr;

        private const string STOCK_FLAG = "[TRU_KHO]";

        public CheckoutController(
            TPTshop2025Context context,
            IVnPayService vnPayService,
            CartService cart,
            IOptions<VietQrOptions> vietQr)
        {
            _context = context;
            _vnPayService = vnPayService;
            _cart = cart;
            _vietQr = vietQr.Value;
        }

        // ================== GIÁ SAU GIẢM (%) ==================
        private static decimal ClampPercent(decimal pt)
        {
            if (pt < 0) return 0;
            if (pt > 99) return 99;
            return pt;
        }

        private static decimal CalcGiaSauGiam(decimal donGia, decimal giamGiaPhanTram)
        {
            var pt = ClampPercent(giamGiaPhanTram);
            var gia = donGia * (100m - pt) / 100m;
            if (gia < 0) gia = 0;
            return gia;
        }

        // ================== GET: /Checkout ==================
        public IActionResult Index()
        {
            var cart = _cart.GetCart();
            ViewBag.TongTien = _cart.GetTotal(); // tổng theo % giảm

            var maKh = HttpContext.Session.GetString("MaKh") ?? HttpContext.Session.GetString("MaKH");
            if (!string.IsNullOrEmpty(maKh))
            {
                var kh = _context.KhachHangs.FirstOrDefault(x => x.MaKh == maKh);
                if (kh != null)
                {
                    ViewBag.HoTen = kh.HoTen ?? "";
                    ViewBag.DiaChi = kh.DiaChi ?? "";
                    ViewBag.DienThoai = kh.DienThoai ?? "";
                    ViewBag.Email = kh.Email ?? "";
                }
            }

            return View(cart);
        }

        private string? GetMaKhOrRedirect(out IActionResult? redirect)
        {
            redirect = null;
            var maKh = HttpContext.Session.GetString("MaKh")
                       ?? HttpContext.Session.GetString("MaKH");

            if (string.IsNullOrEmpty(maKh))
            {
                TempData["Message"] = "Bạn cần đăng nhập trước khi thanh toán.";
                redirect = RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Checkout") });
                return null;
            }

            return maKh;
        }

        // ====== MB: dùng lại đơn MB_BANK "Mới đặt hàng" trong 15 phút ======
        private HoaDon? FindRecentPendingMbOrder(string maKh, int minutes = 15)
        {
            var fromTime = DateTime.Now.AddMinutes(-minutes);

            return _context.HoaDons
                .Where(h => h.MaKh == maKh
                            && h.MaTrangThai == 0
                            && h.CachThanhToan == "MB_BANK"
                            && h.NgayDat >= fromTime)
                .OrderByDescending(h => h.NgayDat)
                .FirstOrDefault();
        }

        // ================== STOCK HELPERS ==================
        private bool IsStockDeducted(HoaDon hd)
            => !string.IsNullOrEmpty(hd.GhiChu) && hd.GhiChu.Contains(STOCK_FLAG);

        private void MarkStockDeducted(HoaDon hd)
        {
            if (IsStockDeducted(hd)) return;
            hd.GhiChu = string.IsNullOrWhiteSpace(hd.GhiChu)
                ? STOCK_FLAG
                : (hd.GhiChu + " | " + STOCK_FLAG);
        }

        // ✅ Trừ kho khi status = 0 hoặc 1
        private void EnsureStockDeductedForOrder(int maHd)
        {
            var hd = _context.HoaDons
                .Include(x => x.ChiTietHds)
                .FirstOrDefault(x => x.MaHd == maHd);

            if (hd == null) return;

            if (!(hd.MaTrangThai == 0 || hd.MaTrangThai == 1)) return;
            if (IsStockDeducted(hd)) return;

            foreach (var ct in hd.ChiTietHds)
            {
                var hh = _context.HangHoas.FirstOrDefault(x => x.MaHh == ct.MaHh);
                if (hh == null) continue;

                int soLuongMua = ct.SoLuong;
                int tonKho = hh.SoLuong;

                if (tonKho < soLuongMua)
                    throw new InvalidOperationException(
                        $"Không đủ tồn kho cho [{hh.TenHh}] (còn {tonKho}, cần {soLuongMua}).");

                hh.SoLuong = tonKho - soLuongMua;
            }

            MarkStockDeducted(hd);
        }

        private void RestoreStockIfDeducted(HoaDon hd)
        {
            if (!IsStockDeducted(hd)) return;

            _context.Entry(hd).Collection(x => x.ChiTietHds).Load();

            foreach (var ct in hd.ChiTietHds)
            {
                var hh = _context.HangHoas.FirstOrDefault(x => x.MaHh == ct.MaHh);
                if (hh != null) hh.SoLuong += ct.SoLuong;
            }

            hd.GhiChu = (hd.GhiChu ?? "")
                .Replace(STOCK_FLAG, "")
                .Replace("||", "|")
                .Trim(' ', '|');
        }

        // ================== MONEY HELPERS ==================
        private string GetDefaultMaNvOrThrow()
        {
            var maNv = _context.NhanViens.Select(x => x.MaNv).FirstOrDefault();
            if (string.IsNullOrEmpty(maNv))
                throw new InvalidOperationException("Chưa có nhân viên trong hệ thống để gán MaNv cho hóa đơn.");
            return maNv;
        }

        // ✅ Tổng dương theo DB (ChiTietHd.GiamGia lưu %)
        private decimal ComputeOrderTotalAbsByDb(int maHd)
        {
            var details = _context.ChiTietHds.Where(x => x.MaHd == maHd).ToList();
            decimal tong = 0m;

            foreach (var d in details)
            {
                decimal donGia = Convert.ToDecimal(d.DonGia);
                decimal giamPt = ClampPercent(Convert.ToDecimal(d.GiamGia));
                var giaSauGiam = CalcGiaSauGiam(donGia, giamPt);
                tong += giaSauGiam * d.SoLuong;
            }

            return tong;
        }

        // ✅ RULE: chỉ 1 và 4 là DƯƠNG, còn lại ÂM
        private void ApplyTongTienByStatus(HoaDon hd)
        {
            // NOTE: PhiVanChuyen có thể null/double/decimal tùy DB, Convert cho an toàn
            var ship = Convert.ToDecimal(hd.PhiVanChuyen);
            var abs = ComputeOrderTotalAbsByDb(hd.MaHd) + ship;

            if (abs < 0) abs = 0;

            hd.TongTien = (hd.MaTrangThai == 1 || hd.MaTrangThai == 4) ? abs : -abs;
        }

        // ====== tạo hóa đơn + chi tiết từ giỏ ======
        private (HoaDon hd, decimal tongTien) CreateOrderFromCart(
            string maKh, string cachThanhToan, string ghiChu,
            string? hoTenNhan, string? diaChiNhan, string? dienThoai, string? email,
            bool truKhoNgay = true)
        {
            var cart = _cart.GetCart();
            if (cart == null || !cart.Any())
                throw new InvalidOperationException("Giỏ hàng trống.");

            var kh = _context.KhachHangs.FirstOrDefault(x => x.MaKh == maKh);

            var sdt = !string.IsNullOrWhiteSpace(dienThoai) ? dienThoai.Trim() : (kh?.DienThoai ?? "");
            var eml = !string.IsNullOrWhiteSpace(email) ? email.Trim() : (kh?.Email ?? "");

            using var tx = _context.Database.CurrentTransaction == null
                ? _context.Database.BeginTransaction()
                : null;

            try
            {
                var hd = new HoaDon
                {
                    MaKh = maKh,
                    NgayDat = DateTime.Now,
                    MaTrangThai = 0, // ✅ mới đặt hàng (âm)
                    CachThanhToan = cachThanhToan,

                    MaNv = GetDefaultMaNvOrThrow(),

                    GhiChu = string.IsNullOrWhiteSpace(ghiChu)
                        ? $"SDT:{sdt} | Email:{eml}"
                        : $"{ghiChu} | SDT:{sdt} | Email:{eml}",

                    HoTen = !string.IsNullOrWhiteSpace(hoTenNhan) ? hoTenNhan.Trim() : (kh?.HoTen ?? ""),
                    DiaChi = !string.IsNullOrWhiteSpace(diaChiNhan) ? diaChiNhan.Trim() : (kh?.DiaChi ?? ""),

                    PhiVanChuyen = 0,
                    CachVanChuyen = "Tiêu chuẩn"
                };

                _context.HoaDons.Add(hd);
                _context.SaveChanges(); // lấy hd.MaHd

                decimal tongTien = 0m;

                foreach (var item in cart)
                {
                    var pt = ClampPercent(item.GiamGiaPhanTram);
                    var giaSauGiam = CalcGiaSauGiam(item.DonGia, pt);

                    var ct = new ChiTietHd
                    {
                        MaHd = hd.MaHd,
                        MaHh = item.MaHh,
                        DonGia = Convert.ToDouble(item.DonGia),
                        SoLuong = item.SoLuong,
                        GiamGia = Convert.ToDouble(pt)
                    };

                    _context.ChiTietHds.Add(ct);
                    tongTien += giaSauGiam * item.SoLuong;
                }

                _context.SaveChanges();

                // ✅ set TongTien theo rule (status 0 => âm)
                ApplyTongTienByStatus(hd);
                _context.SaveChanges();

                // ✅ trừ kho ngay nếu muốn (status đang là 0 nên hợp lệ)
                if (truKhoNgay)
                {
                    EnsureStockDeductedForOrder(hd.MaHd);
                    _context.SaveChanges();
                }

                tx?.Commit();
                return (hd, tongTien);
            }
            catch
            {
                tx?.Rollback();
                throw;
            }
        }

        // ================== ThanhToan ==================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ThanhToan(string payMethod, string? hoTenNhan, string? diaChiNhan, string? dienThoai, string? email)
        {
            var cart = _cart.GetCart();
            if (cart == null || !cart.Any())
            {
                TempData["Message"] = "Giỏ hàng trống, không thể thanh toán.";
                return RedirectToAction("Index", "Cart");
            }

            var maKh = GetMaKhOrRedirect(out var redirect);
            if (redirect != null) return redirect;

            payMethod = (payMethod ?? "").Trim().ToUpperInvariant();

            try
            {
                switch (payMethod)
                {
                    case "COD":
                        {
                            CreateOrderFromCart(
                                maKh!, "COD",
                                "Đặt hàng - thanh toán khi nhận hàng",
                                hoTenNhan, diaChiNhan, dienThoai, email,
                                truKhoNgay: true
                            );

                            _cart.Clear();
                            TempData["Message"] = "Đặt hàng COD thành công! (Đã trừ tồn kho)";
                            return RedirectToAction("Index", "Cart");
                        }

                    case "MB_BANK":
                        {
                            var recent = FindRecentPendingMbOrder(maKh!, 15);
                            if (recent != null)
                            {
                                if (!string.IsNullOrWhiteSpace(hoTenNhan)) recent.HoTen = hoTenNhan.Trim();
                                if (!string.IsNullOrWhiteSpace(diaChiNhan)) recent.DiaChi = diaChiNhan.Trim();

                                // ✅ giữ status 0, đơn chờ admin
                                recent.GhiChu = "Khách mở lại trang QR (MB Bank) - chờ xác nhận";
                                _context.SaveChanges();

                                return RedirectToAction("BankTransfer", new { maHd = recent.MaHd });
                            }

                            var (hd, _) = CreateOrderFromCart(
                                maKh!, "MB_BANK",
                                "Đặt hàng - chuyển khoản MB Bank (chờ xác nhận)",
                                hoTenNhan, diaChiNhan, dienThoai, email,
                                truKhoNgay: true
                            );

                            // không clear giỏ (theo code bạn muốn)
                            return RedirectToAction("BankTransfer", new { maHd = hd.MaHd });
                        }

                    case "VNPAY":
                        {
                            var (hd, tongTien) = CreateOrderFromCart(
                                maKh!, "VNPAY",
                                "Đặt hàng - chọn VNPAY (chưa thanh toán)",
                                hoTenNhan, diaChiNhan, dienThoai, email,
                                truKhoNgay: true
                            );

                            var vnRequest = new VnPayRequest
                            {
                                OrderId = hd.MaHd.ToString(),
                                Amount = tongTien,
                                OrderInfo = $"Thanh toán đơn hàng #{hd.MaHd}"
                            };

                            var paymentUrl = _vnPayService.CreatePaymentUrl(vnRequest, HttpContext);
                            return Redirect(paymentUrl);
                        }

                    default:
                        TempData["Message"] = "Phương thức thanh toán không hợp lệ.";
                        return RedirectToAction("Index", "Checkout");
                }
            }
            catch (Exception ex)
            {
                TempData["Message"] = ex.Message;
                return RedirectToAction("Index", "Cart");
            }
        }

        // ================== MB BANK confirm ==================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmMbBankPaid(int maHd)
        {
            var maKh = GetMaKhOrRedirect(out var redirect);
            if (redirect != null) return redirect;

            using var tx = _context.Database.BeginTransaction();
            try
            {
                var hd = _context.HoaDons.FirstOrDefault(x => x.MaHd == maHd);
                if (hd == null) return NotFound();

                if (hd.MaKh != maKh) return Forbid();

                if (hd.CachThanhToan != "MB_BANK")
                {
                    TempData["Message"] = "Đơn hàng không hợp lệ để xác nhận chuyển khoản.";
                    return RedirectToAction("Index", "Checkout");
                }

                // ✅ theo flow của bạn: khách confirm xong vẫn để 0 (chờ admin)
                hd.MaTrangThai = 0;

                EnsureStockDeductedForOrder(hd.MaHd);
                ApplyTongTienByStatus(hd); // 0 => âm

                var note = $"Khách xác nhận đã chuyển khoản lúc {DateTime.Now:dd/MM/yyyy HH:mm}";
                hd.GhiChu = string.IsNullOrWhiteSpace(hd.GhiChu) ? note : (hd.GhiChu + " | " + note);

                _context.SaveChanges();
                tx.Commit();

                _cart.Clear();
                TempData["Message"] = "Xác nhận chuyển khoản thành công! (Đã trừ tồn kho) - Đơn chờ admin.";
                return RedirectToAction("Index", "Cart");
            }
            catch (Exception ex)
            {
                tx.Rollback();
                TempData["Message"] = ex.Message;
                return RedirectToAction("Index", "Cart");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CancelMbBank(int maHd)
        {
            TempData["Message"] = "Bạn đã hủy thao tác chuyển khoản. Vui lòng chọn phương thức thanh toán khác.";
            return RedirectToAction("Index", "Checkout");
        }

        // ================== Trang QR MB ==================
        public IActionResult BankTransfer(int maHd)
        {
            var hd = _context.HoaDons.FirstOrDefault(x => x.MaHd == maHd);
            if (hd == null) return NotFound();

            var details = _context.ChiTietHds.Where(x => x.MaHd == maHd).ToList();
            if (details.Count == 0) return NotFound();

            decimal tong = 0m;
            foreach (var d in details)
            {
                decimal donGia = Convert.ToDecimal(d.DonGia);
                decimal giamPt = ClampPercent(Convert.ToDecimal(d.GiamGia));
                var giaSauGiam = CalcGiaSauGiam(donGia, giamPt);
                tong += giaSauGiam * d.SoLuong;
            }

            long amount = (long)Math.Round(tong, 0, MidpointRounding.AwayFromZero);
            if (amount < 0) amount = 0;

            var addInfo = $"Thanh toan HD {maHd}";

            var qrUrl = VietQrHelper.BuildQrImageUrl(
                _vietQr.AcqId,
                _vietQr.AccountNo,
                _vietQr.Template,
                amount,
                addInfo,
                _vietQr.AccountName
            );

            var vm = new BankTransferVM
            {
                MaHd = maHd,
                Amount = amount,
                AddInfo = addInfo,
                QrImageUrl = qrUrl,
                AcqId = _vietQr.AcqId,
                AccountNo = _vietQr.AccountNo,
                AccountName = _vietQr.AccountName
            };

            return View(vm);
        }

        // ================== VNPAY RETURN ==================
        [HttpGet]
        [Route("checkout/vnpay-return")]
        public IActionResult VnPayReturn()
        {
            var response = _vnPayService.PaymentExecute(Request.Query);

            // Khách hủy thanh toán
            if (response.ResponseCode == "24")
            {
                if (int.TryParse(response.OrderId, out var maHd))
                {
                    using var tx = _context.Database.BeginTransaction();
                    try
                    {
                        var hd = _context.HoaDons
                            .Include(x => x.ChiTietHds)
                            .FirstOrDefault(x => x.MaHd == maHd);

                        if (hd != null)
                        {
                            RestoreStockIfDeducted(hd);

                            hd.MaTrangThai = -1;
                            ApplyTongTienByStatus(hd); // -1 => âm

                            hd.GhiChu = string.IsNullOrWhiteSpace(hd.GhiChu)
                                ? "Khách hủy thanh toán qua VNPAY"
                                : (hd.GhiChu + " | Khách hủy thanh toán qua VNPAY");

                            _context.SaveChanges();
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                    }
                }

                return View("VnPayCancel", response);
            }

            // Thành công
            if (response.Success)
            {
                if (int.TryParse(response.OrderId, out var maHd))
                {
                    using var tx = _context.Database.BeginTransaction();
                    try
                    {
                        var hd = _context.HoaDons.FirstOrDefault(x => x.MaHd == maHd);
                        if (hd != null)
                        {
                            hd.MaTrangThai = 1;          // ✅ đã thanh toán
                            EnsureStockDeductedForOrder(hd.MaHd);

                            ApplyTongTienByStatus(hd);   // ✅ 1 => dương

                            hd.GhiChu = $"Thanh toán VNPAY thành công. Mã GD: {response.TransactionNo} | {hd.GhiChu}";
                            _context.SaveChanges();
                        }

                        tx.Commit();
                    }
                    catch (Exception ex)
                    {
                        tx.Rollback();
                        TempData["Message"] = ex.Message;
                        return View("VnPayFail", response);
                    }
                }

                _cart.Clear();
                return View("VnPaySuccess", response);
            }

            return View("VnPayFail", response);
        }
    }
}
