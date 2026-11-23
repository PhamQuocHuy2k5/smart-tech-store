# SMART TECH STORE – UI refinement V1.8

## Nội dung sửa trực tiếp
- Trang chủ: cải thiện headline, khối giới thiệu, nhịp khoảng trắng và CTA.
- Thêm dải danh mục 5 mục dễ truy cập: Laptop, Điện thoại, PC, Phụ kiện, Tư vấn AI.
- Cải thiện card danh mục, trạng thái hover/focus, giao diện trên màn hình nhỏ.
- Phân biệt rõ khi API sản phẩm lỗi so với khi API trả về danh mục rỗng; có nút thử tải lại.
- Giữ lại API và nghiệp vụ. Không thêm sản phẩm hoặc doanh thu giả để làm đầy trang.
- Giữ logo xanh–tím STS, favicon và các phân hệ Admin / AI hiện có.

## Vấn đề của bản nguồn vẫn cần sửa trên máy người dùng
- Ảnh chụp cho thấy frontend chạy, nhưng truy vấn sản phẩm thất bại (`Failed to fetch`): Backend/SQL chưa thông. Phần trống không thể giải quyết chỉ bằng CSS.
- FastAPI module thực tế là `app.main:app` (không phải `main:app`). Launcher hiện có đã dùng `app.main:app`.
- Backend khi chạy thủ công cần Jwt:Key, cấu hình Development và connection string. Launcher đang cấp các biến này cho tiến trình con; cần kiểm tra log nếu readiness không thành công.
- Các dependency có cảnh báo bảo mật trong log máy người dùng; chưa sửa tùy tiện để tránh phá tương thích.

## Xác minh tại môi trường tạo bản này
- TSX: `transpileModule` không có lỗi cú pháp.
- Python AI: 39/39 test passed.
- Chưa thể chạy `npm install` offline (thiếu @types/node trong npm cache); KHÔNG xác nhận frontend production build của V1.8.
- Chưa chạy .NET/SQL Server trong môi trường tạo bản.

## Lệnh chạy trên Windows
Trong thư mục chứa `CHAY_SMART_TECH_STORE.ps1`:
```powershell
powershell -ExecutionPolicy Bypass -File .\CHAY_SMART_TECH_STORE.ps1 -SqlServer 'LAPTOP-FGT2G759\SQLEXPRESS' -DemoData
```
Sau khi khởi động, kiểm tra `http://localhost:5000/api/health/ready`, `http://localhost:8000/health`, `http://localhost:5173`. Xem `.local/logs/*.log` khi một dịch vụ không sẵn sàng.
