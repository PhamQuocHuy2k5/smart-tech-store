# SMART TECH STORE – SDLC + ADLC thực thi (V1.2)

## Mục tiêu
Kết hợp vòng đời SDLC (yêu cầu → thiết kế → code → test → triển khai) với vòng lặp AI Agent **chọn việc → sửa code → kiểm chứng → ghi kết quả → cải tiến**. Không đồng nhất *có source* với *đã hoạt động*.

## Cổng nghiệm thu (quality gates)

| Cổng | Điều kiện kiểm chứng | Trạng thái phiên V1.2 |
|---|---|---|
| G0 – Yêu cầu | Đối chiếu source và phạm vi đồ án | Đã đọc source V1.1, còn thiếu chức năng nâng cao |
| G1 – AI unit | `cd ai-service; python -m pytest tests -q` | 39 PASS trong môi trường này |
| G2 – Backend compile | `dotnet build` | CHƯA CHẠY – thiếu .NET SDK |
| G3 – Frontend compile | `cd frontend; npm install; npm run build` | CHƯA CHẠY – thiếu npm dependencies |
| G4 – SQL readiness | `/api/health/ready` trả 200 khi SQL Server kết nối | CHƯA CHẠY – không có SQL Server |
| G5 – Quy trình bán hàng | `tools/smoke-cod.ps1`, test giao dịch đồng thời | CHƯA CHẠY |
| G6 – Nghiệm thu giao diện và UML | E2E, responsive, sơ đồ ↔ mã nguồn | CHƯA CHẠY |

## Quy trình cho mọi lần phát triển
1. Nêu một yêu cầu và tiêu chí đầu ra đo được.
2. Đọc mã liên quan và xác định rủi ro thay đổi.
3. Chỉnh sửa có phạm vi, giữ nguyên các hợp đồng API trừ khi có lý do.
4. Chạy test liên quan, sau đó test hồi quy.
5. Nếu thất bại: ghi nguyên nhân, sửa, chạy lại; không tự đánh dấu đạt.
6. Cập nhật sơ đồ PlantUML, bảng truy vết, README và changelog.
7. Đóng gói phiên bản, lưu bằng chứng và vấn đề còn tồn tại.

## Tình trạng phân hệ quan trọng
- Dự báo AI: đã qua unit tests; chưa có backtest trên bộ dữ liệu thực được giám sát.
- Đặt hàng và tồn kho: có triển khai transaction; concurrency chưa được kiểm chứng trên SQL Server.
- Backend: target **net10.0** trong source; cần cài đúng SDK 10 (hoặc có kế hoạch migration có kiểm chứng nếu buộc dùng net8).
- UI: React có nhiều màn hình nhưng chưa build và chưa E2E.
- UML: còn thiếu bộ sơ đồ đầy đủ được đối chiếu với hành vi chạy thực.

## Nguyên tắc bảo vệ
Không công bố PASS tổng thể khi G2–G6 chưa đạt. Các kết quả AI từ dữ liệu tổng hợp phải mang nhãn tổng hợp. Readiness endpoint chỉ phản ánh khả năng kết nối DB, không khẳng định migration/schema chính xác hay nghiệp vụ hoạt động.
