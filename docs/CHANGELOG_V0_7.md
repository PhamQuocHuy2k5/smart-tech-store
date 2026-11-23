# SMART TECH STORE V0.7 — kiểm thử dự báo và báo cáo doanh nghiệp

## Thay đổi mã nguồn

1. AI forecasting: tách 4 tuần validation dùng để lựa chọn `RandomForest` hoặc `Moving Average 4` với 4 tuần test cuối cùng dùng đánh giá sau lựa chọn. Trong mỗi bước backtest chỉ dùng lịch sử có trước thời điểm dự báo; không huấn luyện trên nhãn của tuần cần dự đoán. Kết quả trả về thêm `selected_mae`, `selected_rmse`, `selected_wape`, `evaluation_protocol` và `evaluation` theo SKU.
2. Không dự báo cho SKU có dưới **20 tuần quan sát liên tục**, có tuần thiếu, hay các kỳ kiểm thử gần nhất bị hết hàng; API trả 422 khi không có chuỗi hợp lệ. Chuỗi hoàn toàn bằng 0 làm WAPE không xác định: trả `-1` để tương thích contract tổng hợp cũ và `null` trong đánh giá SKU; không gọi đây là 0% sai số.
3. ASP.NET Core lưu giao thức đánh giá và MAE của phương pháp được chọn vào ghi chú ForecastRun; các trường MAE/RMSE/WAPE baseline và Random Forest trong DB tiếp tục chứa kết quả kiểm thử, không phải training.
4. File Excel bổ sung sheet **Danh gia AI**: danh sách các lần dự báo đã lưu trong SQL Server, baseline/model metrics và ghi chú. Các sheet đơn hàng/kho trước đây giữ nguyên; chưa có chart Excel tự động.
5. Data Quality Center điều chỉnh ngưỡng lịch sử theo yêu cầu 20 tuần của pipeline mới.
6. Trang chủ React đặt lại trạng thái tải/lỗi khi thay đổi URL tìm kiếm và dùng AbortController để không hiển thị phản hồi cũ sau điều hướng nhanh.
7. Bổ sung 5 bài kiểm thử cho đánh giá holdout, kiểm tra không dùng test để chọn phương pháp, WAPE không xác định, dữ liệu ngắn và truy vết theo SKU.

## Bằng chứng kiểm thử hiện tại

- `cd ai-service && PYTHONPATH=. pytest -q`: **29 passed** (Python 3.13.5).
- `python -m compileall -q ai-service/app`: **đạt**.
- `npm install --offline`: thất bại vì thiếu package `@types/node` trong npm cache. Thử npm install online cũng hết thời gian chờ. **Chưa build frontend**.
- Không có .NET SDK/SQL Server runtime trong môi trường hiện tại: **chưa build C#; chưa kiểm thử EF, Excel thực thi, SQL Server hoặc end-to-end**. Sheet Excel mới chỉ được review source và cần kiểm chứng bằng .NET trên Windows.

## Giới hạn cần minh bạch

- 20 tuần dữ liệu/1 SKU vẫn rất ít cho ML dự báo; so sánh trên holdout không chứng minh được độ chính xác khi triển khai thực tế.
- 4 tuần test để đo sai số là cỡ mẫu nhỏ. Cần bổ sung nhiều cửa sổ backtesting và dữ liệu lịch sử trước khi đưa ra kết luận định lượng trong báo cáo nghiên cứu.
- Mô hình hồi quy chỉ dùng history và các đặc trưng đơn giản, chưa có data pipeline thị trường, không được gọi đó là Demand Sensing.
- Chưa có DB migrations, thanh toán sandbox, Zalo, image search, PC Builder và E2E test.
- Không đổi schema SQL Server trong V0.7; cấu trúc demo sử dụng EF EnsureCreated, không thay đổi DB hiện tại khi nâng cấp source.

## Hướng dẫn test nhanh

```powershell
cd ai-service
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt pytest httpx
$env:AI_INTERNAL_KEY='YOUR_LOCAL_KEY'
python -m pytest -q
```

Để chạy toàn bộ website vẫn cần .NET 10 SDK, SQL Server, npm dependencies theo README; phải build/test từng lớp trước khi gọi bản phát hành.
