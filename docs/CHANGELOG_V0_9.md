# SMART TECH STORE V0.9 – Customer Self-Service Cancellation

## Đã viết mã
- Endpoint `POST /api/orders/my/{id}/cancel` yêu cầu JWT và giới hạn truy vấn theo `UserId`.
- Chỉ đơn COD `AwaitingConfirmation`, `PaymentStatus=Pending` mới được tự hủy.
- Transaction Serializable giải phóng `Reserved` theo SKU, không trừ `OnHand`.
- AuditLog và Notification được lưu cùng transaction.
- React Account có nút hủy với xác nhận, trạng thái gửi yêu cầu, cập nhật đơn và xử lý lỗi.
- Thêm UML Sequence cho luồng khách hàng hủy đơn.

## Chưa được xác nhận
- Không có .NET SDK hoặc SQL Server ở môi trường tạo bản này: **chưa build C# hoặc test transaction đồng thời**.
- Chưa có node_modules ở frontend: **chưa build React**.
- V0.9 không thay đổi schema, không cần migration mới cho phần hủy đơn.
- Khi SQL Server gặp deadlock do tác vụ kho đồng thời, backend hiện chưa bổ sung retry strategy cho toàn bộ operation.

## Test thủ công bắt buộc trên Windows
1. Tạo đơn COD và kiểm tra `InventoryBalances.Reserved` tăng.
2. Dùng tài khoản chủ đơn nhấn hủy, xác nhận trạng thái `Cancelled`, `Reserved` giảm đúng và `OnHand` giữ nguyên.
3. Đăng nhập tài khoản khác, gọi endpoint với cùng ID phải trả 404.
4. Đơn `Processing`/`Shipped` phải trả 409 khi khách tự hủy.
5. Nhấn hủy trùng hai lần: lần thứ hai trả 409, không giải phóng giữ kho lần hai.
6. Thử hủy đồng thời lúc Admin xác nhận đơn: đảm bảo chỉ một trạng thái hợp lệ được ghi.

## Cần tiếp tục
- Build React, ASP.NET Core, kết nối SQL Server và chạy end-to-end trên Windows.
- Bổ sung integration tests xUnit, database migration thay `EnsureCreated`, E2E tests.
- Tích hợp thanh toán sandbox và chính sách hoàn trả riêng.
