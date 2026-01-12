using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using QLBH.Models;
using QLBH.ViewModels.Admin;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AccountController : Controller
    {
        private readonly TPTshop2025Context _context;

        public AccountController(TPTshop2025Context context)
        {
            _context = context;
        }

        // ========== ĐĂNG NHẬP ADMIN ==========
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(AdminLoginVM model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var nv = _context.NhanViens
                .FirstOrDefault(x =>
                    (x.MaNv == model.MaNvOrEmail || x.Email == model.MaNvOrEmail)
                    && x.MatKhau == model.MatKhau);

            if (nv == null)
            {
                ModelState.AddModelError("", "Sai tài khoản hoặc mật khẩu");
                return View(model);
            }

            // ❗ Kiểm tra trạng thái
            if (nv.TrangThai == 0)
            {
                ModelState.AddModelError("", "Tài khoản đang chờ quản lý duyệt.");
                return View(model);
            }

            if (nv.TrangThai == 2)
            {
                ModelState.AddModelError("", "Tài khoản đã bị khóa.");
                return View(model);
            }

            // Lấy phòng ban hiện tại từ PhanCong + PhongBan
            var phongBan = (from pc in _context.PhanCongs
                            join pb in _context.PhongBans on pc.MaPb equals pb.MaPb
                            where pc.MaNv == nv.MaNv
                                  && (pc.HieuLuc == true || pc.HieuLuc == null)
                            orderby pc.NgayPc descending
                            select pb).FirstOrDefault();

            var maPb = phongBan?.MaPb ?? "NV";
            var tenPb = phongBan?.TenPb ?? "Nhân viên";

            // Tạo claims
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, nv.MaNv),
                new Claim(ClaimTypes.Name, nv.HoTen ?? nv.MaNv),
                new Claim(ClaimTypes.Email, nv.Email ?? ""),
                new Claim("MaNv", nv.MaNv),
                new Claim("MaPb", maPb),
                new Claim("TenPb", tenPb),
                new Claim(ClaimTypes.Role, maPb)   // dùng cho [Authorize(Roles="...")]
            };

            var identity = new ClaimsIdentity(claims, "AdminScheme");
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync("AdminScheme", principal,
                new AuthenticationProperties { IsPersistent = model.RememberMe });

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home", new { area = "Admin" });
        }

        // ========== ĐĂNG XUẤT ADMIN ==========
        [Authorize(AuthenticationSchemes = "AdminScheme")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("AdminScheme");
            return RedirectToAction("Login");
        }

        // ========== ĐĂNG KÝ ADMIN (chờ duyệt) ==========
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public IActionResult Register(AdminRegisterVM model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (model.MatKhau != model.XacNhanMatKhau)
            {
                ModelState.AddModelError("", "Mật khẩu xác nhận không khớp");
                return View(model);
            }

            if (_context.NhanViens.Any(n => n.MaNv == model.MaNv || n.Email == model.Email))
            {
                ModelState.AddModelError("", "Mã nhân viên hoặc Email đã tồn tại");
                return View(model);
            }

            // ✔ Tạo nhân viên mới, trạng thái CHỜ DUYỆT
            var nv = new NhanVien
            {
                MaNv = model.MaNv,
                HoTen = model.HoTen,
                Email = model.Email,
                MatKhau = model.MatKhau,
                TrangThai = 0   // CHỜ QUẢN LÝ DUYỆT
            };

            _context.NhanViens.Add(nv);
            _context.SaveChanges();

            TempData["Success"] = "Đăng ký thành công! Vui lòng chờ quản lý duyệt.";
            return RedirectToAction("Login");
        }

        // ========== HỒ SƠ TÀI KHOẢN ADMIN ==========
        [Authorize(AuthenticationSchemes = "AdminScheme")]
        [HttpGet]
        public IActionResult Profile()
        {
            var maNv = User.FindFirst("MaNv")?.Value;
            if (string.IsNullOrEmpty(maNv))
            {
                return RedirectToAction("Login");
            }

            var nv = _context.NhanViens.FirstOrDefault(x => x.MaNv == maNv);
            if (nv == null) return NotFound();

            // Lấy phòng ban hiện tại (nếu có)
            var phongBan = (from pc in _context.PhanCongs
                            join pb in _context.PhongBans on pc.MaPb equals pb.MaPb
                            where pc.MaNv == maNv
                                  && (pc.HieuLuc == true || pc.HieuLuc == null)
                            orderby pc.NgayPc descending
                            select pb).FirstOrDefault();

            var vm = new AdminProfileVM
            {
                MaNv = nv.MaNv,
                HoTen = nv.HoTen,
                Email = nv.Email,
                MaPb = phongBan?.MaPb,
                TenPb = phongBan?.TenPb
            };

            return View(vm);
        }

        [Authorize(AuthenticationSchemes = "AdminScheme")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Profile(AdminProfileVM model)
        {
            var maNv = User.FindFirst("MaNv")?.Value;
            if (string.IsNullOrEmpty(maNv))
            {
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var nv = _context.NhanViens.FirstOrDefault(x => x.MaNv == maNv);
            if (nv == null) return NotFound();

            // kiểm tra trùng email với nhân viên khác
            if (!string.IsNullOrEmpty(model.Email))
            {
                bool emailExists = _context.NhanViens
                    .Any(x => x.Email == model.Email && x.MaNv != maNv);
                if (emailExists)
                {
                    ModelState.AddModelError("Email", "Email đã được dùng bởi nhân viên khác.");
                    return View(model);
                }
            }

            nv.HoTen = model.HoTen;
            nv.Email = model.Email;
            _context.SaveChanges();

            TempData["Success"] = "Cập nhật thông tin tài khoản thành công.";
            return RedirectToAction(nameof(Profile));
        }

        // ========== ĐỔI MẬT KHẨU ADMIN ==========
        [Authorize(AuthenticationSchemes = "AdminScheme")]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            var maNv = User.FindFirst("MaNv")?.Value;
            if (string.IsNullOrEmpty(maNv))
            {
                return RedirectToAction("Login");
            }

            return View(new AdminChangePasswordVM());
        }

        [Authorize(AuthenticationSchemes = "AdminScheme")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(AdminChangePasswordVM model)
        {
            var maNv = User.FindFirst("MaNv")?.Value;
            if (string.IsNullOrEmpty(maNv))
            {
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var nv = _context.NhanViens.FirstOrDefault(x => x.MaNv == maNv);
            if (nv == null) return NotFound();

            // hiện tại mật khẩu admin đang lưu plain-text
            if (!string.Equals(nv.MatKhau, model.MatKhauCu))
            {
                ModelState.AddModelError("MatKhauCu", "Mật khẩu hiện tại không đúng.");
                return View(model);
            }

            nv.MatKhau = model.MatKhauMoi;
            _context.SaveChanges();

            TempData["Success"] = "Đổi mật khẩu thành công.";
            return RedirectToAction(nameof(ChangePassword));
        }

        // ========== ACCESS DENIED ==========
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
