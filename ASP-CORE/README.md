# Cửa hàng phim ASP.NET Core MVC

Bài Lab Phát triển ứng dụng thương mại điện tử tại UEH. Website mô phỏng luồng xem danh mục phim, thêm phim vào giỏ và đặt hàng với thông tin giao hàng mẫu.

## Công nghệ và chức năng

- .NET 10, ASP.NET Core MVC, Razor, Bootstrap, Entity Framework Core và SQL Server.
- Quản lý phim, thể loại và ảnh bìa. Giỏ hàng dùng Session.
- Checkout lưu hóa đơn, chi tiết phim và giao hàng. Ứng dụng gửi email qua Gmail SMTP khi có cấu hình.

## Cấu trúc

- `SourceCode/` chứa dự án MVC, migration, giao diện và tệp cấu hình mẫu.
- `Report/` chứa báo cáo và ảnh minh chứng.

## Chạy dự án

Cài .NET 10 SDK và công cụ `dotnet-ef` phiên bản 10.0.x. Từ thư mục `ASP-CORE/SourceCode`, chạy:

```powershell
dotnet restore
Copy-Item appsettings.example.json appsettings.json
```

Điền thông tin SQL Server của bạn trong `appsettings.json` hoặc dùng biến môi trường `ConnectionStrings__DefaultConnection`. Nếu cần xác nhận đơn qua Gmail, cấu hình thêm `Email__Address` và `Email__AppPassword` trong môi trường chạy.

```powershell
dotnet ef database update
dotnet run --launch-profile http
```

Mở địa chỉ localhost hiển thị trong Terminal. Áp dụng migration khi cần tạo cơ sở dữ liệu hoặc khi có migration mới.
