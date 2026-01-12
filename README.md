# QLBH - Hệ Thống Quản Lý Bán Hàng

## 📝 Giới Thiệu

QLBH (Quản Lý Bán Hàng) là một ứng dụng web quản lý bán hàng trực tuyến được xây dựng trên nền tảng **ASP.NET Core 8.0 MVC**. Hệ thống cung cấp đầy đủ các tính năng cho một website thương mại điện tử hiện đại, bao gồm quản lý sản phẩm, đơn hàng, khách hàng và tích hợp thanh toán trực tuyến.

## ✨ Tính Năng Chính

### 🛒 Dành Cho Khách Hàng
- **Xem và tìm kiếm sản phẩm**: Duyệt danh mục sản phẩm theo loại, tìm kiếm, xem chi tiết
- **Giỏ hàng**: Thêm, xóa, cập nhật số lượng sản phẩm
- **Đặt hàng**: Quy trình đặt hàng đơn giản và nhanh chóng
- **Thanh toán trực tuyến**:
  - VNPAY Payment Gateway
  - VietQR (Chuyển khoản ngân hàng qua QR Code)
- **Quản lý tài khoản**: Đăng ký, đăng nhập, quản lý thông tin cá nhân
- **Lịch sử đơn hàng**: Theo dõi trạng thái đơn hàng
- **Đánh giá sản phẩm**: Chia sẻ trải nghiệm về sản phẩm
- **Yêu thích**: Lưu danh sách sản phẩm yêu thích

### 👨‍💼 Dành Cho Quản Trị Viên
- **Dashboard**: Tổng quan doanh thu, đơn hàng, thống kê
- **Quản lý sản phẩm**: CRUD sản phẩm, loại sản phẩm, hình ảnh
- **Quản lý đơn hàng**: Xem, cập nhật trạng thái đơn hàng
- **Quản lý khách hàng**: Xem danh sách, thông tin khách hàng
- **Quản lý nhà cung cấp**: Thêm, sửa, xóa nhà cung cấp
- **Quản lý nhân viên**: Phân quyền, quản lý tài khoản nhân viên
- **Hệ thống phân quyền**: Kiểm soát truy cập theo vai trò
- **Báo cáo thống kê**: Doanh thu, sản phẩm bán chạy, xu hướng

## 🛠️ Công Nghệ Sử Dụng

### Backend
- **Framework**: ASP.NET Core 8.0 MVC
- **Database**: SQL Server
- **ORM**: Entity Framework Core 9.0.10
- **Authentication**: Cookie-based Authentication
- **API Documentation**: Swagger/OpenAPI

### Frontend
- **View Engine**: Razor Pages
- **CSS Framework**: Bootstrap (tùy chỉnh)
- **JavaScript**: jQuery, vanilla JS

### Thanh Toán
- **VNPAY**: Cổng thanh toán điện tử
- **VietQR**: Tạo mã QR chuyển khoản ngân hàng

## 📋 Yêu Cầu Hệ Thống

- **.NET SDK**: 8.0 hoặc cao hơn
- **SQL Server**: 2019 hoặc cao hơn (hoặc SQL Server Express)
- **Visual Studio**: 2022 hoặc VS Code
- **RAM**: Tối thiểu 4GB
- **Dung lượng**: Tối thiểu 500MB

## ⚙️ Cài Đặt

### 1. Clone Repository

```bash
git clone [repository-url]
cd QLBH
```

### 2. Cấu Hình Database

#### 2.1. Cập nhật Connection String

Mở file `appsettings.json` và cập nhật connection string:

```json
{
  "ConnectionStrings": {
    "Default": "Server=YOUR_SERVER_NAME;Database=TPTshop2025;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

#### 2.2. Tạo Database

Có 2 cách để tạo database:

**Cách 1: Sử dụng Migration (Khuyến nghị)**
```bash
dotnet ef database update
```

**Cách 2: Chạy SQL Scripts**
```bash
# Các file SQL nằm trong thư mục sql/
# Chạy các file theo thứ tự
```

### 3. Cấu Hình Thanh Toán

#### 3.1. VNPAY

Đăng ký tài khoản VNPAY Sandbox tại: https://sandbox.vnpayment.vn

Cập nhật trong `appsettings.json`:

```json
"VnPay": {
  "TmnCode": "YOUR_TMN_CODE",
  "HashSecret": "YOUR_HASH_SECRET",
  "BaseUrl": "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html",
  "ReturnUrl": "http://localhost:5098/checkout/vnpay-return"
}
```

#### 3.2. VietQR

Cập nhật thông tin tài khoản ngân hàng:

```json
"VietQR": {
  "AcqId": YOUR_BANK_CODE,
  "AccountNo": "YOUR_ACCOUNT_NUMBER",
  "AccountName": "YOUR_ACCOUNT_NAME",
  "Template": "compact2",
  "ClientId": "",
  "ApiKey": ""
}
```

### 4. Restore Dependencies

```bash
dotnet restore
```

### 5. Build Project

```bash
dotnet build
```

### 6. Chạy Ứng Dụng

```bash
dotnet run
```

Hoặc nhấn **F5** trong Visual Studio.

Ứng dụng sẽ chạy tại: `https://localhost:5098` hoặc `http://localhost:5098`

## 📂 Cấu Trúc Thư Mục

```
QLBH/
├── Areas/
│   └── Admin/                  # Khu vực quản trị
│       ├── Controllers/        # Controllers cho admin
│       └── Views/              # Views cho admin
├── Controllers/                # Controllers cho trang khách hàng
│   ├── AccountController.cs    # Xác thực, đăng ký, đăng nhập
│   ├── CartController.cs       # Giỏ hàng
│   ├── CheckoutController.cs   # Thanh toán
│   ├── DonHangController.cs    # Đơn hàng
│   ├── HangHoaController.cs    # Sản phẩm
│   ├── HomeController.cs       # Trang chủ
│   └── LienHeController.cs     # Liên hệ
├── Models/                     # Entity Models từ Database
│   ├── TPTshop2025Context.cs   # DbContext
│   ├── HangHoa.cs              # Model sản phẩm
│   ├── KhachHang.cs            # Model khách hàng
│   ├── HoaDon.cs               # Model hóa đơn
│   └── ...
├── ViewModels/                 # View Models cho Razor Views
├── Views/                      # Razor Views
│   ├── Home/
│   ├── HangHoa/
│   ├── Cart/
│   ├── Checkout/
│   └── Shared/
├── Services/                   # Business Logic Services
│   ├── CartService.cs          # Service quản lý giỏ hàng
│   └── VnPayService.cs         # Service tích hợp VNPAY
├── Payment/                    # Payment Integration
│   └── VietQrOptions.cs        # Cấu hình VietQR
├── Helpers/                    # Utility Classes
├── ViewComponents/             # Reusable View Components
├── wwwroot/                    # Static files
│   ├── css/
│   ├── js/
│   └── images/
│       ├── hanghoa/            # Hình ảnh sản phẩm
│       ├── loai/               # Hình ảnh loại sản phẩm
│       └── ncc/                # Hình ảnh nhà cung cấp
├── sql/                        # SQL Scripts
├── Program.cs                  # Entry point
├── appsettings.json            # Cấu hình ứng dụng
└── QLBH.csproj                # Project file
```

## 🔐 Tài Khoản Mặc Định

### Quản Trị Viên
```
Username: admin
Password: admin123
```

### Khách Hàng Test
```
Username: customer1
Password: customer123
```

> ⚠️ **Lưu ý**: Hãy thay đổi mật khẩu mặc định ngay sau khi cài đặt!

## 🌐 API Documentation

Sau khi chạy ứng dụng, truy cập Swagger UI tại:
```
http://localhost:5098/swagger
```

## 📝 Hướng Dẫn Sử Dụng

### Dành Cho Khách Hàng

1. **Đăng ký tài khoản**: Truy cập `/Account/Register`
2. **Đăng nhập**: Truy cập `/Account/Login`
3. **Mua sắm**: 
   - Duyệt sản phẩm trên trang chủ
   - Xem chi tiết sản phẩm
   - Thêm vào giỏ hàng
4. **Thanh toán**:
   - Xem giỏ hàng `/Cart`
   - Tiến hành thanh toán `/Checkout`
   - Chọn phương thức thanh toán (COD/VNPAY/VietQR)
5. **Theo dõi đơn hàng**: Truy cập `/DonHang`

### Dành Cho Quản Trị Viên

1. **Đăng nhập Admin**: Truy cập `/Admin/Account/Login`
2. **Quản lý sản phẩm**:
   - Thêm sản phẩm mới
   - Cập nhật thông tin, hình ảnh
   - Quản lý tồn kho
3. **Quản lý đơn hàng**:
   - Xem danh sách đơn hàng
   - Cập nhật trạng thái (Chờ xác nhận → Đang giao → Hoàn thành)
4. **Xem báo cáo**: Dashboard thống kê doanh thu, đơn hàng

## 🧪 Testing

### Chạy Unit Tests

```bash
dotnet test
```

### Test Thanh Toán

#### VNPAY Sandbox
- Sử dụng thẻ test của VNPAY
- Tài liệu: https://sandbox.vnpayment.vn/apis/docs/huong-dan-tich-hop/

#### VietQR
- Quét mã QR bằng app ngân hàng
- Kiểm tra nội dung chuyển khoản

## 🚀 Deployment

### Deploy lên IIS

1. Publish ứng dụng:
```bash
dotnet publish -c Release -o ./publish
```

2. Tạo Application Pool mới trong IIS
3. Tạo Website mới, trỏ đến thư mục `publish`
4. Cấu hình connection string cho production trong `appsettings.json`

### Deploy lên Azure

1. Tạo Azure Web App
2. Tạo Azure SQL Database
3. Cập nhật connection string trong Azure Portal
4. Deploy từ Visual Studio hoặc GitHub Actions

## 🔧 Troubleshooting

### Lỗi kết nối Database
```
Fix: Kiểm tra connection string và đảm bảo SQL Server đang chạy
```

### Lỗi Migration
```bash
dotnet ef database drop
dotnet ef migrations remove
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### Lỗi 404 cho Static Files
```
Fix: Đảm bảo đã gọi app.UseStaticFiles() trong Program.cs
```

### Lỗi Authentication/Authorization
```
Fix: Kiểm tra thứ tự middleware trong Program.cs:
1. app.UseAuthentication()
2. app.UseAuthorization()
```

## 📚 Dependencies

```xml
<PackageReference Include="Microsoft.EntityFrameworkCore" Version="9.0.10" />
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="9.0.10" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="9.0.10" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.10" />
<PackageReference Include="Microsoft.VisualStudio.Web.CodeGeneration.Design" Version="8.0.7" />
<PackageReference Include="Swashbuckle.AspNetCore" Version="10.0.1" />
```

## 🤝 Đóng Góp

Mọi đóng góp đều được chào đón! Vui lòng:

1. Fork repository
2. Tạo branch mới (`git checkout -b feature/AmazingFeature`)
3. Commit changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to branch (`git push origin feature/AmazingFeature`)
5. Tạo Pull Request

## 📄 License

[Chọn license phù hợp: MIT, Apache 2.0, GPL, etc.]

## 👥 Tác Giả

- **Tên dự án**: QLBH - Quản Lý Bán Hàng
- **Phiên bản**: 1.0.0
- **Database**: TPTshop2025

## 📞 Liên Hệ

- **Email**: [your-email@example.com]
- **Website**: [your-website.com]
- **GitHub**: [github.com/your-username]

## 🎯 Roadmap

### Version 1.1 (Đang phát triển)
- [ ] Tích hợp Momo Payment
- [ ] Hệ thống chat trực tuyến
- [ ] Thông báo real-time (SignalR)
- [ ] Đánh giá sản phẩm có hình ảnh

### Version 2.0 (Kế hoạch)
- [ ] Mobile App (React Native/Flutter)
- [ ] Multi-language support
- [ ] AI recommendation system
- [ ] Advanced analytics dashboard

## ⚡ Performance Tips

1. **Caching**: Sử dụng Redis cho session và cache
2. **CDN**: Sử dụng CDN cho static files
3. **Image Optimization**: Nén và tối ưu hình ảnh
4. **Database Indexing**: Tạo index cho các trường thường query

## 🔒 Security

- ✅ SQL Injection protection (Entity Framework)
- ✅ XSS protection (Razor automatic encoding)
- ✅ CSRF protection (AntiForgeryToken)
- ✅ Password hashing
- ✅ HTTPS enforcement
- ✅ Role-based authorization

## 📊 Database Schema

Hệ thống sử dụng database `TPTshop2025` với các bảng chính:

- `HangHoa`: Sản phẩm
- `Loai`: Danh mục sản phẩm
- `KhachHang`: Thông tin khách hàng
- `HoaDon`: Đơn hàng
- `ChiTietHD`: Chi tiết đơn hàng
- `NhaCungCap`: Nhà cung cấp
- `NhanVien`: Nhân viên
- `TrangThai`: Trạng thái đơn hàng
- `DanhGia`: Đánh giá sản phẩm
- `YeuThich`: Sản phẩm yêu thích

## 📝 Changelog

### Version 1.0.0 (2025-01-12)
- ✨ Release phiên bản đầu tiên
- ✅ Hoàn thiện tính năng cơ bản
- ✅ Tích hợp VNPAY và VietQR
- ✅ Hệ thống quản trị admin
- ✅ Giỏ hàng và đặt hàng

---

**Cảm ơn bạn đã sử dụng QLBH System!** 🎉
#   Q L B H 
 
 
