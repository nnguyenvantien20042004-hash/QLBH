using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using QLBH.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace QLBH.Services
{
    public class CartService
    {
        private readonly IHttpContextAccessor _http;

        // cookie prefix
        private const string CART_PREFIX = "MYCART_";
        private const string GUEST_KEY = "MYCART_GUEST";

        public CartService(IHttpContextAccessor http)
        {
            _http = http;
        }

        private HttpContext Ctx => _http.HttpContext!;

        // ✅ Lấy MaKH trong session (bạn đang dùng MaKH / MaKh nên lấy cả 2)
        private string? CurrentMaKh =>
            Ctx.Session.GetString("MaKH") ?? Ctx.Session.GetString("MaKh");

        // ✅ Key giỏ theo tài khoản
        private string CartKey => string.IsNullOrWhiteSpace(CurrentMaKh)
            ? GUEST_KEY
            : (CART_PREFIX + CurrentMaKh);

        // ====== COOKIE READ/WRITE ======
        private List<CartItem> ReadCart(string key)
        {
            var json = Ctx.Request.Cookies[key];
            if (string.IsNullOrWhiteSpace(json)) return new List<CartItem>();
            return JsonConvert.DeserializeObject<List<CartItem>>(json) ?? new List<CartItem>();
        }

        private void WriteCart(string key, List<CartItem> cart)
        {
            var json = JsonConvert.SerializeObject(cart);

            var opt = new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                Expires = DateTimeOffset.Now.AddDays(7),
                SameSite = SameSiteMode.Lax
            };

            Ctx.Response.Cookies.Append(key, json, opt);
        }

        private void DeleteCart(string key)
        {
            Ctx.Response.Cookies.Delete(key);
        }

        // ====== API ======
        public List<CartItem> GetCart()
        {
            return ReadCart(CartKey);
        }

        public void SaveCart(List<CartItem> cart)
        {
            WriteCart(CartKey, cart);
        }

        public void AddToCart(HangHoa hh, int quantity)
        {
            if (quantity < 1) quantity = 1;

            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.MaHh == hh.MaHh);

            var donGia = Convert.ToDecimal(hh.DonGia);
            var giamPt = Convert.ToDecimal(hh.GiamGia);
            if (giamPt < 0) giamPt = 0;
            if (giamPt > 99) giamPt = 99;

            if (item == null)
            {
                cart.Add(new CartItem
                {
                    MaHh = hh.MaHh,
                    TenHh = hh.TenHh,
                    Hinh = hh.Hinh ?? "",
                    DonGia = donGia,
                    GiamGiaPhanTram = giamPt,
                    SoLuong = quantity,
                    SoLuongTon = hh.SoLuong
                });
            }
            else
            {
                item.SoLuong += quantity;
            }

            SaveCart(cart);
        }

        public void UpdateQuantity(int maHh, int quantity)
        {
            if (quantity < 1) quantity = 1;

            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.MaHh == maHh);
            if (item != null)
            {
                item.SoLuong = quantity;
                SaveCart(cart);
            }
        }

        public void Remove(int maHh)
        {
            var cart = GetCart();
            cart.RemoveAll(x => x.MaHh == maHh);
            SaveCart(cart);
        }

        public int GetCount()
        {
            return GetCart().Sum(x => x.SoLuong);
        }

        public decimal GetTotal()
        {
            var cart = GetCart();
            decimal total = 0;

            foreach (var i in cart)
            {
                var g = i.GiamGiaPhanTram;
                if (g < 0) g = 0;
                if (g > 99) g = 99;

                var giaSau = i.DonGia * (100m - g) / 100m;
                total += giaSau * i.SoLuong;
            }
            return total;
        }

        public void Clear()
        {
            DeleteCart(CartKey);
        }

        // ==============================
        // (TUỲ CHỌN) CHUYỂN GIỎ KHÁCH -> GIỎ USER SAU KHI LOGIN
        // ==============================
        public void MigrateGuestToUser()
        {
            var maKh = CurrentMaKh;
            if (string.IsNullOrWhiteSpace(maKh)) return;

            var guestCart = ReadCart(GUEST_KEY);
            if (guestCart.Count == 0) return;

            var userKey = CART_PREFIX + maKh;
            var userCart = ReadCart(userKey);

            // merge: cộng dồn theo MaHh
            foreach (var g in guestCart)
            {
                var u = userCart.FirstOrDefault(x => x.MaHh == g.MaHh);
                if (u == null) userCart.Add(g);
                else u.SoLuong += g.SoLuong;
            }

            WriteCart(userKey, userCart);
            DeleteCart(GUEST_KEY); // xoá giỏ khách sau khi chuyển
        }
    }
}
