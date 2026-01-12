using Microsoft.AspNetCore.Mvc;
using QLBH.Models;
using QLBH.ViewModels;
using System.Linq;

namespace QLBH.ViewComponents
{
    public class MenuLoaiViewComponent : ViewComponent
    {
        private readonly TPTshop2025Context db;

        public MenuLoaiViewComponent(TPTshop2025Context context)
        {
            db = context;
        }

        public IViewComponentResult Invoke()
        {
            var data = db.Loais
                .Select(lo => new MenuLoaiVM
                {
                    MaLoai = lo.MaLoai,
                    TenLoai = lo.TenLoai,
                    SoLuong = lo.HangHoas.Count()
                }).ToList();

            return View(data);
        }
    }
}
