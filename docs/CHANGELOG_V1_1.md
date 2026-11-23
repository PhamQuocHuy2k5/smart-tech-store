# SMART TECH STORE – V1.1 (04/11/2026)

## Có mã nguồn mới
- **AI monitoring** (`ai-service/app/monitoring.py`): đối soát dự báo với số lượng thực tế trong các tuần đã kết thúc, tính MAE/RMSE/WAPE và độ lệch có dấu; xuất cảnh báo ngưỡng kiểm tra (không khẳng định data drift).
- **API FastAPI**: `POST /internal/forecast/monitor` được bảo vệ bằng `X-Internal-Key`; kiểm tra dữ liệu thiếu, trùng (SKU/model/week), âm hoặc NaN; baseline chỉ được báo cáo khi có đủ tất cả điểm đối chiếu.
- **ASP.NET Core**: `GET /api/admin/forecast/monitor` chỉ dành cho Admin; ghép dự báo đã lưu và tổng hợp bán theo tuần từ SQL Server; chỉ lấy các kỳ đã kết thúc, được dự báo trước tuần mục tiêu; không coi dữ liệu thiếu hoặc có stockout là 0.
- **React**: tab **Giám sát AI**, báo cáo sai số, bias, cảnh báo, trạng thái trống/tải/lỗi. Các chỉ số do API trả về, không hardcode dữ liệu trình diễn.

## Bằng chứng kiểm thử đã chạy
- `cd ai-service && PYTHONPATH=. python -m pytest -q`
- **39 passed** (29 test cũ + 10 test mới) – xem `docs/TEST_OUTPUT_V1_1.txt`.
- `npm install --offline` **không chạy được** vì npm cache không có `@types/node` (`ENOTCACHED`). `npm install` có kết nối bị timeout.
- `dotnet` không có trong môi trường này, do vậy **chưa build C#**, chưa kiểm thử SQL Server, frontend hoặc end-to-end. API proxy C# và giao diện mới chỉ được review tĩnh, chưa được xác nhận chạy thực tế.

## Giới hạn và lưu ý
- Model monitoring mới có giá trị khi đã có các tuần dự báo và doanh số thực tế tương ứng; lúc đầu trang sẽ rỗng, không giả mạo lịch sử.
- Những tuần hoàn toàn không có bản ghi bán hàng hiện bị bỏ qua, vì schema hiện tại không phân biệt tuần thực sự bán 0 với tuần thiếu ETL. Cần thêm nhật ký hoàn tất ETL theo tuần để đối soát cả các tuần có doanh số bằng 0.
- Chưa thiết kế công cụ drift test thống kê hay tự huấn luyện lại; cảnh báo hiện dựa trên ngưỡng theo dõi có cấu hình ở Python.
- Nếu triển khai nhiều dự báo từ các lần chạy khác nhau cùng SKU, mỗi run được đánh giá tách biệt theo mã `model_version-run-id`.

## Ưu tiên tới
1. Build React/C#, chạy migrations SQL Server và kiểm thử hồi quy API trên môi trường Windows có SDK và dependencies.
2. Kiểm thử checkout thực tế với concurrent purchases và idempotency cùng SQL transaction.
3. Bổ sung chốt dữ liệu bán 0 theo tuần để giám sát không bỏ sót các kỳ không có đơn.
4. Hoàn thiện báo cáo Excel và giao diện storefront.
