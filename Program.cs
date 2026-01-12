using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.EntityFrameworkCore;
// === Sửa namespace cho đúng với project của bạn ===
using QLBH.Models;  // ví dụ: tesst.Models, QLSV.Models, ShopMvc.Models
using QLBH.Payment;
using QLBH.Services;   // << THÊM DÒNG NÀY
using QLBH.ViewModels;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// ========== DATABASE ==========
builder.Services.AddDbContext<TPTshop2025Context>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// ========== SERVICES ==========
builder.Services.AddControllersWithViews();  // vì MVC có Views
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();            // có thể bật Swagger song song MVC
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<IVnPayService, VnPayService>();
builder.Services.AddAuthentication("AdminScheme")
    .AddCookie("AdminScheme", options =>
    {
        options.LoginPath = "/Admin/Account/Login";        // khi chưa login mà vào Admin
        options.AccessDeniedPath = "/Admin/Account/AccessDenied";
        options.Cookie.Name = "AdminAuthCookie";
    });

builder.Services.AddAuthorization();
builder.Services.Configure<VietQrOptions>(builder.Configuration.GetSection("VietQR"));

// ========== APP BUILD ==========
var app = builder.Build();

// ========== MIDDLEWARE ==========
app.UseSwagger();
app.UseSession();

app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "MyProject MVC v1");
});

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseStaticFiles();

app.UseAuthentication();   // <--- thêm dòng này

app.UseAuthorization();

// Route cho Areas đặt TRƯỚC default
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();