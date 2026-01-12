using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using QLBH.Models;
using QLBH.Services;
using System.Linq;

namespace QLBH.Controllers
{
    public class CartController : Controller
    {
        private readonly TPTshop2025Context _db;
        private readonly CartService _cart;

        public CartController(TPTshop2025Context db, CartService cart)
        {
            _db = db;
            _cart = cart;
        }

        // ==============================
        // THÊM SẢN PHẨM VÀO GIỎ
        // ==============================
        [HttpGet]
        public IActionResult Add(int id)
        {
            return Add(id, 1);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Add(int id, int quantity)
        {
            if (quantity < 1) quantity = 1;

            var hh = _db.HangHoas.FirstOrDefault(x => x.MaHh == id);
            if (hh == null) return NotFound();

            // ✅ chặn theo tồn kho
            if (hh.SoLuong <= 0)
            {
                TempData["Error"] = "Sản phẩm đã hết hàng.";
                return RedirectToAction("Index");
            }

            if (quantity > hh.SoLuong) quantity = hh.SoLuong;

            // ✅ AddToCart phải lưu đúng % giảm từ DB (hh.GiamGia)
            _cart.AddToCart(hh, quantity);

            TempData["Success"] = "Đã thêm sản phẩm vào giỏ hàng.";
            return RedirectToAction("Index");
        }

        // ==============================
        // HIỂN THỊ GIỎ HÀNG
        // ==============================
        public IActionResult Index()
        {
            var cart = _cart.GetCart();
            if (cart == null) cart = new();

            bool changed = false;

            foreach (var item in cart.ToList())
            {
                // ✅ lấy tồn + giá + % giảm mới nhất từ DB
                var data = _db.HangHoas
                    .Where(x => x.MaHh == item.MaHh)
                    .Select(x => new
                    {
                        Ton = x.SoLuong,
                        DonGia = x.DonGia,
                        GiamGiaPhanTram = x.GiamGia
                    })
                    .FirstOrDefault();

                // sản phẩm bị xóa khỏi DB
                if (data == null)
                {
                    _cart.Remove(item.MaHh);
                    changed = true;
                    TempData["Error"] = "Có sản phẩm không còn tồn tại nên đã bị xóa khỏi giỏ.";
                    continue;
                }

                int ton = data.Ton;
                item.SoLuongTon = ton;

                // ✅ refresh giá + % giảm (Admin nhập %)
                var newDonGia = Convert.ToDecimal(data.DonGia ?? 0d);
                var newGiamPt = Convert.ToDecimal(data.GiamGiaPhanTram);



                // clamp % giảm
                if (newGiamPt < 0) newGiamPt = 0;
                if (newGiamPt > 99) newGiamPt = 99;

                if (item.DonGia != newDonGia || item.GiamGiaPhanTram != newGiamPt)
                {
                    item.DonGia = newDonGia;
                    item.GiamGiaPhanTram = newGiamPt;
                    changed = true;
                }

                // ✅ hết hàng -> remove khỏi giỏ
                if (ton <= 0)
                {
                    _cart.Remove(item.MaHh);
                    changed = true;
                    TempData["Error"] = "Có sản phẩm đã hết hàng nên đã bị xóa khỏi giỏ.";
                    continue;
                }

                // ✅ trong giỏ > tồn -> ép xuống tồn
                if (item.SoLuong > ton)
                {
                    item.SoLuong = ton; // chỉnh trực tiếp
                    changed = true;
                    TempData["Error"] = "Có sản phẩm vượt tồn kho, hệ thống đã tự điều chỉnh lại.";
                }

                if (item.SoLuong < 1)
                {
                    item.SoLuong = 1;
                    changed = true;
                }
            }

            // ✅ nếu có chỉnh giá/%/tồn/quantity -> lưu lại session
            if (changed)
            {
                _cart.SaveCart(cart);
                cart = _cart.GetCart();
            }

            // ✅ tổng tiền = giá sau giảm * số lượng (CartService.GetTotal phải đúng)
            ViewBag.TongTien = _cart.GetTotal();
            ViewBag.Error = TempData["Error"];
            ViewBag.Success = TempData["Success"];

            return View(cart);
        }

        // ==============================
        // CẬP NHẬT SỐ LƯỢNG
        // ==============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(int id, int quantity)
        {
            if (quantity < 1) quantity = 1;

            var hh = _db.HangHoas.FirstOrDefault(x => x.MaHh == id);
            if (hh == null)
            {
                TempData["Error"] = "Sản phẩm không tồn tại.";
                return RedirectToAction("Index");
            }

            int ton = hh.SoLuong;

            if (ton <= 0)
            {
                _cart.Remove(id);
                TempData["Error"] = "Sản phẩm đã hết hàng và đã bị xóa khỏi giỏ.";
                return RedirectToAction("Index");
            }

            if (quantity > ton)
            {
                quantity = ton;
                TempData["Error"] = $"Số lượng vượt tồn kho. Đã tự giảm về tối đa {ton}.";
            }
            else
            {
                TempData["Success"] = "Đã cập nhật số lượng.";
            }

            _cart.UpdateQuantity(id, quantity);
            return RedirectToAction("Index");
        }

        // ==============================
        // XÓA 1 SẢN PHẨM
        // ==============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int id)
        {
            _cart.Remove(id);
            TempData["Success"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
            return RedirectToAction("Index");
        }

        // ==============================
        // CHUYỂN SANG TRANG CHECKOUT
        // ==============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Checkout()
        {
            var cart = _cart.GetCart();

            if (cart == null || cart.Count == 0)
            {
                TempData["Error"] = "Giỏ hàng trống, không thể thanh toán.";
                return RedirectToAction("Index");
            }

            var maKh = HttpContext.Session.GetString("MaKh") ?? HttpContext.Session.GetString("MaKH");
            if (string.IsNullOrEmpty(maKh))
            {
                TempData["Error"] = "Bạn cần đăng nhập để thanh toán.";
                return RedirectToAction("Login", "Account");
            }

            return RedirectToAction("Index", "Checkout");
        }
    }
}
