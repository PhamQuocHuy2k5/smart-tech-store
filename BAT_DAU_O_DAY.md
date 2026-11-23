# SMART TECH STORE – Hướng dẫn chạy trên Windows

## Chạy trên máy có SQL Server

Cần cài **SQL Server (Express/Developer), .NET 10 SDK, Node.js 22 và Python 3.11/3.12**. Lần đầu phải có Internet để tải NuGet/npm/pip. Mở **PowerShell** tại thư mục này:

```powershell
powershell -ExecutionPolicy Bypass -File .\CHAY_SMART_TECH_STORE.ps1 -SqlServer "localhost\SQLEXPRESS" -DemoData
```

Nếu dùng SQL Server instance mặc định:

```powershell
powershell -ExecutionPolicy Bypass -File .\CHAY_SMART_TECH_STORE.ps1 -SqlServer "localhost" -DemoData
```

Khi sẵn sàng, website sẽ mở ở **http://localhost:5173**. Sau lần cài đầu có thể dùng `-SkipInstall` để bỏ qua pip/npm/NuGet restore. Không dùng `-DemoData` khi không muốn tạo 3 sản phẩm minh họa. Dữ liệu seed chỉ dành cho Development và được mô tả rõ là demo, **không phải bộ dữ liệu huấn luyện thực**.

Tài khoản Admin không được tự tạo bằng mật khẩu cố định. Khi backend đã chạy lần đầu và SQL Server sẵn sàng, hãy dừng ứng dụng rồi chạy lệnh tạo admin theo hướng dẫn trong `README.md`. Các quy trình mua hàng cần đăng nhập.

Kiểm tra:

```powershell
powershell -ExecutionPolicy Bypass -File .\KIEM_TRA_HE_THONG.ps1
```

Dừng dịch vụ:

```powershell
powershell -ExecutionPolicy Bypass -File .\DUNG_SMART_TECH_STORE.ps1
```

## Vấn đề thường gặp

- **SQL Server readiness FAIL:** SQL Server chưa cài/chưa chạy, sai tên instance hoặc Windows Authentication chưa có quyền. Chỉnh `-SqlServer` theo máy. Kiểm tra firewall/SQL Server Configuration Manager.
- **npm install FAIL:** cần Internet, Node.js đúng phiên bản và proxy nếu mạng trường học có giới hạn.
- **.NET 10 missing:** cần .NET 10 SDK, không phải .NET Runtime.
- **AI FAIL:** đọc `.local/logs/ai.err.log`; Python cần có `venv` và gói trong requirements.
- **Port 5000/8000/5173 đã dùng:** dừng tiến trình cũ, sau đó chạy lại.
- **Ứng dụng mở nhưng thao tác lỗi:** chạy `KIEM_TRA_HE_THONG.ps1` và xem `.local/logs/`; bài kiểm tra readiness không đảm bảo checkout, SQL concurrency hay thanh toán thực.

## Giới hạn kỹ thuật

Launcher chỉ tự động hóa **cài dependency, sinh khóa bảo mật development, tạo DB mới qua EF EnsureCreated, khởi động 3 dịch vụ và kiểm tra readiness**. Không tự cài SQL Server, không tự xử lý database đang dùng migrations, không tích hợp thanh toán online/LLM/Zalo khi chưa có tài khoản. `EnsureCreated` là cách bootstrap database demo, không thay thế EF Core migrations. Không công bố website lên Internet với cấu hình development.
