using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH.Models;
using System;
using System.Linq;

namespace QLBH.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme")]
    public class GopYController : Controller
    {
        private readonly TPTshop2025Context _db;

        public GopYController(TPTshop2025Context db)
        {
            _db = db;
        }

        // /Admin/GopY
        public IActionResult Index(string? search, bool? canTraLoi, int page = 1, int pageSize = 10)
        {
            // ✅ FIX: DbSet của bạn là Gopies
            IQueryable<GopY> q = _db.Gopies.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                q = q.Where(x =>
                    (x.MaGy != null && x.MaGy.Contains(search)) ||
                    (x.HoTen != null && x.HoTen.Contains(search)) ||
                    (x.Email != null && x.Email.Contains(search)) ||
                    (x.DienThoai != null && x.DienThoai.Contains(search)) ||
                    (x.NoiDung != null && x.NoiDung.Contains(search))
                );
            }

            if (canTraLoi.HasValue)
                q = q.Where(x => x.CanTraLoi == canTraLoi.Value);

            // Chưa trả lời lên trên, mới nhất trước
            q = q.OrderBy(x => x.CanTraLoi)
                 .ThenByDescending(x => x.NgayGy);

            if (page < 1) page = 1;

            int total = q.Count();
            int totalPages = (int)Math.Ceiling(total / (double)pageSize);
            if (totalPages < 1) totalPages = 1;
            if (page > totalPages) page = totalPages;

            var items = q.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.Total = total;
            ViewBag.TotalPages = totalPages;
            ViewBag.Search = search;
            ViewBag.CanTraLoi = canTraLoi;

            return View(items);
        }

        // /Admin/GopY/Details?maGy=GY001
        public IActionResult Details(string maGy)
        {
            if (string.IsNullOrWhiteSpace(maGy)) return NotFound();

            var item = _db.Gopies.FirstOrDefault(x => x.MaGy == maGy);
            if (item == null) return NotFound();

            return View(item);
        }

        // Lưu trả lời + đánh dấu đã trả lời
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult TraLoi(string maGy, string? traLoi)
        {
            if (string.IsNullOrWhiteSpace(maGy)) return NotFound();

            var item = _db.Gopies.FirstOrDefault(x => x.MaGy == maGy);
            if (item == null) return NotFound();

            traLoi = (traLoi ?? "").Trim();

            // DB: TraLoi nvarchar(50)
            if (traLoi.Length > 50)
                traLoi = traLoi.Substring(0, 50);

            item.TraLoi = string.IsNullOrWhiteSpace(traLoi) ? null : traLoi;
            item.CanTraLoi = true;

            // ✅ Nếu model bạn scaffold là DateOnly? (rất hay gặp)
            // item.NgayTl = DateOnly.FromDateTime(DateTime.Today);

            // ✅ Nếu model bạn scaffold là DateTime?
            // item.NgayTl = DateTime.Today;

            // -> Mình viết kiểu DateOnly vì project bạn đang dùng DateOnly
            item.NgayTl = DateOnly.FromDateTime(DateTime.Today);

            _db.SaveChanges();

            TempData["Success"] = "Đã lưu trả lời và đánh dấu đã trả lời.";
            return RedirectToAction("Details", new { maGy });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(string maGy)
        {
            if (string.IsNullOrWhiteSpace(maGy)) return NotFound();

            var item = _db.Gopies.FirstOrDefault(x => x.MaGy == maGy);
            if (item == null) return NotFound();

            _db.Gopies.Remove(item);
            _db.SaveChanges();

            TempData["Success"] = "Đã xoá góp ý/liên hệ.";
            return RedirectToAction("Index");
        }
    }
}
