using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBH.Models;
using QLBH.ViewModels;
using System;
using System.IO;
using System.Linq;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme")]
    public class HangHoaController : Controller
    {
        private readonly TPTshop2025Context _context;
        private readonly IWebHostEnvironment _env;

        // ⚠ Tên trang phải KHỚP với cột TenTrang trong bảng TrangWeb
        // Ví dụ: trong TrangWeb:
        //   MaTrang = "HH"
        //   TenTrang = "Quản lý rau củ quả"
        private const string TEN_TRANG_QUYEN = "Quản lý rau củ quả";

        public HangHoaController(TPTshop2025Context context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // ========== DANH SÁCH RAU CỦ + PHÂN TRANG ==========
        public IActionResult Index(string search, int page = 1, int pageSize = 10)
        {
            // chỉ cho vào nếu có quyền Xem
            if (!HasPermission("Xem"))
                return Forbid();

            var query = _context.HangHoas
                .Include(h => h.MaLoaiNavigation)
                .Include(h => h.MaNccNavigation)
                .AsQueryable();

            // Nếu có từ khoá tìm kiếm (tên rau, tên loại, nhà cung cấp…)
            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(h =>
                    h.TenHh.Contains(search) ||                    // tên rau: Cải bó xôi, Cà chua, Dưa leo...
                    h.TenAlias.Contains(search) ||                 // alias SEO
                    h.MaLoaiNavigation.TenLoai.Contains(search) || // loại: Rau lá, Rau củ, Trái cây...
                    h.MaNccNavigation.TenCongTy.Contains(search)   // nhà cung cấp
                );
            }

            // Phân trang
            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            var items = query
                .OrderByDescending(h => h.MaHh)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var vm = new HangHoaListVM
            {
                Items = items,
                Page = page,
                TotalPages = totalPages
            };

            // Trả lại từ khóa để giữ ô search
            ViewBag.Search = search;

            // quyền để View ẩn/hiện nút
            ViewBag.CanCreate = HasPermission("Them");
            ViewBag.CanEdit = HasPermission("Sua");
            ViewBag.CanDelete = HasPermission("Xoa");

            return View(vm);
        }

        // ========== THÊM SẢN PHẨM RAU CỦ ==========
        public IActionResult Create()
        {
            if (!HasPermission("Them"))
                return Forbid();

            LoadDropdown();
            return View(new HangHoaAdminVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(HangHoaAdminVM model)
        {
            if (!HasPermission("Them"))
                return Forbid();

            if (!ModelState.IsValid)
            {
                LoadDropdown();
                return View(model);
            }

            var hh = new HangHoa
            {
                TenHh = model.TenHh,               // ví dụ: "Cải bó xôi Đà Lạt"
                TenAlias = model.TenAlias,         // URL thân thiện
                MaLoai = model.MaLoai,             // loại rau: rau lá, rau củ, trái cây…
                MoTaDonVi = model.MoTaDonVi,       // đơn vị: "kg", "bó", "túi 500g"…
                DonGia = model.DonGia,             // giá theo đơn vị (thường là giá/kg)
                NgaySx = model.NgaySx,             // có thể hiểu là ngày thu hoạch / ngày nhập kho
                GiamGia = model.GiamGia,
                SoLanXem = model.SoLanXem,
                MoTa = model.MoTa,                 // mô tả: độ tươi, nơi trồng, tiêu chuẩn VietGAP...
                MaNcc = model.MaNcc,               // nhà vườn / hợp tác xã cung cấp

                // 🥬 field mới cho bán rau
                NgayHetHan = model.NgayHetHan,     // ngày hết hạn / nên dùng trước
                SoLuong = model.SoLuong            // tồn kho hiện tại
            };

            if (model.HinhUpload != null && model.HinhUpload.Length > 0)
            {
                hh.Hinh = SaveImage(model.HinhUpload);
            }

            _context.HangHoas.Add(hh);
            _context.SaveChanges();

            TempData["msg"] = "Thêm sản phẩm rau củ thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ========== SỬA THÔNG TIN RAU CỦ ==========
        public IActionResult Edit(int id)
        {
            if (!HasPermission("Sua"))
                return Forbid();

            var hh = _context.HangHoas.Find(id);
            if (hh == null) return NotFound();

            var vm = new HangHoaAdminVM
            {
                MaHh = hh.MaHh,
                TenHh = hh.TenHh,
                TenAlias = hh.TenAlias,
                MaLoai = hh.MaLoai,
                MoTaDonVi = hh.MoTaDonVi,
                DonGia = hh.DonGia,
                HinhCu = hh.Hinh,
                NgaySx = hh.NgaySx,
                GiamGia = hh.GiamGia,
                SoLanXem = hh.SoLanXem,
                MoTa = hh.MoTa,
                MaNcc = hh.MaNcc,

                // 🥬 field mới
                NgayHetHan = hh.NgayHetHan,
                SoLuong = hh.SoLuong
            };

            LoadDropdown();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, HangHoaAdminVM model)
        {
            if (!HasPermission("Sua"))
                return Forbid();

            if (id != model.MaHh) return NotFound();

            if (!ModelState.IsValid)
            {
                LoadDropdown();
                return View(model);
            }

            var hh = _context.HangHoas.Find(id);
            if (hh == null) return NotFound();

            hh.TenHh = model.TenHh;
            hh.TenAlias = model.TenAlias;
            hh.MaLoai = model.MaLoai;
            hh.MoTaDonVi = model.MoTaDonVi;
            hh.DonGia = model.DonGia;
            hh.NgaySx = model.NgaySx;
            hh.GiamGia = model.GiamGia;
            hh.SoLanXem = model.SoLanXem;
            hh.MoTa = model.MoTa;
            hh.MaNcc = model.MaNcc;

            // 🥬 update thêm 2 field mới
            hh.NgayHetHan = model.NgayHetHan;
            hh.SoLuong = model.SoLuong;

            if (model.HinhUpload != null && model.HinhUpload.Length > 0)
            {
                hh.Hinh = SaveImage(model.HinhUpload);
            }

            _context.SaveChanges();

            TempData["msg"] = "Cập nhật thông tin rau củ thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ========== XÓA RAU / SẢN PHẨM ==========
        public IActionResult Delete(int id)
        {
            if (!HasPermission("Xoa"))
                return Forbid();

            var hh = _context.HangHoas
                .Include(h => h.MaLoaiNavigation)
                .Include(h => h.MaNccNavigation)
                .FirstOrDefault(h => h.MaHh == id);

            if (hh == null) return NotFound();

            return View(hh);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            if (!HasPermission("Xoa"))
                return Forbid();

            var hh = _context.HangHoas.Find(id);
            if (hh == null) return NotFound();

            _context.HangHoas.Remove(hh);
            _context.SaveChanges();

            TempData["msg"] = "Xóa sản phẩm rau củ thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ========== HÀM PHỤ: DROPDOWN LOẠI & NHÀ CUNG CẤP ==========
        private void LoadDropdown()
        {
            // Loại rau: Rau lá, Rau củ, Trái cây, Rau gia vị...
            ViewBag.MaLoai = new SelectList(
                _context.Loais.OrderBy(l => l.TenLoai),
                "MaLoai", "TenLoai");

            // Nhà cung cấp: Hợp tác xã, nông trại, nhà vườn...
            ViewBag.MaNcc = new SelectList(
                _context.NhaCungCaps.OrderBy(n => n.TenCongTy),
                "MaNcc", "TenCongTy");
        }

        // ========== LƯU HÌNH ẢNH RAU ==========
        private string SaveImage(IFormFile file)
        {
            var uploadFolder = Path.Combine(_env.WebRootPath, "images", "hanghoa");
            if (!Directory.Exists(uploadFolder))
            {
                Directory.CreateDirectory(uploadFolder);
            }

            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(uploadFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            return fileName;
        }

        // ========== KIỂM TRA PHÂN QUYỀN ==========
        private bool HasPermission(string action)
        {
            // Lấy mã phòng ban từ claim
            var maPb = User.FindFirst("MaPb")?.Value;
            if (string.IsNullOrEmpty(maPb)) return false;

            // 🔥 Quản lý luôn full quyền
            if (maPb == "QL") return true;

            // Tìm TrangWeb theo TÊN, không dựa vào URL
            // Nhớ đảm bảo bảng TrangWeb có dòng:
            //  TenTrang = "Quản lý rau củ quả"
            var trang = _context.TrangWebs
                .FirstOrDefault(t => t.TenTrang == TEN_TRANG_QUYEN);

            if (trang == null) return false;

            var pq = _context.PhanQuyens
                .FirstOrDefault(p => p.MaPb == maPb && p.MaTrang == trang.MaTrang);

            if (pq == null) return false;

            return action switch
            {
                "Xem" => pq.Xem,
                "Them" => pq.Them,
                "Sua" => pq.Sua,
                "Xoa" => pq.Xoa,
                _ => false
            };
        }
    }
}
