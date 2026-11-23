# SMART TECH STORE V1.6 — Báo cáo xếp hạng độc lập

Nguồn: V1.5 Analytics. Chỉ sửa BusinessAnalytics.cs và BusinessReports.tsx, thêm tài liệu nghiệm thu. Không thay đổi cấu trúc SQL Server, AI hoặc luồng đặt hàng.

## Đã thay đổi
- `topProducts`: top 20 theo doanh thu, không thay đổi contract cũ.
- `topByUnits`: top 20 theo số đơn vị bán; xếp doanh thu giảm dần khi đồng hạng.
- `topByProfit`: top 20 theo lợi nhuận gộp; xếp doanh thu giảm dần khi đồng hạng.
- Giao diện Admin > Báo cáo kinh doanh: ba chế độ xếp hạng có nút chuyển.
- Excel: tách ba sheet `Top doanh thu`, `Top ban chay`, `Top loi nhuan` thay cho sheet top đơn.
- Tối ưu tính giá vốn cho biểu đồ: tổng giá vốn từng đơn được tính một lần trước khi gom nhóm kỳ.

## Phạm vi dữ liệu
- Chỉ tính đơn có trạng thái `Completed` và lọc theo `CreatedAt` UTC (KHÔNG PHẢI ngày hoàn tất).
- Lợi nhuận = doanh thu từ chi tiết đơn - giá vốn chụp tại thời điểm mua, chưa trừ vận chuyển, chiết khấu, vận hành và hoàn trả.
- Sản phẩm/danh mục/thương hiệu lịch sử tra từ danh mục hiện hành; không phải snapshot.
- Biểu đồ không sinh các kỳ 0 khi không có đơn; xem là giới hạn cần cải thiện.

## Kết quả xác minh trong phiên này
- `python -m pytest -q` (ai-service): 39 passed.
- `npm run build` (frontend): FAILED do thiếu node_modules/dependencies (react, recharts, @types); không thể xác thực TS/React build.
- `dotnet build`: NOT RUN do môi trường không có .NET SDK.
- SQL Server, xuất Excel và kiểm thử giao diện: NOT RUN.
- Source contract check: chạy qua `tools/check-report-contract.py` (chỉ kiểm tra dây nối mã nguồn; KHÔNG thay thế build hay test API).

## Nghiệm thu cần làm trên Windows
1. Chạy `npm install` trong frontend, sau đó `npm run build`; sửa mọi lỗi TypeScript.
2. Chạy `dotnet restore` và `dotnet build` trong backend/SmartTech.Api.
3. Khởi động SQL Server Development, tạo đơn Completed theo bộ dữ liệu kiểm thử có thể kiểm toán.
4. Mở Admin > Báo cáo kinh doanh, đối chiếu top số lượng/lợi nhuận/doanh thu độc lập.
5. Xuất Excel, kiểm tra ba sheet và so sánh tổng doanh thu/giá vốn theo kỳ.
6. Kiểm tra bảo mật: người không phải Admin phải bị từ chối ở cả hai endpoint.

## Ưu tiên tiếp theo
Build toàn hệ thống và kiểm thử tích hợp trên SQL Server; sau đó bổ sung `CompletedAt`, lịch sử giá trị tồn kho và timestamp phê duyệt AI trước khi báo cáo tài chính chính thức.
