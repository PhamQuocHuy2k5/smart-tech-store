# SMART TECH STORE V0.5 – Thay đổi và kết quả kiểm tra thực tế

## Đã lập trình trong lần này

1. Thêm `ai-service/app/replenishment.py`: máy tính nhập hàng có xét nhu cầu dự báo theo từng tuần, lead time, thời gian dự trữ, tồn khả dụng, hàng đang về trước hạn, số lượng đặt tối thiểu, bội số đóng gói, giá vốn và ngân sách.
2. Thêm endpoint nội bộ `POST /internal/replenishment/preview` có bảo vệ `X-Internal-Key`, chỉ đọc dữ liệu và không tự duyệt đơn nhập.
3. Thêm API quản trị `POST /api/admin/replenishment/preview/{variantId}` để truy xuất tồn kho và *kết quả dự báo đã lưu trong SQL Server*, sau đó gọi FastAPI. API yêu cầu quyền Admin.
4. Thêm UI `frontend/src/ReplenishmentPreview.tsx` và mục **Nhập kho AI** trong Admin; hiển thị lý do đề xuất, lượng nhập, giá dự kiến, giới hạn ngân sách và giả định tính toán.
5. Thêm 11 bài kiểm thử cho thuật toán nhập hàng và xác thực endpoint (các trường hợp biên, nhập theo bội số, ngân sách, giới hạn horizon).
6. Thêm PlantUML Sequence Diagram cho luồng xem trước đề xuất nhập hàng; bổ sung hướng dẫn và chỉ dẫn kiểm thử.

## Đã chạy trong môi trường hiện tại

`cd ai-service && python -m pytest -q` → **24 passed** (13 test từ V0.4 + 11 test mới).

`python -m compileall -q app` → kiểm tra cú pháp Python thành công.

## Chưa có bằng chứng hoàn thành

- **Không thể kiểm thử build React:** `npm install` bản V0.4 bị timeout do môi trường không tải được package. Component mới cũng chưa được build với dependencies thật.
- **Không thể biên dịch ASP.NET Core**: môi trường thiếu `dotnet`, chưa xác nhận đoạn C# mới build thành công.
- **SQL Server và E2E**: chưa chạy trong môi trường hiện tại; kết nối C# → SQL Server → FastAPI → React chưa được xác minh.
- **Dữ liệu AI**: dữ liệu bán hàng có thể không liên tục, API forecast có thể trả 422 hợp lệ nếu không đủ lịch sử; không tự sinh dữ liệu để che kết quả thiếu.
- **Lead time / incoming:** giá trị nhập tay của quản trị viên, chưa lấy từ phiếu đặt hàng/nhà cung cấp thật; API không tạo PO.
- **Không triển khai thanh toán online, Zalo, tìm kiếm ảnh, PC Builder** trong bản này.

## Cách chạy phần kiểm thử được xác minh

```powershell
cd ai-service
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt
pip install pytest httpx
$env:PYTHONPATH='.'
python -m pytest -q
```

## Công việc kế tiếp được ưu tiên

1. Build Frontend/Backend trên Windows có npm/.NET SDK và kiểm tra C# Compile.
2. Thiết lập migrations thay cho `EnsureCreated`, chạy SQL Server LocalDB/Express và integration tests.
3. Tạo lịch quan sát nhu cầu theo tuần có xử lý stockout và zero-sales ngày đủ điều kiện.
4. Lưu phương pháp dự báo theo SKU và phiên bản mô hình; tách validation và final holdout nếu có đủ dữ liệu.
5. Tích hợp dòng xử lý đề xuất → duyệt → phiếu nhập → nhận hàng, bao gồm audit.
