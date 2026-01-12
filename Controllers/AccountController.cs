using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH.Models;
using QLBH.ViewModels;

namespace QLBH.Controllers
{
    public class AccountController : Controller
    {
        private readonly TPTshop2025Context _context;

        public AccountController(TPTshop2025Context context)
        {
            _context = context;
        }

        // ========== ĐĂNG KÝ ==========
        [HttpGet]
        public IActionResult DangKy()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangKy(DangKyVM model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Kiểm tra trùng mã KH
            bool maKhExists = await _context.KhachHangs
                .AnyAsync(k => k.MaKh == model.MaKh);
            if (maKhExists)
            {
                ModelState.AddModelError("MaKh", "Mã khách hàng đã tồn tại, vui lòng chọn mã khác.");
                return View(model);
            }

            // Kiểm tra trùng email
            bool emailExists = await _context.KhachHangs
                .AnyAsync(k => k.Email == model.Email);
            if (emailExists)
            {
                ModelState.AddModelError("Email", "Email đã được sử dụng cho tài khoản khác.");
                return View(model);
            }

            // Tạo entity KhachHang
            var kh = new KhachHang
            {
                MaKh = model.MaKh,
                HoTen = model.HoTen,
                GioiTinh = model.GioiTinh,
                DiaChi = model.DiaChi,
                DienThoai = model.DienThoai,
                Email = model.Email,
                NgaySinh = model.NgaySinh ?? DateTime.Now,
                MatKhau = MaHoaMD5(model.MatKhau),
                HieuLuc = true,
                VaiTro = 0,           // 0 = khách thường (tùy quy ước)
                RandomKey = Guid.NewGuid().ToString()
            };

            _context.KhachHangs.Add(kh);
            await _context.SaveChangesAsync();

            // Đăng nhập luôn sau khi đăng ký
            HttpContext.Session.SetString("MaKH", kh.MaKh);
            HttpContext.Session.SetString("TenKH", kh.HoTen ?? "");

            return RedirectToAction("Index", "Home");
        }

        // ========== ĐĂNG NHẬP ==========
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(DangNhapVM model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string mk = MaHoaMD5(model.MatKhau);

            var kh = await _context.KhachHangs
                .FirstOrDefaultAsync(k => k.MaKh == model.MaKh && k.MatKhau == mk && k.HieuLuc);

            if (kh == null)
            {
                ModelState.AddModelError(string.Empty, "Sai mã khách hàng hoặc mật khẩu, hoặc tài khoản bị khóa.");
                return View(model);
            }

            HttpContext.Session.SetString("MaKH", kh.MaKh);
            HttpContext.Session.SetString("TenKH", kh.HoTen ?? "");

            return RedirectToAction("Index", "Home");
        }

        // ========== ĐĂNG XUẤT ==========
        public IActionResult Logout()
        {
            HttpContext.Session.Remove("MaKH");
            HttpContext.Session.Remove("TenKH");
            //HttpContext.Session.Clear();

            return RedirectToAction("Index", "Home");
        }

        // ========== HỒ SƠ THÀNH VIÊN ==========
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var maKh = HttpContext.Session.GetString("MaKH");
            if (string.IsNullOrEmpty(maKh))
            {
                return RedirectToAction("Login");
            }

            var kh = await _context.KhachHangs.FirstOrDefaultAsync(k => k.MaKh == maKh);
            if (kh == null) return NotFound();

            var model = new ProfileVM
            {
                MaKh = kh.MaKh,
                HoTen = kh.HoTen,
                GioiTinh = kh.GioiTinh,
                NgaySinh = kh.NgaySinh,
                DiaChi = kh.DiaChi,
                DienThoai = kh.DienThoai,
                Email = kh.Email
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileVM model)
        {
            var maKh = HttpContext.Session.GetString("MaKH");
            if (string.IsNullOrEmpty(maKh))
            {
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var kh = await _context.KhachHangs.FirstOrDefaultAsync(k => k.MaKh == maKh);
            if (kh == null) return NotFound();

            // không cho sửa mã khách
            kh.HoTen = model.HoTen;
            kh.GioiTinh = model.GioiTinh;
            kh.NgaySinh = model.NgaySinh ?? DateTime.Now;

            kh.DiaChi = model.DiaChi;
            kh.DienThoai = model.DienThoai;
            kh.Email = model.Email;

            await _context.SaveChangesAsync();

            // cập nhật luôn tên trong session để navbar đổi
            HttpContext.Session.SetString("TenKH", kh.HoTen ?? "");

            TempData["Success"] = "Cập nhật thông tin thành công.";
            return RedirectToAction("Profile");
        }

        // ========== ĐỔI MẬT KHẨU ==========
        [HttpGet]
        public IActionResult DoiMatKhau()
        {
            var maKh = HttpContext.Session.GetString("MaKH");
            if (string.IsNullOrEmpty(maKh))
            {
                return RedirectToAction("Login");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DoiMatKhau(DoiMatKhauVM model)
        {
            var maKh = HttpContext.Session.GetString("MaKH");
            if (string.IsNullOrEmpty(maKh))
            {
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
                return View(model);

            var kh = await _context.KhachHangs.FirstOrDefaultAsync(k => k.MaKh == maKh);
            if (kh == null) return NotFound();

            string mkCuHash = MaHoaMD5(model.MatKhauCu);

            if (!string.Equals(kh.MatKhau, mkCuHash, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(string.Empty, "Mật khẩu hiện tại không đúng.");
                return View(model);
            }

            kh.MatKhau = MaHoaMD5(model.MatKhauMoi);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đổi mật khẩu thành công.";
            return RedirectToAction("Profile");
        }

        // ========== QUÊN MẬT KHẨU ==========
        [HttpGet]
        public IActionResult QuenMatKhau()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuenMatKhau(QuenMatKhauVM model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var kh = await _context.KhachHangs
                .FirstOrDefaultAsync(k => k.MaKh == model.MaKh && k.Email == model.Email);

            if (kh == null)
            {
                ModelState.AddModelError(string.Empty, "Không tìm thấy tài khoản với thông tin cung cấp.");
                return View(model);
            }

            // Tạo mật khẩu mới ngẫu nhiên (8 ký tự)
            var newPassPlain = TaoMatKhauNgauNhien(8);
            kh.MatKhau = MaHoaMD5(newPassPlain);
            await _context.SaveChangesAsync();

            // BÀI TẬP: hiện luôn mật khẩu mới trên màn hình
            ViewBag.NewPassword = newPassPlain;
            TempData["Success"] = "Mật khẩu mới đã được tạo. Hãy dùng mật khẩu dưới đây để đăng nhập và đổi lại.";

            return View();
        }

        // ========== HELPER: MÃ HÓA MD5 (DEMO) ==========
        private static string MaHoaMD5(string input)
        {
            using var md5 = MD5.Create();
            byte[] inputBytes = Encoding.UTF8.GetBytes(input ?? string.Empty);
            byte[] hashBytes = md5.ComputeHash(inputBytes);

            var sb = new StringBuilder();
            foreach (var b in hashBytes)
            {
                sb.Append(b.ToString("x2")); // hex lowercase
            }
            return sb.ToString();
        }

        // ========== HELPER: TẠO MẬT KHẨU NGẪU NHIÊN ==========
        private static string TaoMatKhauNgauNhien(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            var rnd = new Random();
            return new string(Enumerable.Repeat(chars, length)
                .Select(s => s[rnd.Next(s.Length)]).ToArray());
        }
    }
}
