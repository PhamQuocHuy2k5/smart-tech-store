# V1.2 – Quality Gates, readiness và quy trình SDLC + ADLC

- Giữ nguyên project V1.1, thêm endpoint `GET /api/health/ready` kiểm tra kết nối SQL Server qua EF Core, trả 200/503; không lộ connection string hoặc thông báo ngoại lệ.
- Thêm `ai-service/pytest.ini` cho phép chạy tests bằng `python -m pytest` ngay trong thư mục ai-service mà không tự thiết lập PYTHONPATH.
- Thêm `tools/verify.ps1`, `tools/verify.sh` để chạy kiểm thử AI và build backend/frontend khi có SDK; các bước thiếu môi trường là NOT RUN và trả exit code lỗi, không báo PASS.
- Thêm `tools/smoke-readiness.ps1` để kiểm chứng live backend + SQL Server sau khi chạy trên Windows.
- Thêm `docs/SDLC_ADLC_EXECUTION_V1_2.md` với stage gates thực tế.
- Bằng chứng hiện tại: 39/39 tests Python PASS. C# và React không build được trong môi trường hiện tại do thiếu .NET SDK / npm dependencies; SQL Server và end-to-end chưa chạy.
