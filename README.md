QLBH – Hệ Thống Quản Lý Bán Hàng
📌 Giới thiệu

QLBH (Quản Lý Bán Hàng) là ứng dụng web quản lý bán hàng trực tuyến, xây dựng bằng ASP.NET Core 8.0 MVC.
Dự án phục vụ học tập và thực hành, mô phỏng một hệ thống thương mại điện tử cơ bản.

✨ Chức năng chính
🛒 Khách hàng

Xem, tìm kiếm sản phẩm

Thêm / cập nhật giỏ hàng

Đặt hàng và theo dõi đơn hàng

Thanh toán:

VNPAY

VietQR

Quản lý tài khoản cá nhân

👨‍💼 Quản trị viên

Dashboard thống kê

Quản lý sản phẩm (CRUD)

Quản lý đơn hàng

Quản lý khách hàng

Phân quyền người dùng

🛠 Công nghệ sử dụng

Backend

ASP.NET Core 8.0 MVC

Entity Framework Core

SQL Server

Frontend

Razor Pages

Bootstrap

JavaScript / jQuery

Thanh toán

VNPAY

VietQR

⚙️ Cài đặt & chạy dự án
1️⃣ Clone source
git clone https://github.com/nguyenvantien20042004-hash/QLBH.git
cd QLBH

2️⃣ Cấu hình Database

Mở appsettings.json:

"ConnectionStrings": {
  "Default": "Server=.;Database=TPTshop2025;Trusted_Connection=True;TrustServerCertificate=True"
}

3️⃣ Tạo database
dotnet ef database update

4️⃣ Chạy ứng dụng
dotnet run


Hoặc nhấn F5 trong Visual Studio.

📂 Cấu trúc thư mục (rút gọn)
QLBH/
├── Controllers/
├── Models/
├── Views/
├── Services/
├── ViewModels/
├── wwwroot/
├── sql/
├── Program.cs
├── appsettings.json
└── QLBH.csproj

🔐 Tài khoản test

Admin

admin / admin123


Khách hàng

customer1 / customer123


⚠️ Nên đổi mật khẩu sau khi chạy.

👤 Tác giả

Nguyễn Tiền

Sinh viên CNTT – ASP.NET MVC

🚀 Ghi chú

Dự án phục vụ học tập

Có thể mở rộng thêm Momo, SignalR, Mobile App

📜 Phiên bản

v1.0.0 – 12/01/2026
