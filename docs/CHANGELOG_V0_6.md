# SMART TECH STORE V0.6 — nhật ký thay đổi và giới hạn xác minh

## Nguồn

Tiếp tục từ `SMART_TECH_STORE_V0_5`, không tạo lại backend/frontend/AI service. Không thay đổi các endpoint đặt hàng, giữ kho, huấn luyện AI đã có.

## Tính năng bổ sung (mã nguồn)

- `GET /api/admin/data-quality` trả về trạng thái chất lượng dữ liệu **đọc trực tiếp SQL Server** và được bảo vệ bằng quyền `AdminOnly`.
- Các quy tắc: SKU không có dòng kho, số lượng kho không hợp lệ, giá âm, SKU đang mở thuộc sản phẩm ẩn, giá bán bằng 0, ảnh sản phẩm thiếu, lịch sử bán <12 tuần, thiếu tuần và tuần gần đây bị hết hàng, dữ liệu số lượng bán âm.
- `frontend/src/DataQualityPanel.tsx` tạo trang quản trị mới, hiển thị KPI, trạng thái tải/lỗi, lọc mức độ, dữ liệu thực từ API.
- Thêm `docs/uml/DataQuality_Sequence.puml` để truy vết tương tác frontend–API–SQL Server.

## Phân biệt nghiệp vụ và AI

Phần kiểm soát dữ liệu mới là **rule-based validation**, không phải mô hình Machine Learning. Nó giúp chuẩn bị và làm sạch dữ liệu trước khi dùng cho AI dự báo; không thay thế kiểm thử hoặc đánh giá mô hình.

## Kiểm thử & giới hạn

- Python: thực thi `python -m pytest -q` trong `ai-service`, lưu đầu ra vào `docs/AI_TEST_OUTPUT_V0_6.txt`.
- C#: chưa xác minh biên dịch và chạy SQL Server nếu môi trường thiếu .NET SDK và DB thật.
- React: npm dependencies không tải được trong môi trường làm việc; vì thế chưa xác nhận `npm run build` hoàn tất.
- Chưa kiểm thử tích hợp API mới với SQL Server thực, chưa xác nhận toàn bộ website end-to-end.
- Các tích hợp LLM, Zalo, thanh toán online và những module AI khác chưa được kích hoạt hoặc xác nhận thành công.

## Rủi ro cần giải quyết

1. Kiểm thử build .NET SDK và React ở máy có đầy đủ dependencies.
2. Chạy kiểm thử SQL Server có dữ liệu sản phẩm/tồn kho/lịch sử để xác minh bộ quy tắc.
3. Thêm migration EF Core thay thế `EnsureCreated` trước khi coi hệ thống có khả năng nâng cấp cơ sở dữ liệu an toàn.
4. Hoàn thiện luồng mua hàng, đối soát kho và bảo mật giao dịch trước các module AI mở rộng.
