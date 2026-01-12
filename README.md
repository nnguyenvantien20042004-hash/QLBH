<div align="center">

# 🛒 QLBH - Hệ Thống Quản Lý Bán Hàng

**Ứng dụng thương mại điện tử hiện đại được xây dựng với ASP.NET Core 8.0 MVC**

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-8.0-512BD4)](https://asp.net/)
[![EF Core](https://img.shields.io/badge/EF%20Core-9.0-512BD4)](https://docs.microsoft.com/ef/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-2019+-CC2927?logo=microsoft-sql-server)](https://www.microsoft.com/sql-server)

[Tính Năng](#-tính-năng) • [Cài Đặt](#️-cài-đặt) • [Cấu Hình](#-cấu-hình) • [Sử Dụng](#-sử-dụng)

</div>

---

## 📝 Giới Thiệu

**QLBH** là hệ thống quản lý bán hàng trực tuyến đầy đủ tính năng với giao diện hiện đại, hỗ trợ thanh toán đa dạng và hệ thống quản trị mạnh mẽ.

## ✨ Tính Năng

<table>
<tr>
<td width="50%">

### 🛒 Khách Hàng
- 🔍 Tìm kiếm & lọc sản phẩm
- 🛍️ Giỏ hàng thông minh
- 💳 Thanh toán: COD, VNPAY, VietQR
- 👤 Quản lý tài khoản & lịch sử đơn
- ⭐ Đánh giá & yêu thích sản phẩm

</td>
<td width="50%">

### 👨‍💼 Quản Trị
- 📊 Dashboard thống kê trực quan
- 📦 Quản lý sản phẩm & kho
- 📋 Xử lý đơn hàng
- 👥 Quản lý khách hàng & nhân viên
- 🔐 Phân quyền & bảo mật

</td>
</tr>
</table>

## 🛠️ Công Nghệ

```
Backend:     ASP.NET Core 8.0 MVC • EF Core 9.0 • SQL Server
Frontend:    Razor Pages • Bootstrap • jQuery
Payment:     VNPAY • VietQR
Security:    Cookie Authentication • Role-based Authorization
```

## ⚙️ Cài Đặt

### 1️⃣ Clone & Restore

```bash
git clone [repository-url]
cd QLBH
dotnet restore
```

### 2️⃣ Cấu Hình Database

Cập nhật `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "Default": "Server=YOUR_SERVER;Database=TPTshop2025;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

Tạo database:

```bash
dotnet ef database update
```

### 3️⃣ Chạy Ứng Dụng

```bash
dotnet run
```

🌐 Truy cập: `https://localhost:5098`

## 🔐 Cấu Hình

### 💳 Thanh Toán VNPAY

Đăng ký tại [sandbox.vnpayment.vn](https://sandbox.vnpayment.vn) và cập nhật:

```json
"VnPay": {
  "TmnCode": "YOUR_TMN_CODE",
  "HashSecret": "YOUR_HASH_SECRET",
  "ReturnUrl": "http://localhost:5098/checkout/vnpay-return"
}
```

### 🏦 VietQR

```json
"VietQR": {
  "AcqId": 970422,
  "AccountNo": "YOUR_ACCOUNT_NUMBER",
  "AccountName": "YOUR_ACCOUNT_NAME"
}
```

## 📂 Cấu Trúc

```
QLBH/
├── 📁 Areas/Admin/          → Quản trị viên
├── 📁 Controllers/          → Logic nghiệp vụ
├── 📁 Models/              → Database entities
├── 📁 ViewModels/          → View models
├── 📁 Views/               → Razor templates
├── 📁 Services/            → Business services
├── 📁 wwwroot/             → Static files & images
└── 📄 Program.cs           → Entry point
```

## 🚀 Sử Dụng

### � Tài Khoản Mặc Định

| Vai trò | Username | Password |
|---------|----------|----------|
| Admin | `admin` | `admin123` |
| Customer | `customer1` | `customer123` |

> ⚠️ **Quan trọng**: Đổi mật khẩu ngay sau khi cài đặt!

### 🛍️ Quy Trình Mua Hàng

1. Đăng ký/Đăng nhập → `/Account/Login`
2. Duyệt & thêm sản phẩm vào giỏ
3. Thanh toán → `/Checkout`
4. Theo dõi đơn hàng → `/DonHang`

### ⚙️ Quản Trị

1. Đăng nhập Admin → `/Admin/Account/Login`
2. Quản lý sản phẩm, đơn hàng, khách hàng
3. Xem báo cáo & thống kê

## 📊 Database

**TPTshop2025** bao gồm các bảng chính:

`HangHoa` • `Loai` • `KhachHang` • `HoaDon` • `ChiTietHD` • `NhaCungCap` • `NhanVien` • `TrangThai` • `DanhGia` • `YeuThich`

## 🧪 Testing

```bash
# Unit tests
dotnet test

# Swagger API
http://localhost:5098/swagger
```

## 🚀 Deployment

### IIS

```bash
dotnet publish -c Release -o ./publish
```

Sau đó tạo Application Pool và Website trong IIS Manager.

### Azure

1. Tạo Azure Web App + SQL Database
2. Cập nhật connection string
3. Deploy từ Visual Studio/GitHub Actions

## 🔧 Xử Lý Lỗi

| Lỗi | Giải pháp |
|-----|-----------|
| Database connection | Kiểm tra connection string & SQL Server |
| Migration failed | `dotnet ef database drop && dotnet ef database update` |
| 404 static files | Thêm `app.UseStaticFiles()` trong `Program.cs` |
| Auth không hoạt động | Đảm bảo thứ tự: `UseAuthentication()` → `UseAuthorization()` |

## 🔒 Bảo Mật

✅ SQL Injection protection  
✅ XSS protection  
✅ CSRF protection  
✅ Password hashing  
✅ HTTPS enforcement  
✅ Role-based authorization

## 🎯 Roadmap

### 📌 Version 1.1
- [ ] Tích hợp Momo Payment
- [ ] Chat trực tuyến (SignalR)
- [ ] Thông báo real-time
- [ ] Upload ảnh đánh giá

### 📌 Version 2.0
- [ ] Mobile App
- [ ] Đa ngôn ngữ
- [ ] AI gợi ý sản phẩm
- [ ] Phân tích nâng cao

## 📚 Dependencies

| Package | Version |
|---------|---------|
| Microsoft.EntityFrameworkCore | 9.0.10 |
| Microsoft.EntityFrameworkCore.SqlServer | 9.0.10 |
| Microsoft.EntityFrameworkCore.Tools | 9.0.10 |
| Swashbuckle.AspNetCore | 10.0.1 |

## 🤝 Đóng Góp

Contributions are welcome! 

```bash
git checkout -b feature/AmazingFeature
git commit -m 'Add AmazingFeature'
git push origin feature/AmazingFeature
```

Sau đó tạo Pull Request.

## 📄 License

MIT License - xem file [LICENSE](LICENSE) để biết thêm chi tiết.

## 📞 Liên Hệ

📧 Email: [your-email@example.com]  
🌐 Website: [your-website.com]  
💻 GitHub: [github.com/your-username]

---

<div align="center">

**Phát triển với ❤️ bởi đội ngũ QLBH**

⭐ Star repo nếu bạn thấy hữu ích!

</div>
